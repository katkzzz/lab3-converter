import type { ReactNode } from "react";
import * as Label from "@radix-ui/react-label";

export function Field({
    id,
    title,
    children,
}: {
    id: string;
    title: string;
    children: ReactNode;
}) {
    return (
        <div className="field">
            <Label.Root htmlFor={id}>{title}</Label.Root>
            {children}
        </div>
    );
}
