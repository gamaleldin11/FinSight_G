"""ITI Gateway (gpt-oss) — custom Langflow model component.

Wraps the ITI student gateway (`POST {base_url}/student/chat`) as a LangChain
chat model so it can drive Langflow's Tool Calling Agent.

Why a custom component instead of the built-in OpenAI/Groq node:
  * The gateway response shape is bespoke (`{"output_text", "usage", ...}`),
    not OpenAI's `choices[]`, so no built-in node can parse it.
  * gpt-oss-120b on this gateway rejects `system` messages -> we fold system
    text into a user turn.
  * It is a reasoning model: small max_tokens returns empty text -> default high.
  * Native tool calls are DROPPED by the gateway response, so we EMULATE tool
    calling: inject tool schemas into the prompt and parse a JSON tool-call
    object back out of `output_text` into `AIMessage.tool_calls`.

The module is dual-purpose:
  * Inside Langflow, `ITIGatewayModel` is the component (needs `lfx`).
  * Standalone (no `lfx`), `ITIGatewayChatModel` can be imported and used
    directly for smoke tests.
"""

from __future__ import annotations

import json
import re
import uuid
from typing import Any

import requests
from langchain_core.callbacks import CallbackManagerForLLMRun
from langchain_core.language_models.chat_models import BaseChatModel
from langchain_core.messages import (
    AIMessage,
    BaseMessage,
    HumanMessage,
    SystemMessage,
    ToolMessage,
)
from langchain_core.outputs import ChatGeneration, ChatResult
from langchain_core.utils.function_calling import convert_to_openai_tool


def _as_text(content: Any) -> str:
    """LangChain message content may be a str or a list of content blocks."""
    if isinstance(content, str):
        return content
    if isinstance(content, list):
        parts = []
        for block in content:
            if isinstance(block, str):
                parts.append(block)
            elif isinstance(block, dict):
                parts.append(block.get("text") or block.get("content") or "")
        return "".join(parts)
    return str(content) if content is not None else ""


def _find_json_object(text: str) -> dict | None:
    """Extract the first balanced {...} JSON object from text, tolerating
    code fences and surrounding prose. Returns the parsed dict or None."""
    t = text.strip()
    # Strip a leading ```json / ``` fence if present.
    fence = re.match(r"^```[a-zA-Z]*\s*(.*?)\s*```$", t, flags=re.DOTALL)
    if fence:
        t = fence.group(1).strip()
    start = t.find("{")
    if start == -1:
        return None
    depth = 0
    in_str = False
    esc = False
    for i in range(start, len(t)):
        ch = t[i]
        if in_str:
            if esc:
                esc = False
            elif ch == "\\":
                esc = True
            elif ch == '"':
                in_str = False
            continue
        if ch == '"':
            in_str = True
        elif ch == "{":
            depth += 1
        elif ch == "}":
            depth -= 1
            if depth == 0:
                candidate = t[start : i + 1]
                try:
                    obj = json.loads(candidate)
                    return obj if isinstance(obj, dict) else None
                except (ValueError, TypeError):
                    return None
    return None


def _parse_emulated_tool_calls(output_text: str) -> list[dict] | None:
    """Turn a model reply into LangChain tool_calls, or None for a plain answer.

    Accepts either {"tool_calls":[{"name","arguments"}, ...]} or a bare single
    call {"name","arguments"}.
    """
    obj = _find_json_object(output_text)
    if not obj:
        return None

    raw_calls = None
    if isinstance(obj.get("tool_calls"), list):
        raw_calls = obj["tool_calls"]
    elif "name" in obj and ("arguments" in obj or "args" in obj):
        raw_calls = [obj]

    if not raw_calls:
        return None

    calls = []
    for c in raw_calls:
        if not isinstance(c, dict):
            continue
        # OpenAI-style nesting: {"function": {"name", "arguments"}}
        fn = c.get("function") if isinstance(c.get("function"), dict) else c
        name = fn.get("name")
        if not name:
            continue
        args = fn.get("arguments", fn.get("args", {}))
        if isinstance(args, str):
            try:
                args = json.loads(args)
            except (ValueError, TypeError):
                args = {"__raw__": args}
        if not isinstance(args, dict):
            args = {"__value__": args}
        calls.append(
            {
                "name": name,
                "args": args,
                "id": f"call_{uuid.uuid4().hex[:12]}",
                "type": "tool_call",
            }
        )
    return calls or None


