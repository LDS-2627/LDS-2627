$ErrorActionPreference = "Stop"

$testsDir = $PSScriptRoot
$backendDir = Split-Path $testsDir -Parent
$targetDir = Join-Path $testsDir "TestResults\coverage-integration"

if (-not (Get-Command reportgenerator -ErrorAction SilentlyContinue)) {
    Write-Error "reportgenerator nao encontrado. Instalar com: dotnet tool install --global dotnet-reportgenerator-globaltool"
    exit 1
}

Push-Location $backendDir
try {
    $projects = @(
        "DockIn.Infrastructure.IntegrationTests",
        "DockIn.Api.IntegrationTests"
    )

    foreach ($name in $projects) {
        $resDir = Join-Path $backendDir "tests\$name\TestResults"
        if (Test-Path $resDir) {
            Remove-Item $resDir -Recurse -Force -ErrorAction SilentlyContinue
        }

        dotnet test "tests\$name\$name.csproj" `
            --configuration Release `
            --results-directory "$resDir" `
            --collect:"XPlat Code Coverage" `
            --settings coverage.runsettings
    }

    if (-not (Test-Path $targetDir)) {
        New-Item -ItemType Directory -Force -Path $targetDir | Out-Null
    }

    $reports = "tests/DockIn.Infrastructure.IntegrationTests/TestResults/**/coverage.cobertura.xml;tests/DockIn.Api.IntegrationTests/TestResults/**/coverage.cobertura.xml"
    reportgenerator `
        "-reports:$reports" `
        "-targetdir:$targetDir" `
        "-assemblyfilters:+DockIn.Domain;+DockIn.Application;+DockIn.Infrastructure;+DockIn.Api" `
        "-reporttypes:Html;Cobertura;TextSummary" `
        "--minimumCoverageThresholds:lineCoverage=30"

    $indexHtml = Join-Path $targetDir "index.html"
    if (Test-Path $indexHtml) {
        Start-Process $indexHtml
    }
} finally {
    Pop-Location
}
