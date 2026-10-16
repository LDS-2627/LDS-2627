$ErrorActionPreference = 'Stop'
$raizProjeto = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
Push-Location $raizProjeto
try {
    & ./tools/coverage-bin/dotnet-coverage.exe shutdown DockIn-I020
    if ($LASTEXITCODE -ne 0) { throw 'Não foi possível fechar a sessão de cobertura.' }
    $relatorio = Join-Path $raizProjeto 'TestResults/Postman/coverage.cobertura.xml'
    if (-not (Test-Path $relatorio)) { throw 'O coletor não produziu o relatório.' }
    [xml]$xml = Get-Content -Raw $relatorio
    $modulos = @($xml.coverage.packages.package | ForEach-Object { $_.name -replace '\.dll$', '' })
    foreach ($modulo in @('DockIn.Api', 'DockIn.Application', 'DockIn.Domain', 'DockIn.Infrastructure')) {
        if ($modulos -notcontains $modulo) {
            throw "Falta $modulo no relatório. Não uses esta percentagem como cobertura de todo o backend."
        }
    }
    $cobertas = [double]$xml.coverage.'lines-covered'
    $total = [double]$xml.coverage.'lines-valid'
    if ($total -le 0) { throw 'O relatório não contém linhas válidas.' }
    $percentagem = 100 * $cobertas / $total
    Write-Host ('Cobertura Postman: {0:N2}% ({1}/{2} linhas).' -f $percentagem, $cobertas, $total)
    Write-Host "Relatório: $relatorio"
    if ($percentagem -lt 30) { throw 'Ainda não atingiu 30%. É preciso acrescentar um cenário e voltar a medir.' }
    if ($percentagem -gt 50) { Write-Host 'Ultrapassou 50%; não é necessário acrescentar casos para atingir os 30%.' }
    Write-Host 'Se a API continuar aberta no primeiro terminal, termina-a com Ctrl+C.'
}
finally { Pop-Location }
