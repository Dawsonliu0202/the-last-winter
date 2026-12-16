#!/usr/bin/env python3
"""Curate the CC0 audio set for The Last Winter (2D isometric vertical slice).

What this script does
---------------------
1. Downloads only the source files that are actually used from the CC0 Sounds Web
   mirror (https://github.com/rowink/CC0-Sounds-Web, public/sounds/...), or reuses
   a local download cache.
2. Produces the role-named files in Assets/_Project/Audio/Iso/:
   - byte-for-byte copies of original Ogg files when no processing is needed;
   - trimmed / peak-normalised / cross-faded Ogg Vorbis encodes for WAV sources;
   - the original placeholder music loop (music_night.ogg), synthesised offline
     from a CC0 NOX Sound wind recording plus numpy-generated low pad and bells.
3. Writes Assets/_Project/Audio/Iso/manifest.json.
4. Verifies every output (magic bytes, ffprobe, size limits, hashes, manifest
   coverage, required roles) and writes Tools/AudioIso/verification.json.

It does NOT touch C#, existing Resources audio/icons, or any other asset folder.

Usage
-----
    python Tools/AudioIso/curate_audio.py
    python Tools/AudioIso/curate_audio.py --cache-dir Tools/AudioIso/_cache
    python Tools/AudioIso/curate_audio.py --check-only

Requirements: Python 3.10+, numpy, ffmpeg and ffprobe on PATH.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
import re
import shutil
import subprocess
import sys
import tempfile
import urllib.parse
import urllib.request
import wave
from datetime import datetime, timezone
from pathlib import Path
from typing import Any

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
OUT_DIR = ROOT / "Assets" / "_Project" / "Audio" / "Iso"
REPORT_PATH = ROOT / "Tools" / "AudioIso" / "verification.json"

RAW_BASE = "https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/public/sounds"
REPO_URL = "https://github.com/rowink/CC0-Sounds-Web"
REPO_README_RAW = "https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/README.md"
REPO_README_HTML = "https://github.com/rowink/CC0-Sounds-Web/blob/main/README.md"
REPO_LICENSE_RAW = "https://raw.githubusercontent.com/rowink/CC0-Sounds-Web/main/LICENSE.txt"
CC0_URL = "https://creativecommons.org/publicdomain/zero/1.0/"
USER_AGENT = "TheLastWinter-audio-curator/1.0 (+local build script)"

EFFECT_LIMIT = 2 * 1024 * 1024
AMBIENCE_LIMIT = 15 * 1024 * 1024


# --------------------------------------------------------------------------- #
# Source pack metadata (one entry per pack that contributes files)
# --------------------------------------------------------------------------- #
def raw_pack_url(pack: str, rel_path: str) -> str:
    """Return a raw.githubusercontent.com URL for a file inside a pack folder."""
    return f"{RAW_BASE}/{urllib.parse.quote(pack)}/{urllib.parse.quote(rel_path, safe='/')}"


PACKS: dict[str, dict[str, Any]] = {
    "kenney_rpgaudio": {
        "name": "Kenney RPG Audio",
        "author": "Kenney (Kenney Vleugels, kenney.nl)",
        "evidence": "pack-level",
        "evidence_url": raw_pack_url("kenney_rpgaudio", "License.txt"),
        "evidence_quote": "License (Creative Commons Zero, CC0) ... Credit (Kenney or www.kenney.nl) would be nice but is not mandatory.",
    },
    "kenney_interfacesounds": {
        "name": "Kenney Interface Sounds",
        "author": "Kenney (Kenney Vleugels, kenney.nl)",
        "evidence": "pack-level",
        "evidence_url": raw_pack_url("kenney_interfacesounds", "License.txt"),
        "evidence_quote": "License: (Creative Commons Zero, CC0) ... Support us by crediting Kenney or www.kenney.nl (this is not mandatory).",
    },
    "kenney_impactsounds": {
        "name": "Kenney Impact Sounds",
        "author": "Kenney (Kenney Vleugels, kenney.nl)",
        "evidence": "pack-level",
        "evidence_url": raw_pack_url("kenney_impactsounds", "License.txt"),
        "evidence_quote": "License: (Creative Commons Zero, CC0) ... Support us by crediting Kenney or www.kenney.nl (this is not mandatory).",
    },
    "Essentials_Series_NOX_SOUND": {
        "name": "Essentials Series - NOX Sound (Nature folder)",
        "author": "NOX Sound",
        "evidence": "pack-level",
        "evidence_url": raw_pack_url("Essentials_Series_NOX_SOUND", "Essentials_Series_README.pdf"),
        "evidence_quote": "All these sounds are under CC0 license. (text extracted from the bundled README PDF)",
    },
    "bb - Fans and Drones (Jul 2021)": {
        "name": "bb - Fans and Drones (Jul 2021)",
        "author": "Benjamin Burnes (bb / Abstraction Music)",
        "evidence": "pack-level",
        "evidence_url": raw_pack_url("bb - Fans and Drones (Jul 2021)", "_README.txt"),
        "evidence_quote": "These sounds are public domain (Creative Commons 0).",
    },
    "80-CC0-creature-SFX": {
        "name": "80 CC0 Creature SFX",
        "author": "Not stated in the mirror (pack: 80 CC0 Creature SFX)",
        "evidence": "repository-level",
        "evidence_url": REPO_README_RAW,
        "evidence_quote": "Pack name asserts CC0; mirror README: 'All audio files are CC0 licensed.' No per-pack license file exists in the mirror.",
    },
    "80-CC0-RPG-SFX": {
        "name": "80 CC0 RPG SFX",
        "author": "Not stated in the mirror (pack: 80 CC0 RPG SFX)",
        "evidence": "repository-level",
        "evidence_url": REPO_README_RAW,
        "evidence_quote": "Pack name asserts CC0; mirror README: 'All audio files are CC0 licensed.' No per-pack license file exists in the mirror.",
    },
    "beast_or_animal": {
        "name": "beast or animal",
        "author": "Not stated in the mirror",
        "evidence": "repository-level",
        "evidence_url": REPO_README_RAW,
        "evidence_quote": "Mirror README: 'All audio files are CC0 licensed.' No per-pack license file exists in the mirror. Weakest provenance of this set: repository-level CC0 statement only.",
    },
    "Retro Sounds 32-Bit - Update 1": {
        "name": "Retro Sounds 32-Bit - Update 1",
        "author": "Not stated in the mirror",
        "evidence": "repository-level",
        "evidence_url": REPO_README_RAW,
        "evidence_quote": "Mirror README: 'All audio files are CC0 licensed.' No per-pack license file exists in the mirror.",
    },
    "Micro Pack - Organic Wooshes": {
        "name": "Micro Pack - Organic Wooshes",
        "author": "Benjamin Burnes (bb / Abstraction Music)",
        "evidence": "pack-level",
        "evidence_url": raw_pack_url("Micro Pack - Organic Wooshes", "_README.txt"),
        "evidence_quote": "These sounds are public domain (Creative Commons 0).",
    },
    "Free Sound Assets": {
        "name": "Free Sound Assets",
        "author": "Not stated in the mirror (pack: Free Sound Assets)",
        "evidence": "pack-level",
        "evidence_url": raw_pack_url("Free Sound Assets", "license.txt"),
        "evidence_quote": "Bundled license.txt is the CC0 1.0 Universal legal code.",
    },
    "30-cc0-sfx-loops": {
        "name": "30 cc0 sfx loops",
        "author": "Not stated in the mirror (pack: 30 cc0 sfx loops)",
        "evidence": "repository-level",
        "evidence_url": REPO_README_RAW,
        "evidence_quote": "Pack name asserts CC0; mirror README: 'All audio files are CC0 licensed.' No per-pack license file exists in the mirror.",
    },
}


# --------------------------------------------------------------------------- #
# Role specification
# --------------------------------------------------------------------------- #
REQUIRED_ROLES = (
    ["amb_wind_loop", "amb_fire_loop", "amb_store_hum", "music_night", "fire_loop"]
    + [f"foot_snow_{i}" for i in range(1, 5)]
    + [f"foot_concrete_{i}" for i in range(1, 5)]
    + [f"foot_wood_{i}" for i in range(1, 5)]
    + ["door_open", "door_close", "door_creak", "door_locked"]
    + [f"search_cloth_{i}" for i in range(1, 4)]
    + ["item_take", "item_drop", "metal_latch", "paper_rustle"]
    + ["chop_wood", "chop_metal"]
    + ["fire_ignite", "fire_out", "cook", "cloth"]
    + ["ui_click", "ui_hover", "ui_open", "ui_close", "ui_confirm", "ui_error", "ui_tab", "ui_page"]
    + ["dog_bark", "dog_growl", "radio_static"]
)


def _entry(
    role: str,
    pack: str,
    orig: str,
    *,
    file: str | None = None,
    group: str = "role",
    op: str = "copy",
    loop: bool = False,
    notes: str,
    **opts: Any,
) -> dict[str, Any]:
    return {
        "role": role,
        "file": file or f"{role}.ogg",
        "group": group,
        "pack": pack,
        "orig": orig,
        "op": op,
        "loop": bool(loop),
        "notes": notes,
        "opts": opts,
    }


def build_specs() -> list[dict[str, Any]]:
    specs: list[dict[str, Any]] = []

    # ---- ambience / music -------------------------------------------------
    specs += [
        _entry(
            "amb_wind_loop",
            "Essentials_Series_NOX_SOUND",
            "Nature_Essentials_NOX_SOUND/Ambiance_Wind_Calm_Loop_Stereo.wav",
            op="encode",
            loop=True,
            notes=(
                "Cold open-air wind bed. The 29.85 s source is the NOX Sound designed wind loop; "
                "full length kept so the original loop point is preserved. Stereo 48 kHz, "
                "Ogg Vorbis q5, peak-normalised to -6 dBFS (about +18 dB)."
            ),
            target_peak_db=-6.0,
            quality=5,
        ),
        _entry(
            "amb_fire_loop",
            "Essentials_Series_NOX_SOUND",
            "Nature_Essentials_NOX_SOUND/Ambiance_Firecamp_Small_Loop_Mono.wav",
            op="encode",
            loop=True,
            notes=(
                "Small fire / barrel crackle loop from NOX Sound (Firecamp Small). Full 9.72 s "
                "loop kept. Mono 48 kHz, Ogg Vorbis q5, peak-normalised to -4 dBFS."
            ),
            target_peak_db=-4.0,
            quality=5,
        ),
        _entry(
            "amb_store_hum",
            "bb - Fans and Drones (Jul 2021)",
            "Refridgerator.wav",
            op="encode",
            loop=True,
            notes=(
                "Low interior / refrigerator compressor hum. Real CC0 recording (not synthetic). "
                "First 26 s of the 65.44 s source are turned into a 24 s loop with a 2 s linear "
                "crossfade at the seam. Stereo 44.1 kHz, Ogg Vorbis q5, peak-normalised to -6 dBFS."
            ),
            loop_seconds=24.0,
            crossfade_seconds=2.0,
            crossfade_curve="linear",
            target_peak_db=-6.0,
            quality=5,
        ),
        _entry(
            "music_night",
            "Essentials_Series_NOX_SOUND",
            "Nature_Essentials_NOX_SOUND/Ambiance_Wind_Calm_Loop_Stereo.wav",
            op="synth_music",
            loop=True,
            notes=(
                "ORIGINAL PLACEHOLDER - OFFLINE SYNTHESIS (not a third-party music track). "
                "48 s stereo loop in D minor: numpy-generated Dm drone pad, Bb and C colour "
                "swells at about 18 s / 36 s, sparse glassy bell motif, and a low-passed CC0 "
                "NOX Sound wind bed. Loop seam closed with a 4 s equal-power crossfade; "
                "loudness-normalised to -20 LUFS. Human listening / taste QA is still recommended."
            ),
            target_lufs=-20.0,
            quality=6,
        ),
        _entry(
            "fire_loop",
            "Essentials_Series_NOX_SOUND",
            "Nature_Essentials_NOX_SOUND/Ambiance_Firecamp_Small_Loop_Mono.wav",
            op="encode",
            loop=True,
            notes=(
                "Alias of amb_fire_loop.ogg: same CC0 NOX Sound Firecamp Small loop and identical "
                "processing, provided because the follow-up request asked for a 'fire loop' filename. "
                "Mono 48 kHz, Ogg Vorbis q5, peak-normalised to -4 dBFS, 9.72 s."
            ),
            target_peak_db=-4.0,
            quality=5,
        ),
    ]

    # ---- footsteps (Kenney Impact Sounds, original Oggs copied as-is) -----
    for i, suffix in enumerate(("000", "001", "002", "003"), start=1):
        specs.append(
            _entry(
                f"foot_snow_{i}",
                "kenney_impactsounds",
                f"Audio/footstep_snow_{suffix}.ogg",
                notes=f"Snow footstep, Kenney Impact Sounds variant {suffix}. Original OGG copied byte-for-byte.",
            )
        )
    for i, suffix in enumerate(("000", "001", "002", "003"), start=1):
        specs.append(
            _entry(
                f"foot_concrete_{i}",
                "kenney_impactsounds",
                f"Audio/footstep_concrete_{suffix}.ogg",
                notes=f"Concrete / hard-ground footstep, Kenney Impact Sounds variant {suffix}. Original OGG copied byte-for-byte.",
            )
        )
    for i, suffix in enumerate(("000", "001", "002", "003"), start=1):
        specs.append(
            _entry(
                f"foot_wood_{i}",
                "kenney_impactsounds",
                f"Audio/footstep_wood_{suffix}.ogg",
                notes=f"Wooden-floor footstep, Kenney Impact Sounds variant {suffix}. Original OGG copied byte-for-byte.",
            )
        )

    # ---- doors -------------------------------------------------------------
    specs += [
        _entry(
            "door_open",
            "kenney_rpgaudio",
            "Audio/doorOpen_1.ogg",
            notes="Door opening, Kenney RPG Audio doorOpen_1. Original OGG copied byte-for-byte.",
        ),
        _entry(
            "door_close",
            "kenney_rpgaudio",
            "Audio/doorClose_1.ogg",
            notes="Door closing, Kenney RPG Audio doorClose_1. Original OGG copied byte-for-byte.",
        ),
        _entry(
            "door_creak",
            "kenney_rpgaudio",
            "Audio/creak1.ogg",
            notes="Door hinge creak, Kenney RPG Audio creak1. Original OGG copied byte-for-byte.",
        ),
        _entry(
            "door_locked",
            "80-CC0-RPG-SFX",
            "lock_02.ogg",
            notes=(
                "Lock / latch rattle for locked-door attempts, 80 CC0 RPG SFX lock_02. Original OGG "
                "copied byte-for-byte. No per-pack license file in the mirror; CC0 relies on the "
                "repository-wide README/LICENSE statement."
            ),
        ),
    ]

    # ---- search, items, latch, paper --------------------------------------
    for i in (1, 2, 3):
        specs.append(
            _entry(
                f"search_cloth_{i}",
                "kenney_rpgaudio",
                f"Audio/cloth{i}.ogg",
                notes=f"Clothing / fabric search rustle, Kenney RPG Audio cloth{i}. Original OGG copied byte-for-byte.",
            )
        )
    specs += [
        _entry(
            "item_take",
            "kenney_rpgaudio",
            "Audio/handleSmallLeather.ogg",
            notes="Small leather item handling used as the generic 'take / equip' sound, Kenney RPG Audio handleSmallLeather. Original OGG copied byte-for-byte.",
        ),
        _entry(
            "item_drop",
            "kenney_rpgaudio",
            "Audio/dropLeather.ogg",
            notes="Leather item drop used as the generic 'drop' sound, Kenney RPG Audio dropLeather. Original OGG copied byte-for-byte.",
        ),
        _entry(
            "metal_latch",
            "kenney_rpgaudio",
            "Audio/metalLatch.ogg",
            notes="Metal latch / clasp, Kenney RPG Audio metalLatch. Original OGG copied byte-for-byte.",
        ),
        _entry(
            "paper_rustle",
            "kenney_rpgaudio",
            "Audio/bookFlip2.ogg",
            notes="Short paper / page flip used for paper rustle, Kenney RPG Audio bookFlip2. Original OGG copied byte-for-byte.",
        ),
    ]

    # ---- chopping ----------------------------------------------------------
    specs += [
        _entry(
            "chop_wood",
            "kenney_rpgaudio",
            "Audio/chop.ogg",
            notes="Axe / chop hit for wood, Kenney RPG Audio chop. Original OGG copied byte-for-byte.",
        ),
        _entry(
            "chop_metal",
            "kenney_impactsounds",
            "Audio/impactMetal_heavy_000.ogg",
            notes="Heavy metal impact used for chopping / striking metal, Kenney Impact Sounds impactMetal_heavy_000. Original OGG copied byte-for-byte.",
        ),
    ]

    # ---- fire / cooking / fabric action cues (follow-up request) ------------
    specs += [
        _entry(
            "fire_ignite",
            "Micro Pack - Organic Wooshes",
            "Swish 2.wav",
            op="encode",
            notes=(
                "Short ignite whoosh for lighting the fire barrel. No dedicated 'fire ignition' "
                "recording exists in the allowed CC0 mirror, so this is the CC0 Organic Wooshes "
                "'Swish 2' (Benjamin Burnes) chosen as a short whoosh. Stereo 44.1 kHz, Ogg Vorbis q6, "
                "peak-normalised to -4 dBFS. One-shot cue. Alternate: alt_fire_ignite_lighter.ogg."
            ),
            target_peak_db=-4.0,
            quality=6,
        ),
        _entry(
            "fire_out",
            "Micro Pack - Organic Wooshes",
            "Gentle Swish.wav",
            op="encode",
            notes=(
                "Short extinguish whoosh for putting the fire out; CC0 Organic Wooshes 'Gentle Swish' "
                "(Benjamin Burnes), a soft air swish used as the extinguish cue. Stereo 44.1 kHz, "
                "Ogg Vorbis q6, peak-normalised to -4 dBFS. One-shot cue."
            ),
            target_peak_db=-4.0,
            quality=6,
        ),
        _entry(
            "cook",
            "30-cc0-sfx-loops",
            "water_boiling.ogg",
            op="encode",
            notes=(
                "Boiling / simmer cue for the completed 'cook' action. No sizzle recording exists in "
                "the allowed mirror; this is an excerpt of the CC0 'water_boiling' loop: first 2.5 s "
                "of the 4.49 s source with a 0.35 s fade-out, used as a one-shot cue. Stereo 48 kHz, "
                "Ogg Vorbis q6, peak-normalised to -3 dBFS. No per-pack license file in the mirror; "
                "CC0 relies on the repository README/LICENSE and the pack's '30-cc0' name."
            ),
            max_seconds=2.5,
            fade_out_seconds=0.35,
            target_peak_db=-3.0,
            quality=6,
        ),
        _entry(
            "cloth",
            "kenney_rpgaudio",
            "Audio/cloth4.ogg",
            notes=(
                "Short fabric / clothing rustle, Kenney RPG Audio cloth4 (fourth variant, complements "
                "search_cloth_1..3 which use cloth1..3). Original OGG copied byte-for-byte."
            ),
        ),
    ]

    # ---- UI ----------------------------------------------------------------
    specs += [
        _entry("ui_click", "kenney_interfacesounds", "Audio/click_001.ogg", notes="UI click, Kenney Interface Sounds click_001. Original OGG copied byte-for-byte."),
        _entry("ui_hover", "kenney_interfacesounds", "Audio/tick_001.ogg", notes="UI hover tick, Kenney Interface Sounds tick_001. Original OGG copied byte-for-byte."),
        _entry("ui_open", "kenney_interfacesounds", "Audio/open_001.ogg", notes="UI panel open, Kenney Interface Sounds open_001. Original OGG copied byte-for-byte."),
        _entry("ui_close", "kenney_interfacesounds", "Audio/close_001.ogg", notes="UI panel close, Kenney Interface Sounds close_001. Original OGG copied byte-for-byte."),
        _entry("ui_confirm", "kenney_interfacesounds", "Audio/confirmation_001.ogg", notes="UI confirm, Kenney Interface Sounds confirmation_001. Original OGG copied byte-for-byte."),
        _entry("ui_error", "kenney_interfacesounds", "Audio/error_001.ogg", notes="UI error / invalid action, Kenney Interface Sounds error_001. Original OGG copied byte-for-byte."),
        _entry("ui_tab", "kenney_interfacesounds", "Audio/switch_002.ogg", notes="UI tab / switch, Kenney Interface Sounds switch_002. Original OGG copied byte-for-byte."),
        _entry(
            "ui_page",
            "kenney_rpgaudio",
            "Audio/bookFlip1.ogg",
            notes="UI page turn, Kenney RPG Audio bookFlip1 (a long paper flip). Original OGG copied byte-for-byte.",
        ),
    ]

    # ---- dog and radio -----------------------------------------------------
    specs += [
        _entry(
            "dog_bark",
            "80-CC0-creature-SFX",
            "barking_01.ogg",
            notes=(
                "Dog bark, 80 CC0 Creature SFX barking_01. Original OGG copied byte-for-byte. "
                "No per-pack license file in the mirror; CC0 relies on the repository-wide "
                "README/LICENSE statement."
            ),
        ),
        _entry(
            "dog_growl",
            "beast_or_animal",
            "Growl 1.wav",
            op="encode",
            notes=(
                "Dog / beast growl, beast_or_animal Growl 1.wav. Leading and trailing silence / "
                "pre-roll trimmed (threshold -35 dBFS, 30 ms pad), mono 44.1 kHz, Ogg Vorbis q6, "
                "peak-normalised to -6 dBFS. Weakest license provenance in this set: no per-pack "
                "license file, repository-level CC0 statement only."
            ),
            trim_silence_db=-35.0,
            trim_pad_seconds=0.03,
            target_peak_db=-6.0,
            quality=6,
        ),
        _entry(
            "radio_static",
            "Retro Sounds 32-Bit - Update 1",
            "static1.wav",
            op="encode",
            loop=True,
            notes=(
                "Radio static loop. The 1.51 s static1.wav source is tiled twice and cross-faded "
                "into a 2.5 s loop (0.3 s equal-power crossfade). Mono 44.1 kHz, Ogg Vorbis q6, "
                "peak-normalised to -4 dBFS. No per-pack license file in the mirror; CC0 relies "
                "on the repository-wide README/LICENSE statement."
            ),
            tile=2,
            loop_seconds=2.5,
            crossfade_seconds=0.3,
            crossfade_curve="equal_power",
            target_peak_db=-4.0,
            quality=6,
        ),
    ]

    # ---- extras (beyond the requested role list) ---------------------------
    specs.append(
        _entry(
            "amb_rain_loop",
            "Essentials_Series_NOX_SOUND",
            "Nature_Essentials_NOX_SOUND/Ambiance_Rain_Calm_Loop_Stereo.wav",
            group="extra",
            op="encode",
            loop=True,
            notes=(
                "EXTRA beyond the explicitly requested role list: provided because shared task-3 "
                "asks for rain / ambient atmosphere. Calm rain loop from NOX Sound, full 30.0 s "
                "kept. Stereo 48 kHz, Ogg Vorbis q5, peak-normalised to -6 dBFS."
            ),
            target_peak_db=-6.0,
            quality=5,
        )
    )

    # ---- alternates --------------------------------------------------------
    specs += [
        _entry(
            "alt_foot_snow_5",
            "kenney_impactsounds",
            "Audio/footstep_snow_004.ogg",
            group="alternate",
            notes="Alternate snow footstep (5th Kenney variant), provided as an extra variation. Original OGG copied byte-for-byte.",
        ),
        _entry(
            "alt_door_creak_2",
            "kenney_rpgaudio",
            "Audio/creak2.ogg",
            group="alternate",
            notes="Alternate longer door creak, Kenney RPG Audio creak2. Original OGG copied byte-for-byte.",
        ),
        _entry(
            "alt_door_locked_2",
            "80-CC0-RPG-SFX",
            "lock_03.ogg",
            group="alternate",
            notes="Alternate lock rattle, 80 CC0 RPG SFX lock_03. Original OGG copied byte-for-byte. Repository-level CC0 evidence only.",
        ),
        _entry(
            "alt_dog_bark_2",
            "80-CC0-creature-SFX",
            "barking_02.ogg",
            group="alternate",
            notes="Alternate dog bark, 80 CC0 Creature SFX barking_02. Original OGG copied byte-for-byte. Repository-level CC0 evidence only.",
        ),
        _entry(
            "alt_dog_growl_2",
            "beast_or_animal",
            "Growl 2.wav",
            group="alternate",
            op="encode",
            notes="Alternate dog / beast growl, beast_or_animal Growl 2.wav. Same trim/normalise/q6 treatment as dog_growl. Repository-level CC0 evidence only.",
            trim_silence_db=-35.0,
            trim_pad_seconds=0.03,
            target_peak_db=-6.0,
            quality=6,
        ),
        _entry(
            "alt_chop_wood_2",
            "kenney_impactsounds",
            "Audio/impactWood_heavy_000.ogg",
            group="alternate",
            notes="Alternate wood chop / heavy wood impact, Kenney Impact Sounds impactWood_heavy_000. Original OGG copied byte-for-byte.",
        ),
        _entry(
            "alt_fire_ignite_lighter",
            "Free Sound Assets",
            "tools/lighter.wav",
            group="alternate",
            op="encode",
            notes=(
                "Alternate ignite cue: a real lighter flick from the CC0 Free Sound Assets pack. "
                "Mono 44.1 kHz, Ogg Vorbis q6, peak-normalised to -4 dBFS. Offered in case the "
                "swish-based fire_ignite.ogg is not to taste. The pack has an explicit CC0 "
                "license.txt; the author is not stated in the mirror."
            ),
            target_peak_db=-4.0,
            quality=6,
        ),
    ]

    return specs


# --------------------------------------------------------------------------- #
# Small helpers
# --------------------------------------------------------------------------- #
def run(cmd: list[str], **kwargs: Any) -> subprocess.CompletedProcess[str]:
    return subprocess.run(cmd, check=True, text=True, capture_output=True, **kwargs)


def sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with open(path, "rb") as fh:
        for chunk in iter(lambda: fh.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def magic_ok(path: Path) -> bool:
    """True when the file starts like audio, not HTML / an error page."""
    head = path.read_bytes()[:64]
    if not head:
        return False
    if head.lstrip()[:1] == b"<":
        return False
    suffix = path.suffix.lower()
    if suffix == ".ogg":
        return head.startswith(b"OggS")
    if suffix == ".wav":
        return head.startswith(b"RIFF")
    return False


def probe(path: Path) -> dict[str, Any]:
    """ffprobe a media file and return the facts we record."""
    r = run(
        [
            "ffprobe",
            "-v",
            "error",
            "-select_streams",
            "a:0",
            "-show_entries",
            "stream=codec_name,channels,sample_rate:format=duration,size,format_name",
            "-of",
            "json",
            str(path),
        ]
    )
    data = json.loads(r.stdout)
    streams = data.get("streams") or []
    if not streams:
        raise RuntimeError(f"No audio stream in {path}")
    st = streams[0]
    fmt = data["format"]
    return {
        "codec": st.get("codec_name"),
        "channels": int(st.get("channels", 0)),
        "sampleRate": int(st.get("sample_rate", 0)),
        "container": fmt.get("format_name"),
        "durationSec": round(float(fmt["duration"]), 3),
        "bytes": int(fmt["size"]),
    }


def decode_audio(path: Path, tmp: Path, target_sr: int | None = None) -> tuple[np.ndarray, int]:
    """Decode an audio file to float64 samples shaped (frames, channels)."""
    info = probe(path)
    raw = tmp / "decode.f32le"
    cmd = ["ffmpeg", "-v", "error", "-y", "-i", str(path), "-vn", "-f", "f32le", "-acodec", "pcm_f32le"]
    if target_sr is not None:
        cmd += ["-ar", str(target_sr)]
    cmd += [str(raw)]
    run(cmd)
    sr = target_sr or info["sampleRate"]
    x = np.fromfile(raw, dtype="<f4").astype(np.float64).reshape(-1, info["channels"])
    return x, sr


def write_wav(x: np.ndarray, sr: int, path: Path) -> None:
    """Write float samples as 16-bit PCM WAV (an intermediate for ffmpeg only)."""
    clipped = np.clip(x, -1.0, 1.0)
    pcm = np.round(clipped * 32767.0).astype("<i2")
    with wave.open(str(path), "wb") as w:
        w.setnchannels(int(x.shape[1]))
        w.setsampwidth(2)
        w.setframerate(int(sr))
        w.writeframes(pcm.tobytes())


def encode_ogg(x: np.ndarray, sr: int, out: Path, quality: int, tmp: Path) -> None:
    wav = tmp / "encode_input.wav"
    write_wav(x, sr, wav)
    run(
        [
            "ffmpeg",
            "-v",
            "error",
            "-y",
            "-i",
            str(wav),
            "-vn",
            "-c:a",
            "libvorbis",
            "-q:a",
            str(quality),
            "-map_metadata",
            "-1",
            str(out),
        ]
    )


def peak_normalise(x: np.ndarray, target_peak_db: float) -> np.ndarray:
    peak = float(np.max(np.abs(x)))
    if peak <= 0:
        raise RuntimeError("Refusing to normalise silent audio")
    return x * (10.0 ** (target_peak_db / 20.0) / peak)


def trim_silence(x: np.ndarray, sr: int, threshold_db: float, pad_seconds: float) -> np.ndarray:
    """Trim leading/trailing material below threshold_db, keeping a small pad."""
    threshold = 10.0 ** (threshold_db / 20.0)
    loud = np.flatnonzero(np.max(np.abs(x), axis=1) > threshold)
    if not len(loud):
        return x
    pad = int(round(pad_seconds * sr))
    start = max(0, int(loud[0]) - pad)
    end = min(len(x), int(loud[-1]) + 1 + pad)
    return x[start:end]


def crossfade_loop(
    x: np.ndarray, sr: int, loop_seconds: float, crossfade_seconds: float, curve: str = "linear"
) -> np.ndarray:
    """Make an x of length > L+X into a seamless loop of L seconds.

    The first X seconds of the output blend the source's head (fading in) with
    the source's audio just past the loop point (fading out), so wrapping from
    the end back to the start is continuous. "linear" is right for correlated
    material; "equal_power" (sin/cos) avoids a power dip for noise-like beds.
    """
    frames = int(round(loop_seconds * sr))
    xf = int(round(crossfade_seconds * sr))
    needed = frames + xf
    if len(x) < needed:
        raise RuntimeError(f"crossfade_loop needs {needed} frames, source has {len(x)}")
    y = x[:needed]
    u = (np.arange(xf) + 0.5) / xf
    if curve == "equal_power":
        fade_in, fade_out = np.sin(0.5 * np.pi * u), np.cos(0.5 * np.pi * u)
    elif curve == "linear":
        fade_in, fade_out = u, 1.0 - u
    else:
        raise ValueError(f"Unknown crossfade curve: {curve}")
    out = np.empty((frames, x.shape[1]), dtype=np.float64)
    out[:xf] = y[:xf] * fade_in[:, None] + y[frames:frames + xf] * fade_out[:, None]
    out[xf:frames] = y[xf:frames]
    return out


def measure_lufs(path: Path) -> float:
    """Measure integrated loudness in LUFS using ffmpeg's ebur128 filter."""
    r = subprocess.run(
        [
            "ffmpeg",
            "-hide_banner",
            "-nostats",
            "-i",
            str(path),
            "-filter_complex",
            "ebur128=peak=true",
            "-f",
            "null",
            "-",
        ],
        text=True,
        capture_output=True,
        check=False,
    )
    text = r.stderr
    matches = re.findall(r"Integrated loudness:\s*\n?\s*I:\s*(-?[\d.]+)\s*LUFS", text)
    if not matches:
        matches = re.findall(r"I:\s*(-?[\d.]+)\s*LUFS", text)
    if not matches:
        raise RuntimeError("Could not parse integrated loudness from ffmpeg ebur128 output")
    return float(matches[-1])


