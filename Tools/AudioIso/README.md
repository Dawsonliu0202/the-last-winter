# Tools/AudioIso — CC0 audio curation for The Last Winter

This folder reproduces how the runtime audio under `Assets/_Project/Audio/Iso/` was
selected, downloaded, processed and verified. The vertical slice replaces the
prototype's runtime-synthesised beeps with these real audio files; no C# is edited
by this tooling.

## Files here

| File | Purpose |
|---|---|
| `curate_audio.py` | One-command pipeline: downloads only the used sources, cuts/loops/normalises them, synthesises the music placeholder, writes `manifest.json`, then verifies everything and writes `verification.json`. |
| `verification.json` | Machine-readable result of the last run (checks, warnings, per-file bytes/duration/codec/SHA-256). |
| `README.md` | This guide. |

No downloaded packs or zips are kept here or under `Assets/`. By default downloads go
to a throw-away temp directory that is deleted at the end of the run.

## What gets produced

53 Ogg Vorbis files (about 3 MB) in `Assets/_Project/Audio/Iso/`:

- **45 required roles**: ambience/music, 12 footsteps, 4 door sounds, 3 cloth searches,
  4 item/latch/paper sounds, 2 chops, 4 fire/cook/cloth action cues, 8 UI sounds,
  dog bark/growl, and radio static.
- **1 extra**: `amb_rain_loop.ogg` (rain, added for shared task-3's rain/ambient
  requirement; not in the explicit role list).
- **7 alternates**: `alt_foot_snow_5`, `alt_door_creak_2`, `alt_door_locked_2`,
  `alt_dog_bark_2`, `alt_dog_growl_2`, `alt_chop_wood_2`,
  `alt_fire_ignite_lighter`.

Role → file, duration, loop flag, source pack, original filename, raw source URL,
license, processing, notes and SHA-256 live in
[`../../Assets/_Project/Audio/Iso/manifest.json`](../../Assets/_Project/Audio/Iso/manifest.json).
The canonical mapping is that file; this README only summarises it.

Loops (`loop: true`, also listed in `manifest.json` → `loopFiles`):
`amb_wind_loop.ogg`, `amb_fire_loop.ogg`, `fire_loop.ogg`, `amb_store_hum.ogg`,
`music_night.ogg`, `radio_static.ogg`, `amb_rain_loop.ogg`.

### Naming conventions

- Hand-authored roles use their runtime-facing names, e.g. `foot_snow_1.ogg`,
  `door_open.ogg`, `ui_hover.ogg`, `fire_ignite.ogg`, `cloth.ogg`.
- `search_cloth_1..3.ogg` = Kenney `cloth1..3`; `cloth.ogg` = Kenney `cloth4`.
- `fire_loop.ogg` is an alias of `amb_fire_loop.ogg` (same NOX source and processing),
  added because the follow-up request asked for a "fire loop" filename.
- `audio` sources are always `.ogg`; filenames match the manifest keys exactly.

## Requirements

- Python 3.10+ with `numpy` (tested with Python 3.14, numpy 2.4.0)
- `ffmpeg` and `ffprobe` on `PATH`, with the `libvorbis` encoder (tested with ffmpeg 8.1.1)
- Network access to `raw.githubusercontent.com` for a clean run

## Usage

From the project root:

```powershell
# Rebuild everything from the network (default: temp cache, removed on exit)
python Tools/AudioIso/curate_audio.py

# Reuse (or populate) a persistent download cache
python Tools/AudioIso/curate_audio.py --cache-dir Tools/AudioIso/_cache

# Never download; fail on a cache miss
python Tools/AudioIso/curate_audio.py --cache-dir Tools/AudioIso/_cache --no-network

# Re-verify the existing outputs against manifest.json without rebuilding
python Tools/AudioIso/curate_audio.py --check-only
```

The cache (if used) holds only the individual source files listed in the spec table —
never whole packs or zips. Outputs and `verification.json` are rewritten on each run.
The exit code is 0 only when every verification check passes.

## Pipeline

1. **Spec table** (`build_specs()` in `curate_audio.py`) declares each delivered file,
   its source pack/folder, the original filename inside `public/sounds/`, license
   evidence, processing options and notes. Required roles are asserted before any I/O.
2. **Download** each source from
   `https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/...`.
   Every download is checked for OggS / RIFF magic bytes and a sane size, so an HTML
   error page can never reach the output. Retries are bounded.
3. **Process:**
   - `copy`: original Ogg is copied byte-for-byte (most Kenney effects, dog bark, lock).
   - `encode`: ffmpeg decodes the source, then optional trim / truncate / tiling /
     crossfade-loop / fade-in / fade-out / peak normalisation is applied in numpy, and
     ffmpeg libvorbis writes the `.ogg`.
   - `synth_music`: the original placeholder loop (`music_night.ogg`) is built with
     numpy and the CC0 NOX wind layer; loudness is normalised to -20 LUFS.
4. **Manifest** records role → file, duration, loop, source pack, original filename,
   source URL, author, license, evidence URL/level, processing, notes, bytes, channels,
   sample rate, SHA-256 and source SHA-256.
