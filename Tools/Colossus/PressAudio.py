"""Original CyberVeil mechanical heart and lung press. Run with Python 3 and NumPy."""
from pathlib import Path
import wave

import numpy as np

OUT = Path(__file__).resolve().parents[2] / "Assets/Colossus/Resources/Sound"
RATE = 44100
IMPACT = round(.95 * RATE)
TAU = 2 * np.pi


def time(seconds):
    return np.arange(round(seconds * RATE)) / RATE


def envelope(t, attack, decay):
    return -np.expm1(-t / attack) * np.exp(-t / decay)


def air(t, low, high, seed):
    # Soft band edges keep the valve and piston noise away from the sub bass.
    f = np.fft.rfftfreq(len(t), 1 / RATE)
    band = (1 - np.exp(-(f / low)**4)) * np.exp(-(f / high)**2)
    spectrum = np.fft.rfft(np.random.default_rng(seed).standard_normal(len(t)))
    noise = np.fft.irfft(spectrum * band, n=len(t))
    return noise / np.std(noise)


def drop(t, high, low, fall):
    return np.sin(TAU * (low * t + (high - low) * fall * -np.expm1(-t / fall)))


def chamber(x, size):
    # Soften distant reflections and retain a clean, dry onset.
    reflected = np.convolve(x, np.hanning(17) / 8, "same")
    y = x.copy()
    for delay, gain in ((.043, .18), (.079, -.14), (.138, .10), (.227, .08), (.351, -.05)):
        n = round(delay * size * RATE)
        y[n:] += gain * reflected[:-n]
    return y


def press():
    t = time(1.95)
    x = np.zeros_like(t)
    # Catch clicks shut. The compressor winds up and cuts out before contact.
    a = t[:IMPACT]
    pressure = (.45 + a) * (1 - np.exp(-a / .065)) * np.clip((.9 - a) / .115, 0, 1)
    cycles = 83 * a + 8 * a**2 + 4 * a**4
    motor = np.sin(TAU * cycles) + .47 * np.sin(TAU * 5.07 * cycles)
    intake = .145 * air(a, 870, 3920, 38) + .082 * air(a, 265, 815, 29)
    x[:IMPACT] = pressure * (.144 * motor + intake * (1 + .15 * np.sin(TAU * 13 * a)))
    x += .105 * air(t, 1285, 4900, 85) * envelope(t, .015, .118)
    x += (.45 * np.sin(TAU * 632 * t) + .26 * air(t, 350, 5350, 41)) * envelope(t, .001, .044)

    # Build the entire impact from local sample zero so no attack precedes 950 ms.
    b = time(1)
    hit = 1.55 * drop(b, 238, 52, .015) * envelope(b, .0006, .145)
    hit += .51 * air(b, 180, 6250, 52) * envelope(b, .00025, .023)
    for hz, gain, decay in ((108, .61, .187), (263, .56, .15), (413, .4, .097),
                            (831, .31, .126), (1497, .19, .079), (2232, .13, .084)):
        hit += gain * np.sin(TAU * hz * b) * envelope(b, .0008, decay)
    for delay, gain in ((.029, .56), (.073, .31), (.126, .18)):
        r = np.maximum(0, b - delay)
        hit += gain * drop(r, 1035, 177, .004) * envelope(r, .0003, .029)
    hit += .43 * air(b, 475, 3570, 86) * envelope(np.maximum(0, b - .051), .03, .199)
    x[IMPACT:] += hit
    return chamber(x, .62)


def heartbeat():
    # Two diaphragms flex in succession. The short second stroke is lighter.
    t = time(.79)
    x = np.zeros_like(t)
    for start, gain, low in ((0, 1, 49), (.235, .61, 66)):
        u = np.maximum(0, t-start)
        thump = drop(u, 108, low, .029) + .32 * drop(u, 189, 2*low, .021)
        tissue = .24 * air(u, 90, 385, 76)
        x += gain * (thump + tissue) * envelope(u, .011, .074)
        x += gain * .12 * air(u, 225, 1120, 74) * envelope(u, .002, .019)
    return chamber(x, .67)


def write(name, x):
    x -= x.mean()
    x[:12] *= np.linspace(0, 1, 12)
    n = round(.18 * RATE)
    x[-n:] *= np.cos(np.linspace(0, np.pi / 2, n))**2
    peak = 32767 * 10**(-1.5 / 20)
    pcm = np.rint(x * peak / np.max(np.abs(x))).astype("<i2")
    with wave.open(str(OUT / (name + ".wav")), "wb") as wav:
        wav.setparams((1, 2, RATE, len(pcm), "NONE", "not compressed"))
        wav.writeframes(pcm.tobytes())


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    write("press", press())
    write("heartbeat", heartbeat())
