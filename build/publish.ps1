# Builds the portable release: dist\AcerControlCenter.exe (single file, no installation, no .NET required).
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$output = "$root\dist\portable"

dotnet test "$root\AcerControlCenter.slnx" -c Release --filter "Category!=Hardware" --nologo
if ($LASTEXITCODE) { throw 'Tests failed' }

if (Test-Path $output) { Remove-Item $output -Recurse -Force }
# Self-contained: the runtime travels inside the exe. ReadyToRun keeps start-up fast.
dotnet publish "$root\src\AcerControlCenter.App" -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:PublishReadyToRun=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -o $output --nologo
if ($LASTEXITCODE) { throw 'Publish failed' }

$exe = "$root\dist\AcerControlCenter.exe"
Copy-Item "$output\AcerControlCenter.exe" $exe -Force
"{0}`n{1:N0} bytes`nSHA256 {2}" -f $exe, (Get-Item $exe).Length, (Get-FileHash $exe -Algorithm SHA256).Hash.ToLower()
