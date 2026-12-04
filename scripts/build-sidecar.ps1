param(
    [switch]$Aot
)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$cliProj = Join-Path $root 'cli\emui-cli\emui-cli.csproj'
$format = Join-Path $root 'external\EMUI\src\EMUI.Format\EMUI.Format.csproj'
if (-not (Test-Path $format)) { throw "EMUI submodule missing: run 'git submodule update --init'" }
$binDir = Join-Path $root 'src-tauriinaries'
$pubDir = Join-Path $root 'cli\emui-cliin\publish'
New-Item -ItemType Directory -Force -Path $binDir | Out-Null

$triple = 'x86_64-pc-windows-msvc'
$dest = Join-Path $binDir "emui-cli-$triple.exe"

if ($Aot) {
    Write-Host "[EMUI Studio] Publishing emui-cli (NativeAOT)..."
    dotnet publish $cliProj -c Release -r win-x64 -p:EmuiPublishMode=aot -o $pubDir --nologo
} else {
    Write-Host "[EMUI Studio] Publishing emui-cli (Single-File Self-Contained win-x64)..."
    dotnet publish $cliProj -c Release -r win-x64 -p:EmuiPublishMode=singlefile -o $pubDir --nologo
}
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

Copy-Item -Force (Join-Path $pubDir 'emui-cli.exe') $dest
Write-Host "[EMUI Studio] Sidecar ready: $dest ($([math]::Round((Get-Item $dest).Length / 1MB, 2)) MB)"
