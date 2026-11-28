# MarkovGen — Project Context

Random tag generation prototype combining **sequential Markov transitions** with **block-level token co-occurrence**. Ingest text blocks, train two probability graphs, then generate tokens biased by optional seed input.

## Solution layout

| Path | Purpose |
|------|---------|
| `markov-gen.slnx` | Solution file |
| `src/MarkovGen.Core/` | Core library: tokenization, training, generation |
| `src/MarkovGen.Cli/` | CLI for train-and-generate experiments |
| `src/MarkovGen.Server/` | HTTP API for tag/prompt generation |
| `tests/MarkovGen.Core.Tests/` | xUnit tests |

**Target framework:** .NET 10 (`net10.0`)

## Core algorithm

### Training input

- A **block** is a paragraph/chunk of text (CLI `--block`, file split on blank lines, or whole file if no blank lines).
- Each block is tokenized, then **`<END>` is appended** before both graphs are built.
- `<START>` is **not** appended to blocks; it exists only in the sequential graph as a synthetic entry point.

### Two graphs

1. **Sequential graph** (`CountGraph` in `MarkovTagTrainer.TrainSequential`)
   - Records `previousToken → nextToken` counts.
   - `<START> → firstToken` for each block.
   - Includes transitions through content tokens and into `<END>` (via appended block tokens).

2. **Co-occurrence graph** (`MarkovTagTrainer.TrainCooccurrence`)
   - For each block, every token occurrence is an anchor (duplicates are kept).
   - Counts co-occurrence with every token in the same block, including self.
   - `<END>` participates like any content token.

Counts live in `CountGraph`; normalized probabilities are computed on demand via `GetNormalized`.

### Generation

Entry point: `MarkovTagModel.Generate(inputTokens, options, random?)` where `inputTokens` is a list of `WeightedToken`.

1. **Block bias** — `BuildBlockBias(inputTokens)`:
   - For each input token, look up its co-occurrence counts.
   - **Scale** each token's counts by its weight, **add** across input tokens (key **union**), then normalize.
   - Empty input → no block bias (Markov-only).

2. **Avoidance bias** — `BuildBlockBias(options.AvoidTokens)`:
   - Uses the same weighted co-occurrence union-sum semantics as positive block bias.
   - Applied as a soft penalty, not a hard exclusion: tokens near avoid input have their weights divided by `2^avoidanceWeight`, then normalized.

3. **Each step** (up to `options.Count`):
   - Markov distribution from `<START>` on the first step, then from each generated token.
   - Apply temperature if `≠ 1.0`.
   - **Merge** Markov distribution with block bias: multiply per-token weights, normalize (`ProbabilityMath.Merge`).
   - Apply **avoidance penalty** from negative block bias, if any (`ProbabilityMath.ApplyAvoidancePenalty`).
   - Apply **repetition penalty** if `≠ 1.0`: divide weights of already-generated tokens by `penalty^occurrences`, skipping tokens in `options.RepetitionExclusions`, then normalize (`ProbabilityMath.ApplyRepetitionPenalty`).
   - Sample next token with `WeightedSampler`.
   - If sample is `<END>` or null → **stop** (END is not emitted).
   - Otherwise append token and continue.

`TagGenerationOptions.Count` is a **maximum** length, not a fixed length. Generation often stops early when `<END>` is sampled.

### Special tokens

| Token | Value | Role |
|-------|-------|------|
| Start | `<START>` | Sequential-only entry when generating without input tokens |
| End | `<END>` | Appended to every block for training; sampled to stop generation |

`<END>` is treated like any other token in merge/normalize. The only special case is output handling: it terminates generation and is not returned.

## Key types

