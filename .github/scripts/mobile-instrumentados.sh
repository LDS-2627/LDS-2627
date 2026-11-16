#!/usr/bin/env bash
# Testes de sistema do frontend mobile (QG-07), executados dentro do emulador da CI.
set -euo pipefail
: "${RESULTADOS:?Falta RESULTADOS}"
mkdir -p "$RESULTADOS"

# Ligar o localhost:5000 do emulador à API que corre no runner.
adb wait-for-device
adb reverse tcp:5000 tcp:5000


codigo=0
./gradlew :app:connectedDebugAndroidTest --console=plain \
  -PdockinAmbienteExterno=true \
  -Pandroid.testInstrumentationRunnerArguments.ambienteDescartavel=true \
  -Pandroid.injected.androidTest.leaveApksInstalledAfterRun=true \
  || codigo=$?

adb pull /sdcard/Android/data/pt.ipp.estg.dockin/files/testes-falhas "$RESULTADOS/capturas" \
  > /dev/null 2>&1 || true

cat > "$RESULTADOS/execucao.md" <<EOF
instante_utc=$(date -u +%Y-%m-%dT%H:%M:%SZ)
commit=$(git rev-parse HEAD)
dispositivo=$(adb get-serialno)
android_api=$(adb shell getprop ro.build.version.sdk | tr -d '\r')
apk_sha256=$(sha256sum app/build/outputs/apk/debug/app-debug.apk | cut -d' ' -f1)
apk_testes_sha256=$(sha256sum app/build/outputs/apk/androidTest/debug/app-debug-androidTest.apk | cut -d' ' -f1)
codigo_saida=$codigo
EOF
cat "$RESULTADOS/execucao.md"

exit "$codigo"
