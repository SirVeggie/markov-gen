@echo off
setlocal

rem Run from repo root no matter where this file is launched.
cd /d "%~dp0"

rem --- Edit training options below --------------------------------------------

rem Text file (blank lines split blocks). Leave empty to skip.
::set INPUT=

rem SQLite source database and query. Leave DB empty to skip.
set "SQLITE_DB=data/appdata.sqlite3"
set "SQLITE_QUERY=SELECT positive FROM extradata WHERE positive NOT LIKE '' LIMIT 100000"

rem Inline blocks (repeat --block as needed). Comment out to skip.
::set BLOCK_1=space opera stars
::set BLOCK_2=space travel galaxy

rem Output model path (default if omitted: data/markov-model.db)
set "SAVE_MODEL=data/markov-model.db"

rem word-boundary (default), word-split, or symbolic
set "TOKENIZE=symbolic"

rem Tokenizer grammar file (cleanup rules and custom token patterns)
set "GRAMMAR=data/grammar.txt"

rem Intended output format saved with model: plain, lines, csv, or concat
set FORMAT=concat

rem Intended sampling temperature saved with model
set TEMPERATURE=1

rem --- Build command ------------------------------------------------------------

set ARGS=train

::if defined INPUT set ARGS=%ARGS% --input "%INPUT%"
if defined SQLITE_DB set ARGS=%ARGS% --sqlite-db "%SQLITE_DB%" --select "%SQLITE_QUERY%"
::if defined BLOCK_1 set ARGS=%ARGS% --block "%BLOCK_1%"
::if defined BLOCK_2 set ARGS=%ARGS% --block "%BLOCK_2%"
if defined SAVE_MODEL set ARGS=%ARGS% --save-model "%SAVE_MODEL%"
if defined TOKENIZE set ARGS=%ARGS% --tokenize %TOKENIZE%
if defined GRAMMAR set ARGS=%ARGS% --grammar "%GRAMMAR%"
if defined FORMAT set ARGS=%ARGS% --format %FORMAT%
if defined TEMPERATURE set ARGS=%ARGS% --temperature %TEMPERATURE%

dotnet run --project src/MarkovGen.Cli -- %ARGS%
exit /b %ERRORLEVEL%
