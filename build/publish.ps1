# Builds the release package: dist\AcerControlCenter-<version>-win-x64.zip
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$version = ([xml](Get-Content "$root\Directory.Build.props")).Project.PropertyGroup.Version | Where-Object { $_ }
$output = "$root\dist\win-x64"

dotnet test "$root\AcerControlCenter.slnx" -c Release --filter "Category!=Hardware" --nologo
if ($LASTEXITCODE) { throw 'Tests failed' }

if (Test-Path $output) { Remove-Item $output -Recurse -Force }
# Framework-dependent single file with ReadyToRun: tiny download, fast start.
dotnet publish "$root\src\AcerControlCenter.App" -c Release -r win-x64 --self-contained false `
    -p:PublishSingleFile=true -p:PublishReadyToRun=true -p:IncludeNativeLibrariesForSelfExtract=true -o $output --nologo
if ($LASTEXITCODE) { throw 'Publish failed' }

$zip = "$root\dist\AcerControlCenter-$version-win-x64.zip"
Compress-Archive -Path "$output\AcerControlCenter.exe" -DestinationPath $zip -CompressionLevel Optimal -Force
"{0}`n{1:N0} bytes`nSHA256 {2}" -f $zip, (Get-Item $zip).Length, (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
