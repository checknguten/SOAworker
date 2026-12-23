param([switch]$SkipSmoke)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
function Invoke-Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet failed ($LASTEXITCODE)" }
}
Invoke-Dotnet build SOAworker.sln -c Release
Invoke-Dotnet run --project Tests -c Release --no-build
$stage = Join-Path $PWD ("dist\stage-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Force $stage | Out-Null
Copy-Item App/bin/Release/net48/* $stage -Recurse -Exclude *.pdb
Copy-Item README.md,PROJECT_STATUS.md,NOTICE.txt,sample.json $stage
if (!(Test-Path "$stage\runtimes\win-x64\native\e_sqlite3.dll")) { throw "Missing native SQLite" }
if (!$SkipSmoke) {
    $smoke = Start-Process "$stage\SOAworker.exe" -ArgumentList '--smoke' -PassThru
    if (!$smoke.WaitForExit(30000)) { $smoke.Kill(); throw "Windows smoke test timed out" }
    if ($smoke.ExitCode -ne 0) { throw "Windows smoke test failed" }
}
Compress-Archive -Path "$stage\*" -DestinationPath dist\SOAworker-Windows-x64.zip -Force
if ($env:GITHUB_ACTIONS) { Move-Item $stage dist\portable }
Write-Host "Release in dist\SOAworker-Windows-x64.zip"