| Type | File | Notes |
|------|------|-------|
| `ITokenizer` / tokenizers | `ITokenizer.cs`, `WordBoundaryTokenizer.cs`, etc. | `word-boundary` (default), `word-split`, `symbolic` |
| `TokenizerGrammar` | `TokenizerGrammar.cs` | Parses grammar files (`[CLEANUP_TEXT]`, `[CUSTOM_TOKENS]`, `[REPETITION_EXCLUSIONS]`) |
| `CleanupRulePattern` | `CleanupRulePattern.cs` | Compiled cleanup regex + replacement (empty = remove) |
| `TokenizerFactory` | `TokenizerFactory.cs` | Creates tokenizer by strategy + optional grammar text |
| `MarkovTagTrainer` | `MarkovTagTrainer.cs` | `Train(blocks, progress?)`, `TrainFromText(text)` |
| `MarkovTagModel` | `MarkovTagModel.cs` | `Generate(...)`, internal graphs and `BuildBlockBias` |
| `TrainingProgress` | `TrainingProgress.cs` | Block training progress payload for `IProgress<>` reporting |
| `SqliteBlockReader` | `SqliteBlockReader.cs` | Read training blocks from SQLite via SELECT (first column) |
| `MarkovTagModelStore` | `MarkovTagModelStore.cs` | Save/load trained models to SQLite |
| `MarkovTagModelPruner` | `MarkovTagModelPruner.cs` | Drop tokens below a minimum occurrence count from both graphs |
| `TagOutputFormat` | `TagOutputFormat.cs` | Intended output format persisted with trained models |
| `CountGraph` | `CountGraph.cs` | Count storage + normalized views |
| `ProbabilityMath` | `ProbabilityMath.cs` | `Normalize`, `AddCounts` (union), `AddWeightedCounts`, `Multiply` (intersection), `Merge`, avoidance/repetition penalties |
| `WeightedSampler` | `WeightedSampler.cs` | Deterministic ordering for reproducible sampling |
| `WeightedToken` | `WeightedToken.cs` | Token + positive weight for guidance; optional `=weight` suffix parsing |
| `TagGenerationOptions` | `TagGenerationOptions.cs` | `Count`, `Seed` (RNG), `Temperature`, `RepetitionPenalty`, `RepetitionExclusions`, `AvoidTokens` (`WeightedToken[]`) |

Internal members on `MarkovTagModel` are visible to tests via `InternalsVisibleTo` in `MarkovGen.Core.csproj`.

### Saved model SQLite schema

Saved models use normalized integer IDs to avoid repeating token strings on every edge:

| Table | Purpose |
|-------|---------|
| `model_meta` | Key/value metadata (`tokenization_strategy`, `grammar`, `output_format`, `temperature`) |
| `graph_kinds` | Graph type registry (`sequential`, `cooccurrence`) |
| `tokens` | Unique token strings, each stored once |
| `transition_counts` | `(graph_id, source_token_id, target_token_id, count)` edges |

Save drops and recreates graph storage tables (no migration; retraining replaces the whole DB file).

## CLI

```bash
dotnet run --project src/MarkovGen.Cli -- train --grammar data/grammar.txt --block "space opera stars"
dotnet run --project src/MarkovGen.Cli -- train --input corpus.txt
dotnet run --project src/MarkovGen.Cli -- train --sqlite-db corpus.db --select "SELECT body FROM blocks"
dotnet run --project src/MarkovGen.Cli -- generate --model data/markov-model.db --input "space=2" --input "opera=0.5" --avoid "military=3" --count 5 --format csv
dotnet run --project src/MarkovGen.Cli -- tokenize --block "Space Opera, Stars!"
dotnet run --project src/MarkovGen.Cli -- prune --model data/markov-model.db --min-count 3
```

