# Audio Credits — The Last Winter (2D isometric vertical slice)

Curated: 2026-12-16  
Deliverable folder: `Assets/_Project/Audio/Iso/` — 53 Ogg Vorbis files, 45 required roles + 1 extra ambient loop + 7 alternates (about 3 MB total).  
Machine-readable map: `Assets/_Project/Audio/Iso/manifest.json`  
License text: `Assets/_Project/Audio/Iso/LICENSE.txt`  
Reproduction: `Tools/AudioIso/curate_audio.py` · verification: `Tools/AudioIso/verification.json`

## 中文摘要

- 所有第三方音频都取自 CC0 Sounds Web 镜像仓库（<https://github.com/rowink/CC0-Sounds-Web>）的 `public/sounds/`，许可为 **CC0 1.0**；没有使用 CC-BY、CC-BY-SA、CC-BY-NC 或其他许可不清的素材，也没有使用其他素材站。
- 交付 53 个 `.ogg`：**45 个必需角色**、1 个额外环境循环（`amb_rain_loop.ogg`，雨声）和 7 个备选。全量角色→文件映射见 `manifest.json`。
- `music_night.ogg` 是**离线合成的原创占位音乐**（48 秒 D 小调氛围循环，包含 CC0 NOX Sound 风声音轨），不是第三方成品音乐。`amb_store_hum.ogg` 是真实 CC0 冰箱录音循环，**不是合成**。
- 以包内自带 CC0 声明的素材为主（Kenney、NOX Sound、Benjamin Burnes、Free Sound Assets）。有 **8 个文件**只依赖仓库级 CC0 声明（包内没有独立许可文件）：`door_locked.ogg`、`dog_bark.ogg`、`dog_growl.ogg`、`radio_static.ogg`、`cook.ogg` 以及 3 个相关备选文件；详见 §1 的风险说明。
- 未修改任何 C#，未触碰既有 `Assets/Resources` 音频与图标；改动只发生在 `Assets/_Project/Audio/Iso/`、`Tools/AudioIso/` 和本文件。
- 已完成技术校验：OggS 魔数、ffprobe 解码、时长/大小/SHA-256、清单覆盖、循环映射一致性，全部通过。**尚未在编辑器/游戏内试听**，见 §5。

## 1. License and source verification

