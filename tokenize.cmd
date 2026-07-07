@echo off
setlocal

rem Run from repo root no matter where this file is launched.
cd /d "%~dp0"

rem --- Edit tokenize options below --------------------------------------------

rem Text file to tokenize. Leave empty to skip.
::set INPUT=data/example_data.txt

rem Inline text to tokenize. Comment out to skip.
set "BLOCK=Space Opera, Stars!"

rem word-boundary (default), word-split, or symbolic
set "TOKENIZE=symbolic"

rem Tokenizer grammar file (cleanup rules and custom token patterns)
set "GRAMMAR=data/grammar.txt"

rem --- Build command ------------------------------------------------------------

set ARGS=tokenize

if defined INPUT set ARGS=%ARGS% --input "%INPUT%"
::if defined BLOCK set ARGS=%ARGS% --block "%BLOCK%"
if defined TOKENIZE set ARGS=%ARGS% --tokenize %TOKENIZE%
if defined GRAMMAR set ARGS=%ARGS% --grammar "%GRAMMAR%"

dotnet run --project src/MarkovGen.Cli -- %ARGS%
exit /b %ERRORLEVEL%
