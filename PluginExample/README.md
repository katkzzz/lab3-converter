# Пример подключаемого модуля

Сборка из корня: `dotnet build PluginExample/PluginExample.csproj`.

DLL: `PluginExample/bin/Debug/net10.0/PluginExample.dll`.
Загрузите её через панель администратора или положите в Web/plugins и обновите список.
Появится направление PCMS2 → KRSU-DEMO. Это демонстрационная обёртка над PCMS2 → KRSU, не новый формат для дополнительных баллов.

В папку plugins копируется только PluginExample.dll; Core.dll уже поставляется сервером.
Модуль проверен установкой через HTTP, обнаружением в списке, выдачей прав и конвертацией.