| Flag | Command | Meaning |
|------|---------|---------|
| `train` / `generate` / `tokenize` / `prune` | all | Subcommand (required) |
| `--input` / `-i` | train | Training text file |
| `--sqlite-db` | train | SQLite database path for training block extraction |
| `--sqlite-query` / `--select` | train | SELECT returning one text block per row (first column) |
| `--save-model` | train | Output model path (default: `data/markov-model.db`) |
| `--tokenize` | train | `word-boundary` (default), `word-split`, or `symbolic` |
| `--grammar` | train, tokenize | Tokenizer grammar file (`[CLEANUP_TEXT]` + `[CUSTOM_TOKENS]` sections) |
| `--format` | train | Intended output format saved with model: `plain` (default), `lines`, `csv`, or `concat` |
| `--temperature` | train | Intended sampling temperature saved with model (default: 1.0) |
| `--min-count` | train | Prune tokens occurring fewer than this many times before saving |
| `--block` / `-b` | train | Inline training block (repeatable) |
| `--model` | generate | Saved SQLite model path (required) |
| `--input` / `-i` | generate | Input token or phrase for positive block bias; optional suffix `=weight` (repeatable) |
| `--avoid` | generate | Avoid token or phrase for negative block bias; optional suffix `=weight` (repeatable) |
| `--count` / `-c` | generate | Max tokens to generate |
| `--random-seed` | generate | RNG seed |
| `--temperature` | generate | Override model sampling temperature |
| `--repetition-penalty` | generate | Divide weights of already-generated tokens by this factor (default: 1.0) |
| `--format` | generate | Override model output format: `plain`, `lines`, `csv`, or `concat` |
| `--input` / `-i` | tokenize | Text file to tokenize |
| `--block` / `-b` | tokenize | Inline text to tokenize (repeatable; joined with newlines) |
| `--tokenize` | tokenize | `word-boundary` (default), `word-split`, or `symbolic` |
| `--model` | prune | Saved SQLite model path (required) |
| `--min-count` | prune | Drop tokens occurring fewer than this many times |
| `--remove-tokens` | prune | JSON file with an array of tokens to drop whatever their count (prune needs this, `--min-count`, or both) |
| `--save-model` | prune | Output model path (default: overwrite `--model`) |

### Pruning

A token's occurrence count is the sum of its outgoing sequential edge counts (incoming for tokens with no outgoing edges). Pruning removes tokens below `--min-count` and every edge touching them in both graphs; `<START>` and `<END>` are never removed. Kept tokens whose successors were all removed would become dead ends (generation would stop without sampling `<END>`), so they are removed too, repeating until none remain. Tokens listed in `--remove-tokens` are removed whatever their count. Finally, tokens no longer reachable from `<START>` through kept sequential edges are removed, since generation can never produce them (this cannot create new dead ends). Remaining tokens that lost an edge to a pruned token report a lower count afterwards, so pruning again with the same threshold can remove a few more.

Training progress is written to **stderr** (block N/M and save status); generated tags and tokenize output go to **stdout**. The tokenize command prints one token per line and renders spaces as `⋅` and newlines as `↵`.

## Server

Loads a saved model at startup and exposes generation over HTTP (default `http://localhost:5080`).

```bash
serve.cmd
dotnet run --project src/MarkovGen.Server
curl -X POST http://localhost:5080/api/generate -H "Content-Type: application/json" -d "{\"input\":[{\"token\":\"girl\",\"weight\":1.0},{\"token\":\"space\",\"weight\":2.0}],\"avoid\":[{\"token\":\"military\",\"weight\":3.0}],\"count\":10}"
curl "http://localhost:5080/api/generate?input=girl&input=car&input=space%3D2&avoid=military&count=10&format=plain"
```

| Setting | Source | Meaning |
|---------|--------|---------|
| `MarkovGen:ModelPath` | `appsettings.json`, env `MarkovGen__ModelPath` | SQLite model path (default: `data/markov-model.db`) |
| `MarkovGen:DefaultCount` | config | Default max tokens when request omits `count` |
| `MarkovGen:DefaultTemperature` | config | Fallback temperature when model metadata omits it |
| `Urls` / `ASPNETCORE_URLS` | config / env | Listen URL(s) |