# --------------------------------------------------------------------------- #
# Offline-designed music placeholder
# --------------------------------------------------------------------------- #
def build_music(wind: np.ndarray, sr: int, target_lufs: float, tmp: Path) -> tuple[np.ndarray, dict[str, float]]:
    """Create the 48 s original placeholder loop from a CC0 wind bed + synthesis.

    Every tonal layer uses frequencies with an integer number of cycles over the
    48 s loop, so those layers are mathematically periodic. The wind bed is made
    cyclic with an equal-power crossfade and the bell motifs are written with
    wrap-around, so the final loop seam is continuous.
    """
    seconds = 48.0
    frames = int(round(seconds * sr))
    xfade = int(round(4.0 * sr))
    t = np.arange(frames, dtype=np.float64) / sr

    # --- Wind bed: tile, gentle band-limit, 4 s crossfade loop -------------
    reps = int(math.ceil((frames + xfade) / len(wind)))
    w = np.tile(wind, (reps, 1))[: frames + xfade]
    spectrum = np.fft.rfft(w, axis=0)
    freqs = np.fft.rfftfreq(len(w), 1.0 / sr)
    gate = np.ones_like(freqs)
    gate *= np.clip((freqs - 55.0) / 45.0, 0.0, 1.0)      # high-pass below ~100 Hz
    gate *= np.clip((2700.0 - freqs) / 1100.0, 0.0, 1.0)  # low-pass ~1.6-2.7 kHz
    w = np.fft.irfft(spectrum * gate[:, None], n=len(w), axis=0)
    w = crossfade_loop(w, sr, seconds, 4.0, "equal_power")
    w[:, 0] *= 0.85 + 0.15 * np.sin(2 * np.pi * (2 * t / seconds) + 0.7)
    w[:, 1] *= 0.85 + 0.15 * np.sin(2 * np.pi * (2 * t / seconds) + 1.9)
    w *= 0.040 / math.sqrt(float(np.mean(w ** 2)) + 1e-20)

    def bump(center: float, sigma: float) -> np.ndarray:
        """Smooth circular bump envelope (periodic over the 48 s loop)."""
        d = ((t - center + seconds / 2.0) % seconds) - seconds / 2.0
        return np.exp(-(d * d) / (2.0 * sigma * sigma))

    def tone(
        freq: float,
        amp: float,
        *,
        lfo_cycles: float = 0.0,
        phase: float = 0.0,
        spread: float = 0.0,
        side: int = 0,
        harmonics: tuple[tuple[float, float], ...] = ((1.0, 1.0), (2.0, 0.12), (3.0, 0.05)),
    ) -> np.ndarray:
        f_l = round(freq * (1.0 - spread) * seconds) / seconds
        f_r = round(freq * (1.0 + spread) * seconds) / seconds
        base = (f_l, f_r)[side]
        out = np.zeros_like(t)
        for harmonic, level in harmonics:
            out += level * np.sin(2 * np.pi * (round(base * harmonic * seconds) / seconds) * t + phase * harmonic)
        if lfo_cycles:
            out *= 0.65 + 0.35 * np.sin(2 * np.pi * lfo_cycles * t / seconds + phase)
        return amp * out

    # --- Pad: D minor drone with Bb (around 18 s) and C (around 36 s) swells
    pad = np.zeros((frames, 2), dtype=np.float64)
    main_voices = [
        (36.71, 0.100, 2, 0.0),
        (55.00, 0.085, 3, 1.1),
        (73.42, 0.170, 2, 2.0),
        (110.00, 0.110, 4, 0.6),
        (146.83, 0.090, 3, 1.5),
        (174.61, 0.055, 5, 2.6),
        (220.00, 0.045, 2, 0.2),
        (293.66, 0.022, 7, 1.8),
        (349.23, 0.012, 4, 0.9),
    ]
    for freq, amp, lfo_cycles, phase in main_voices:
        for side in (0, 1):
            pad[:, side] += tone(freq, amp, lfo_cycles=lfo_cycles, phase=phase, spread=0.0015, side=side)

    # A very quiet, high "cold air" shimmer.
    for freq, amp, lfo_cycles, phase in ((587.33, 0.006, 5, 0.3), (880.0, 0.004, 7, 1.4), (1174.66, 0.0025, 9, 2.4)):
        for side in (0, 1):
            pad[:, side] += tone(freq, amp, lfo_cycles=lfo_cycles, phase=phase, spread=0.002, side=side, harmonics=((1.0, 1.0), (2.0, 0.08)))

    swell_b = bump(18.0, 5.0)
    for freq, amp in ((116.54, 0.11), (174.61, 0.075), (233.08, 0.05), (293.66, 0.04)):
        for side in (0, 1):
            pad[:, side] += swell_b * tone(freq, amp, lfo_cycles=1, phase=0.4, spread=0.002, side=side)

    swell_c = bump(36.0, 6.0)
    for freq, amp in ((130.81, 0.10), (196.00, 0.07), (261.63, 0.05), (293.66, 0.035)):
        for side in (0, 1):
            pad[:, side] += swell_c * tone(freq, amp, lfo_cycles=2, phase=1.2, spread=0.002, side=side)

    pad *= 0.10 / math.sqrt(float(np.mean(pad ** 2)) + 1e-20)

    # --- Sparse glassy bell motif; notes wrap around the loop end ----------
    bells = np.zeros((frames, 2), dtype=np.float64)
    notes = [
        (2.5, 587.33, 0.100, -0.35),
        (6.5, 440.00, 0.085, 0.30),
        (10.5, 698.46, 0.095, -0.15),
        (14.5, 523.25, 0.080, 0.45),
        (18.8, 587.33, 0.100, -0.25),
        (22.8, 466.16, 0.085, 0.25),
        (26.5, 440.00, 0.080, -0.40),
        (30.5, 698.46, 0.095, 0.35),
        (34.5, 523.25, 0.080, -0.20),
        (38.5, 587.33, 0.100, 0.30),
        (42.0, 440.00, 0.085, -0.30),
        (45.5, 349.23, 0.090, 0.15),
    ]
    partials = ((1.0, 1.0, 3.2), (2.0, 0.18, 2.1), (3.01, 0.07, 1.4), (4.18, 0.03, 0.8))
    for start_s, freq, amp, pan in notes:
        dur = 7.0
        count = int(dur * sr)
        tau = np.arange(count) / sr
        env = (1.0 - np.exp(-tau / 0.012)) * np.exp(-tau / 2.4)
        snd = np.zeros(count)
        for mult, level, decay in partials:
            snd += level * np.sin(2 * np.pi * freq * mult * tau + 0.3 * mult) * np.exp(-tau * (1.0 / decay - 1.0 / 2.4))
        snd *= env * amp
        gl = math.cos((pan + 1.0) * math.pi / 4.0)
        gr = math.sin((pan + 1.0) * math.pi / 4.0)
        start = int(round(start_s * sr))
        for delay_s, gain, swap in ((0.0, 1.0, False), (0.47, 0.28, True), (0.93, 0.14, False), (1.61, 0.06, True)):
            idx = (start + int(delay_s * sr) + np.arange(count)) % frames
            gl2, gr2 = (gr, gl) if swap else (gl, gr)
            np.add.at(bells[:, 0], idx, gain * snd * gl2)
            np.add.at(bells[:, 1], idx, gain * snd * gr2)

    mix = pad + bells + w

    # --- Static loudness normalisation (-20 LUFS), guarded against clipping -
    pre = tmp / "music_pre.wav"
    write_wav(mix, sr, pre)
    lufs_pre = measure_lufs(pre)
    mix *= 10.0 ** ((target_lufs - lufs_pre) / 20.0)
    peak = float(np.max(np.abs(mix)))
    peak_limit = 10.0 ** (-1.0 / 20.0)
    if peak > peak_limit:
        mix *= peak_limit / peak
    post = tmp / "music_post.wav"
    write_wav(mix, sr, post)
    lufs_post = measure_lufs(post)
    stats = {
        "integratedLufs": round(lufs_post, 1),
        "peakDbfs": round(20.0 * math.log10(max(float(np.max(np.abs(mix))), 1e-12)), 2),
    }
    return mix, stats


