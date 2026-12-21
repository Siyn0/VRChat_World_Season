"""Render a seamless 80-second bamboo and zither loop, bell and dial sounds."""
from pathlib import Path
import wave
import numpy as np

root = Path(__file__).resolve().parents[2] / "Assets/Season/Audio"
root.mkdir(exist_ok=True, parents=True)
rate = 32000
rng = np.random.default_rng(576)
tau = np.pi*2

def write(name, x):
    with wave.open(str(root/(name+".wav")), "wb") as f:
        f.setparams((1, 2, rate, 0, 'NONE', ''))
        f.writeframes(np.rint(x/np.max(abs(x))*26500).astype('<i2').tobytes())

def add(track, start, f, dur, vol, attack, decay, harmonics, tremolo=0):
    t = np.arange(round(dur*rate))/rate
    wavelet = np.zeros_like(t)
    for h, amp in harmonics:
        phase = tau*f*h*t + tremolo*np.sin(t*tau*4.7)
        wavelet += amp*np.sin(phase)*np.exp(-t*decay*(.7+.3*h))
    wavelet *= vol*(1-np.exp(-t/attack))*np.minimum(1,(dur-t)*4)
    track[(round(start*rate)+np.arange(len(t)))%len(track)] += wavelet

score = np.zeros(80*rate)
silk = [(1,1),(2.003,.34),(3.01,.19),(4.02,.09),(5.06,.035)]
reed = [(1,1),(2,.19),(3,.10)]
# D major pentatonic, four long phrases with room for conversation.
notes = [293.665,329.628,369.994,440,493.883,587.33,659.255,739.989,880]
melodies = [[0,2,3,5,4,3,2],[1,3,4,6,5,4,3],[2,5,7,8,7,5,4],[3,4,2,1,0,1,0]]
for bar, bass in enumerate([0,4,3,1,0,2,4,3,4,2,3,1,0,4,3,0]):
    pos = bar*5
    f = notes[bass]/2
    add(score,pos,f/2,8,.25,.47,.41,reed)
    for delay,ratio in [(0,1),(.625,1.5),(1.875,2),(3.75,1.5)]:
        add(score,pos+delay,f*ratio,4,.16,.011,1.45,silk)
    for offset, note in zip([.31,1.25,1.875,3.125,5,6.25,7.19], melodies[bar//4]):
        if bar%2==0:
            add(score,pos+offset,notes[note],5,.22,.007,1.38,silk)
    if bar%2==1:
        add(score,pos+.62,notes[melodies[bar//4][-1]],3.7,.09,.38,.53,reed,.25)
for dt, strength in [(.285,.18),(.489,.14),(.953,.11),(1.503,.085),(2.4,.045)]:
    score += strength * np.roll(score,round(dt*rate))
write("FourSeasons",score)
bell=np.zeros(rate*4)
for delay,frequency,gain in [(0,1318,.8),(.21,1760,.35),(.55,1318,.24)]:
    add(bell,delay,frequency,3.4,gain,.002,1.7,[(1,1),(1.004,.35),(2.34,.2),(3.76,.11)])
write("Porcelain",bell)

# Two contacts per tooth: the pawl lifts and settles against a felt-lined case.
wheel = np.zeros(round(rate*2.45))
t = np.arange(round(rate*.115))/rate
def click(at, gain, pitch):
    dry = rng.normal(size=len(t))
    felt = np.convolve(dry, np.hanning(11)/5, 'same')
    contact = (felt - np.convolve(felt, np.ones(33)/33, 'same'))*np.exp(-t*320)
    body = .0
    for freq, weight, damper in [(343,.19,110),(713,.13,167),(1281,.18,211),(2182,.093,238),(3243,.042,345)]:
        body += weight*np.sin(tau*freq*pitch*t)*np.exp(-t*damper)
    start = round(at*rate)
    wheel[start:start+len(t)] += gain*(body+contact)*(1-np.exp(-t*2600))

for step in range(19):
    phase = step/18
    at = .012+2.16*np.arccos(1-2*phase)/np.pi+rng.uniform(-.004,.004)
    gain = (.87+.13*np.sin(np.pi*phase))*rng.uniform(.8,1.1)
    click(at, gain, rng.uniform(.965,1.04))
    click(at+rng.uniform(.016,.027), gain*rng.uniform(.29,.46), 1.23)
for dt, gain in [(.018,.105),(.037,.061),(.071,.035)]:
    wheel[round(dt*rate):] += gain*wheel[:-round(dt*rate)]
write("Escapement",wheel)
