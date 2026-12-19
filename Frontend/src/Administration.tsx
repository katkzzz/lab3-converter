import { useState, useEffect, type FormEvent } from "react";
import { api, ApiError, type User, type ConversionModule } from "./api";
import { Field } from "./Field";
import { PasswordInput } from "./PasswordInput";
import { UserPermissions } from "./UserPermissions";

type Report = (message: string) => void;
function message(error: unknown) {
    return error instanceof Error
        ? error.message
        : "Не удалось выполнить действие.";
}
export function Administration({
    modules,
    refresh,
    report,
}: {
    modules: ConversionModule[];
    refresh: () => Promise<void>;
    report: Report;
}) {
    const [users, setUsers] = useState<User[]>([]);
    const [busy, setBusy] = useState(false);
    const [errors, setErrors] = useState<Record<string, string>>({});
    const loadUsers = async () => setUsers(await api<User[]>("users"));
    useEffect(() => {
        loadUsers().catch((error) => report(message(error)));
    }, []);
    async function register(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        const target = event.currentTarget;
        const form = new FormData(target);
        const validation: Record<string, string> = {};
        if (!String(form.get("name") ?? "").trim()) validation.name = "Введите логин.";
        if (String(form.get("password") ?? "").length < 8) validation.password = "Пароль минимум 8 символов.";
        setErrors(validation);
        report("");
        if (Object.keys(validation).length) return;
        setBusy(true);
        try {
            await api("users", {
                name: form.get("name"),
                password: form.get("password"),
            });
            target.reset();
            await loadUsers();
            report("Пользователь создан.");
        } catch (error) {
            if (error instanceof ApiError && Object.keys(error.errors).length) {
                setErrors(Object.fromEntries(Object.entries(error.errors).map(([field, messages]) => [field, messages[0]])));
            } else setErrors({ form: message(error) });
        } finally {
            setBusy(false);
        }
    }
    async function install(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        const target = event.currentTarget;
        const form = new FormData(target);
        setBusy(true);
        try {
            await api("plugins", form);
            target.reset();
            await refresh();
            report("Модуль установлен.");
        } catch (error) {
            report(message(error));
        } finally {
            setBusy(false);
        }
    }
    return (
        <div className="admin-grid">
            <section>
                <h2>Пользователи</h2>
                <form onSubmit={register} noValidate onChange={() => setErrors({})}>
                    <Field id="new-name" title="Новый логин">
                        <input id="new-name" name="name" maxLength={100} required aria-invalid={!!errors.name} aria-describedby={errors.name ? "new-name-error" : undefined} />
                        {errors.name && <span id="new-name-error" className="field-error" role="alert">{errors.name}</span>}
                    </Field>
                    <Field id="new-password" title="Пароль">
                        <PasswordInput
                            id="new-password"
                            name="password"
                            minLength={8}
                            autoComplete="new-password"
                            aria-invalid={!!errors.password}
                            aria-describedby={errors.password ? "new-password-error" : undefined}
                            required
                        />
                        {errors.password && <span id="new-password-error" className="field-error" role="alert">{errors.password}</span>}
                    </Field>
                    <button disabled={busy}>Создать пользователя</button>
                    {errors.form && <p className="field-error" role="alert">{errors.form}</p>}
                </form>
                {users.map((user) => (
                    <UserPermissions
                        key={user.name}
                        user={user}
                        modules={modules}
                        report={report}
                    />
                ))}
            </section>
            <section>
                <h2>Модули преобразования</h2>
                <p>Подключите новое направление с помощью DLL.</p>
                <form onSubmit={install}>
                    <Field id="plugin" title="Библиотека модуля">
                        <input
                            id="plugin"
                            type="file"
                            name="file"
                            accept=".dll"
                            required
                        />
                    </Field>
                    <button disabled={busy}>Установить модуль</button>
                </form>
            </section>
        </div>
    );
}
