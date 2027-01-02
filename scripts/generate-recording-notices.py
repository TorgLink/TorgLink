#!/usr/bin/env python3
"""Generate localized female-voice call-recording notices as Ogg Opus (12 kbit/s)."""

from __future__ import annotations

import subprocess
import sys
import tempfile
from pathlib import Path

import imageio_ffmpeg


VOICES = {
    # Svetlana intermittently returns no audio for longer phrases; Ava's multilingual voice is reliable.
    "ru": "en-US-AvaMultilingualNeural",
    "en": "en-US-AvaNeural",
    "de": "de-DE-TanjaNeural",
    "es": "es-ES-ElviraNeural",
    "fr": "fr-FR-YvetteNeural",
    "zh": "zh-CN-XiaoxiaoNeural",
}

TEXTS = {
    "started": {
        "ru": "Звонок записывается.",
        "en": "The call is being recorded.",
        "de": "Der Anruf wird aufgezeichnet.",
        "es": "La llamada se está grabando.",
        "fr": "L'appel est en cours d'enregistrement.",
        "zh": "通话正在录音。",
    },
    "stopped": {
        "ru": "Запись разговора остановлена.",
        "en": "Call recording has stopped.",
        "de": "Die Anrufaufzeichnung wurde beendet.",
        "es": "La grabación de la llamada se ha detenido.",
        "fr": "L'enregistrement de l'appel est terminé.",
        "zh": "通话录音已停止。",
    },
}


def run(args: list[str]) -> subprocess.CompletedProcess[str]:
    return subprocess.run(args, check=False, capture_output=True, text=True)


def synthesize(text: str, voice: str, output_mp3: Path) -> None:
    attempts = [
        ["-m", "edge_tts", "--voice", voice, "--text", text, "--write-media", str(output_mp3), "--no-progress"],
        ["-m", "edge_tts", "--voice", voice, "--text", text.rstrip(".!。"), "--write-media", str(output_mp3), "--no-progress"],
    ]
    last_error = ""
    for attempt in attempts:
        result = run([sys.executable, *attempt])
        if output_mp3.exists() and output_mp3.stat().st_size > 0:
            return
        last_error = (result.stderr or result.stdout).strip()
    raise RuntimeError(f"TTS failed for {voice}: {last_error}")


def encode_opus(source_mp3: Path, output_ogg: Path) -> None:
    ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
    result = run(
        [
            ffmpeg,
            "-y",
            "-hide_banner",
            "-loglevel",
            "error",
            "-i",
            str(source_mp3),
            "-c:a",
            "libopus",
            "-b:a",
            "12k",
            "-vbr",
            "on",
            "-application",
            "voip",
            "-ar",
            "48000",
            "-ac",
            "1",
            str(output_ogg),
        ]
    )
    if result.returncode != 0 or not output_ogg.exists() or output_ogg.stat().st_size == 0:
        raise RuntimeError(f"ffmpeg failed for {output_ogg}: {result.stderr.strip()}")


def main() -> None:
    root = Path(__file__).resolve().parents[1]
    output_dir = root / "src" / "TorgLink.Maui" / "Resources" / "Raw"
    output_dir.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="torglink-rec-notices-") as temp_dir:
        temp = Path(temp_dir)
        for kind, phrases in TEXTS.items():
            for lang, phrase in phrases.items():
                mp3 = temp / f"{kind}_{lang}.mp3"
                ogg = output_dir / f"recording_{kind}_{lang}.ogg"
                synthesize(phrase, VOICES[lang], mp3)
                encode_opus(mp3, ogg)
                print(f"{ogg.name}: {ogg.stat().st_size} bytes")


if __name__ == "__main__":
    main()
