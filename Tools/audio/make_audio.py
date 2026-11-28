"""Synthesises every Colorfall sound effect and music loop (original, made for this game).

Style: glass, porcelain and brass - bell partials, soft clicks, filtered water noise,
plucked celesta/harp voices over warm pads, all in a gentle reverb.
Run:  python Tools/audio/make_audio.py
"""
import os
import wave

import numpy as np

SR = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Colorfall", "Resources", "Audio")
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)


def t_axis(sec):
    return np.arange(int(SR * sec)) / SR


def env_exp(sec, decay, attack=0.002):
    t = t_axis(sec)
    a = np.clip(t / max(attack, 1e-5), 0, 1)
    return a * np.exp(-t / decay)


def sine(freq, sec, phase=0.0):
    t = t_axis(sec)
    if callable(freq):
        f = freq(t)
        return np.sin(2 * np.pi * np.cumsum(f) / SR + phase)
    return np.sin(2 * np.pi * freq * t + phase)


def noise(sec):
    return rng.standard_normal(int(SR * sec))


def onepole_lp(x, cutoff):
    a = np.exp(-2 * np.pi * cutoff / SR)
    y = np.empty_like(x)
    acc = 0.0
    for i in range(len(x)):
        acc = (1 - a) * x[i] + a * acc
        y[i] = acc
    return y


def bandpass(x, lo, hi):
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / SR)
    m = np.clip((f - lo * 0.7) / (lo * 0.3 + 1e-9), 0, 1) * np.clip((hi * 1.3 - f) / (hi * 0.3 + 1e-9), 0, 1)
    return np.fft.irfft(X * m, len(x))


def lowpass_fft(x, hi):
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / SR)
    m = 1 / (1 + (f / hi) ** 4)
    return np.fft.irfft(X * m, len(x))


def bell(freq, sec=1.2, decay=0.5, partials=((1, 1.0), (2.76, 0.45), (5.40, 0.25), (8.93, 0.12)), bright=1.0):
    out = np.zeros(int(SR * sec))
    for ratio, amp in partials:
        d = decay / (1 + (ratio - 1) * 0.6 / bright)
        out += amp * sine(freq * ratio, sec) * env_exp(sec, d)
    return out


def pluck(freq, sec=1.6, decay=0.7, harmonics=8, brightness=0.6):
    out = np.zeros(int(SR * sec))
    for h in range(1, harmonics + 1):
        amp = (brightness ** (h - 1)) / h
        out += amp * sine(freq * h * (1 + 0.0008 * h * h), sec) * env_exp(sec, decay / (1 + 0.35 * (h - 1)), 0.003)
    return out


def pad(freqs, sec, attack=1.2, release=1.5, detune=0.004):
    t = t_axis(sec)
    out = np.zeros(len(t))
    for f in freqs:
        for d in (-detune, 0, detune):
            out += sine(f * (1 + d), sec, rng.random() * 6.28) * (0.6 if d else 1.0)
            out += 0.25 * sine(f * 2 * (1 + d), sec) * 0.5
    envl = np.clip(t / attack, 0, 1) * np.clip((sec - t) / release, 0, 1)
    lfo = 0.85 + 0.15 * np.sin(2 * np.pi * 0.13 * t)
    return out * envl * lfo / (len(freqs) * 2.5)


def reverb(x, seconds=2.2, mix=0.28, seed=1):
    r = np.random.default_rng(seed)
    n = int(SR * seconds)
    t = np.arange(n) / SR
    ir = r.standard_normal(n) * np.exp(-t / (seconds / 5.5))
    ir = lowpass_fft(ir, 5500)
    ir[0] = 0
    ir /= np.sqrt(np.sum(ir ** 2)) + 1e-9
    L = len(x) + n
    Y = np.fft.irfft(np.fft.rfft(x, L) * np.fft.rfft(ir, L), L)
    out = np.zeros(L)
    out[:len(x)] += x * (1 - mix)
    out += Y * mix
    return out


