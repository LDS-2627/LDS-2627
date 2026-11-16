param(
    [string]$Dispositivo,
    [string]$JavaHome = $env:JAVA_HOME,
    [string]$Adb = 'adb'
)

$ErrorActionPreference = 'Stop'
$mobile = Split-Path $PSScriptRoot -Parent
$repositorio = Split-Path $mobile -Parent
$nomeContentor = 'dockin-mobile-test-' + [guid]::NewGuid().ToString('N')
$pastaExecucao = Join-Path ([IO.Path]::GetTempPath()) $nomeContentor
$api = $null
$contentorCriado = $false
$manterEcraAnterior = $null
$nomesVariaveis = @('JAVA_HOME', 'ANDROID_SERIAL', 'DOTNET_PROCESSOR_COUNT', 'MOBILE_TEST_DB', 'ConnectionStrings__DockIn',
    'Jwt__Key', 'Jwt__Issuer', 'Jwt__Audience', 'BootstrapAdmin__Enabled', 'ASPNETCORE_URLS', 'ASPNETCORE_ENVIRONMENT')
$valoresAnteriores = @{}
foreach ($nome in $nomesVariaveis) { $valoresAnteriores[$nome] = [Environment]::GetEnvironmentVariable($nome) }

function Confirmar-Comando([string]$Passo) {
    if ($LASTEXITCODE -ne 0) { throw "Falhou: $Passo (código $LASTEXITCODE)." }
}

