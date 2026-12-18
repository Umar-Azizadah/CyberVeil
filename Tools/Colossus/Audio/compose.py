"""Render CyberVeil's original score and sounds. Run with Python 3, numpy and scipy."""
from pathlib import Path
import wave
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve

OUT = Path(__file__).resolve().parents[3] / "Assets/Colossus/Resources/Sound"
OUT.mkdir(parents=True, exist_ok=True)
R = 24000
BEAT = .75
N = 32 * int(R * BEAT)
TAU = 2 * np.pi
rng = np.random.default_rng(3221)


def clock(sec):
    return np.arange(round(sec * R)) / R


def hz(note):
    return 440 * 2**((note - 69)/12)


def sin(x):
    return np.sin(TAU * x)


def noise(t, lo, hi):
    filt = butter(2, [lo, hi], 'bandpass', fs=R, output='sos')
    v = sosfilt(filt, rng.standard_normal(len(t)))
    return v / max(v.std(), .001)


def shape(t, attack, decay, fall=.04):
    return np.minimum(t / attack, 1) * np.exp(-t / decay) * np.minimum((t[-1]-t) / fall, 1)


def write(name, data, peak=.52, loop=False):
    if data.ndim == 1:
        data = np.stack((data, data), axis=1)
    data = sosfilt(butter(2, 28, 'highpass', fs=R, output='sos'), data, axis=0)
    if loop:
        # Fold reverberation and late notes back to the next bar.
        data[:len(data)-N] += data[N:]
        data = data[:N]
    else:
        data[-1200:] *= np.linspace(1, 0, 1200)[:, None]
    data = np.tanh(1.23 * data / np.max(np.abs(data))) * (peak/np.tanh(1.23))
    with wave.open(str(OUT / (name + ".wav")), "wb") as w:
        w.setparams((2, 2, R, 0, "NONE", "NONE"))
        w.writeframes(np.round(data * 32767).astype('<i2').tobytes())
    print(name, "RMS", round(np.sqrt(np.mean(data**2)), 3), flush=True)


def chamber(x, seconds, send):
    t = clock(seconds)
    y = np.zeros((len(x) + len(t), 2))
    for i in range(2):
        impulse = noise(t, 220, 4100) * np.exp(-6*t/seconds) * np.minimum(1, 18*t)
        impulse[:int(.028*R)] = 0
        impulse /= np.linalg.norm(impulse)
        wet = fftconvolve(x[:, i], impulse)
        y[:len(wet), i] = send * wet
        y[:len(x), i] += x[:, i]
    return y


def place(x, t, y, pan=0):
    a = int(R * t)
    x[a:a+len(y)] += y[:, None]*np.sqrt([1-pan, 1+pan])


def reed(f, sec, decay):
    # A low, breathing reed with a slow attack and gentle pitch movement.
    t = clock(sec)
    breath = 1 - np.exp(-t * 7)
    phase = .5*f*t + .016*breath*sin(t*4.6) - .06*(1-np.exp(-t*17))
    tone = sin(phase) + .16*sin(2*phase) + .29*sin(3*phase) + .08*sin(5*phase)
    return tone * shape(t, min(.115, sec*.19), decay*1.24, min(.32,sec*.32))


def drum(f, t):
    return (sin(f*t - 3.8*np.exp(-31*t)) + .34*sin(1.52*f*t) +
            .35*noise(t,75,290) + .25*noise(t,880,4600)*np.exp(-40*t)) * shape(t,.001,.15)


def sing(f, t):
    # Breath, vibrato and drifting vocal formants. Each voice begins out of phase.
    p = rng.uniform(0, 1)
    phase = f*(1+rng.uniform(-.004,.004))*t + .024*sin(4.4*t+p) + .11*sin(.32*t+p)
    voice = .045*noise(t,310,1200)
    for k in range(1, 19):
        h = k*f
        amp = (.66/k + .68*np.exp(-((h-530)/175)**2) +
               .23*np.exp(-((h-980)/170)**2) + .11*np.exp(-((h-2440)/220)**2))
        voice += amp*sin(k*phase+p)
    return voice * np.sin(np.pi*t/t[-1])**1.3