def norm(x, peak=0.85):
    m = np.max(np.abs(x)) + 1e-9
    return x / m * peak


def fade(x, fin=0.002, fout=0.02):
    n = len(x)
    a = np.ones(n)
    i = int(SR * fin)
    o = int(SR * fout)
    if i > 0:
        a[:i] = np.linspace(0, 1, i)
    if o > 0:
        a[-o:] *= np.linspace(1, 0, o)
    return x * a


def write(name, x, stereo=None, peak=0.85):
    if stereo is None:
        data = (np.clip(norm(fade(x), peak), -1, 1) * 32767).astype(np.int16)
        ch = 1
    else:
        L, R = stereo
        m = max(np.max(np.abs(L)), np.max(np.abs(R))) + 1e-9
        data = np.empty(len(L) * 2, np.int16)
        data[0::2] = (np.clip(L / m * peak, -1, 1) * 32767).astype(np.int16)
        data[1::2] = (np.clip(R / m * peak, -1, 1) * 32767).astype(np.int16)
        ch = 2
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(ch)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())


def mixat(dst, src, at):
    i = int(at * SR)
    n = min(len(src), len(dst) - i)
    if n > 0:
        dst[i:i + n] += src[:n]
    return dst


def note(n):  # MIDI note -> Hz
    return 440.0 * 2 ** ((n - 69) / 12)


# ---------------------------------------------------------------- SFX

def click(f1=2200, f2=3400, sec=0.06, d=0.012, nz=0.15):
    x = sine(f1, sec) * env_exp(sec, d) + 0.5 * sine(f2, sec) * env_exp(sec, d * 0.7)
    x += nz * bandpass(noise(sec), 2000, 8000) * env_exp(sec, 0.004)
    return x