**License.** Every third-party file in this pack is **CC0 1.0 Universal** (<https://creativecommons.org/publicdomain/zero/1.0/>). CC0 requires no attribution; credit is given here and in `manifest.json` on a voluntary basis. `music_night.ogg` is an original placeholder created for this project and is dedicated to CC0 1.0 as well.

**Source.** All third-party files were fetched from the CC0 Sounds Web mirror:

- Repository: <https://github.com/rowink/CC0-Sounds-Web>
- Raw base URL: `https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/`
- Repository README: "All audio files are CC0 licensed. The website code is CC0 licensed." — <https://github.com/rowink/CC0-Sounds-Web/blob/main/README.md>
- Repository LICENSE.txt is the CC0 1.0 legal text — <https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/LICENSE.txt>

No asset site outside this repository was used.

**Verification tiers.** Two levels of evidence are recorded per file (`licenseEvidenceLevel` in `manifest.json`):

- **pack-level** — the pack ships its own CC0 license/readme (quote and URL recorded below and in the manifest).
- **repository-level only** — the pack has no per-pack license file in the mirror; its CC0 status rests on the repository README/LICENSE and, where present, the pack's own CC0 name. Eight delivered files fall into this tier: `door_locked.ogg`, `alt_door_locked_2.ogg`, `dog_bark.ogg`, `alt_dog_bark_2.ogg`, `dog_growl.ogg`, `alt_dog_growl_2.ogg`, `radio_static.ogg`, `cook.ogg`. `beast_or_animal` and `Retro Sounds 32-Bit - Update 1` (the `dog_growl` and `radio_static` sources) are the weakest provenance in the set. **If pack-level proof is mandatory for a release, replace or drop those eight files**; this is a licensing decision for the lead, not a technical blocker. `verification.json` records one warning per such file.

Pack summary (files used counts the delivered files, including alternates; the wind layer inside `music_night.ogg` is counted separately in §2):

| Pack (mirror folder) | Author / credit | Files | CC0 evidence | Evidence link |
|---|---|---:|---|---|
| `kenney_rpgaudio` | Kenney (Kenney Vleugels, kenney.nl) | 14 | pack-level file | [evidence](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_rpgaudio/License.txt) |
| `kenney_interfacesounds` | Kenney (Kenney Vleugels, kenney.nl) | 7 | pack-level file | [evidence](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_interfacesounds/License.txt) |
| `kenney_impactsounds` | Kenney (Kenney Vleugels, kenney.nl) | 15 | pack-level file | [evidence](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/License.txt) |
| `Essentials_Series_NOX_SOUND` | NOX Sound | 4 | pack-level file | [evidence](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/Essentials_Series_NOX_SOUND/Essentials_Series_README.pdf) |
| `bb - Fans and Drones (Jul 2021)` | Benjamin Burnes (bb / Abstraction Music) | 1 | pack-level file | [evidence](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/bb%20-%20Fans%20and%20Drones%20%28Jul%202021%29/_README.txt) |
| `Micro Pack - Organic Wooshes` | Benjamin Burnes (bb / Abstraction Music) | 2 | pack-level file | [evidence](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/Micro%20Pack%20-%20Organic%20Wooshes/_README.txt) |
| `Free Sound Assets` | Not stated in the mirror (pack: Free Sound Assets) | 1 | pack-level file | [evidence](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/Free%20Sound%20Assets/license.txt) |
| `30-cc0-sfx-loops` | Not stated in the mirror (pack: 30 cc0 sfx loops) | 1 | repository-level only | [evidence](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/README.md) |
| `80-CC0-creature-SFX` | Not stated in the mirror (pack: 80 CC0 Creature SFX) | 2 | repository-level only | [evidence](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/README.md) |
| `80-CC0-RPG-SFX` | Not stated in the mirror (pack: 80 CC0 RPG SFX) | 2 | repository-level only | [evidence](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/README.md) |
| `beast_or_animal` | Not stated in the mirror | 2 | repository-level only | [evidence](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/README.md) |
| `Retro Sounds 32-Bit - Update 1` | Not stated in the mirror | 1 | repository-level only | [evidence](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/README.md) |

## 2. Offline-synthesised and derived assets

### 2.1 `music_night.ogg` — ORIGINAL PLACEHOLDER / OFFLINE SYNTHESIS

- 48.0 s, stereo 48 kHz, Ogg Vorbis q6, loop = true. Measured integrated loudness **-20.0 LUFS**, true peak about **-6.9 dBFS**.
- **Why synthesized:** the mirror's music collections (`CHAOS - a collection of music`, `Maximiliano-Stradex-Ambient`, `Piano Pack`, `Horror Strings`, …) ship no per-pack license file. To avoid "unclear" provenance, no third-party music track was used.
- **Layers (all tonal material generated in `build_music()` in `curate_audio.py` with numpy):**
  - D-minor drone pad (D1, A1, D2, A2, D3, F3, A3, D4, F4 plus a very quiet high shimmer), each voice with its own slow periodic amplitude LFO;
  - a B♭ (B-flat) colour swell around 18 s and a C colour swell around 36 s, giving slow bVI–bVII–i motion;
  - 12 sparse glassy bell notes (D5/F5/A4/C5/B♭4) with wrap-around tails and three echo taps;
  - a low-passed CC0 NOX Sound wind bed: `Nature_Essentials_NOX_SOUND/Ambiance_Wind_Calm_Loop_Stereo.wav` (<https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/Essentials_Series_NOX_SOUND/Nature_Essentials_NOX_SOUND/Ambiance_Wind_Calm_Loop_Stereo.wav>), tiled and closed with a 4 s equal-power crossfade.
- **Looping:** every tonal frequency is snapped to an integer number of cycles over 48 s, bell notes are written modulo the loop length, and the wind bed uses the same crossfade-loop helper as the ambience. A seam check found no discontinuity beyond normal sample steps.
- **Status:** original placeholder, clearly labelled `synthetic: true` and `originalPlaceholder: true` in the manifest. It is a usable cold-ambient bed for the vertical slice, but taste/arrangement QA by a human is still recommended. Replacing it later with a clearly CC0 third-party track is a clean drop-in (update this file and the manifest).

### 2.2 Derived / processed CC0 files

All other files are either byte-identical copies of a CC0 source or derived from one by gain, trimming, looping, or re-encoding. The exact steps are recorded per entry in `manifest.json` (`processing`).

| File | Source | What was done |
|---|---|---|
| `amb_wind_loop.ogg` | NOX Sound `Ambiance_Wind_Calm_Loop_Stereo.wav` | Full 29.85 s designed loop kept; stereo 48 kHz; re-encoded q5; gain to -6 dBFS peak (about +18 dB). |
| `amb_fire_loop.ogg` | NOX Sound `Ambiance_Firecamp_Small_Loop_Mono.wav` | Full 9.72 s designed loop kept; mono 48 kHz; re-encoded q5; gain to -4 dBFS peak. |
| `fire_loop.ogg` | same as `amb_fire_loop.ogg` | Alias added because the follow-up request asked for a "fire loop" filename; same source and processing, 9.72 s, loop = true. |
| `amb_store_hum.ogg` | Benjamin Burnes `Refridgerator.wav` | Real CC0 refrigerator recording (not synthetic). First 26 s of the 65.44 s source become a 24 s loop with a 2 s linear crossfade; stereo 44.1 kHz; gain to -6 dBFS peak. |
| `amb_rain_loop.ogg` (extra) | NOX Sound `Ambiance_Rain_Calm_Loop_Stereo.wav` | Extra beyond the requested role list, added for shared task-3's rain/ambient requirement; full 30.0 s loop; stereo 48 kHz; gain to -6 dBFS peak. |
| `dog_growl.ogg`, `alt_dog_growl_2.ogg` | `beast_or_animal/Growl 1.wav`, `Growl 2.wav` | Leading/trailing low-level pre-roll trimmed (threshold -35 dBFS, 30 ms pad); mono 44.1 kHz; q6; peak -6 dBFS. |
| `radio_static.ogg` | `Retro Sounds 32-Bit - Update 1/static1.wav` | 1.509 s source tiled twice, then cut to a 2.5 s loop with a 0.3 s equal-power crossfade; mono 44.1 kHz; q6; peak -4 dBFS; loop = true. |
| `cook.ogg` | `30-cc0-sfx-loops/water_boiling.ogg` | First 2.5 s of the 4.49 s boiling loop with a 0.35 s fade-out, used as a one-shot "food is ready" simmer cue; stereo 48 kHz; q6; peak -3 dBFS. |
| `fire_ignite.ogg` | Micro Pack - Organic Wooshes `Swish 2.wav` | CC0 short swish used as the ignite whoosh (no dedicated fire-ignition recording exists in the mirror); stereo 44.1 kHz; q6; peak -4 dBFS. |
| `fire_out.ogg` | Micro Pack - Organic Wooshes `Gentle Swish.wav` | CC0 soft swish used as the extinguish cue; stereo 44.1 kHz; q6; peak -4 dBFS. |
| `alt_fire_ignite_lighter.ogg` | `Free Sound Assets/tools/lighter.wav` | Alternate ignite cue: a real lighter flick; mono 44.1 kHz; q6; peak -4 dBFS. |
| Every other delivered file | see §3 | **Byte-for-byte copy** of the original Ogg (no re-encode, no gain change). Verified: `sha256` equals `sourceSha256` in `manifest.json` for every copied entry. |

### 2.3 Follow-up role names and aliases

After the initial brief, the lead asked for exact role filenames `fire_ignite.ogg`, `fire_out.ogg`, `cook.ogg`, `cloth.ogg`, a fire loop, `radio_static.ogg`, and `ui_hover.ogg`. Status:

- `fire_ignite.ogg`, `fire_out.ogg`, `cook.ogg` — new files from the CC0 sources above.
- `cloth.ogg` — byte-copy of Kenney RPG Audio `Audio/cloth4.ogg` (short fabric rustle; complements `search_cloth_1..3` = `cloth1..3`).
- `fire_loop.ogg` — alias of `amb_fire_loop.ogg` (same NOX fire source).
- `radio_static.ogg`, `ui_hover.ogg` — already present from the initial list and unchanged.
- Footsteps are exactly `foot_snow_1..4.ogg`, `foot_concrete_1..4.ogg`, `foot_wood_1..4.ogg` (Kenney Impact Sounds variants 000–003). A fifth snow variant is `alt_foot_snow_5.ogg`.

The current `IsoAudioDirector` fallbacks for `cloth` (→ `search_cloth_1`), `fire_ignite` (→ `ui_confirm`), `fire_out` (→ `ui_close`) and `cook` (→ `ui_confirm`) are no longer needed once the new files are imported under these names; no C# was changed by this task.

## 3. Per-pack attribution, original filenames, and source URLs

Every row below is one delivered file. "Original filename" is the path inside the pack under the mirror's `public/sounds/`; the source URL is the exact raw file used. Full per-file processing, hashes, durations, channels, sample rates and loop flags are in `manifest.json`.

### 1. Kenney RPG Audio — Kenney (Kenney Vleugels, kenney.nl)

- License: CC0 1.0 (pack-level).
- Evidence: "License (Creative Commons Zero, CC0) ... Credit (Kenney or www.kenney.nl) would be nice but is not mandatory." — [license / readme](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_rpgaudio/License.txt)
- Files used: 14.

| Delivered file | Role | Original filename | Source URL |
|---|---|---|---|
| `door_open.ogg` | `door_open` | `Audio/doorOpen_1.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_rpgaudio/Audio/doorOpen_1.ogg) |
| `door_close.ogg` | `door_close` | `Audio/doorClose_1.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_rpgaudio/Audio/doorClose_1.ogg) |
| `door_creak.ogg` | `door_creak` | `Audio/creak1.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_rpgaudio/Audio/creak1.ogg) |
| `search_cloth_1.ogg` | `search_cloth_1` | `Audio/cloth1.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_rpgaudio/Audio/cloth1.ogg) |
| `search_cloth_2.ogg` | `search_cloth_2` | `Audio/cloth2.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_rpgaudio/Audio/cloth2.ogg) |
| `search_cloth_3.ogg` | `search_cloth_3` | `Audio/cloth3.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_rpgaudio/Audio/cloth3.ogg) |
| `item_take.ogg` | `item_take` | `Audio/handleSmallLeather.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_rpgaudio/Audio/handleSmallLeather.ogg) |
| `item_drop.ogg` | `item_drop` | `Audio/dropLeather.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_rpgaudio/Audio/dropLeather.ogg) |
| `metal_latch.ogg` | `metal_latch` | `Audio/metalLatch.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_rpgaudio/Audio/metalLatch.ogg) |
| `paper_rustle.ogg` | `paper_rustle` | `Audio/bookFlip2.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_rpgaudio/Audio/bookFlip2.ogg) |
| `chop_wood.ogg` | `chop_wood` | `Audio/chop.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_rpgaudio/Audio/chop.ogg) |
| `cloth.ogg` | `cloth` | `Audio/cloth4.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_rpgaudio/Audio/cloth4.ogg) |
| `ui_page.ogg` | `ui_page` | `Audio/bookFlip1.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_rpgaudio/Audio/bookFlip1.ogg) |
| `alt_door_creak_2.ogg` | `alt_door_creak_2 (alternate)` | `Audio/creak2.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_rpgaudio/Audio/creak2.ogg) |

