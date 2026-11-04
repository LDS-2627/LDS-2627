#!/usr/bin/env bash
# Same test commands, report formats and failure handling as .gitlab-ci.yml.
set -euo pipefail
dotnet tool install trx2junit --tool-path "$GITHUB_WORKSPACE/.ci-tools" --version 2.1.0
dotnet build DockIn.Backend.sln --configuration Release --no-restore
assemblies="$GITHUB_WORKSPACE/DockIn.Backend/src/DockIn.Api/bin/Release/net10.0"
for assembly in DockIn.Domain DockIn.Application DockIn.Infrastructure DockIn.Api; do
  test -f "$assemblies/$assembly.dll"
  test -f "$assemblies/$assembly.pdb"
done
if [ "$TEST_GROUP" = integration ]; then
  # GitHub-hosted Ubuntu runners expose Docker directly to Testcontainers.
  docker info > /dev/null
fi
failed=0
raw="$GITHUB_WORKSPACE/ci-results/$TEST_GROUP/raw"
mkdir -p "$raw"
for project in $TEST_PROJECTS; do
  name=$(basename "$project" .csproj)
  results="$GITHUB_WORKSPACE/ci-results/$TEST_GROUP/$name"
  mkdir -p "$results"
  dotnet test "$project" --configuration Release --no-build --no-restore \
    --results-directory "$results" \
    --logger 'trx;LogFileName=test-results.trx' \
    --collect:"XPlat Code Coverage" \
    --settings coverage.runsettings \
    -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.IncludeDirectory="$assemblies/" \
    || failed=1
  for format in cobertura opencover; do
    coverage_report=$(find "$results" -name "coverage.$format.xml" -print -quit)
    if [ -z "$coverage_report" ]; then
      echo "Falta relatorio $format de $name"
      failed=1
    else
      cp "$coverage_report" "$raw/$name.$format.xml"
    fi
  done
  if [ ! -f "$results/test-results.trx" ]; then
    echo "Falta resultado TRX de $name"
    failed=1
  else
    DOTNET_ROLL_FORWARD=Major "$GITHUB_WORKSPACE/.ci-tools/trx2junit" "$results/test-results.trx" || failed=1
  fi
done
exit "$failed"