class ITIGatewayChatModel(BaseChatModel):
    """LangChain chat model backed by the ITI student gateway `/student/chat`."""

    base_url: str = "http://apiaccess.iti.net.eg/api/v1"
    api_key: str = ""
    model_id: str = "openai.gpt-oss-120b-1:0"
    max_tokens: int = 1500
    temperature: float = 0.2
    request_timeout: int = 90
    # OpenAI-format tool schemas attached by bind_tools(); empty = no tools.
    bound_tools: list[dict] = []

    @property
    def _llm_type(self) -> str:
        return "iti_gateway_gpt_oss"

    def bind_tools(self, tools: list, **kwargs: Any) -> "ITIGatewayChatModel":
        formatted = [convert_to_openai_tool(t) for t in tools]
        return self.model_copy(update={"bound_tools": formatted})

    # -- message mapping -----------------------------------------------------
    def _to_gateway_messages(self, messages: list[BaseMessage]) -> list[dict]:
        gw: list[dict] = []
        pending_system: list[str] = []
        for m in messages:
            if isinstance(m, SystemMessage):
                pending_system.append(_as_text(m.content))
            elif isinstance(m, HumanMessage):
                text = _as_text(m.content)
                if pending_system:
                    text = "\n\n".join(pending_system + [text])
                    pending_system = []
                gw.append({"role": "user", "content": text})
            elif isinstance(m, AIMessage):
                text = _as_text(m.content)
                tool_calls = getattr(m, "tool_calls", None) or []
                if tool_calls:
                    rendered = "; ".join(
                        f'{c.get("name")}({json.dumps(c.get("args", {}))})'
                        for c in tool_calls
                    )
                    text = (text + "\n" if text else "") + f"[Called tools: {rendered}]"
                gw.append({"role": "assistant", "content": text or "(no content)"})
            elif isinstance(m, ToolMessage):
                name = getattr(m, "name", None) or "tool"
                gw.append(
                    {"role": "user", "content": f'Tool "{name}" returned: {_as_text(m.content)}'}
                )
            else:
                gw.append({"role": "user", "content": _as_text(m.content)})

        if pending_system:
            gw.insert(0, {"role": "user", "content": "\n\n".join(pending_system)})

        # Inject the tool-calling instruction onto the active (last user) turn.
        if self.bound_tools:
            instruction = self._tool_instruction()
            for i in range(len(gw) - 1, -1, -1):
                if gw[i]["role"] == "user":
                    gw[i]["content"] = gw[i]["content"] + "\n\n" + instruction
                    break
            else:
                gw.append({"role": "user", "content": instruction})
        return gw

    def _tool_instruction(self) -> str:
        schemas = json.dumps(self.bound_tools, ensure_ascii=False, indent=2)
        return (
            "You can use tools. To call one or more tools, reply with ONLY a JSON "
            "object and nothing else, in this exact form:\n"
            '{"tool_calls": [{"name": "<tool_name>", "arguments": { ... }}]}\n'
            "If you do NOT need a tool, reply normally with your final answer and "
            "do not output any JSON.\n"
            f"Available tools (OpenAI function schema):\n{schemas}"
        )

    # -- gateway call --------------------------------------------------------
    def _call_gateway(self, gw_messages: list[dict], max_tokens: int) -> dict:
        resp = requests.post(
            f"{self.base_url}/student/chat",
            headers={
                "Authorization": f"Bearer {self.api_key}",
                "Content-Type": "application/json",
            },
            json={
                "model_id": self.model_id,
                "messages": gw_messages,
                "max_tokens": max_tokens,
                "temperature": self.temperature,
            },
            timeout=self.request_timeout,
        )
        try:
            data = resp.json()
        except ValueError as exc:
            msg = f"ITI gateway returned non-JSON (HTTP {resp.status_code}): {resp.text[:300]}"
            raise RuntimeError(msg) from exc
        if isinstance(data, dict) and data.get("error"):
            err = data["error"]
            msg = f"ITI gateway error: {err.get('code')} - {err.get('message')} {err.get('details', '')}"
            raise RuntimeError(msg)
        resp.raise_for_status()
        return data

    def _generate(
        self,
        messages: list[BaseMessage],
        stop: list[str] | None = None,
        run_manager: CallbackManagerForLLMRun | None = None,
        **kwargs: Any,
    ) -> ChatResult:
        gw_messages = self._to_gateway_messages(messages)

        data = self._call_gateway(gw_messages, self.max_tokens)
        output_text = (data.get("output_text") or "").strip()
        stop_reason = (data.get("usage") or {}).get("stop_reason")

        # Reasoning model may spend the whole budget thinking -> retry once bigger.
        if not output_text and stop_reason == "max_tokens":
            data = self._call_gateway(gw_messages, self.max_tokens * 2)
            output_text = (data.get("output_text") or "").strip()

        if not output_text:
            raise RuntimeError(
                "ITI gateway returned empty output_text "
                f"(stop_reason={stop_reason}). Try increasing max_tokens."
            )

        tool_calls = _parse_emulated_tool_calls(output_text) if self.bound_tools else None
        if tool_calls:
            message = AIMessage(content="", tool_calls=tool_calls)
        else:
            message = AIMessage(content=output_text)

        return ChatResult(generations=[ChatGeneration(message=message)])