### 2. Kenney Interface Sounds — Kenney (Kenney Vleugels, kenney.nl)

- License: CC0 1.0 (pack-level).
- Evidence: "License: (Creative Commons Zero, CC0) ... Support us by crediting Kenney or www.kenney.nl (this is not mandatory)." — [license / readme](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_interfacesounds/License.txt)
- Files used: 7.

| Delivered file | Role | Original filename | Source URL |
|---|---|---|---|
| `ui_click.ogg` | `ui_click` | `Audio/click_001.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_interfacesounds/Audio/click_001.ogg) |
| `ui_hover.ogg` | `ui_hover` | `Audio/tick_001.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_interfacesounds/Audio/tick_001.ogg) |
| `ui_open.ogg` | `ui_open` | `Audio/open_001.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_interfacesounds/Audio/open_001.ogg) |
| `ui_close.ogg` | `ui_close` | `Audio/close_001.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_interfacesounds/Audio/close_001.ogg) |
| `ui_confirm.ogg` | `ui_confirm` | `Audio/confirmation_001.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_interfacesounds/Audio/confirmation_001.ogg) |
| `ui_error.ogg` | `ui_error` | `Audio/error_001.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_interfacesounds/Audio/error_001.ogg) |
| `ui_tab.ogg` | `ui_tab` | `Audio/switch_002.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_interfacesounds/Audio/switch_002.ogg) |

### 3. Kenney Impact Sounds — Kenney (Kenney Vleugels, kenney.nl)

- License: CC0 1.0 (pack-level).
- Evidence: "License: (Creative Commons Zero, CC0) ... Support us by crediting Kenney or www.kenney.nl (this is not mandatory)." — [license / readme](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/License.txt)
- Files used: 15.

| Delivered file | Role | Original filename | Source URL |
|---|---|---|---|
| `foot_snow_1.ogg` | `foot_snow_1` | `Audio/footstep_snow_000.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/Audio/footstep_snow_000.ogg) |
| `foot_snow_2.ogg` | `foot_snow_2` | `Audio/footstep_snow_001.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/Audio/footstep_snow_001.ogg) |
| `foot_snow_3.ogg` | `foot_snow_3` | `Audio/footstep_snow_002.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/Audio/footstep_snow_002.ogg) |
| `foot_snow_4.ogg` | `foot_snow_4` | `Audio/footstep_snow_003.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/Audio/footstep_snow_003.ogg) |
| `foot_concrete_1.ogg` | `foot_concrete_1` | `Audio/footstep_concrete_000.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/Audio/footstep_concrete_000.ogg) |
| `foot_concrete_2.ogg` | `foot_concrete_2` | `Audio/footstep_concrete_001.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/Audio/footstep_concrete_001.ogg) |
| `foot_concrete_3.ogg` | `foot_concrete_3` | `Audio/footstep_concrete_002.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/Audio/footstep_concrete_002.ogg) |
| `foot_concrete_4.ogg` | `foot_concrete_4` | `Audio/footstep_concrete_003.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/Audio/footstep_concrete_003.ogg) |
| `foot_wood_1.ogg` | `foot_wood_1` | `Audio/footstep_wood_000.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/Audio/footstep_wood_000.ogg) |
| `foot_wood_2.ogg` | `foot_wood_2` | `Audio/footstep_wood_001.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/Audio/footstep_wood_001.ogg) |
| `foot_wood_3.ogg` | `foot_wood_3` | `Audio/footstep_wood_002.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/Audio/footstep_wood_002.ogg) |
| `foot_wood_4.ogg` | `foot_wood_4` | `Audio/footstep_wood_003.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/Audio/footstep_wood_003.ogg) |
| `chop_metal.ogg` | `chop_metal` | `Audio/impactMetal_heavy_000.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/Audio/impactMetal_heavy_000.ogg) |
| `alt_foot_snow_5.ogg` | `alt_foot_snow_5 (alternate)` | `Audio/footstep_snow_004.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/Audio/footstep_snow_004.ogg) |
| `alt_chop_wood_2.ogg` | `alt_chop_wood_2 (alternate)` | `Audio/impactWood_heavy_000.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/kenney_impactsounds/Audio/impactWood_heavy_000.ogg) |