try {
    New-Item -ItemType Directory -Path $pastaExecucao | Out-Null
    $env:JAVA_HOME = $JavaHome
    $env:DOTNET_PROCESSOR_COUNT = '2'
    if ($Dispositivo) { $env:ANDROID_SERIAL = $Dispositivo }
    & $Adb get-state
    Confirmar-Comando 'dispositivo Android disponível'
    $manterEcraAnterior = (& $Adb shell settings get global stay_on_while_plugged_in).Trim()
    & $Adb shell input keyevent KEYCODE_WAKEUP
    & $Adb shell wm dismiss-keyguard
    Confirmar-Comando 'ecrã desbloqueado para a instrumentação'
    & $Adb shell svc power stayon usb

    $passwordBase = [guid]::NewGuid().ToString('N')
    docker run --detach --name $nomeContentor --publish '127.0.0.1::5432' --env POSTGRES_DB=dockin_mobile_test --env POSTGRES_USER=mobile --env "POSTGRES_PASSWORD=$passwordBase" --env TZ=UTC postgres:18-alpine | Out-Null
    Confirmar-Comando 'PostgreSQL descartável'
    $contentorCriado = $true
    $portaBase = (docker port $nomeContentor 5432/tcp).Split(':')[-1]
    $env:MOBILE_TEST_DB = "Host=127.0.0.1;Port=$portaBase;Database=dockin_mobile_test;Username=mobile;Password=$passwordBase"
    $limite = [DateTime]::UtcNow.AddSeconds(60)
    do {
        docker exec $nomeContentor pg_isready -U mobile -d dockin_mobile_test 2>&1 | Out-Null
        if ($LASTEXITCODE -eq 0) { break }
        if ([DateTime]::UtcNow -gt $limite) { throw 'O PostgreSQL não ficou disponível.' }
        Start-Sleep -Milliseconds 250
    } while ($true)

    $artefactos = Join-Path $mobile 'app/build/ambiente-instrumentado'
    dotnet run --project (Join-Path $PSScriptRoot 'AmbienteInstrumentado/AmbienteInstrumentado.csproj') --artifacts-path $artefactos -p:NuGetAudit=false -p:RestoreIgnoreFailedSources=true
    Confirmar-Comando 'migrações e seed'
    dotnet build (Join-Path $repositorio 'DockIn.Backend/src/DockIn.Api/DockIn.Api.csproj') --artifacts-path $artefactos --verbosity quiet -m:1 -nodeReuse:false -p:NuGetAudit=false -p:RestoreIgnoreFailedSources=true
    Confirmar-Comando 'API de teste'

    $reserva = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
    $reserva.Start()
    $portaApi = $reserva.LocalEndpoint.Port
    $reserva.Stop()
    $env:ConnectionStrings__DockIn = $env:MOBILE_TEST_DB
    $env:Jwt__Key = [guid]::NewGuid().ToString('N') + [guid]::NewGuid().ToString('N')
    $env:Jwt__Issuer = 'DockInMobileTestes'
    $env:Jwt__Audience = 'DockInMobileTestes'
    $env:BootstrapAdmin__Enabled = 'false'
    $env:ASPNETCORE_ENVIRONMENT = 'Testing'
    $env:ASPNETCORE_URLS = "http://127.0.0.1:$portaApi"
    $ficheiroApi = Join-Path $artefactos 'bin/DockIn.Api/debug/DockIn.Api.dll'
    $api = Start-Process dotnet -ArgumentList @('exec', ('"' + $ficheiroApi + '"')) -WorkingDirectory (Join-Path $repositorio 'DockIn.Backend/src/DockIn.Api') -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $pastaExecucao 'api.log') -RedirectStandardError (Join-Path $pastaExecucao 'api-erros.log')
    $limite = [DateTime]::UtcNow.AddSeconds(60)
    do {
        if ($api.HasExited) { throw "A API terminou. Consultar os logs em $pastaExecucao." }
        try {
            $resposta = Invoke-WebRequest "http://127.0.0.1:$portaApi/auth/me" -UseBasicParsing -TimeoutSec 2
        } catch {
            if ($_.Exception.Response -and [int]$_.Exception.Response.StatusCode -eq 401) { break }
        }
        if ([DateTime]::UtcNow -gt $limite) { throw 'A API de teste não ficou disponível.' }
        Start-Sleep -Milliseconds 250
    } while ($true)

    & $Adb reverse "tcp:$portaApi" "tcp:$portaApi"
    Confirmar-Comando 'ligação do dispositivo à API de teste'
    Push-Location $mobile
    try {
        & .\gradlew.bat :app:testDebugUnitTest :app:connectedDebugAndroidTest "-PdockinApiUrl=http://localhost:$portaApi/" '-Pandroid.testInstrumentationRunnerArguments.ambienteDescartavel=true' --continue --console=plain
        $codigoTestes = $LASTEXITCODE
        $resultados = Join-Path $mobile 'app/build/outputs/androidTest-results/connected/debug'
        New-Item -ItemType Directory -Path $resultados -Force | Out-Null
        & $Adb pull '/sdcard/Android/data/pt.ipp.estg.dockin/files/testes-falhas' (Join-Path $resultados 'capturas') 2>&1 | Out-Null
        $manifesto = @{
            instanteUtc = [DateTime]::UtcNow.ToString('o')
            sha = (git rev-parse HEAD).Trim()
            alteracoesLocais = [bool](git status --porcelain)
            dispositivo = (& $Adb get-serialno).Trim()
            androidApi = (& $Adb shell getprop ro.build.version.sdk).Trim()
            apkSha256 = (Get-FileHash (Join-Path $mobile 'app/build/outputs/apk/debug/app-debug.apk') -Algorithm SHA256).Hash
            testesApkSha256 = (Get-FileHash (Join-Path $mobile 'app/build/outputs/apk/androidTest/debug/app-debug-androidTest.apk') -Algorithm SHA256).Hash
            codigoSaida = $codigoTestes
        }
        $manifesto | ConvertTo-Json | Set-Content (Join-Path $resultados 'execucao.json') -Encoding UTF8
        if ($codigoTestes -ne 0) { throw "Falharam os testes (código $codigoTestes)." }
    } finally { Pop-Location }
} finally {
    if ($api -and !$api.HasExited) { Stop-Process -Id $api.Id }
    if ($portaApi) { & $Adb reverse --remove "tcp:$portaApi" 2>&1 | Out-Null }
    if ($contentorCriado) { docker rm --force $nomeContentor | Out-Null }
    if ($null -ne $manterEcraAnterior) {
        & $Adb shell settings put global stay_on_while_plugged_in $manterEcraAnterior
    }
    foreach ($nome in $nomesVariaveis) { [Environment]::SetEnvironmentVariable($nome, $valoresAnteriores[$nome]) }
    Write-Output "Logs do ambiente de testes: $pastaExecucao"
}