def compose():
    vault, glass, choir, march, furnace = [np.zeros((N+6*R, 2)) for _ in range(5)]
    # D minor, 80 bpm. The descending A–F–E resolves to D when the story ends.
    harmony = [(38,50,53,57), (34,50,53,58), (41,48,53,57), (36,48,52,55),
               (38,50,53,57), (34,50,53,58), (31,50,55,58), (33,52,57,60)]
    melody = [(0,69),(1.5,65),(2.5,64),(4,62),(6,65),(8,72),(9.5,69),(11,65),
              (13,67),(15,64),(16,69),(17.5,65),(18.5,64),(20,62),(22,70),
              (24,67),(25.5,62),(26,58),(28,60),(29.5,64),(31,57)]
    for b, note in melody:
        place(glass, b*BEAT, reed(hz(note), 3.4, .76), rng.uniform(-.48,.48))
        place(glass, (b+.75)*BEAT, .22*reed(hz(note+12), 1.5, .45), .61)
    for bar,(bass,*chord) in enumerate(harmony):
        start = bar*4*BEAT
        t = clock(4.2)
        f = hz(bass)
        pad = np.sin(np.pi*t/t[-1])**1.2
        place(vault, start, pad*(sin(f*t) + .3*sin(1.501*f*t) + .12*sin(3*f*t)))
        for side in [-1,1]:
            place(vault, start, pad*(.18*noise(t,80,360) + .04*noise(t,700,3500)), side)
            for i,note in enumerate(chord):
                place(choir, start+.07*i, sing(hz(note),t), side*.68)
        for eighth in range(8):
            pos = start+eighth*.5*BEAT
            note = chord[[0,2,1,0,1,2,0,1][eighth]]
            u = clock(.5)
            pluck = sin(hz(note)*u + .245*sin(2*hz(note)*u)*np.exp(-10*u))
            place(furnace, pos, .47*pluck*shape(u,.012,.13),(-1)**eighth*.28)
            if eighth in (0,3,5,6):
                place(furnace, pos, (sin(f*u)+.23*sin(2*f*u))*shape(u,.012,.24))
                place(march, pos, drum(52 if eighth in (0,5) else 87, clock(.78))*(1 if eighth==0 else .6))
            if eighth in (2,6):
                place(march, pos, noise(u,580,4900)*shape(u,.002,.077)*.48, .21)
            if bar%4 == 3 and eighth > 4:
                place(march, pos + .25*BEAT, drum(110, u)*.46, -.45)
    for name,x,amount in (("Vault",vault,.38),("Choir",choir,.59),("Glass",glass,.48),
                          ("March",march,.21),("Furnace",furnace,.15)):
        write(name, chamber(x,3,amount), .48, True)


