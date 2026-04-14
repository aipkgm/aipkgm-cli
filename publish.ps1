param(
    [string]$PublishProfile = "aipkgm-releases-folder"
)

$ErrorActionPreference = "Stop"

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectPath = Join-Path $scriptRoot "src/aipkgm/aipkgm.csproj"

if (-not (Test-Path $projectPath)) {
    throw "Project file not found: $projectPath"
}

Write-Host "Publishing '$projectPath' with profile '$PublishProfile'..."

& dotnet publish $projectPath /p:PublishProfile=$PublishProfile

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

Write-Host "Publish completed."