### 4. Essentials Series - NOX Sound (Nature folder) — NOX Sound

- License: CC0 1.0 (pack-level).
- Evidence: "All these sounds are under CC0 license. (text extracted from the bundled README PDF)" — [license / readme](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/Essentials_Series_NOX_SOUND/Essentials_Series_README.pdf)
- Files used: 4.

| Delivered file | Role | Original filename | Source URL |
|---|---|---|---|
| `amb_wind_loop.ogg` | `amb_wind_loop` | `Nature_Essentials_NOX_SOUND/Ambiance_Wind_Calm_Loop_Stereo.wav` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/Essentials_Series_NOX_SOUND/Nature_Essentials_NOX_SOUND/Ambiance_Wind_Calm_Loop_Stereo.wav) |
| `amb_fire_loop.ogg` | `amb_fire_loop` | `Nature_Essentials_NOX_SOUND/Ambiance_Firecamp_Small_Loop_Mono.wav` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/Essentials_Series_NOX_SOUND/Nature_Essentials_NOX_SOUND/Ambiance_Firecamp_Small_Loop_Mono.wav) |
| `fire_loop.ogg` | `fire_loop` | `Nature_Essentials_NOX_SOUND/Ambiance_Firecamp_Small_Loop_Mono.wav` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/Essentials_Series_NOX_SOUND/Nature_Essentials_NOX_SOUND/Ambiance_Firecamp_Small_Loop_Mono.wav) |
| `amb_rain_loop.ogg` | `amb_rain_loop (extra)` | `Nature_Essentials_NOX_SOUND/Ambiance_Rain_Calm_Loop_Stereo.wav` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/Essentials_Series_NOX_SOUND/Nature_Essentials_NOX_SOUND/Ambiance_Rain_Calm_Loop_Stereo.wav) |

