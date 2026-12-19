$projectRoot = Split-Path -Parent $PSScriptRoot
$gamePath = Join-Path $projectRoot 'Builds\Windows\Eldoria_Bagan.exe'
if (-not (Test-Path -LiteralPath $gamePath)) {
    throw "The Windows build was not found at $gamePath. Build from Unity first."
}
Start-Process -FilePath $gamePath
