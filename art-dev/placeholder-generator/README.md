# Placeholder creature generator

This is the "prototype placeholder" track from [AD-005](../../docs/art/ART_DECISIONS.md#ad-005--trilha-placeholder-de-protótipo-para-novas-criaturas). Everything it outputs has status **PLACEHOLDER** and is never READY. Use it only for creatures that have no READY art.

- `placeholder.py` is the generator. It uses only the Python standard library and is deterministic.
- The generator uses one fixed global palette (`RAMPS`, `OUTLINE`, `SHADOW`, `GLOW`). It has 3 body models (`biped`, `quadruped`, `floater`) and one motion library shared by all of them.
- `specs/<id>.json` is the creature sheet (2 KB or less). It sets the body model, the palette ramps, the features and the timing contract.
- `tests/smoke-*.json` are smoke specs for the quadruped and floater models. They are not real species.
- `out/<id>/` holds the generated output. It stays in `art-dev/`, which Godot does not import because of `.gdignore`.

## Usage

```
python placeholder.py build  specs/rastreador-da-torre.json out/rastreador-da-torre
python placeholder.py verify specs/rastreador-da-torre.json out/rastreador-da-torre
python placeholder.py smoke
```

## Output per clip

Each clip folder contains:

- `frames/NN.png`: one 64×64 RGBA8 frame per file.
- `sheet.png`: all frames in a single row.
- `animation.json`: the current runtime schema, plus `status`, `generator` and `spec_sha256`.
- `source.svg`: the base vector masses. The PNG is the canonical raster.

At the root of `out/<id>/`:

- `review.png`: every clip at 2× on the board colour.
- `manifest.sha256`: SHA-256 hashes of the output files.

## Automatic validation (`verify`)

`verify` runs these checks:

- It builds twice into temporary folders and compares the SHA-256 of every file. It also compares the build with what is on disk.
- It checks the clip set: the 6 runtime clips plus the ability clip.
- Every frame and sheet must be 64×64 RGBA8 without interlace. Each sheet tile must match its frame.
- Every pixel must belong to the fixed palette.
- The lowest opaque row must be y=62 and row 63 must be empty. In grounded models the body touches y=62 in every frame. Nothing may touch the frame border.
- The pivot must be [32, 62]. The ground shadow must stay inside the ellipse centred on the pivot.
- `idle` and `run` must loop and every other clip must not. The loop seam must be non-zero and no larger than the biggest step inside the clip. No two consecutive frames may be identical.
- Durations must add up and events must fall on frame boundaries. `basic_attack`, the ability and `special_attack` must match the spec timing: the Hunter shot is 560 ms with the aim ending at 300 ms.

## Integration notes (Developer)

Integration is not done by this tool.

1. Copy `out/<id>/<clip>/` to `art/characters/<id>/`.
2. Build the `CreatureVisuals` with `Placeholder = true` and `Pivot = (32, 62)`.
3. Copy the timing values from the spec `timing` block.