def effects():
    def cue(name, sec, peak, layers, chord=(), wet=.2):
        x = np.zeros((round(sec*R), 2))
        for offset, length, gain, start, end, attack, decay, pan in layers:
            t = clock(length)
            if start < 0:
                v = noise(t,-start,end)
            elif end == 0:
                v = drum(start, t)
            else:
                v = sin(start*t + (end-start)*t*t/(2*length))
            place(x,offset,v*shape(t,attack,decay)*gain,pan)
        for offset, note, gain in chord:
            place(x,offset,reed(hz(note),sec-offset,min(.84,sec*.35))*gain,rng.uniform(-.28,.28))
        write(name,chamber(x, min(2,sec*.74),wet), peak)

    # Offset, length, gain, initial pitch (negative means filtered air), final pitch, attack, decay, pan.
    foot = [(0,.18,1,106,0,.002,.16,0),(.026,.13,.64,-500,2400,.005,.032,.23)]
    blade = [(0,.27,.83,-300,1100,.06,.094,-.44),(.036,.27,.6,-790,4700,.05,.106,.46),
             (.073,.23,1,465,120,.029,.082,0),(.096,.23,.27,1670,1603,.001,.13,.2)]
    strike = [(0,.46,1.65,75,0,.002,.55,0),(.005,.21,.91,-380,7200,.002,.038,0),
              (.016,.32,.59,948,830,.002,.105,.3),(.017,.28,.34,1931,1864,.003,.08,-.34)]
    blast = [(0,.85,2,48,0,.002,.63,0),(.02,.58,.9,-78,390,.005,.21,.2),
             (.05,.78,1.18,98,29,.003,.28,0),(.126,.52,.37,-700,5600,.005,.15,-.34)]
    air = [(0,.76,.41,-280,4200,.15,.25,-.52),(.12,.74,.67,-204,950,.06,.28,.49)]
    cue("step",.21,.19,foot,wet=.09)
    cue("swing",.36,.48,blade)
    cue("heavy",.92,.72,blade+blast)
    cue("charge",.97,.44,[(0,.94,.5,-460,2700,.85,.96,0),(0,.96,.5,115,330,.7,1,0)],[(.23,57,.47),(.56,69,.49)])
    cue("blink",.54,.50,[(0,.42,.84,-580,6300,.016,.086,-.69),(.04,.35,.69,-270,900,.036,.12,.67),
                         (0,.25,.71,630,83,.012,.087,0)],[(.13,81,.24)])
    cue("hit",.51,.61,strike)
    cue("hurt",.93,.65,blast+[(.013,.48,1.2,255,52,.008,.16,0)])
    cue("kill",1.1,.48,[(0,.75,.48,-520,4800,.015,.18,0),(0,.81,1.1,166,45,.007,.23,0)],
        [(.02,81,.54),(.09,74,.52),(.21,69,.52)])
    cue("windup",.76,.51,[(0,.49,.85,215,545,.021,.44,0),(.16,.52,.45,428,570,.023,.34,0),
                          (0,.65,.39,-940,5300,.32,.41,0)])
    cue("slam",1.38,.73,blast+strike+[(.23,.77,1.5,63,0,.012,.48,.23)],wet=.34)
    cue("phantom",1.2,.6,blade+air,[(.05,74,.82),(.14,81,.74),(.23,86,.46)],.4)
    cue("gravity",1.4,.65,air+[(0,1.2,1.4,211,36,.01,.49,0),(.21,.85,1.75,53,0,.002,.56,0)],wet=.32)
    cue("surge",2.3,.74,air+blast,[(i*.07,n,1.06) for i,n in enumerate((38,50,57,62,65,69,74,81))],.35)
    cue("interact",1.03,.44,[],[(0,62,1),(.18,69,.86)])
    cue("secret",1.82,.46,[],[(0,69,1),(.15,65,1),(.29,64,1),(.54,74,1)],.45)
    cue("ui",.3,.32,[],[(0,74,.8),(.035,81,.5)],.12)
    cue("death",2.8,.55,blast+[(0,2.5,1,147,28,.21,1.35,0)],[(0,57,1),(.48,53,.92),(.96,52,.8)],.43)
    cue("reveal",4.8,.71,air+[(0,4,1.1,-68,350,.84,1.36,0),(0,4,2.4,73,74,.37,1.9,0)],
        [(.23,50,1.5),(.42,57,1.25),(.65,62,1.24),(.8,69,.93),(1.72,81,.94)],.53)
    cue("win",4.8,.64,air,[(i*.37,n,1) for i,n in enumerate((69,65,64,62))]+
        [(1.11,38,1.25),(1.15,57,.7),(1.21,74,.56),(1.93,81,.45)],.45)


if __name__ == "__main__":
    compose()
    effects()