# ---------------------------------------------------------------------------
# Langflow component (only defined when running inside Langflow, which has lfx).
# ---------------------------------------------------------------------------
try:
    from lfx.base.models.model import LCModelComponent
    from lfx.field_typing import LanguageModel
    from lfx.field_typing.range_spec import RangeSpec
    from lfx.io import IntInput, MessageTextInput, SecretStrInput, SliderInput

    class ITIGatewayModel(LCModelComponent):
        display_name: str = "ITI Gateway (gpt-oss)"
        description: str = "Chat via the ITI student gateway (/student/chat), with emulated tool calling."
        icon = "bot"
        name = "ITIGatewayModel"

        inputs = [
            *LCModelComponent.get_base_inputs(),
            SecretStrInput(
                name="api_key",
                display_name="ITI API Key",
                info="Student gateway key (sbg_...). Sent as 'Authorization: Bearer'.",
                real_time_refresh=True,
            ),
            MessageTextInput(
                name="base_url",
                display_name="Gateway Base URL",
                info="Base path before /student/chat.",
                value="http://apiaccess.iti.net.eg/api/v1",
                advanced=True,
            ),
            MessageTextInput(
                name="model_id",
                display_name="Model ID",
                info="Bedrock model id approved for your key.",
                value="openai.gpt-oss-120b-1:0",
            ),
            IntInput(
                name="max_tokens",
                display_name="Max Output Tokens",
                info="Reasoning model: keep this generous (>=1000) or output_text may be empty.",
                value=1500,
            ),
            SliderInput(
                name="temperature",
                display_name="Temperature",
                value=0.2,
                range_spec=RangeSpec(min=0, max=2, step=0.01),
                advanced=True,
            ),
        ]

        def build_model(self) -> LanguageModel:  # type: ignore[type-var]
            return ITIGatewayChatModel(
                base_url=(self.base_url or "http://apiaccess.iti.net.eg/api/v1").rstrip("/"),
                api_key=self.api_key or "",
                model_id=self.model_id or "openai.gpt-oss-120b-1:0",
                max_tokens=self.max_tokens or 1500,
                temperature=self.temperature if self.temperature is not None else 0.2,
            )

except ImportError:
    # Running standalone (no Langflow); ITIGatewayChatModel is still usable.
    ITIGatewayModel = None  # type: ignore[assignment,misc]
