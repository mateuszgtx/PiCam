#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
mkdir -p artifacts
# .NET 10 SDK. Save the actual output, not a fabricated success report.
dotnet restore pi-camera.slnx -p:NuGetAudit=true 2>&1 | tee artifacts/restore-audit.txt
dotnet package list --project pi-camera/pi-camera.csproj --vulnerable --include-transitive 2>&1 | tee artifacts/dependency-audit.txt
dotnet package list --project pi-camera.Tests/pi-camera.Tests.csproj --vulnerable --include-transitive 2>&1 | tee artifacts/test-dependency-audit.txt
