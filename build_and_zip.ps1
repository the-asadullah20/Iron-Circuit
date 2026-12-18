# Builds Windows .exe + WebGL, then zips both. Requires Unity Hub signed in (active license).
$ErrorActionPreference = 'Stop'
$proj = $PSScriptRoot
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe"
New-Item -ItemType Directory -Force "$proj\Temp" | Out-Null
Set-Content "$proj\Temp\TriggerBuildAll.txt" go
Start-Process $unity -ArgumentList '-projectPath', "`"$proj`"", '-logFile', "`"$proj\Build_all.log`"" -Wait

Get-Content "$proj\Build\build_status_StandaloneWindows64.txt", "$proj\Build\build_status_WebGL.txt"

# Windows zip: exe + data folders (everything in Build except WebGL, status files, debug info)
$win = "$proj\Build\_win"; Remove-Item $win -Recurse -Force -ErrorAction SilentlyContinue; New-Item -ItemType Directory $win | Out-Null
Get-ChildItem "$proj\Build" | Where-Object { $_.Name -notin 'WebGL', '_win' -and $_.Name -notlike 'build_status*' -and $_.Name -notlike '*DoNotShip*' } |
    Copy-Item -Destination $win -Recurse
Compress-Archive -Path "$win\*" -DestinationPath "$proj\IronCircuit_Windows.zip" -Force
Remove-Item $win -Recurse -Force

# WebGL zip for itch.io: index.html must be at the zip root
Compress-Archive -Path "$proj\Build\WebGL\*" -DestinationPath "$proj\IronCircuit_WebGL_itch.zip" -Force
Write-Host "Done: IronCircuit_Windows.zip and IronCircuit_WebGL_itch.zip"
