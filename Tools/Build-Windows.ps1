$ErrorActionPreference = 'Stop'
$project = Split-Path $PSScriptRoot -Parent
$version = (Get-Content "$project\ProjectSettings\ProjectVersion.txt" -First 1).Split(' ')[1]
$unity = "$env:ProgramFiles\Unity\Hub\Editor\$version\Editor\Unity.exe"
if (!(Test-Path $unity)) { throw "Unity editor missing at $unity" }
$log = "$project\Logs\WindowsBuild.log"
New-Item -ItemType Directory -Force "$project\Logs" | Out-Null
$arguments = "-batchmode -quit -force-d3d11 -projectPath `"$project`" -buildTarget Win64 -executeMethod Wizarder.Editor.WindowsBuild.Run -logFile `"$log`""
$process = Start-Process -FilePath $unity -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
if ($process.ExitCode -ne 0) {
    Get-Content $log -Tail 25
    throw "Unity exited with code $($process.ExitCode). See $log"
}
Write-Output (Get-Item "$project\Builds\Windows\Wizarder.exe").FullName