**POST `/api/generate`** — JSON body: `input` and `avoid` (arrays of `{ "token", "weight" }`), optional `count`, `seed` (RNG), `temperature` (override; defaults to model's saved temperature), `repetitionPenalty` (default: 1.0), `format` (override; defaults to model's trained format). Returns `{ "tokens": [...], "text": "...", "temperature": ..., "repetitionPenalty": ... }`.

Input and avoid tokens are resolved to corpus vocabulary in order: exact match, whitespace-insensitive match (`"car"` → `" car"`), then closest Levenshtein match on whitespace-stripped forms.

**GET `/api/generate`** — same fields as query parameters. Repeat `input` for each input token and `avoid` for each avoid token. Optional `=weight` suffixes are supported on query values (`?input=space=2&input=opera=0.5`).

**GET `/health`** — `{ "status": "ok" }`.

## Commands

```bash
dotnet build
dotnet test
dotnet run --project src/MarkovGen.Cli -- --help
```

## Design decisions (read before changing behavior)

- **Block bias scales co-occurrence counts by per-token weight** before union-sum normalization. Tokens from any input token's co-occurrence neighborhood can receive non-zero block weight. Because `<END>` is in every block, it often appears in block bias when input tokens are valid corpus tokens.
- **Counts vs probabilities** are separated so training and normalization can evolve independently.
- **Input-guided generation** always starts Markov context from `<START>`; input and avoid tokens affect only block bias, not the first Markov transition.
- Prefer **minimal, focused diffs** and match existing naming (`CountGraph`, `Merge`, `blockBias`, etc.).

## Tests

Tests use small corpora with predictable structure. Important cases:

- Normalization sums to 1.
- Co-occurrence and sequential graphs include `<END>` where expected.
- Block bias union-sum semantics (`BuildBlockBias_sums_seed_token_cooccurrence_counts`).
- Per-token guidance weighting (`BuildBlockBias_scales_seed_token_contribution_by_weight`, weighted avoidance tests).
- Deterministic generation with fixed RNG.
- Early stop when `<END>` is sampled (`Generate_stops_when_end_token_is_sampled`).

Run `dotnet test` after core algorithm changes.

## Extension ideas (not implemented)

- Smarter tokenization extensions (stemming, n-grams, phrase tokens).
- Separate `<START>` into block co-occurrence (explicitly deferred; user said START asymmetry is acceptable).

## Tokenizer grammar

Grammar files (e.g. `data/grammar.txt`) replace the old `--custom-tokens` / `--remove-tokens` flags.

Text preprocessing normalizes line endings (`\r\n` and lone `\r` → `\n`) before cleanup rules run, so cleanup patterns and custom tokens like `\n\n` behave the same on Windows and Unix files.

### `[CLEANUP_TEXT]`

One regex per line. Replaces the old remove-token list.

- **No arrow** — matched text is removed (replaced with empty string).
- **` => ` arrow** — split pattern from replacement. The splitter is a space, `=>`, and a space; the first space after `=>` ends the splitter, and any further characters are the replacement value. Example: `{[\d.:]*} =>  ` replaces a match with a single space (two spaces after `=>`: one for the splitter, one for the replacement).
- Replacements support regex groups (`$1`, `$2`, …).
- Replacement values support backslash escapes (`\n`, `\r`, `\t`, `\\`, …) via `Regex.Unescape`. Write `\\n` in the grammar file to insert a literal backslash followed by `n`.

### `[CUSTOM_TOKENS]`

One regex per line (newline-separated). Matched before standard tokenization, same as before.

### `[REPETITION_EXCLUSIONS]`

One token per line (not regex). Tokens listed here are excluded from repetition penalty during generation. Exclusions are read from the grammar stored with the trained model. Token values support the same backslash escapes as cleanup replacements (`\n`, `\r`, `\t`, `\\`, …).

Saved models store the full grammar text in `model_meta.grammar`.