# --------------------------------------------------------------------------- #
# Download / process
# --------------------------------------------------------------------------- #
def fetch_source(pack: str, orig: str, cache_dir: Path, allow_network: bool) -> Path:
    """Return a cached source file, downloading it (and validating its magic) if needed."""
    dest = cache_dir / pack / orig
    if dest.exists() and magic_ok(dest) and dest.stat().st_size > 256:
        return dest
    if dest.exists():
        dest.unlink()
    if not allow_network:
        raise FileNotFoundError(f"Missing cached source and network disabled: {dest}")
    url = raw_pack_url(pack, orig)
    dest.parent.mkdir(parents=True, exist_ok=True)
    last_error: Exception | None = None
    for attempt in range(1, 4):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
            with urllib.request.urlopen(req, timeout=120) as resp, open(dest, "wb") as out:
                shutil.copyfileobj(resp, out)
            if dest.stat().st_size > 256 and magic_ok(dest):
                return dest
            last_error = RuntimeError(f"Downloaded file is not valid Ogg/WAV (attempt {attempt}): {url}")
        except Exception as exc:  # network errors: report and retry
            last_error = exc
        if dest.exists():
            dest.unlink()
    raise RuntimeError(f"Could not download {url}: {last_error}")


def process_entry(entry: dict[str, Any], cache_dir: Path, out_dir: Path, tmp: Path, allow_network: bool) -> dict[str, Any]:
    """Create one output file and return the facts needed for the manifest."""
    role = entry["role"]
    out_path = out_dir / entry["file"]
    src = fetch_source(entry["pack"], entry["orig"], cache_dir, allow_network)
    src_sha = sha256_file(src)
    op = entry["op"]
    opts = entry["opts"]

    if op == "copy":
        if src.suffix.lower() != ".ogg" or out_path.suffix.lower() != ".ogg":
            raise RuntimeError(f"copy op expects .ogg -> .ogg: {entry}")
        shutil.copyfile(src, out_path)

    elif op == "encode":
        x, sr = decode_audio(src, tmp)
        if opts.get("trim_silence_db") is not None:
            x = trim_silence(x, sr, float(opts["trim_silence_db"]), float(opts.get("trim_pad_seconds", 0.03)))
        if opts.get("max_seconds") is not None:
            x = x[: int(round(float(opts["max_seconds"]) * sr))]
        if opts.get("tile"):
            x = np.tile(x, (int(opts["tile"]), 1))
        if opts.get("loop_seconds") is not None:
            x = crossfade_loop(
                x,
                sr,
                float(opts["loop_seconds"]),
                float(opts["crossfade_seconds"]),
                str(opts.get("crossfade_curve", "linear")),
            )
        if opts.get("fade_in_seconds"):
            n = max(1, int(round(float(opts["fade_in_seconds"]) * sr)))
            n = min(n, len(x))
            u = np.arange(n) / max(1, n - 1)
            x[:n] *= (0.5 - 0.5 * np.cos(np.pi * u))[:, None]
        if opts.get("fade_out_seconds"):
            n = max(1, int(round(float(opts["fade_out_seconds"]) * sr)))
            n = min(n, len(x))
            u = np.arange(n) / max(1, n - 1)
            x[-n:] *= (0.5 + 0.5 * np.cos(np.pi * u))[:, None]
        if opts.get("target_peak_db") is not None:
            x = peak_normalise(x, float(opts["target_peak_db"]))
        encode_ogg(x, sr, out_path, int(opts.get("quality", 5)), tmp)

    elif op == "synth_music":
        wind, sr = decode_audio(src, tmp, target_sr=48000)
        if wind.shape[1] != 2:
            raise RuntimeError("The music wind bed is expected to be stereo")
        x, stats = build_music(wind, sr, float(opts.get("target_lufs", -20.0)), tmp)
        encode_ogg(x, sr, out_path, int(opts.get("quality", 6)), tmp)
        entry["_music_stats"] = stats

    else:
        raise RuntimeError(f"Unknown op: {op}")

    if not out_path.exists() or not magic_ok(out_path):
        raise RuntimeError(f"Output is missing or not valid audio: {out_path}")
    info = probe(out_path)
    return {
        "srcSha": src_sha,
        "outSha": sha256_file(out_path),
        "info": info,
    }