### 5. bb - Fans and Drones (Jul 2021) — Benjamin Burnes (bb / Abstraction Music)

- License: CC0 1.0 (pack-level).
- Evidence: "These sounds are public domain (Creative Commons 0)." — [license / readme](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/bb%20-%20Fans%20and%20Drones%20%28Jul%202021%29/_README.txt)
- Files used: 1.

| Delivered file | Role | Original filename | Source URL |
|---|---|---|---|
| `amb_store_hum.ogg` | `amb_store_hum` | `Refridgerator.wav` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/bb%20-%20Fans%20and%20Drones%20%28Jul%202021%29/Refridgerator.wav) |

### 6. Micro Pack - Organic Wooshes — Benjamin Burnes (bb / Abstraction Music)

- License: CC0 1.0 (pack-level).
- Evidence: "These sounds are public domain (Creative Commons 0)." — [license / readme](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/Micro%20Pack%20-%20Organic%20Wooshes/_README.txt)
- Files used: 2.

| Delivered file | Role | Original filename | Source URL |
|---|---|---|---|
| `fire_ignite.ogg` | `fire_ignite` | `Swish 2.wav` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/Micro%20Pack%20-%20Organic%20Wooshes/Swish%202.wav) |
| `fire_out.ogg` | `fire_out` | `Gentle Swish.wav` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/Micro%20Pack%20-%20Organic%20Wooshes/Gentle%20Swish.wav) |

