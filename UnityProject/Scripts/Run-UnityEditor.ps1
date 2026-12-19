$projectRoot = Split-Path -Parent $PSScriptRoot
$unityPath = Join-Path $env:ProgramFiles 'Unity\Hub\Editor\6000.6.8f1\Editor\Unity.exe'
if (-not (Test-Path -LiteralPath $unityPath)) {
    throw "Unity 6000.6.8f1 was not found at $unityPath"
}
Start-Process -FilePath $unityPath -ArgumentList @('-projectPath', $projectRoot)
