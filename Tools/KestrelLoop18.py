import numpy as np,wave,sys
with wave.open(sys.argv[1]) as f:
 x=np.frombuffer(f.readframes(f.getnframes()),np.uint8).reshape(-1,3).astype(float)@[1,256,65536]
 x[x>=8388608]-=16777216
 x=x.reshape(-1,2)/8388608
# Loop one steady section with an equal-power overlap
a=x[69600:170400];n=14400
t=np.linspace(0,np.pi/2,n)[:,None]
a[:n]=a[:n]*np.sin(t)+a[-n:]*np.cos(t)
with wave.open('KestrelLoop.wav','wb') as f:
 f.setparams((2,2,48000,0,'NONE',''));f.writeframes((np.clip(a[:-n],-1,1)*32767).astype('<i2').tobytes())
