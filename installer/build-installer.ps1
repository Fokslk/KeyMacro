$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src\KeyMacro.App\KeyMacro.App.csproj'
$publish = Join-Path $root 'publish\win-x64'
$iss = Join-Path $PSScriptRoot 'KeyMacro.iss'

if (Test-Path $publish) {
    Remove-Item $publish -Recurse -Force
}

Write-Host 'Publishing self-contained win-x64 build...'
& dotnet publish $project -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=false -p:PublishTrimmed=false -p:PublishReadyToRun=false `
    -p:DebugType=none -p:DebugSymbols=false `
    -o $publish
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

$candidates = @(
    @(
        (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')
    ) | Where-Object { $_ -and (Test-Path $_) }
)

if ($candidates.Count -eq 0) {
    Write-Warning "Inno Setup 6 was not found. Published files are in $publish."
    exit 0
}

Write-Host "Compiling installer with $($candidates[0])..."
& $candidates[0] $iss
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup failed with exit code $LASTEXITCODE."
}

Write-Host "Installer written to $(Join-Path $root 'dist')."
