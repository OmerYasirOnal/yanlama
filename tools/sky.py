"""Gökyüzü HDR'lerinde güneşin yönünü bulur, güneş diskini kırpar (ışık yönlü lambadan gelecek)."""
import numpy as np, re, json, sys, math
from numba import njit
@njit
def rle(d,o,w,h):
    out=np.zeros((h,w,4),np.uint8)
    for y in range(h):
        o+=4
        for c in range(4):
            x=0
            while x<w:
                n=d[o];o+=1
                if n>128:
                    v=d[o];o+=1
                    for _ in range(n-128): out[y,x,c]=v;x+=1
                else:
                    for _ in range(n): out[y,x,c]=d[o];o+=1;x+=1
    return out
def read(p):
    b=open(p,'rb').read(); i=b.index(b'\n\n')+2; j=b.index(b'\n',i); m=re.match(rb'-Y (\d+) \+X (\d+)',b[i:j]); h,w=int(m[1]),int(m[2]); d=np.frombuffer(b,np.uint8)
    e=rle(d,j+1,w,h) if d[j+1]==2 and d[j+2]==2 else d[j+1:j+1+w*h*4].reshape(h,w,4); return e[...,:3].astype(np.float32)*np.ldexp(1.,e[...,3].astype(int)-136)[...,None].astype(np.float32)
def write(p,a):
    m=a.max(-1); f,e=np.frexp(np.maximum(m,1e-32)); k=(f*256/np.maximum(m,1e-32))[...,None]; q=np.dstack([np.clip(a*k,0,255),(e+128)]).astype(np.uint8); q[m<1e-32]=0; h,w=m.shape
    with open(p,'wb') as o:
        o.write(b'#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n'+f'-Y {h} +X {w}\n'.encode())
        for y in range(h):
            o.write(bytes([2,2,w>>8,w&255])); r=q[y].T
            for c in range(4):
                l=r[c].tobytes(); o.write(b''.join(bytes([min(128,w-i)])+l[i:i+128] for i in range(0,w,128)))
D='../Assets/_Game/Art/Sky/'; R={}
for n in ['kloofendal_48d_partly_cloudy_puresky','qwantani_late_afternoon_puresky','belfast_sunset_puresky','qwantani_night_puresky','autoshop_01']:
    import glob; src=[g for g in glob.glob(f'../raw/hdri/{n}*')][0]; a=read(src); h,w,_=a.shape; L=a@np.array([.2126,.7152,.0722],np.float32); 
    from scipy.ndimage import uniform_filter; B=uniform_filter(L,9); y,x=np.unravel_index(B.argmax(),B.shape); el=90-(y+.5)/h*180; az=(x+.5)/w*360
    th=np.radians((np.arange(h)+.5)/h*180); W=np.sin(th)[:,None]*(np.pi/h)*(2*np.pi/w); up=np.cos(th).clip(0)[:,None]; lux=lambda q:float((q*W*up).sum())
    cap=np.percentile(L[:h//2],99.0)*6 if 'auto' not in n else 1e9; k=np.minimum(1,cap/np.maximum(L,1e-9))[...,None]; b=a*k; R[n]=dict(el=round(el,1),az=round(az,1),lux=round(lux(L),4),lux_kirpik=round(lux(b@np.array([.2126,.7152,.0722],np.float32)),4),max=float(L.max()),gunes=[round(float(v),3) for v in a[max(0,y-3):y+4,max(0,x-3):x+4].mean((0,1))/L[max(0,y-3):y+4,max(0,x-3):x+4].mean()]); 
    if 'auto' not in n: write(D+n+'.hdr',b)
    print(n,a.shape,R[n])
json.dump(R,open('out/sky.json','w'))
