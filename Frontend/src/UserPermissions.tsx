import { useState } from "react";
import { api, type User, type ConversionModule } from "./api";

type Report = (message: string) => void;
function message(error: unknown) {
    return error instanceof Error
        ? error.message
        : "Не удалось выполнить действие.";
}
export function UserPermissions({
    user,
    modules,
    report,
}: {
    user: User;
    modules: ConversionModule[];
    report: Report;
}) {
    const [selected, setSelected] = useState(user.modules);
    const [busy, setBusy] = useState(false);
    async function save() {
        setBusy(true);
        try {
            await api("rights", { name: user.name, modules: selected });
            report("Права сохранены.");
        } catch (error) {
            report(message(error));
        } finally {
            setBusy(false);
        }
    }
    return (
        <div className="user">
            <strong>{user.name}</strong>
            <small>{user.role}</small>
            {modules.map((item) => (
                <label key={item.id} className="check">
                    <input
                        type="checkbox"
                        checked={selected.includes(item.id)}
                        onChange={(event) =>
                            setSelected(
                                event.target.checked
                                    ? [...selected, item.id]
                                    : selected.filter((id) => id !== item.id),
                            )
                        }
                    />
                    {item.from} → {item.to}
                </label>
            ))}
            <button onClick={save} disabled={busy}>
                Сохранить права
            </button>
        </div>
    );
}
