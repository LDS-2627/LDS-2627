param(
    [string]$Evidencias = (Join-Path ([System.IO.Path]::GetTempPath()) ("DockIn-I024-" + (Get-Date -Format "yyyyMMdd-HHmmss"))),
    [switch]$AtualizarBaseTeste
)
$ErrorActionPreference = "Stop"
$backend = Split-Path $PSScriptRoot -Parent
$jwtAnterior = $env:Jwt__Key
$resultados = [System.Collections.Generic.List[object]]::new()
New-Item -ItemType Directory -Force -Path $Evidencias | Out-Null
$Evidencias = (Resolve-Path $Evidencias).Path
Set-Location $backend
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw "Instalar SDK .NET 10 antes da verificacao." }
# Chave efemera somente para o arranque CLI/testes; nao substitui a configuracao do servidor.
if (-not $env:Jwt__Key) { $env:Jwt__Key = [Guid]::NewGuid().ToString("N") + [Guid]::NewGuid().ToString("N") }
function Invoke-Dotnet {
    param([string]$Nome, [string[]]$Argumentos)
    & dotnet @Argumentos 2>&1 | Tee-Object -FilePath (Join-Path $Evidencias ($Nome + ".log")) | Out-Host
    $codigo = $LASTEXITCODE
    $resultados.Add([pscustomobject]@{ comando = $Nome; exitCode = $codigo; sucesso = ($codigo -eq 0) })
    return $codigo
}
try {
    $commit = "nao-identificado"
    $estado = "arquivo-sem-historico-git"
    if (Get-Command git -ErrorAction SilentlyContinue) {
        $sha = & git rev-parse HEAD 2>$null
        if ($LASTEXITCODE -eq 0) {
            $commit = ($sha | Out-String).Trim()
            $estado = (& git status --porcelain | Out-String).Trim()
        }
    }
    [pscustomobject]@{
        issue = "I024"; commitTestado = $commit; alteracoesLocais = $estado
        baseArquivo = "56c5e29b6858d804ea10cec36a4a6611dfcd972e"
        dataUTC = (Get-Date).ToUniversalTime().ToString("o")
        sdk = (& dotnet --version | Out-String).Trim()
    } | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $Evidencias "execucao.json")
    Get-ChildItem src,tests -Recurse -File | Where-Object {
        $_.Extension -in ".cs", ".csproj", ".json", ".sql" -and $_.FullName -notmatch "[\\/](bin|obj)[\\/]"
    } | Get-FileHash -Algorithm SHA256 | Select-Object Path,Hash |
        Export-Csv -NoTypeInformation -Encoding UTF8 (Join-Path $Evidencias "ficheiros-sha256.csv")
    if ((Invoke-Dotnet "restore" @("restore", "DockIn.Backend.sln")) -eq 0) {
        $build = Invoke-Dotnet "build" @("build", "DockIn.Backend.sln", "--no-restore", "-p:RunAnalyzers=true")
        if ($build -eq 0) {
            $null = Invoke-Dotnet "testes" @("test", "DockIn.Backend.sln", "--no-build", "--no-restore", "--logger", "trx", "--collect:XPlat Code Coverage", "--results-directory", (Join-Path $Evidencias "testes"))
        }
        $null = Invoke-Dotnet "format" @("format", "DockIn.Backend.sln", "--verify-no-changes", "--no-restore")
    }
    if ($AtualizarBaseTeste) {
        # So usar uma BD de desenvolvimento/testes isolada com a cadeia comum de migrations integrada.
        if (-not $env:I024_TEST_CONNECTION) { throw "Definir I024_TEST_CONNECTION para a BD isolada de testes." }
        $null = Invoke-Dotnet "tool-restore" @("tool", "restore")
        $null = Invoke-Dotnet "ef-migrations-list" @("ef", "migrations", "list", "--no-connect", "--project", "src/DockIn.Infrastructure", "--startup-project", "src/DockIn.Api")
        $null = Invoke-Dotnet "ef-database-update" @("ef", "database", "update", "--project", "src/DockIn.Infrastructure", "--startup-project", "src/DockIn.Api", "--connection", $env:I024_TEST_CONNECTION)
    }
    else {
        $resultados.Add([pscustomobject]@{ comando = "ef-database-update"; sucesso = $null; motivo = "Nao solicitado; exige BD isolada e migrations comuns integradas." })
    }
}
finally {
    $env:Jwt__Key = $jwtAnterior
    $resultados | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 (Join-Path $Evidencias "resultados.json")
    Write-Host "Evidencias: $Evidencias"
}
if (@($resultados | Where-Object { $_.sucesso -eq $false }).Count -gt 0) { throw "Existem verificacoes falhadas. Consultar resultados.json e logs." }
