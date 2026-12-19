# Frontend

React + TypeScript + Vite + Radix UI.

В корне проекта запустите API: `dotnet run --project Web/Web.csproj`.
В этой папке выполните `npm ci`, затем `npm run dev`.

`npm run build` проверяет TypeScript и создаёт production-сборку в dist.
Vite проксирует /api на localhost:5083. Исходники находятся в src.
node_modules и dist исключены из Git, package-lock.json хранится в Git.
