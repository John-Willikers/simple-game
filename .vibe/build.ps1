# Builds the Windows player to Builds/Windows with the editor version this project is pinned to.
# Set UNITY_EDITOR to the full path of Unity.exe if it is not in Unity Hub's default folder.
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot

$versionFile = Join-Path $project 'ProjectSettings\ProjectVersion.txt'
$version = (Select-String -Path $versionFile -Pattern '^m_EditorVersion: (.+)$').Matches[0].Groups[1].Value.Trim()

$unity = $env:UNITY_EDITOR
if (-not $unity) { $unity = "$env:ProgramFiles\Unity\Hub\Editor\$version\Editor\Unity.exe" }
if (-not (Test-Path $unity)) {
    Write-Host "Unity $version not found at $unity. Install it with Unity Hub or set UNITY_EDITOR."
    exit 1
}

$player = Join-Path $project 'Builds\Windows\SimpleGame.exe'
$arguments = "-batchmode -quit -projectPath `"$project`" -buildWindows64Player `"$player`" -logFile -"

# Unity.exe is a GUI program, so PowerShell would not wait for it if it were called directly.
$process = Start-Process -FilePath $unity -ArgumentList $arguments -NoNewWindow -PassThru
$null = $process.Handle # keeps ExitCode readable after the process ends
$process.WaitForExit()
exit $process.ExitCode
