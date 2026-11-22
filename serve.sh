#!/usr/bin/env bash
# Linux counterpart of serve.cmd: the server on http://localhost:5080.
cd "$(dirname "$0")"

# --- Edit server options below ---
MODEL=data/markov-model.db
URLS=http://localhost:5080

export MarkovGen__ModelPath="$MODEL"
export ASPNETCORE_URLS="$URLS"
exec dotnet run --project src/MarkovGen.Server