def sfx():
    write("ui_tap", reverb(click(1900, 3100, 0.08, 0.014), 0.6, 0.15), peak=0.55)
    write("select", reverb(click(2500, 3900, 0.07, 0.01), 0.5, 0.12), peak=0.45)
    two = np.zeros(int(SR * 0.16))
    mixat(two, click(1500, 2600, 0.06, 0.01, 0.3), 0)
    mixat(two, click(1800, 3000, 0.06, 0.01, 0.3), 0.055)
    write("rotate", reverb(two, 0.6, 0.15), peak=0.55)

    sweep = lambda a, b, s: (lambda t: a + (b - a) * (t / s))
    write("pickup", reverb(sine(sweep(620, 940, 0.12), 0.12) * env_exp(0.12, 0.05, 0.01), 0.7, 0.2), peak=0.4)
    write("remove", reverb(sine(sweep(760, 420, 0.14), 0.14) * env_exp(0.14, 0.06, 0.005) + 0.4 * click(1300, 2100, 0.14), 0.6, 0.2), peak=0.45)
    write("cancel", reverb(sine(sweep(330, 230, 0.18), 0.18) * env_exp(0.18, 0.08, 0.01), 0.5, 0.2), peak=0.4)

    # Glass clink with a soft porcelain thud: placing a piece
    clink = (bell(2350, 0.5, 0.22, ((1, 1), (1.58, 0.6), (2.21, 0.35), (3.1, 0.2)), 1.4)
             + 0.6 * sine(180, 0.5) * env_exp(0.5, 0.05) + 0.2 * bandpass(noise(0.5), 1500, 6000) * env_exp(0.5, 0.006))
    write("place", reverb(clink, 1.0, 0.22), peak=0.6)

    # Valve / brass
    brass = (sine(120, 0.6) * env_exp(0.6, 0.08) * 0.9
             + bell(880, 0.6, 0.25, ((1, 1), (1.5, 0.6), (2.43, 0.4)), 0.8) * 0.5
             + bandpass(noise(0.6), 300, 1200) * env_exp(0.6, 0.03) * 0.4)
    write("valve", reverb(brass, 1.2, 0.25), peak=0.6)

    start = np.zeros(int(SR * 0.9))
    mixat(start, bandpass(noise(0.3), 400, 1000) * env_exp(0.3, 0.12, 0.05) * 0.6, 0)
    mixat(start, bell(note(84), 0.8, 0.35) * 0.4, 0.08)
    mixat(start, bell(note(91), 0.8, 0.35) * 0.35, 0.16)
    write("sim_start", reverb(start, 1.4, 0.3), peak=0.6)

    # A single droplet "plip"
    plip = sine(lambda t: 1300 - 5500 * np.minimum(t, 0.06), 0.09) * env_exp(0.09, 0.03, 0.002)
    write("flow_tick", reverb(plip, 0.6, 0.2), peak=0.35)

    # Pouring: modulated band noise
    sec = 1.1
    t = t_axis(sec)
    pour = bandpass(noise(sec), 500, 2600) * (0.6 + 0.4 * np.sin(2 * np.pi * 7 * t + rng.random())) * np.clip(t / 0.08, 0, 1) * np.clip((sec - t) / 0.4, 0, 1)
    for k in range(8):
        mixat(pour, plip * 0.5 * rng.uniform(0.5, 1), rng.uniform(0, 0.9))
    write("pour", reverb(pour, 1.0, 0.25), peak=0.5)

    # Filling a glass: band rises as it fills
    sec = 0.95
    t = t_axis(sec)
    base = noise(sec)
    fill = np.zeros(len(t))
    seg = 8
    for s in range(seg):
        a, b = int(len(t) * s / seg), int(len(t) * (s + 1) / seg)
        c = 600 + 1400 * s / seg
        fill[a:b] = bandpass(base, c * 0.8, c * 1.4)[a:b]
    fill *= np.clip(t / 0.05, 0, 1) * np.clip((sec - t) / 0.25, 0, 1)
    write("fill", reverb(fill, 1.0, 0.25), peak=0.45)

    # Bubbling mix
    mix = np.zeros(int(SR * 1.1))
    for k in range(18):
        f0 = rng.uniform(500, 1400)
        b = sine(lambda t, f0=f0: f0 + 3000 * t, 0.07) * env_exp(0.07, 0.02)
        mixat(mix, b * rng.uniform(0.3, 0.8), rng.uniform(0, 0.95))
    mixat(mix, sine(lambda t: 140 + 40 * np.sin(2 * np.pi * 3 * t), 1.0) * env_exp(1.0, 0.5, 0.2) * 0.3, 0)
    write("mix", reverb(mix, 1.2, 0.3), peak=0.55)

    # Splash / spill
    sp = lowpass_fft(noise(0.45), 2500) * env_exp(0.45, 0.09, 0.004)
    for k in range(5):
        mixat(sp, plip * 0.6, rng.uniform(0.05, 0.35))
    write("spill", reverb(sp, 0.9, 0.25), peak=0.55)

    # Soft error "bonk": muted minor second
    err = (sine(330, 0.4) + sine(349, 0.4)) * env_exp(0.4, 0.12, 0.004)
    err = lowpass_fft(err + 0.3 * sine(165, 0.4) * env_exp(0.4, 0.15), 1200)
    write("error", reverb(err, 0.9, 0.2), peak=0.55)

    write("chime", reverb(bell(note(84), 1.6, 0.7) + 0.4 * bell(note(91), 1.6, 0.6), 1.8, 0.3), peak=0.55)

    st = np.zeros(int(SR * 1.2))
    for i, n in enumerate((88, 91, 96)):
        mixat(st, bell(note(n), 1.0, 0.35, bright=1.5) * 0.6, i * 0.06)
    write("star", reverb(st, 1.5, 0.3), peak=0.55)

    co = np.zeros(int(SR * 0.9))
    for i in range(6):
        f = rng.uniform(2600, 4200)
        mixat(co, bell(f, 0.4, 0.08, ((1, 1), (1.47, 0.6), (2.09, 0.4)), 2) * rng.uniform(0.4, 0.8), i * 0.06 + rng.uniform(0, 0.02))
    write("coins", reverb(co, 1.0, 0.25), peak=0.5)

    hi = np.zeros(int(SR * 1.4))
    for i, n in enumerate((79, 83, 86, 91, 95)):
        mixat(hi, bell(note(n), 1.0, 0.4) * 0.5, i * 0.07)
    mixat(hi, pad([note(67), note(74), note(79)], 1.4, 0.3, 0.8) * 0.8, 0)
    write("hint", reverb(hi, 2.0, 0.35), peak=0.55)

    fl = np.zeros(int(SR * 1.0))
    mixat(fl, pluck(note(79), 0.8, 0.3) * 0.6, 0)
    mixat(fl, pluck(note(74), 0.8, 0.35) * 0.6, 0.16)
    write("fail", reverb(fl, 1.4, 0.3), peak=0.5)

    pop = np.zeros(int(SR * 0.5))
    mixat(pop, bandpass(noise(0.2), 300, 1500) * env_exp(0.2, 0.06, 0.03) * 0.5, 0)
    mixat(pop, bell(note(88), 0.45, 0.2) * 0.35, 0.04)
    write("ui_popup", reverb(pop, 1.0, 0.25), peak=0.45)

    pl = np.zeros(int(SR * 0.7))
    mixat(pl, bell(note(76), 0.6, 0.3) * 0.6, 0)
    mixat(pl, bell(note(83), 0.6, 0.3) * 0.6, 0.07)
    mixat(pl, click(2000, 3200, 0.06) * 0.5, 0)
    write("ui_play", reverb(pl, 1.2, 0.3), peak=0.55)

    # The signature restoration flourish: rising bells over a blooming pad
    sec = 3.6
    rs = np.zeros(int(SR * sec))
    mixat(rs, pad([note(60), note(64), note(67), note(71), note(74)], 3.4, 0.6, 1.6) * 1.4, 0)
    seq = [72, 76, 79, 83, 84, 86, 88, 91, 95, 96]
    for i, n in enumerate(seq):
        mixat(rs, bell(note(n), 1.6, 0.6, bright=1.2) * (0.35 + 0.04 * i), 0.15 + i * 0.13)
    for k in range(30):
        mixat(rs, bell(rng.uniform(3000, 6000), 0.3, 0.1) * 0.08, rng.uniform(0.6, 2.6))
    write("restore", reverb(rs, 2.6, 0.38), peak=0.75)