def processing_summary(entry: dict[str, Any]) -> str:
    op, opts = entry["op"], entry["opts"]
    if op == "copy":
        return "Copied byte-for-byte (original Ogg Vorbis, no re-encode, no gain change)"
    if op == "synth_music":
        return (
            "Offline-synthesised (numpy) pad + bells; CC0 wind flattened/looped; "
            "loudness-normalised to -20 LUFS; encoded with ffmpeg libvorbis q6"
        )
    parts = ["Decoded with ffmpeg"]
    if opts.get("trim_silence_db") is not None:
        parts.append(f"leading/trailing silence trimmed at {opts['trim_silence_db']} dBFS")
    if opts.get("max_seconds") is not None:
        parts.append(f"truncated to {opts['max_seconds']} s")
    if opts.get("tile"):
        parts.append(f"source tiled x{opts['tile']}")
    if opts.get("loop_seconds") is not None:
        parts.append(
            f"{opts['loop_seconds']} s loop with {opts['crossfade_seconds']} s "
            f"{opts.get('crossfade_curve', 'linear')} crossfade"
        )
    if opts.get("fade_in_seconds"):
        parts.append(f"{opts['fade_in_seconds']} s fade-in")
    if opts.get("fade_out_seconds"):
        parts.append(f"{opts['fade_out_seconds']} s fade-out")
    if opts.get("target_peak_db") is not None:
        parts.append(f"peak-normalised to {opts['target_peak_db']} dBFS")
    parts.append(f"encoded to Ogg Vorbis q{opts.get('quality', 5)}")
    return "; ".join(parts)


