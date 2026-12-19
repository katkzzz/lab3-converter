export interface CurrentUser {
    name: string;
    admin: boolean;
}
export interface ConversionModule {
    id: string;
    from: string;
    to: string;
}
export interface User {
    name: string;
    role: string;
    modules: string[];
}
export interface ConversionResult {
    token: string;
    name: string;
    files: number;
    entries: string[];
    format: string;
    target: string;
    status: string;
}

export class ApiError extends Error {
    constructor(message: string, public status: number, public errors: Record<string, string[]> = {}) {
        super(message);
    }
}

export async function api<T = void>(path: string, body?: unknown): Promise<T> {
    const headers: Record<string, string> = { "X-Lab3": "1" };
    const options: RequestInit = { headers };
    if (body !== undefined) {
        options.method = "POST";
        if (body instanceof FormData) options.body = body;
        else {
            headers["Content-Type"] = "application/json";
            options.body = JSON.stringify(body);
        }
    }
    const response = await fetch(`/api/${path}`, options);
    const text = await response.text();
    let data;
    try {
        data = text ? JSON.parse(text) : undefined;
    } catch {
        data = undefined;
    }
    if (!response.ok)
        throw new ApiError(
            data?.error ??
                (response.status === 403
                    ? "Недостаточно прав."
                    : response.status === 401
                      ? "Необходимо войти. Проверьте логин и пароль."
                      : "Ошибка сервера."),
            response.status,
            data?.errors ?? {},
        );
    return data as T;
}
