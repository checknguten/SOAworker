param([switch]$SkipSmoke, [int]$Build = 0, [int]$Attempt = 1)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$version = (Get-Content VERSION -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid VERSION' }
if ($env:GITHUB_ACTIONS -eq 'true') {
    $Build = [int]$env:GITHUB_RUN_NUMBER
    $Attempt = [int]$env:GITHUB_RUN_ATTEMPT
    $env:SMOKE_IMAGE_DIR = "$PWD\dist\smoke-images"
}
if ($Build -eq 0) {
    $Build = 1
    Get-ChildItem dist -Filter "SOAworker-v$version-build*-Windows-x64.zip" -ErrorAction SilentlyContinue | ForEach-Object {
        if ($_.Name -match '-build(\d+)-') { $Build = [Math]::Max($Build, 1 + [int]$Matches[1]) }
    }
}
if ($Build -lt 1 -or $Attempt -lt 1) { throw 'Invalid build number or attempt' }
$prefix = "SOAworker-v$version-build$Build"
if ($Attempt -gt 1) { $prefix += "-attempt$Attempt" }
$zip = "dist\$prefix-Windows-x64.zip"
if (Test-Path $zip) { throw "Build already exists at $zip" }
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
$product = [Diagnostics.FileVersionInfo]::GetVersionInfo("$stage\SOAworker.exe").ProductVersion
if (($product -split '[+]')[0] -ne $version) { throw 'Executable and package version mismatch' }
if (!$SkipSmoke) {
    $smoke = Start-Process "$stage\SOAworker.exe" -ArgumentList '--smoke' -PassThru
    if (!$smoke.WaitForExit(30000)) { $smoke.Kill(); throw "Windows smoke test timed out" }
    if ($smoke.ExitCode -ne 0) { throw "Windows smoke test failed" }
}
if (Get-ChildItem $stage -Recurse -File -Include *.sqlite,*.db,*.pfx,*.secret,*.pdb) {
    throw 'Unexpected runtime data in package'
}
Compress-Archive -Path "$stage\*" -DestinationPath $zip
if ($env:GITHUB_ACTIONS -eq 'true') {
    Move-Item $stage dist\portable
    git archive --format=tar HEAD -o "$env:RUNNER_TEMP\source.tar"
    if ($LASTEXITCODE) { throw 'Source archive failed' }
    New-Item dist\source -ItemType Directory | Out-Null
    tar -xf "$env:RUNNER_TEMP\source.tar" -C dist\source
    if ($LASTEXITCODE -or !(Test-Path dist\source\.github\workflows\windows.yml)) { throw 'Source incomplete' }
    "PREFIX=$prefix" >> $env:GITHUB_ENV
    "prefix=$prefix" >> $env:GITHUB_OUTPUT
}
Write-Host "Release in $zip"
