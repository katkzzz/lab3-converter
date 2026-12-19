import { useRef, useState, type FormEvent } from "react";
import { api, type ConversionModule, type ConversionResult } from "./api";
import { Field } from "./Field";

const MAX_FILE_BYTES = 30 * 1024 * 1024;
interface Inspection {
    token: string; name: string; format: string; tests: number; groups: number;
    timeLimitSeconds: number | null; memoryLimitBytes: number | null;
    modules: ConversionModule[];
}
function fileSize(bytes: number) {
    return bytes < 1024 * 1024 ? `${(bytes / 1024).toFixed(1)} КБ` : `${(bytes / 1024 / 1024).toFixed(1)} МБ`;
}

export function Converter({ modules, report }: { modules: ConversionModule[]; report: (message: string) => void }) {
    const [file, setFile] = useState<File>();
    const [error, setError] = useState("");
    const [result, setResult] = useState<ConversionResult>();
    const [busy, setBusy] = useState(false);
    const [inspection, setInspection] = useState<Inspection>();
    const [target, setTarget] = useState("");
    const [dragging, setDragging] = useState(false);
    const input = useRef<HTMLInputElement>(null);

    function selectFile(files: FileList | null) {
        if (busy || !files?.length) return;
        setResult(undefined);
        setInspection(undefined);
        setFile(undefined);
        const candidate = files[0];
        if (files.length !== 1) setError("Выберите один ZIP-пакет.");
        else if (!candidate.name.toLowerCase().endsWith(".zip")) setError("Поддерживаются только ZIP-файлы.");
        else if (!candidate.size) setError("Файл пустой.");
        else if (candidate.size > MAX_FILE_BYTES) setError("Размер ZIP не должен превышать 30 МБ.");
        else { setFile(candidate); setError(""); }
        if (input.current) input.current.value = "";
    }

    async function submit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        if (!file) { setError("Выберите ZIP-пакет."); return; }
        const form = new FormData(event.currentTarget);
        form.set("file", file);
        setBusy(true); setError(""); setResult(undefined); report("");
        try {
            const checked = await api<Inspection>("packages/inspect", form);
            setInspection(checked);
            setTarget(checked.modules[0]?.id ?? "");
        }
        catch (error) { setError(error instanceof Error ? error.message : "Не удалось преобразовать пакет."); }
        finally { setBusy(false); }
    }

    async function convert() {
        if (!inspection) return;
        setBusy(true); setError(""); setResult(undefined);
        try { setResult(await api<ConversionResult>("packages/convert", { token: inspection.token, module: target })); }
        catch (error) { setError(error instanceof Error ? error.message : "Ошибка конвертации."); }
        finally { setBusy(false); }
    }

    return <section aria-busy={busy}>
        <span className="eyebrow">01 / КОНВЕРТАЦИЯ</span>
        <h2>Преобразование пакета</h2>
        <form onSubmit={submit}>
            <Field id="module" title="Исходный формат">
                <select id="module" name="format" required disabled={busy} onChange={() => { setInspection(undefined); setResult(undefined); }}>
                    {[...new Set(modules.map(item => item.from))].map(format => <option key={format} value={format}>{format}</option>)}
                </select>
            </Field>
            <div className={`drop-zone${dragging ? " dragging" : ""}`} onDragOver={event => {
                event.preventDefault(); if (!busy) setDragging(true);
            }} onDragLeave={event => { if (!event.currentTarget.contains(event.relatedTarget as Node)) setDragging(false); }}
                onDrop={event => { event.preventDefault(); setDragging(false); selectFile(event.dataTransfer.files); }}>
                <p>{file ? "Пакет выбран" : "Перетащите ZIP-файл сюда"}</p>
                {file && <div className="selected-file"><strong>{file.name}</strong><span>{fileSize(file.size)}</span></div>}
                <input ref={input} id="package-file" type="file" accept=".zip" hidden disabled={busy} onChange={event => selectFile(event.target.files)} />
                <button type="button" disabled={busy} onClick={() => input.current?.click()} aria-describedby="package-help package-error">{file ? "Заменить файл" : "Выбрать файл"}</button>
                {file && <button type="button" className="secondary" disabled={busy} onClick={() => { setFile(undefined); setError(""); setResult(undefined); setInspection(undefined); }}>Убрать</button>}
                <small id="package-help">ZIP до 30 МБ · содержимое до 128 МБ</small>
            </div>
            <div id="package-error" className="field-error" role="alert">{error}</div>
            {busy && <p className="processing" role="status"><span className="spinner" aria-hidden="true" />Загружаем, проверяем и преобразуем пакет. Дождитесь результата.</p>}
            <button disabled={busy || !modules.length}>{busy ? "Обработка…" : "Загрузить и проверить"}</button>
        </form>
        {inspection && <div className="result">
            <h3>Пакет проверен: {inspection.name}</h3>
            <p>Формат: {inspection.format} · Тестов: {inspection.tests} · Групп: {inspection.groups}</p>
            <p>Время: {inspection.timeLimitSeconds ?? "не задано"} с · Память: {inspection.memoryLimitBytes == null ? "не задана" : `${Math.round(inspection.memoryLimitBytes / 1048576)} МБ`}</p>
            <Field id="target-format" title="Формат результата"><select id="target-format" value={target} disabled={busy} onChange={event => { setTarget(event.target.value); setResult(undefined); }}>{inspection.modules.map(module => <option key={module.id} value={module.id}>{module.to}</option>)}</select></Field>
            <button type="button" disabled={busy || !target} onClick={convert}>Преобразовать</button>
        </div>}
        {result && <div className="result" role="status"><h3>{result.name}</h3><p>{result.status} · {result.files} файлов</p><a className="button" href={`/api/download/${result.token}`}>Скачать ZIP ↓</a><details><summary>Файлы пакета</summary><pre>{result.entries.join("\n")}</pre></details></div>}
    </section>;
}
