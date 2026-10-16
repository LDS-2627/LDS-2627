param([int]$Porta = 5080)
$ErrorActionPreference = 'Stop'
$raizProjeto = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
Push-Location $raizProjeto
try {
    dotnet build src/DockIn.Api/DockIn.Api.csproj -m:1
    if ($LASTEXITCODE -ne 0) { throw 'Falhou a compilação da API.' }

    $pastaFerramenta = Join-Path $raizProjeto 'tools/coverage-bin'
    $ferramenta = Join-Path $pastaFerramenta 'dotnet-coverage.exe'
    if (-not (Test-Path $ferramenta)) {
        dotnet tool install dotnet-coverage --version 18.12.0 --tool-path $pastaFerramenta
        if ($LASTEXITCODE -ne 0) { throw 'Falhou a instalação do coletor de cobertura.' }
    }
    New-Item -ItemType Directory -Force TestResults/Postman | Out-Null
    # O administrador deve existir antes de medir os pedidos Postman.
    $bootstrapAnterior = $env:BootstrapAdmin__Enabled
    $env:BootstrapAdmin__Enabled = 'false'
    & $ferramenta collect --server-mode --background --session-id DockIn-I020 `
        --settings tests/postman/cobertura.config `
        --include-files 'src/DockIn.Api/bin/Debug/net10.0/DockIn.*.dll' `
        --output-format cobertura --output TestResults/Postman/coverage.cobertura.xml
    if ($LASTEXITCODE -ne 0) { throw 'Falhou o arranque do coletor. Verifica se já existe uma sessão DockIn-I020.' }

    Write-Host 'Executa a coleção Postman e depois Parar-Cobertura.ps1 noutro terminal.'
    & $ferramenta connect DockIn-I020 dotnet src/DockIn.Api/bin/Debug/net10.0/DockIn.Api.dll `
        --urls "http://localhost:$Porta"
    if ($LASTEXITCODE -ne 0) { throw 'A API terminou com erro. Verifica a configuração JWT e a ligação à BD.' }
}
finally {
    if (Get-Variable bootstrapAnterior -ErrorAction SilentlyContinue) {
        $env:BootstrapAdmin__Enabled = $bootstrapAnterior
    }
    Pop-Location
}