# --------------------------------------------------------------------------- #
# Manifest + verification
# --------------------------------------------------------------------------- #
def role_manifest_entry(
    entry: dict[str, Any], facts: dict[str, Any]
) -> dict[str, Any]:
    pack = PACKS[entry["pack"]]
    info = facts["info"]
    entry["_info"] = info
    result: dict[str, Any] = {
        "file": entry["file"],
        "durationSec": info["durationSec"],
        "loop": entry["loop"],
        "license": "CC0-1.0",
        "synthetic": entry["op"] == "synth_music",
        "processing": processing_summary(entry),
        "notes": entry["notes"],
        "bytes": info["bytes"],
        "channels": info["channels"],
        "sampleRate": info["sampleRate"],
        "format": "Ogg Vorbis",
        "sha256": facts["outSha"],
        "sourceSha256": facts["srcSha"],
    }
    if entry["op"] == "synth_music":
        result.update(
            {
                "sourcePack": "Original offline synthesis (wind layer: Essentials_Series_NOX_SOUND)",
                "sourcePackName": "Original placeholder + NOX Sound wind",
                "originalFilename": "Ambiance_Wind_Calm_Loop_Stereo.wav (wind layer only; all tonal layers were generated offline)",
                "sourceUrl": raw_pack_url(entry["pack"], entry["orig"]),
                "author": "Original synthesis for The Last Winter; wind layer by NOX Sound",
                "license": "CC0-1.0 (original placeholder; includes CC0-1.0 NOX Sound wind)",
                "licenseEvidence": "Original work created for this project; wind layer is pack-level CC0",
                "licenseEvidenceUrl": pack["evidence_url"],
                "licenseEvidenceLevel": "original (wind layer: pack-level CC0)",
            }
        )
        result["originalPlaceholder"] = True
        stats = entry.get("_music_stats", {})
        if stats:
            result["integratedLufs"] = stats["integratedLufs"]
            result["peakDbfs"] = stats["peakDbfs"]
    else:
        result.update(
            {
                "sourcePack": entry["pack"],
                "sourcePackName": pack["name"],
                "originalFilename": entry["orig"],
                "sourceUrl": raw_pack_url(entry["pack"], entry["orig"]),
                "author": pack["author"],
                "licenseEvidence": pack["evidence"],
                "licenseEvidenceUrl": pack["evidence_url"],
                "licenseEvidenceLevel": (
                    "pack-level license/readme file" if pack["evidence"] == "pack-level" else "repository-level CC0 statement only"
                ),
            }
        )
    return result


