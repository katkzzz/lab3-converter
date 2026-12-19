import { useState, type FormEvent } from "react";
import { api, ApiError } from "./api";
import { Field } from "./Field";
import { PasswordInput } from "./PasswordInput";

type Report = (message: string) => void;
function message(error: unknown) {
    return error instanceof Error
        ? error.message
        : "Не удалось выполнить действие.";
}
export function Login({
    onLogin,
    report,
}: {
    onLogin: () => Promise<void>;
    report: Report;
}) {
    const [busy, setBusy] = useState(false);
    const [errors, setErrors] = useState<Record<string, string>>({});
    async function submit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        const form = new FormData(event.currentTarget);
        const validation: Record<string, string> = {};
        if (!String(form.get("name") ?? "").trim()) validation.name = "Введите логин.";
        if (!form.get("password")) validation.password = "Введите пароль.";
        setErrors(validation);
        if (Object.keys(validation).length) return;
        setBusy(true);
        report("");
        try {
            await api("login", {
                name: form.get("name"),
                password: form.get("password"),
            });
            await onLogin();
        } catch (error) {
            setErrors({ password: error instanceof ApiError && error.status === 401 ? "Неверный логин или пароль." : message(error) });
        } finally {
            setBusy(false);
        }
    }
    return (
        <section className="login">
            <span className="eyebrow">ДОБРО ПОЖАЛОВАТЬ</span>
            <h2>Вход в аккаунт</h2>
            <form onSubmit={submit} noValidate onChange={() => setErrors({})}>
                <Field id="name" title="Логин">
                    <input
                        id="name"
                        name="name"
                        autoComplete="username"
                        aria-invalid={!!errors.name}
                        aria-describedby={errors.name ? "login-name-error" : undefined}
                        required
                    />
                    {errors.name && <span id="login-name-error" className="field-error" role="alert">{errors.name}</span>}
                </Field>
                <Field id="password" title="Пароль">
                    <PasswordInput
                        id="password"
                        name="password"
                        autoComplete="current-password"
                        aria-invalid={!!errors.password}
                        aria-describedby={errors.password ? "login-password-error" : undefined}
                        required
                    />
                    {errors.password && <span id="login-password-error" className="field-error" role="alert">{errors.password}</span>}
                </Field>
                <button disabled={busy}>{busy ? "Входим…" : "Войти"}</button>
            </form>
        </section>
    );
}
