import { useState } from "react";
import type { FormEvent } from "react";
import { login } from "../api/authApi";
import { useAuthStore } from "../store/authStore";

export function LoginPage() {
  const setToken = useAuthStore((state) => state.setToken);
  const [userName, setUserName] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError("");
    setIsSubmitting(true);

    try {
      const result = await login({ userName, password });
      setToken(result.token);
    } catch {
      setError("User name or password is invalid.");
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <main className="auth-layout">
      <form className="login-form" onSubmit={handleSubmit}>
        <p className="eyebrow">FinSight</p>
        <h1>Sign in</h1>
        <label>
          User name
          <input value={userName} onChange={(event) => setUserName(event.target.value)} />
        </label>
        <label>
          Password
          <input
            type="password"
            value={password}
            onChange={(event) => setPassword(event.target.value)}
          />
        </label>
        {error ? <p className="form-error">{error}</p> : null}
        <button type="submit" disabled={isSubmitting}>
          {isSubmitting ? "Signing in..." : "Sign in"}
        </button>
      </form>
    </main>
  );
}