5. **Verification** (`verify_deliverables`) checks required roles, manifest coverage,
   file existence, magic bytes, decode/ffprobe, size limits, hashes, copied-source
   identity, durations and loop-map consistency; warnings are written for
   repository-level-only license evidence.

Files and operations:

| Operation | Delivered files |
|---|---|
| Byte-identical copy | All Kenney one-shots, `cloth.ogg`, `door_locked.ogg` (+ alt), `dog_bark.ogg` (+ alt). Verified `sha256 == sourceSha256`. |
| WAV/Ogg re-encode + gain + loop | `amb_wind_loop`, `amb_fire_loop`, `fire_loop`, `amb_store_hum`, `amb_rain_loop`, `radio_static` |
| Trim + gain + re-encode | `dog_growl`, `alt_dog_growl_2` |
| Truncate + fade-out + gain | `cook` |
| Gain + re-encode | `fire_ignite`, `fire_out`, `alt_fire_ignite_lighter` |
| Offline synthesis | `music_night` (original placeholder, only synthetic file) |

### Loop construction

- `amb_wind_loop`, `amb_fire_loop`, `fire_loop`, `amb_rain_loop` keep the full designed
  loop from NOX Sound (29.85 s / 9.72 s / 30.0 s).
- `amb_store_hum` turns the first 26 s of the 65.44 s refrigerator recording into a
  24 s loop with a 2 s linear crossfade.
- `radio_static` tiles the 1.509 s source and makes a 2.5 s loop with a 0.3 s
  equal-power crossfade.
- `music_night` combines integer-cycle-periodic tonal layers, wrap-around bell tails
  and a 4 s equal-power wind crossfade, so the 48 s loop seam is continuous.
- The helper `crossfade_loop()` is shared by all of these.

## Source and license policy

- The **only** source is the CC0 Sounds Web mirror:
  <https://github.com/rowink/CC0-Sounds-Web>. No other asset site is used.
- Packs with a bundled CC0 license/readme: Kenney RPG Audio, Kenney Interface Sounds,
  Kenney Impact Sounds, NOX Sound Essentials Series (Nature), bb – Fans and Drones,
  Micro Pack – Organic Wooshes, Free Sound Assets.
- Packs with **no** bundled license file (repository-level CC0 only): 80 CC0 Creature
  SFX, 80 CC0 RPG SFX, 30 cc0 sfx loops, beast or animal, Retro Sounds 32-Bit –
  Update 1. Eight delivered files depend on these:
  `door_locked.ogg`, `alt_door_locked_2.ogg`, `dog_bark.ogg`, `alt_dog_bark_2.ogg`,
  `dog_growl.ogg`, `alt_dog_growl_2.ogg`, `radio_static.ogg`, `cook.ogg`.
  Each is flagged in the manifest (`licenseEvidenceLevel`) and produces a warning in
  `verification.json`. If pack-level proof is mandatory, replace or drop these files.
- No CC-BY / CC-BY-SA / CC-BY-NC or unclear material was used.
- `music_night.ogg` is original offline synthesis (released CC0), not a third-party
  track. It contains a CC0 NOX wind layer.

Full attribution, evidence quotes, original filenames and source URLs:
[`../../docs/AUDIO_CREDITS.md`](../../docs/AUDIO_CREDITS.md). License text for the audio folder:
[`../../Assets/_Project/Audio/Iso/LICENSE.txt`](../../Assets/_Project/Audio/Iso/LICENSE.txt).

## Changing or extending the set

1. Add or edit an `_entry(...)` in `build_specs()` (and add the pack to `PACKS` if new,
   with its author and CC0 evidence URL/quote).
2. Add the role to `REQUIRED_ROLES` only if it is genuinely required.
3. Run `python Tools/AudioIso/curate_audio.py`. The manifest and verification report are
   regenerated.
4. Update `docs/AUDIO_CREDITS.md` (attribution tables/sections) and the counts in
   `Assets/_Project/Audio/Iso/LICENSE.txt` if the set size changes.

`music_night.ogg` is deterministic in content; ffmpeg may vary Ogg container bytes
(stream serial numbers) between runs, so a rebuilt file can have a different SHA-256
with the same audible content. The script always rewrites the manifest to match the
current outputs.

## QA status

- Verified: magic bytes, full decode, durations, channels/sample rates, size limits
  (effects < 2 MB, ambience/music < 15 MB), SHA-256, copied-source identity, loop-map
  consistency, 53/53 files.
- Not done here: in-Editor / in-game listening. Role choices come from pack semantics
  and filenames plus envelope/loudness/loop-seam inspection. Taste QA is still needed,
  especially for `music_night.ogg` (original placeholder), `fire_ignite.ogg` /
  `fire_out.ogg` (short CC0 swish aliases; a real lighter flick is provided as
  `alt_fire_ignite_lighter.ogg`) and `cook.ogg` (boiling excerpt).
- This tooling does not import assets into Unity, generate `.meta` files, or touch
  `Assets/Resources`.
