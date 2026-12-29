$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Push-Location (Join-Path $root "web")
npm run build
Pop-Location
& "C:\Program Files\dotnet\dotnet.exe" publish (Join-Path $root "src\GamePlayTracker.Desktop\GamePlayTracker.Desktop.csproj") -c Release -r win-x64 --self-contained false -o (Join-Path $root "publish")
Write-Output "Published to $root\publish"
