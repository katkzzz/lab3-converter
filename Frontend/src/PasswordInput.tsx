import { useState, type InputHTMLAttributes } from "react";

type PasswordInputProps = Omit<InputHTMLAttributes<HTMLInputElement>, "type">;

export function PasswordInput(props: PasswordInputProps) {
    const [visible, setVisible] = useState(false);
    const label = visible ? "Скрыть пароль" : "Показать пароль";

    return (
        <div className="password-input">
            <input {...props} type={visible ? "text" : "password"} />
            <button
                type="button"
                className="password-toggle"
                aria-label={label}
                aria-controls={props.id}
                title={label}
                disabled={props.disabled}
                onClick={() => setVisible((current) => !current)}
            >
                <svg width="20" height="20" viewBox="0 0 24 24" fill="none"
                    stroke="currentColor" strokeWidth="1.8" strokeLinecap="round"
                    strokeLinejoin="round" aria-hidden="true">
                    <path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12Z" />
                    <circle cx="12" cy="12" r="3" />
                    {visible && <path d="m3 3 18 18" />}
                </svg>
            </button>
        </div>
    );
}
