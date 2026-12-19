import { useState, useEffect } from "react";
import * as Tabs from "@radix-ui/react-tabs";
import { api, type CurrentUser, type ConversionModule } from "./api";
import { Login } from "./Login";
import { Converter } from "./Converter";
import { Administration } from "./Administration";

type Report = (message: string) => void;
function message(error: unknown) {
    return error instanceof Error
        ? error.message
        : "Не удалось выполнить действие.";
}
export function App() {
    const [user, setUser] = useState<CurrentUser>();
    const [modules, setModules] = useState<ConversionModule[]>([]);
    const [notice, setNotice] = useState("");
    const [loading, setLoading] = useState(true);
    async function refresh() {
        const current = await api<CurrentUser>("me");
        const items = await api<ConversionModule[]>("modules");
        setUser(current);
        setModules(items);
    }
    useEffect(() => {
        refresh()
            .catch(() => {})
            .finally(() => setLoading(false));
    }, []);
    async function logout() {
        try {
            await api("logout", {});
            setUser(undefined);
            setNotice("");
        } catch (error) {
            setNotice(message(error));
        }
    }
    return (
        <>
            <header>
                <b>▦ PACKET / LAB</b>
                {user && (
                    <div>
                        {user.name}{" "}
                        <button className="secondary" onClick={logout}>
                            Выйти
                        </button>
                    </div>
                )}
            </header>
            <main>
                <span className="eyebrow">
                    ИНСТРУМЕНТЫ ДЛЯ ОЛИМПИАДНЫХ ЗАДАЧ
                </span>
                <h1>Конвертер пакетов</h1>
                {notice && (
                    <div className="notice" role="status">
                        {notice}
                    </div>
                )}
                {loading ? (
                    <p>Загрузка…</p>
                ) : !user ? (
                    <Login onLogin={refresh} report={setNotice} />
                ) : (
                    <Tabs.Root defaultValue="convert">
                        <Tabs.List aria-label="Разделы приложения">
                            <Tabs.Trigger value="convert">
                                Конвертация
                            </Tabs.Trigger>
                            {user.admin && (
                                <Tabs.Trigger value="admin">
                                    Администрирование
                                </Tabs.Trigger>
                            )}
                        </Tabs.List>
                        <Tabs.Content value="convert">
                            <Converter modules={modules} report={setNotice} />
                        </Tabs.Content>
                        {user.admin && (
                            <Tabs.Content value="admin">
                                <Administration
                                    modules={modules}
                                    refresh={refresh}
                                    report={setNotice}
                                />
                            </Tabs.Content>
                        )}
                    </Tabs.Root>
                )}
            </main>
        </>
    );
}
