@echo off
setlocal

rem Run from repo root no matter where this file is launched.
cd /d "%~dp0"

rem --- Edit generation options below ------------------------------------------

set MODEL=data/markov-model.db
set INPUT=
set AVOID=
set COUNT=500
set RANDOM_SEED=
set TEMPERATURE=

rem plain, lines, csv, or concat. Omit to use the format saved during training.
set FORMAT=

rem --- Build command ------------------------------------------------------------

set ARGS=generate --model "%MODEL%" --input "%INPUT%" --count %COUNT%

if defined TEMPERATURE set ARGS=%ARGS% --temperature %TEMPERATURE%
if defined FORMAT set ARGS=%ARGS% --format %FORMAT%
if defined AVOID set ARGS=%ARGS% --avoid "%AVOID%"

if defined RANDOM_SEED set ARGS=%ARGS% --random-seed %RANDOM_SEED%

dotnet run --project src/MarkovGen.Cli -- %ARGS%
exit /b %ERRORLEVEL%