def verify_deliverables(
    specs: list[dict[str, Any]], manifest: dict[str, Any], out_dir: Path, tools: dict[str, str]
) -> dict[str, Any]:
    warnings: list[str] = []
    audio_files = sorted(
        p.name for p in out_dir.iterdir() if p.is_file() and p.suffix.lower() in {".ogg", ".wav"}
    )
    manifest_files = sorted(entry["file"] for entry in specs)
    missing_files = sorted(set(manifest_files) - set(audio_files))
    unexpected_files = sorted(set(audio_files) - set(manifest_files))

    all_entries: list[tuple[str, dict[str, Any]]] = []
    for group in ("roles", "extras", "alternates"):
        for role, item in manifest.get(group, {}).items():
            all_entries.append((role, item))

    files_report: list[dict[str, Any]] = []
    bad_magic: list[str] = []
    missing: list[str] = []
    over_limit: list[str] = []
    hash_mismatch: list[str] = []
    duration_mismatch: list[str] = []
    decode_failures: list[str] = []
    for role, item in all_entries:
        path = out_dir / item["file"]
        if not path.exists():
            missing.append(item["file"])
            continue
        magic = magic_ok(path)
        if not magic:
            bad_magic.append(item["file"])
        decode = subprocess.run(
            ["ffmpeg", "-v", "error", "-i", str(path), "-f", "null", "-"],
            text=True,
            capture_output=True,
            check=False,
        )
        decode_ok = decode.returncode == 0 and not decode.stderr.strip()
        if not decode_ok:
            decode_failures.append(item["file"])
        info = probe(path)
        limit = AMBIENCE_LIMIT if (item["file"].startswith("amb_") or item["file"].startswith("music_")) else EFFECT_LIMIT
        if path.stat().st_size > limit:
            over_limit.append(f"{item['file']} ({path.stat().st_size} bytes)")
        digest = sha256_file(path)
        if digest != item.get("sha256"):
            hash_mismatch.append(item["file"])
        if abs(info["durationSec"] - float(item["durationSec"])) > 0.02:
            duration_mismatch.append(item["file"])
        files_report.append(
            {
                "file": item["file"],
                "role": role,
                "bytes": path.stat().st_size,
                "durationSec": info["durationSec"],
                "channels": info["channels"],
                "sampleRate": info["sampleRate"],
                "codec": info["codec"],
                "magicOk": magic,
                "decodeOk": decode_ok,
                "sha256": digest,
            }
        )

    roles_present = set(manifest.get("roles", {}).keys())
    missing_roles = [role for role in REQUIRED_ROLES if role not in roles_present]
    copied_not_identical = [
        item["file"]
        for _, item in all_entries
        if item.get("processing", "").startswith("Copied byte-for-byte")
        and item.get("sha256") != item.get("sourceSha256")
    ]
    loops_expected = {
        role: item["file"]
        for group in ("roles", "extras", "alternates")
        for role, item in manifest.get(group, {}).items()
        if item.get("loop")
    }
    loop_map = manifest.get("loopFiles", {})
    loops_ok = loops_expected == loop_map
    if not loops_ok:
        warnings.append("loopFiles mapping does not match the per-entry loop flags")
    if unexpected_files:
        warnings.append(f"Unexpected audio files in output folder: {unexpected_files}")
    for role, item in all_entries:
        if item.get("licenseEvidenceLevel", "").startswith("repository-level"):
            warnings.append(f"{role}: {item['licenseEvidenceLevel']} (no per-pack license file)")
    if missing_roles:
        warnings.append(f"Missing required roles: {missing_roles}")

    checks = {
        "allRequiredRolesPresent": not missing_roles,
        "manifestCoversAllFiles": not missing_files and not unexpected_files,
        "allFilesExist": not missing,
        "allMagicBytesValid": not bad_magic,
        "allDecodeCleanly": not decode_failures,
        "allWithinSizeLimits": not over_limit,
        "sha256MatchesManifest": not hash_mismatch,
        "copiedEntriesByteIdenticalToSource": not copied_not_identical,
        "durationsMatchManifest": not duration_mismatch,
        "loopFilesMappingConsistent": loops_ok,
        "noHtmlOrErrorPages": not bad_magic and not any(item.startswith("<") for item in missing),
    }
    passed = all(checks.values())
    return {
        "checkedAt": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "tooling": tools,
        "summary": {
            "totalAudioFiles": len(files_report),
            "requiredRoles": len(REQUIRED_ROLES),
            "rolesPresent": len(roles_present),
            "extras": len(manifest.get("extras", {})),
            "alternates": len(manifest.get("alternates", {})),
            "loops": len(loop_map),
            "totalBytes": sum(f["bytes"] for f in files_report),
            "passed": passed,
        },
        "checks": checks,
        "warnings": warnings,
        "files": sorted(files_report, key=lambda f: f["file"]),
    }


