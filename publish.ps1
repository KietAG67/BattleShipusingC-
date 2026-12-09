# Đóng gói BattleShip thành một file .exe tự chứa (không cần cài .NET).
# Chạy: .\publish.ps1   ->   kết quả ở dist\BattleShip\BattleShip.exe
$ErrorActionPreference = 'Stop'
$out = Join-Path $PSScriptRoot 'dist\BattleShip'
if (Test-Path $out) { Remove-Item $out -Recurse -Force }

dotnet publish "$PSScriptRoot\src\BattleShip.Wpf\BattleShip.Wpf.csproj" `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
    -o $out
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }

Rename-Item (Join-Path $out 'BattleShip.Wpf.exe') 'BattleShip.exe'
Get-ChildItem $out -Filter *.pdb | Remove-Item
Write-Host "Xong: $out\BattleShip.exe"
