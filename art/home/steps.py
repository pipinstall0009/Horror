"""Render a soft shoe impact and a muted wooden floor resonance."""

import struct
import wave
from math import exp, pi, sin
from pathlib import Path
from random import Random

target = Path(__file__).resolve().parents[2] / "assets/audio/sfx/footstep.wav"
random = Random(32)
rate = 44100
slow = fast = 0.0
samples = []
for index in range(int(0.38 * rate)):
    t = index / rate
    noise = random.uniform(-1, 1)
    slow += 0.046 * (noise - slow)
    fast += 0.36 * (noise - fast)
    value = 0
    for delay, weight in [(0, 1), (0.064, 0.49), (0.094, 0.15)]:
        u = t - delay
        if u < 0:
            continue
        contact = (1 - exp(-450 * u)) * weight
        value += contact * (
            (slow + 0.23 * fast) * exp(-33 * u)
            + 0.22 * sin(2 * pi * 89 * u) * exp(-24 * u)
            + 0.09 * sin(2 * pi * 164 * u) * exp(-35 * u)
            + 0.04 * sin(2 * pi * 261 * u) * exp(-25 * u)
        )
    samples.append(value)
scale = 25300 / max(abs(v) for v in samples)
with wave.open(str(target), "wb") as audio:
    audio.setparams((1, 2, rate, 0, "NONE", ""))
    audio.writeframes(b"".join(struct.pack("<h", round(v * scale)) for v in samples))