# --------------------------------------------------------------------------- #
# Main
# --------------------------------------------------------------------------- #
def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument(
        "--cache-dir",
        type=Path,
        default=None,
        help="Persistent folder for downloaded sources (default: fresh temp dir, removed on exit).",
    )
    parser.add_argument(
        "--check-only",
        action="store_true",
        help="Do not download/rebuild anything; verify the existing output against manifest.json.",
    )
    parser.add_argument(
        "--no-network",
        action="store_true",
        help="Fail instead of downloading a source missing from the cache.",
    )
    args = parser.parse_args()

    ffmpeg = shutil.which("ffmpeg")
    ffprobe = shutil.which("ffprobe")
    if not ffmpeg or not ffprobe:
        print("ERROR: ffmpeg and ffprobe must be on PATH.", file=sys.stderr)
        return 2
    ffmpeg_version = run([ffmpeg, "-version"]).stdout.splitlines()[0]
    tools = {
        "python": sys.version.split()[0],
        "numpy": np.__version__,
        "ffmpeg": ffmpeg_version,
        "ffprobe": run([ffprobe, "-version"]).stdout.splitlines()[0],
    }
    specs = build_specs()

    # Sanity-check the specification table before doing any I/O.
    role_names = [e["role"] for e in specs]
    if len(set(role_names)) != len(role_names):
        print("ERROR: duplicate role names in spec table.", file=sys.stderr)
        return 2
    if len(set(e["file"] for e in specs)) != len(specs):
        print("ERROR: duplicate output filenames in spec table.", file=sys.stderr)
        return 2
    missing_specs = [r for r in REQUIRED_ROLES if r not in role_names]
    if missing_specs:
        print(f"ERROR: spec table is missing required roles: {missing_specs}", file=sys.stderr)
        return 2

    OUT_DIR.mkdir(parents=True, exist_ok=True)
    if args.check_only:
        manifest_path = OUT_DIR / "manifest.json"
        if not manifest_path.exists():
            print("ERROR: --check-only needs an existing manifest.json.", file=sys.stderr)
            return 2
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        # Keep only specs for files that are in the manifest, then verify.
        known_files = {
            item["file"] for group in ("roles", "extras", "alternates") for item in manifest.get(group, {}).values()
        }
        specs = [e for e in specs if e["file"] in known_files]
        report = verify_deliverables(specs, manifest, OUT_DIR, tools)
        REPORT_PATH.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print(json.dumps(report["summary"], ensure_ascii=False, indent=2))
        return 0 if report["summary"]["passed"] else 1

    temp_root = Path(tempfile.mkdtemp(prefix="audio_iso_"))
    network = not args.no_network
    if args.cache_dir is not None:
        cache_dir = args.cache_dir.resolve()
        cache_dir.mkdir(parents=True, exist_ok=True)
    else:
        # Put the default cache inside the temp folder so it is removed on exit.
        cache_dir = temp_root / "cache"
        cache_dir.mkdir(parents=True, exist_ok=True)

    try:
        results: list[tuple[dict[str, Any], dict[str, Any]]] = []
        for index, entry in enumerate(specs, start=1):
            print(f"[{index:02d}/{len(specs)}] {entry['role']} <- {entry['pack']}/{entry['orig']}", flush=True)
            facts = process_entry(entry, cache_dir, OUT_DIR, temp_root, network)
            results.append((entry, facts))

        groups: dict[str, dict[str, Any]] = {"roles": {}, "extras": {}, "alternates": {}}
        for entry, facts in results:
            item = role_manifest_entry(entry, facts)
            group_key = {"role": "roles", "extra": "extras", "alternate": "alternates"}[entry["group"]]
            groups[group_key][entry["role"]] = item

        all_roles = {**groups["roles"], **groups["extras"], **groups["alternates"]}
        loop_files = {role: item["file"] for role, item in all_roles.items() if item["loop"]}
        processed_assets = [
            role
            for role, item in all_roles.items()
            if item["synthetic"] or not item["processing"].startswith("Copied byte-for-byte")
        ]
        synthetic_assets = {
            role: {
                "file": item["file"],
                "label": "original placeholder / offline-designed synth loop",
                "synthetic": True,
                "notes": item["notes"],
            }
            for role, item in all_roles.items()
            if item.get("synthetic")
        }
        used_packs: dict[str, dict[str, Any]] = {}
        for role, item in all_roles.items():
            pack_id = item["sourcePack"]
            if pack_id not in PACKS:
                continue
            meta = PACKS[pack_id]
            slot = used_packs.setdefault(
                pack_id,
                {
                    "name": meta["name"],
                    "author": meta["author"],
                    "license": "CC0-1.0",
                    "licenseEvidence": meta["evidence"],
                    "licenseEvidenceUrl": meta["evidence_url"],
                    "licenseEvidenceQuote": meta["evidence_quote"],
                    "filesUsed": [],
                },
            )
            slot["filesUsed"].append({"role": role, "originalFilename": item["originalFilename"]})

        manifest = {
            "schemaVersion": 1,
            "project": "The Last Winter - 2D isometric vertical slice (prototype refactor)",
            "generatedAt": datetime.now(timezone.utc).strftime("%Y-%m-%d"),
            "license": "CC0-1.0 (all third-party files; music_night.ogg is an original CC0-dedicated placeholder)",
            "licenseUrl": CC0_URL,
            "sourceRepository": REPO_URL,
            "sourceRepositoryLicense": "CC0-1.0",
            "sourceRepositoryEvidence": {
                "readme": REPO_README_HTML,
                "readmeQuote": "All audio files are CC0 licensed. The website code is CC0 licensed.",
                "licenseText": REPO_LICENSE_RAW,
            },
            "downloadBaseUrl": RAW_BASE,
            "conventions": {
                "files": "Ogg Vorbis (.ogg) in this folder; effect files are short one-shots unless loop=true.",
                "roleNaming": "role keys and filenames are the runtime-facing names; alternates use the alt_ prefix.",
                "loopFiles": "Mapping of every role whose AudioSource should use loop=true.",
                "processing": "Per-entry 'processing' describes exactly what was done to the original file.",
                "syntheticAssets": "Files authored offline for this project rather than taken from a sound pack.",
            },
            "roles": groups["roles"],
            "extras": groups["extras"],
            "alternates": groups["alternates"],
            "loopFiles": loop_files,
            "syntheticAssets": synthetic_assets,
            "processedAssets": sorted(processed_assets),
            "sourcePacks": used_packs,
            "missingRoles": [],
            "summary": {
                "requiredRoleCount": len(REQUIRED_ROLES),
                "roleCount": len(groups["roles"]),
                "extraCount": len(groups["extras"]),
                "alternateCount": len(groups["alternates"]),
                "fileCount": len(all_roles),
                "loopCount": len(loop_files),
                "totalBytes": sum(item["bytes"] for item in all_roles.values()),
            },
        }
        (OUT_DIR / "manifest.json").write_text(
            json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
        )

        report = verify_deliverables(specs, manifest, OUT_DIR, tools)
        REPORT_PATH.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print("\nVerification summary:")
        print(json.dumps(report["summary"], ensure_ascii=False, indent=2))
        if report["warnings"]:
            print("\nWarnings:")
            for warning in report["warnings"]:
                print(f"  - {warning}")
        return 0 if report["summary"]["passed"] else 1
    finally:
        if args.cache_dir is None:
            shutil.rmtree(temp_root, ignore_errors=True)


if __name__ == "__main__":
    raise SystemExit(main())