### 7. Free Sound Assets — Not stated in the mirror (pack: Free Sound Assets)

- License: CC0 1.0 (pack-level).
- Evidence: "Bundled license.txt is the CC0 1.0 Universal legal code." — [license / readme](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/Free%20Sound%20Assets/license.txt)
- Files used: 1.

| Delivered file | Role | Original filename | Source URL |
|---|---|---|---|
| `alt_fire_ignite_lighter.ogg` | `alt_fire_ignite_lighter (alternate)` | `tools/lighter.wav` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/Free%20Sound%20Assets/tools/lighter.wav) |

### 8. 30 cc0 sfx loops — Not stated in the mirror (pack: 30 cc0 sfx loops)

- License: CC0 1.0 (repository-level).
- Evidence: "Pack name asserts CC0; mirror README: 'All audio files are CC0 licensed.' No per-pack license file exists in the mirror." — [license / readme](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/README.md)
- Files used: 1.

| Delivered file | Role | Original filename | Source URL |
|---|---|---|---|
| `cook.ogg` | `cook` | `water_boiling.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/30-cc0-sfx-loops/water_boiling.ogg) |

### 9. 80 CC0 Creature SFX — Not stated in the mirror (pack: 80 CC0 Creature SFX)

- License: CC0 1.0 (repository-level).
- Evidence: "Pack name asserts CC0; mirror README: 'All audio files are CC0 licensed.' No per-pack license file exists in the mirror." — [license / readme](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/README.md)
- Files used: 2.

| Delivered file | Role | Original filename | Source URL |
|---|---|---|---|
| `dog_bark.ogg` | `dog_bark` | `barking_01.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/80-CC0-creature-SFX/barking_01.ogg) |
| `alt_dog_bark_2.ogg` | `alt_dog_bark_2 (alternate)` | `barking_02.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/80-CC0-creature-SFX/barking_02.ogg) |

### 10. 80 CC0 RPG SFX — Not stated in the mirror (pack: 80 CC0 RPG SFX)

- License: CC0 1.0 (repository-level).
- Evidence: "Pack name asserts CC0; mirror README: 'All audio files are CC0 licensed.' No per-pack license file exists in the mirror." — [license / readme](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/README.md)
- Files used: 2.

| Delivered file | Role | Original filename | Source URL |
|---|---|---|---|
| `door_locked.ogg` | `door_locked` | `lock_02.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/80-CC0-RPG-SFX/lock_02.ogg) |
| `alt_door_locked_2.ogg` | `alt_door_locked_2 (alternate)` | `lock_03.ogg` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/80-CC0-RPG-SFX/lock_03.ogg) |

### 11. beast or animal — Not stated in the mirror

- License: CC0 1.0 (repository-level).
- Evidence: "Mirror README: 'All audio files are CC0 licensed.' No per-pack license file exists in the mirror. Weakest provenance of this set: repository-level CC0 statement only." — [license / readme](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/README.md)
- Files used: 2.

