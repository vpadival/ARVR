from pathlib import Path
import numpy as np
from scipy.ndimage import map_coordinates as sample
root=Path('stage21/Editor')
rng=np.random.default_rng(211)
grid=rng.standard_normal((512,512)).astype('f')
def noise(x,y):
 return sample(grid,[y,x],order=1,mode='grid-wrap')
def sat(x):return np.clip(x,0,1)
def mix(a,b,w):return np.array(a)+(np.asarray(b)-a)*w[...,None]
def fb(x,y,n):
 return sum(noise(x*(2**i)+25*i,y*(2**i)+77*i)*.53**i for i in range(n))
sun=np.array([.965,.207,-.158]);sun/=np.linalg.norm(sun)
N=512
line=(np.arange(N,dtype='f')+.5)/N*2-1
u,v=np.meshgrid(line,line)
o=np.ones_like(u)
with open(root/'Sky.bytes','wb') as f:
 for face in [(o,-v,-u),(-o,-v,u),(u,o,v),(u,-o,-v),(u,-v,o),(-u,-v,-o)]:
  a=np.stack(face);x,y,z=a/np.sqrt((a*a).sum(0))
  dot=sat(x*sun[0]+y*sun[1]+z*sun[2])
  h=sat(y)
  glow=dot**9
  horizon=mix([.70,.69,.61],[1.28,.70,.325],glow)
  sky=mix(horizon,[.042,.185,.39],1-np.exp(-h*5))
  sky+=mix([.04,.10,.16],[.20,.14,.065],glow)*np.exp(-((h-.27)/.31)**2)[...,None]
  X=x/(h+.06)*2.15;Y=z/(h+.06)*2.15
  field=fb(X,Y,7)
  cloud=sat((field-.47)*1.35)*sat((h-.025)*10)*sat(1.2-h)
  rim=sat(.98-field*.52)
  col=mix([.40,.395,.405],[1.2,.92,.66],rim*.65+.3*glow)
  sky=mix(sky,col,cloud*.85)
  sky+=(dot**65*.57+dot**450*.48+dot**6800*1.7+sat((dot-.99986)*34000)*10)[...,None]*[1,.59,.21]
  for k in range(2):
   ridge=fb(x*4+k*40,z*4+30,7)
   crest=(.088-.034*k+.032*ridge)*sat((.98-dot)*6)
   crest+=.115*np.exp(-((z-.53)**2+(x-.81)**2)*65)
   rock=mix([.25,.335,.36],[.71,.54,.39],glow)+k*-.048
   sky=mix(sky,rock,sat((crest-y)*260)*(.51+.13*k))
  water=mix([.025,.145,.185],[.5,.56,.57],np.exp(-abs(y)*7))
  sky=mix(sky,water,sat((-y-.015)*30))
  np.concatenate([sky,o[...,None]],axis=-1).astype('<f2').tofile(f)
# 8 m periodic aggregate and patch variation for the race surface
n=1024;uv=np.arange(n,dtype='f')/n
x,y=np.meshgrid(uv,uv)
stone=rng.standard_normal((n,n))
for i in (4,8,16,32,64,128,256,512):
 a=rng.standard_normal((i,i)).astype('f')
 stone+=sample(a,[y*i,x*i],mode='grid-wrap',order=1)*(.135 if i<128 else .4)
value=np.clip(64+stone*9,24,108)
np.stack([value*.96,value,value*1.055],axis=-1).astype('uint8').tofile(root/'Aggregate.bytes')
