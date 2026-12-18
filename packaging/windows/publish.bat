@echo off
rem Publishes Enigma Work Tracker (Enigma.WorkTracker) for Windows x64. Runs, from wherever it is started:
rem
rem     dotnet publish .\src\Enigma.WorkTracker.Desktop\ -c Release -r win-x64 -p:PublishReadyToRun=true
rem
rem A Release build for win-x64, compiled ReadyToRun so it starts faster, which runs on the installed
rem .NET 10 and ASP.NET Core 10 runtimes (the assistant's MCP server runs on ASP.NET Core). The result
rem lands in
rem
rem     src\Enigma.WorkTracker.Desktop\bin\Release\net10.0\win-x64\publish\
rem
rem and dotnet's last line names that folder. Start Enigma.WorkTracker.Desktop.exe in it.
rem
rem The same publish as publish.ps1, for a cmd prompt: no PowerShell execution policy applies.

setlocal

rem Resolved from this script rather than the current directory, so it runs from anywhere.
set "project=%~dp0..\..\src\Enigma.WorkTracker.Desktop"

dotnet publish "%project%" -c Release -r win-x64 -p:PublishReadyToRun=true

rem dotnet's exit code is the script's, so a failed publish fails the script.
exit /b %ERRORLEVEL%
