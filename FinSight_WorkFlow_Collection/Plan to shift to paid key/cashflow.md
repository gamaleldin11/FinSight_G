# Plan Replace the Groq node with the ITI Gateway model (`openai.gpt-oss-120b-10`)

## Context

The Langflow flow `FinSight_CashFlow_time_series_Nixtla.json` uses a Groq model node that
produces a LangChain `LanguageModel` feeding a Tool Calling Agent. The user wants to swap Groq
for the paid `openai.gpt-oss-120b-10` model served by the ITI student gateway
(`httpapiaccess.iti.net.egapiv1studentchat`).

This is not a drop-in swap. Testing the gateway (with the user's key) established hard constraints
that rule out Langflow's built-in OpenAIGroq nodes, so we must build a small custom Langflow
component that wraps the gateway as a LangChain chat model and emulates tool calling so the
existing agent keeps working unchanged.

### Flow shape (in `FinSight_WorkFlow_CollectionFinSight_CashFlow_time_series_Nixtla.json`)
`Chat Input` + `Prompt Template` → Tool Calling Agent ← Groq node (`model_output` → agent `model` input),
agent binds 3 tools (`GetCompanyContextTool`, `GetLatestForecastTool`, `PostAlertsToWebhookTool`) → `Chat Output`.
- Model→agent edge node `GroqModel-dBAA5` handle `model_output` (type `LanguageModel`, method `build_model`) → `ToolCallingAgent-OFyZM` field `model`. (JSON lines ~3–31 and node ~1781–2170.)

### Gateway facts (verified by live probes)
- URL `POST {base_url}studentchat`, base `httpapiaccess.iti.net.egapiv1`, header `Authorization Bearer sbg_...`.
- Request `{model_id,messages[{role,content}],max_tokens,temperature}`. NOTE `content` (the `multimodal-chat` sample uses `text` — different endpoint).
- Response (success) `{output_text,usage{...,stop_reason},estimated_cost_usd,...}` — bespoke, not OpenAI `choices[]` → built-in OpenAI node cannot parse it.
- Response (failure) `{error{code,message,details}}`.
- `system` role rejected by gpt-oss-120b (`ValidationException This model doesn't support system messages`) → fold system text into a user turn.
- Multi-turn `user``assistant` roles work (verified).
- Reasoning model low `max_tokens` (e.g. 30) → empty `output_text` (budget spent on reasoning). Default to ~1500.
- Tool calls dropped sending `tools` is accepted, model consumes tokens, but the response has no tool-call field → native tool calling is unusable → emulate via prompt + JSON parsing.

## Approach (user-approved)

Build a custom Langflow component subclassing `LCModelComponent` (same base as the Groq node), whose
`build_model()` returns a custom `BaseChatModel` that talks to the gateway and emulates tool calling.
Deliver both a standalone `.py` and an edited flow JSON.

### Component design
Two classes in one modulecode block

1. `ITIGatewayChatModel(BaseChatModel)` — the LangChain model
   - Fields `base_url`, `api_key`, `model_id`, `max_tokens` (default 1500), `temperature` (default 0.2), plus `_bound_tools` (list of OpenAI-format tool schemas).
   - `bind_tools(self, tools, kwargs)` convert each tool via `langchain_core.utils.function_calling.convert_to_openai_tool`, return a copy of self carrying `_bound_tools` (so `create_tool_calling_agent` works).
   - `_generate(messages, stop, run_manager, kwargs)`
     - Message mapping (verified-safe roles) `SystemMessage` → prepend into the first `user` message; `HumanMessage` → `user`; `AIMessage` → `assistant` (if it carried emulated `tool_calls`, render them as readable assistant text); `ToolMessage` → `user` labeled `Tool name returned content`.
     - Tool-call emulation if `_bound_tools` present, append an instruction block to the folded usersystem content describing each tool's JSON schema and telling the model to call tools respond with ONLY `{tool_calls[{name..,arguments{..}}]}`, otherwise answer normally. Do not send `tools` to the gateway (it drops them).
     - POST `{base_url}studentchat` with `{model_id, messages, max_tokens, temperature}` via `requests` (timeout ~90s). Raise on `{error...}`.
     - Parse `output_text` strip code fences, attempt to extract a JSON object with `tool_calls` (or a bare `{name,arguments}`). If found → return `AIMessage(content=, tool_calls=[{name,args,idfcall_{uuid4}}])`; else → `AIMessage(content=output_text)`.
     - If `output_text` empty AND `stop_reason == max_tokens` → retry once with doubled `max_tokens`, else raise a clear error.
   - `_llm_type` → `iti_gateway_gpt_oss`.
   - This makes the existing `ToolCallingAgent` work unchanged its output parser reads `AIMessage.tool_calls`; when empty it finishes with `content`.

2. `ITIGatewayModel(LCModelComponent)` — the Langflow node
   - `display_name = ITI Gateway (gpt-oss)`, custom iconnamedescription.
   - `inputs = [LCModelComponent.get_base_inputs(), SecretStrInput(api_key), MessageTextInput(base_url, value=httpapiaccess.iti.net.egapiv1), MessageTextInput(model_id, value=openai.gpt-oss-120b-10), IntInput(max_tokens, value=1500), SliderInput(temperature, value=0.2, range 0–2)]`.
   - `build_model()` → returns `ITIGatewayChatModel(...)`. Keep the inherited `model_output` (type `LanguageModel`, method `build_model`) so the agent edge stays type-compatible.

## Files

- Create `FinSight_WorkFlow_Collectioniti_gateway_model.py` — the standalone custom component (both classes), importable in Langflow via New Custom Component  components folder.
- Create `FinSight_WorkFlow_CollectionFinSight_CashFlow_time_series_Nixtla.ITIGateway.json` — a copy of the flow with the Groq node replaced (original left intact for easy diffrollback).

### JSON edit method (low-risk transform of the existing Groq node)
The Groq node already has exactly the output we need (`model_output` → `LanguageModel`, method `build_model`) and the right input types (SecretStrMessageTextIntSlider). Transform it in place rather than hand-authoring a node from scratch
- Replace `template.code.value` with the custom component source.
- Change `type`, `display_name`, `description`, `icon`, `metadata.module`, and the node class name to the ITI component; swap the `model_name` dropdown for a `model_id` `MessageTextInput` (value `openai.gpt-oss-120b-10`); set `base_url` value to the gateway; set `max_tokens` value 1500.
- Keep the `model_output` output block unchanged (namemethodtypes) so the agent edge remains valid.
- Update the model→agent edge (JSON ~3–31) change the source `dataType``id` strings from `GroqModel``GroqModel-dBAA5` to the new node typeid in `sourceHandle`, `source`, and the composite edge `id`. Target handle (agent `model` input) is unchanged.
- Set `api_key` value to the user's `sbg_...` key (or leave as a Langflow secret reference — confirm during implementation whether to inline the key or keep it a global secret).

If Langflow rejects the imported custom-component node, fall back to the UI method below using the `.py`.

## Verification

1. Unit smoke (outside Langflow) small Python script importing `ITIGatewayChatModel`; call `.invoke(Capital of Egypt in one word)` → expect `Cairo`. Then `.bind_tools([...]).invoke(call get_weather for Cairo)` → expect an `AIMessage` with populated `.tool_calls`. (Uses the live gateway + key.)
2. In Langflow (UI path, also the fallback) add the component via New Custom Component (or components dir), drop it on the canvas, drag its Language Model output to the Tool Calling Agent's model input, delete the Groq node, set keybase_urlmodel_id. Open the Playground and send a query that should trigger a tool (e.g. asks for the latest forecast) → confirm the agent invokes `GetLatestForecastTool` and returns a grounded answer.
3. Imported JSON path import `...ITIGateway.json` into Langflow, confirm the node loads with fields populated and the edge to the agent is intact, then repeat the Playground test.
4. Watch `estimated_cost_usd`budget on the dashboard (each call ≈ $0.0005; well within the $10 budget).

## Notes  risks
- Emulated tool calling depends on gpt-oss following the JSON-output instruction; parsing is defensive (code-fence stripping, both `{tool_calls[...]}` and bare-object forms). May need light prompt tuning after the first Playground run.
- API key handling decide at implementation time between inlining `sbg_...` in the JSON vs. a Langflow global secret (recommended for the shareable JSON).