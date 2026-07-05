@echo off
setlocal

rem Run from repo root no matter where this file is launched.
cd /d "%~dp0"

rem --- Edit server options below ------------------------------------------------

set MODEL=data/markov-model.db
set URLS=http://localhost:5080

rem --- Launch server ------------------------------------------------------------

set MarkovGen__ModelPath=%MODEL%
set ASPNETCORE_URLS=%URLS%

dotnet run --project src/MarkovGen.Server
exit /b %ERRORLEVEL%
