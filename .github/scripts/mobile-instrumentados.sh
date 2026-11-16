#!/usr/bin/env bash
# Testes de sistema do frontend mobile (QG-07) no emulador da CI. A API de teste já está a correr em
# 127.0.0.1:5000 sobre o PostgreSQL descartável; corre a partir de DockIn.Mobile/.
#
# Variáveis: RESULTADOS (pasta de evidências).
set -euo pipefail

: "${RESULTADOS:?Falta RESULTADOS}"
mkdir -p "$RESULTADOS"

adb wait-for-device
adb reverse tcp:5000 tcp:5000
adb reverse --list

codigo=0
./gradlew :app:connectedDebugAndroidTest --console=plain \
  -Pandroid.testInstrumentationRunnerArguments.ambienteDescartavel=true \
  || codigo=$?

# Capturas de ecrã das falhas (CapturaFalha.kt); a pasta só existe se algum teste falhou.
adb pull /sdcard/Android/data/pt.ipp.estg.dockin/files/testes-falhas "$RESULTADOS/capturas" > /dev/null 2>&1 || true

{
  printf 'instante_utc=%s\n' "$(date -u +%Y-%m-%dT%H:%M:%SZ)"
  printf 'commit=%s\n' "$(git rev-parse HEAD)"
  printf 'dispositivo=%s\n' "$(adb get-serialno)"
  printf 'android_api=%s\n' "$(adb shell getprop ro.build.version.sdk | tr -d '\r')"
  printf 'apk_sha256=%s\n' "$(sha256sum app/build/outputs/apk/debug/app-debug.apk | cut -d' ' -f1)"
  printf 'apk_testes_sha256=%s\n' "$(sha256sum app/build/outputs/apk/androidTest/debug/app-debug-androidTest.apk | cut -d' ' -f1)"
  printf 'codigo_saida=%s\n' "$codigo"
} > "$RESULTADOS/execucao.txt"
cat "$RESULTADOS/execucao.txt"

exit "$codigo"
