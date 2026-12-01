param(
    [string]$ProjectDirectory,
    [string]$AssemblyName,
    [string]$Configuration
)

$pathFile = Join-Path $ProjectDirectory "build\plugin_folder_path"
if (-not (Test-Path $pathFile)) {
    Write-Host "Skipping plugin copy: build\plugin_folder_path not found"
    exit 0
}

$destFolder = (Get-Content $pathFile -Raw).Trim()
if ([string]::IsNullOrWhiteSpace($destFolder)) {
    Write-Host "Skipping plugin copy: plugin_folder_path is empty"
    exit 0
}

if (-not (Test-Path $destFolder)) {
    Write-Host "Skipping plugin copy: destination folder '$destFolder' not found"
    exit 0
}

$sourceFile = Join-Path $ProjectDirectory "bin\$Configuration\net48\$AssemblyName.dll"
if (Test-Path $sourceFile) {
    Copy-Item $sourceFile $destFolder -Force
    Write-Host "Plugin DLL copied to: $destFolder\$AssemblyName.dll"
} else {
    Write-Warning "Source DLL not found: $sourceFile"
}