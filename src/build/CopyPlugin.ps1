param(
    [string]$ProjectDirectory,
    [string]$AssemblyName,
    [string]$Configuration
)

$pathFile = Join-Path $ProjectDirectory "build\plugin_folder_path"
if (-not (Test-Path $pathFile)) {
    Write-Warning "plugin_folder_path not found - mod will not be copied"
    exit 0
}

$destFolder = (Get-Content $pathFile -Raw).Trim()
if ([string]::IsNullOrWhiteSpace($destFolder)) {
    Write-Warning "plugin_folder_path is empty - set the folder to enable copying"
    exit 0
}

if (-not (Test-Path $destFolder)) {
    Write-Warning "Destination folder '$destFolder' not found - mod will not be copied"
    exit 0
}

$sourceFile = Join-Path $ProjectDirectory "bin\$Configuration\net48\$AssemblyName.dll"
if (Test-Path $sourceFile) {
    Copy-Item $sourceFile $destFolder -Force
    Write-Host "Plugin DLL copied to: $destFolder\$AssemblyName.dll"
} else {
    Write-Warning "Source DLL not found: $sourceFile"
}