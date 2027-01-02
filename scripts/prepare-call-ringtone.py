#!/usr/bin/env python3
"""Build the loopable call-ringback assets from assets/sounds/zoomer.ogg.

The source clip is repeated while the caller waits for an answer. A cosine fade-in at the start and
a cosine fade-out at the end remove the abrupt boundary between repetitions.
"""

from __future__ import annotations

import argparse
from pathlib import Path

import numpy as np
import soundfile as sf


def cosine_fade(samples: int, fade_in: bool) -> np.ndarray:
    if samples <= 0:
        return np.ones(0, dtype=np.float64)
    phase = np.linspace(0.0, np.pi, samples, endpoint=False)
    curve = 0.5 - 0.5 * np.cos(phase)
    return curve if fade_in else curve[::-1]


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--source", default="assets/sounds/zoomer.ogg")
    parser.add_argument("--output-dir", default="src/TorgLink.Maui/Resources/Raw")
    parser.add_argument("--fade-in-ms", type=int, default=300)
    parser.add_argument("--fade-out-ms", type=int, default=500)
    args = parser.parse_args()

    root = Path(__file__).resolve().parents[1]
    source = (root / args.source).resolve()
    output_dir = (root / args.output_dir).resolve()
    output_dir.mkdir(parents=True, exist_ok=True)

    audio, sample_rate = sf.read(source, always_2d=True)
    audio = np.asarray(audio, dtype=np.float64)
    if audio.ndim != 2 or audio.shape[0] == 0:
        raise SystemExit(f"Unsupported or empty audio: {source}")

    fade_in = min(int(sample_rate * args.fade_in_ms / 1000), len(audio))
    fade_out = min(int(sample_rate * args.fade_out_ms / 1000), len(audio))
    if fade_in > 0:
        audio[:fade_in] *= cosine_fade(fade_in, fade_in=True)[:, None]
    if fade_out > 0:
        audio[-fade_out:] *= cosine_fade(fade_out, fade_in=False)[:, None]

    wav_path = output_dir / "zoomer_loop.wav"
    ogg_path = output_dir / "zoomer_loop.ogg"
    sf.write(wav_path, audio, sample_rate, format="WAV", subtype="PCM_16")
    sf.write(ogg_path, audio, sample_rate, format="OGG", subtype="VORBIS")
    print(
        f"Wrote {wav_path} ({wav_path.stat().st_size} bytes) and "
        f"{ogg_path} ({ogg_path.stat().st_size} bytes); "
        f"duration={len(audio) / sample_rate:.3f}s, sample_rate={sample_rate}, "
        f"channels={audio.shape[1]}, fade_in={args.fade_in_ms}ms, fade_out={args.fade_out_ms}ms"
    )


if __name__ == "__main__":
    main()
