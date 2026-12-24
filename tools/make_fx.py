"""Duman, kıvılcım, lastik izi ve cam çatlağı dokuları."""
import numpy as np; from PIL import Image,ImageDraw,ImageFilter; from scipy.ndimage import gaussian_filter,map_coordinates
O='../Assets/_Game/Art/Textures/'; g=np.random.default_rng(4); S=512; y,x=np.mgrid[0:S,0:S]/S-.5; r=np.hypot(x,y)
n=sum(gaussian_filter(g.normal(size=(S,S)),s,mode='wrap')*s*w for s,w in((40,1.),(20,.62),(10,.36),(5,.2),(2.5,.1))); n=(n-n.mean())/n.std()
wx=gaussian_filter(g.normal(size=(S,S)),30)*30*40; wy=gaussian_filter(g.normal(size=(S,S)),30)*30*40; n=map_coordinates(n,[(y+.5)*S+wy,(x+.5)*S+wx],order=1,mode='wrap')
a=np.clip((.40-r+n*.055)*3.4,0,1)*np.clip(.72+n*.20,.2,1)*np.clip((.5-r)*9,0,1); c=np.clip(225+n*14,170,255); Image.fromarray(np.dstack([c,c,c,a*255]).astype(np.uint8),'RGBA').save(O+'duman_d.png')
h=gaussian_filter(n,2); gy,gx=np.gradient(h); N=np.dstack([-gx*9+x*1.6,gy*9-y*1.6,np.ones_like(x)]); N/=np.linalg.norm(N,axis=2,keepdims=True); Image.fromarray(((N*.5+.5)*255).astype(np.uint8)).save(O+'duman_n.png')
a=np.exp(-(r*5.2)**2); Image.fromarray(np.dstack([np.full_like(a,255)]*3+[a*255]).astype(np.uint8),'RGBA').save(O+'parilti_d.png')
u=np.linspace(0,1,256); v=np.linspace(0,1,512); U,V=np.meshgrid(u,v); e=np.clip(np.minimum(U,1-U)*9,0,1); rib=.72+.28*np.sign(np.sin(U*np.pi*2*5)); q=gaussian_filter(g.normal(size=(512,256)),(9,1.2),mode='wrap'); q/=q.std(); a=np.clip(e*rib*(.80+.13*q),0,1); Image.fromarray(np.dstack([np.full_like(a,16)]*3+[a*255]).astype(np.uint8),'RGBA').save(O+'iz_d.png')
# cam çatlağı: ışınsal ve halka çatlaklar
S=1024; im=Image.new('L',(S,S),0); d=ImageDraw.Draw(im); R=np.random.default_rng(9)
for cx,cy,k in((420,470,26),(760,620,13)):
    An=np.sort(R.uniform(0,2*np.pi,k)); L=R.uniform(200,620,k); P=[]
    for an,l in zip(An,L):
        p=[(cx,cy)]; aa=an; t=0
        while t<l: s=R.uniform(18,46); aa+=R.normal(0,.13); p.append((p[-1][0]+np.cos(aa)*s,p[-1][1]+np.sin(aa)*s)); t+=s
        d.line(p,fill=235,width=2); P.append(p)
    for ring in(2,3,5,8):
        for i in range(k):
            a,b=P[i],P[(i+1)%k]
            if len(a)>ring and len(b)>ring and R.random()<.75: d.line([a[ring],b[ring]],fill=200,width=2)
    d.ellipse((cx-20,cy-20,cx+20,cy+20),fill=210)
b=np.asarray(im.filter(ImageFilter.GaussianBlur(.8))).astype(float); hz=gaussian_filter(b,14)*1.5; al=np.clip(b*.92+hz*.8,0,235); Image.fromarray(np.dstack([np.full((S,S),226)]*3+[al]).astype(np.uint8),'RGBA').save(O+'catlak_d.png'); print('efekt dokuları tamam')
# egzoz alevi: v=0 egzoz ağzı. Dipte mavi-beyaz çekirdek, ortada sarı, uçta turuncu; zemin siyah (ışık olarak eklenir)
W,H=128,256; v,u=np.mgrid[0:H,0:W]; v=(v+.5)/H; u=(u+.5)/W*2-1; R=np.random.default_rng(21); q=gaussian_filter(R.normal(size=(H,W)),(16,6)); q/=q.std()
en=.30+.55*np.sin(np.clip(v*1.15,0,1)*np.pi)**.8*(1-.55*v)+.07*q*v; en*=np.sqrt(np.clip(1-v**2.5,0,1)); govde=np.clip(1-np.abs(u)/np.maximum(en,.05),0,1)**1.3*np.clip((1-v)*1.5+.08*q*(1-v),0,1)**1.4; cek=np.exp(-(u/.20)**2-(v/.24)**2)
t=np.clip(v*1.5,0,1)[...,None]; renk=np.array([.35,.50,1.])*(1-t)+np.array([1.,.40,.07])*t; mavi=np.clip(1-v*2.6,0,1)[...,None]*np.clip(1-np.abs(u)/np.maximum(en*1.25,.05),0,1)[...,None]*np.array([.05,.16,.6])
im=govde[...,None]*renk+mavi+cek[...,None]*np.array([.75,.85,1.]); im*=np.clip((1-np.abs(u))*6,0,1)[...,None]; Image.fromarray((np.clip(im,0,1)**(1/2.2)*255).astype(np.uint8)[::-1]).save(O+'alev_d.png')
y,x=np.mgrid[0:128,0:128]/63.5-1; r=np.hypot(x,y); a=np.clip(1-r,0,1)**2.4; im=a[...,None]*np.array([1.,.42,.10])+(np.clip(1-r*2.6,0,1)**2)[...,None]*np.array([.3,.45,1.]); Image.fromarray((np.clip(im,0,1)**(1/2.2)*255).astype(np.uint8)).save(O+'alev_parilti_d.png')