| Delivered file | Role | Original filename | Source URL |
|---|---|---|---|
| `dog_growl.ogg` | `dog_growl` | `Growl 1.wav` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/beast_or_animal/Growl%201.wav) |
| `alt_dog_growl_2.ogg` | `alt_dog_growl_2 (alternate)` | `Growl 2.wav` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/beast_or_animal/Growl%202.wav) |

### 12. Retro Sounds 32-Bit - Update 1 — Not stated in the mirror

- License: CC0 1.0 (repository-level).
- Evidence: "Mirror README: 'All audio files are CC0 licensed.' No per-pack license file exists in the mirror." — [license / readme](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/README.md)
- Files used: 1.

| Delivered file | Role | Original filename | Source URL |
|---|---|---|---|
| `radio_static.ogg` | `radio_static` | `static1.wav` | [raw GitHub](https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds/Retro%20Sounds%2032-Bit%20-%20Update%201/static1.wav) |

Additional note on the NOX Sound table: `music_night.ogg` also uses `Ambiance_Wind_Calm_Loop_Stereo.wav` as its wind layer (see §2.1) and is therefore partly derived from this pack, even though the file itself is an original synthesis not listed in that table.

## 4. Verification and reproduction

`Tools/AudioIso/verification.json` (regenerated with the assets) records:

- 53 audio files present: 45 required roles, 1 extra, 7 alternates; 7 files flagged `loop=true`;
- all 53 have valid `OggS` magic bytes (no HTML error pages), decode cleanly with ffmpeg, are Ogg Vorbis, and are inside the size limits (effects < 2 MB, ambience/music < 15 MB);
- manifest coverage is exact (no missing or unexpected audio files), durations match, SHA-256 matches, copied entries are byte-identical to their sources, and the top-level `loopFiles` map agrees with every entry's `loop` flag;
- 8 warnings, all of the form "repository-level CC0 statement only (no per-pack license file)".

Quick checks:

```powershell
python Tools/AudioIso/curate_audio.py --check-only
python Tools/AudioIso/curate_audio.py                    # full rebuild from the network
python Tools/AudioIso/curate_audio.py --cache-dir Tools/AudioIso/_cache
```

Reproduction notes: `curate_audio.py` downloads only the files listed in its spec table (never whole packs or zips), validates their magic bytes before use, and leaves no download cache behind by default. Byte hashes in the manifest refer to that run; ffmpeg's Ogg muxer may vary container bytes (serial numbers) between runs, so a rebuilt file can have a different SHA-256 with the same audible content — the script rewrites the manifest to match. Requires Python 3.10+, numpy, ffmpeg, ffprobe.

## 5. QA status, limitations, and notes

- **Auditioning:** all files were verified technically and by inspecting duration, channel layout, loudness, envelopes and loop seams. They were **not** listened to in a game session. Role choices are based on pack semantics and filenames; taste QA in-engine is still needed, especially for the music placeholder, `fire_ignite.ogg` / `fire_out.ogg` (swish aliases) and `cook.ogg` (boiling excerpt).
- **Repository-level files:** the eight files listed in §1 have no per-pack CC0 file in the mirror. They are recorded with explicit warnings in the manifest and verification report. They were included because the requested roles (dog bark, door lock, radio static, cooking cue) have no better candidate inside the allowed source and the repository-wide license explicitly covers all audio. If strict pack-level proof is required, remove or replace them.
- **Unknown authors:** six packs do not state an author in the mirror (80 CC0 Creature SFX, 80 CC0 RPG SFX, beast or animal, Retro Sounds 32-Bit - Update 1, 30 cc0 sfx loops, Free Sound Assets). They are credited by pack name; no credit is fabricated.
- **Music:** `music_night.ogg` is a designed placeholder, not a licensed song. The music collections in the mirror were deliberately skipped for lack of per-pack license files.
- **No dedicated fire recordings:** the allowed mirror has fire *loops* and generic swishes but no distinct ignite/extinguish one-shot; `fire_ignite` and `fire_out` are therefore short CC0 swishes, with a real lighter flick provided as `alt_fire_ignite_lighter.ogg`.
- **Scope compliance:** no C# was edited, no existing `Assets/Resources` audio or icons were touched, no packs/zips were left in `Assets/`, and all scratch downloads were removed from `Tools/AudioIso/` after curation.

