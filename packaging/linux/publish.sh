#!/usr/bin/env bash
#
# Publishes Enigma Work Tracker (Enigma.WorkTracker) for Linux x64. Runs, from wherever it is started:
#
#   dotnet publish src/Enigma.WorkTracker.Desktop -c Release -r linux-x64 -p:PublishReadyToRun=true
#
# A Release build for linux-x64, compiled ReadyToRun so it starts faster, which runs on the installed
# .NET 10 and ASP.NET Core 10 runtimes (the assistant's MCP server runs on ASP.NET Core). The result
# lands in
#
#   src/Enigma.WorkTracker.Desktop/bin/Release/net10.0/linux-x64/publish/
#
# and dotnet's last line names that folder. To build and install in one step, into the desktop
# launcher, use install.sh in this same directory instead.

set -euo pipefail

script_dir=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
readonly script_dir

# Resolved from this script rather than the current directory, so it runs from anywhere; exec, so
# dotnet's exit code is the script's.
exec dotnet publish "${script_dir}/../../src/Enigma.WorkTracker.Desktop" -c Release -r linux-x64 -p:PublishReadyToRun=true