# ---------------------------------------------------------------- music

def music_loop(name, bpm, bars, chords, scale, voice="celesta", tick=False, seed=0, melody_density=0.55, drips=False):
    """Ambient loop: pad chords + plucked/bell melody (+ optional clockwork ticks). Seamless via wrapped reverb tail."""
    r = np.random.default_rng(seed)
    beat = 60 / bpm
    bar = beat * 4
    sec = bar * bars
    n = int(SR * sec)
    L = np.zeros(n + SR * 4)
    R = np.zeros(n + SR * 4)
    for i in range(bars):
        ch = chords[i % len(chords)]
        p = pad([note(m) for m in ch], bar + 1.5, 1.0, 1.6) * 0.55
        mixat(L, p, i * bar)
        mixat(R, p * 0.95, i * bar + 0.01)
        mixat(L, pluck(note(ch[0] - 12), bar, 1.6, 4, 0.4) * 0.28, i * bar)
        mixat(R, pluck(note(ch[0] - 12), bar, 1.6, 4, 0.4) * 0.28, i * bar)
        # melody on eighths, pentatonic, gentle contour
        last = r.integers(0, len(scale))
        for s in range(8):
            if r.random() > melody_density:
                continue
            last = int(np.clip(last + r.integers(-2, 3), 0, len(scale) - 1))
            m = scale[last]
            if voice == "celesta":
                v = bell(note(m), 1.8, 0.55)
            elif voice == "crystal":
                v = bell(note(m), 2.6, 0.9, partials=((1, 1.0), (3.01, 0.32), (6.2, 0.16), (9.4, 0.07)))
            else:
                v = pluck(note(m), 1.6, 0.6, 7, 0.55)
            pan = r.uniform(0.3, 0.7)
            at = i * bar + s * beat / 2 + r.uniform(0, 0.015)
            mixat(L, v * 0.32 * (1 - pan) * 2, at)
            mixat(R, v * 0.32 * pan * 2, at)
        if drips:
            # water drops in the cave: short upward sine chirps at random off-beats
            for _ in range(int(r.integers(1, 3))):
                at = i * bar + r.uniform(0, bar - 0.2)
                f0 = r.uniform(700, 1100)
                ts = t_axis(0.09)
                ph = 2 * np.pi * np.cumsum(f0 * (1 + 1.4 * ts / 0.09)) / SR
                d = np.sin(ph) * env_exp(0.09, 0.025, 0.001) * 0.16
                pan = r.uniform(0.2, 0.8)
                mixat(L, d * (1 - pan) * 2, at)
                mixat(R, d * pan * 2, at + 0.004)
        if tick:
            for s in range(8):
                tk = click(1100 if s % 2 == 0 else 1500, 2300, 0.05, 0.008, 0.4) * (0.14 if s % 2 == 0 else 0.08)
                mixat(L, tk, i * bar + s * beat / 2)
                mixat(R, tk * 0.7, i * bar + s * beat / 2 + 0.003)
    L = reverb(L, 3.0, 0.4, seed + 1)
    R = reverb(R, 3.0, 0.4, seed + 2)
    # wrap the tail onto the start for a seamless loop
    outL, outR = L[:n].copy(), R[:n].copy()
    outL[:len(L) - n] += L[n:][: n]
    outR[:len(R) - n] += R[n:][: n]
    write(name, None, stereo=(outL, outR), peak=0.7)


