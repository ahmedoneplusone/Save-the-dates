import numpy as np, wave, shutil, uuid, re, os
from scipy.signal import butter,sosfilt
A='Assets/_Game/Resources/Audio/'; R=44100
bp=lambda x,lo,hi:sosfilt(butter(2,[lo,hi],'band',fs=R,output='sos'),x)
def kick(seed,tune):
    g=np.random.default_rng(seed); t=np.arange(int(.2*R))/R
    f=170+190*np.exp(-t/.018); body=np.sin(2*np.pi*np.cumsum(f*tune)/R)*np.exp(-t/.05)
    # the ball's own hollow «tok»: what a small speaker can play
    tok=sum(a*np.sin(2*np.pi*q*tune*t*(1-.12*np.minimum(t/.05,1)))*np.exp(-t/d) for q,a,d in((520,1,.034),(860,.7,.024),(1340,.35,.015)))
    slap=bp(g.standard_normal(len(t)),900,3800); slap*=np.exp(-t/.011)/np.abs(slap).max()
    x=.55*body+.75*tok+.9*slap; x*=np.minimum(t/.0012,1)*np.minimum((t[-1]-t)/.03,1)
    x=np.tanh(1.5*x); return x/np.abs(x).max()*.88
def save(n,x):
    w=wave.open(A+n+'.wav','wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x*32767).astype('<i2').tobytes()); w.close()
for n,s,k in(('kick',1,1.0),('kick_1',2,1.07),('kick_2',3,.94)):
    save(n,kick(s,k)); m=A+n+'.wav.meta'
    if not os.path.exists(m): open(m,'w').write(re.sub(r'guid: \w+','guid: '+uuid.uuid4().hex,open(A+'kick.wav.meta').read(),1))
hp=butter(4,350,'high',fs=R,output='sos')
def phone(a,r):
    y=sosfilt(butter(4,350,'high',fs=r,output='sos'),a); k=int(r*.05); return 20*np.log10(max((y[i:i+k]**2).mean()**.5 for i in range(0,len(y)-k//2,k//4)))
import subprocess
def rd(b):
    import io; w=wave.open(io.BytesIO(b)); a=np.frombuffer(w.readframes(w.getnframes()),'<i2')/32768.; c=w.getnchannels(); return a.reshape(-1,c).mean(1),w.getframerate()
old=subprocess.run(['git','-C','/home/claude/work/game','show','HEAD:Assets/_Game/Resources/Audio/kick.wav'],capture_output=True).stdout
print('old kick x.55: %.1f'%(phone(*rd(old))+20*np.log10(.55)))
for n,v in(('kick',.9),('kick_1',.9),('kick_2',.9),('sling',.55),('bounce_wall',.35),('break_1',.6)): print(n,'%.1f'%(phone(*rd(open(A+n+'.wav','rb').read()))+20*np.log10(v)))
