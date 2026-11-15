$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$projectRoot = Split-Path -Parent $PSScriptRoot
$sdkCommand = Get-Command dotnet -ErrorAction SilentlyContinue
$taskSdk = Join-Path $PSScriptRoot 'dotnet\dotnet.exe'
$sdk = if (Test-Path -LiteralPath $taskSdk) { $taskSdk } elseif ($sdkCommand) { $sdkCommand.Source } else { throw 'Для сборки установите .NET 10 SDK.' }
$publishRoot = Join-Path $PSScriptRoot 'bin\publish'
& $sdk publish (Join-Path $PSScriptRoot 'MailArchive.csproj') -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None --source https://api.nuget.org/v3/index.json -o $publishRoot
if ($LASTEXITCODE -ne 0) { throw 'Сборка завершилась с ошибкой. Закройте приложение перед сборкой.' }
Copy-Item -LiteralPath (Join-Path $publishRoot 'MailArchive.exe') -Destination (Join-Path $projectRoot 'Почтовый архив.exe') -Force