def music_caverns():
    C = lambda *ns: list(ns)
    music_loop("music_caverns", 66, 16,
               [C(52, 59, 62, 66), C(48, 55, 59, 64), C(50, 57, 60, 64), C(47, 54, 59, 62)],
               [71, 74, 76, 78, 79, 83, 86, 88], voice="crystal", seed=11, melody_density=0.42, drips=True)


def music_isles():
    C = lambda *ns: list(ns)
    # bright and airy: Lydian colours, harp voice, a little faster
    music_loop("music_isles", 78, 16,
               [C(60, 67, 71, 74), C(62, 66, 69, 74), C(57, 64, 67, 71), C(59, 66, 69, 74)],
               [72, 74, 76, 78, 79, 81, 83, 86], voice="harp", seed=17, melody_density=0.5)


def music():
    C = lambda *ns: list(ns)
    music_loop("music_garden", 72, 16,
               [C(60, 64, 67, 71), C(57, 60, 64, 67), C(65, 69, 72, 76), C(62, 65, 69, 72)],
               [72, 74, 76, 79, 81, 84, 86, 88], voice="celesta", seed=3)
    music_loop("music_workshop", 84, 16,
               [C(62, 65, 69, 72), C(60, 64, 67, 71), C(55, 59, 62, 65), C(57, 60, 64, 67)],
               [69, 71, 72, 74, 76, 79, 81, 84], voice="harp", tick=True, seed=5, melody_density=0.5)
    music_caverns()
    music_isles()
    music_loop("music_menu", 64, 12,
               [C(56, 60, 63, 67), C(53, 56, 60, 63), C(61, 65, 68, 72), C(58, 61, 65, 68)],
               [68, 70, 72, 75, 77, 80, 82, 84], voice="celesta", seed=9, melody_density=0.4)


if __name__ == "__main__":
    sfx()
    music()
    print("audio written to", OUT)
