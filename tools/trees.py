"""Yaprak kartı dokusu (gerçek yaprak taramalarından) ve üç ağaç modeli, üçer ayrıntı düzeyi."""
import numpy as np, math, random, sys; from PIL import Image; from scipy import ndimage as nd; from scipy.spatial import cKDTree
from geo import *
R=random.Random(11); NP=np.random.default_rng(11); LEAF='../raw/leaf/'
def load(k):
    i={'2':'002','5':'005','19':'019','23':'023','24':'024'}[k]; b=f'{LEAF}L{i}/LeafSet{i}_1K-JPG_'; c=np.asarray(Image.open(b+'Color.jpg').convert('RGB')).astype(np.float32)/255; a=np.asarray(Image.open(b+'Opacity.jpg').convert('L')).astype(np.float32)/255; n=np.asarray(Image.open(b+'NormalGL.jpg').convert('RGB')).astype(np.float32)/255*2-1
    lb,m=nd.label(nd.binary_opening(a>.5,iterations=2)); out=[]
    for j,s in enumerate(nd.find_objects(lb)):
        h,w=s[0].stop-s[0].start,s[1].stop-s[1].start
        if h*w<5000: continue
        p=6; y0,y1,x0,x1=max(0,s[0].start-p),s[0].stop+p,max(0,s[1].start-p),s[1].stop+p; al=a[y0:y1,x0:x1]*nd.binary_dilation(lb[y0:y1,x0:x1]==j+1,iterations=2); out.append((c[y0:y1,x0:x1],n[y0:y1,x0:x1],al))
    return out
class Cv:
    def __init__(s,S): s.S=S; s.c=np.zeros((S,S,3),np.float32); s.n=np.zeros((S,S,3),np.float32); s.n[...,2]=1; s.a=np.zeros((S,S),np.float32)
    def put(s,L,base,ang,ln,axis,gain,tint):
        """L yaprağını sap noktası base'e, ang yönüne (0=yukarı) ln piksel uzunlukla koyar. axis: taramada sapın bulunduğu kenar."""
        c,n,a=L; h,w=a.shape; src={'l':(h/2,3.),'r':(h/2,w-4.),'b':(h-4.,w/2)}[axis]; full=w if axis in 'lr' else h; k=full/ln
        vx,vy={'l':(1,0),'r':(-1,0),'b':(0,-1)}[axis]  # taramada sap->uç yönü (x,y aşağı)
        dx,dy=math.sin(ang),-math.cos(ang)  # tuvalde sap->uç yönü
        # tuval -> kaynak: u=(p-base); boy=u.d, en=u.perp
        x0,x1=int(max(0,base[0]-ln*1.15)),int(min(s.S,base[0]+ln*1.15)); y0,y1=int(max(0,base[1]-ln*1.15)),int(min(s.S,base[1]+ln*1.15))
        if x1<=x0 or y1<=y0: return
        Y,X=np.mgrid[y0:y1,x0:x1]; ux,uy=X-base[0],Y-base[1]; al=(ux*dx+uy*dy)*k; ac=(ux*-dy+uy*dx)*k; sx=src[1]+vx*al-vy*ac; sy=src[0]+vy*al+vx*ac
        q=[sy,sx]; A=nd.map_coordinates(a,q,order=1); 
        if A.max()<.05: return
        C=np.stack([nd.map_coordinates(c[...,i],q,order=1,mode='nearest') for i in range(3)],-1)*gain*tint; N=np.stack([nd.map_coordinates(n[...,i],q,order=1,mode='nearest') for i in range(3)],-1)
        # normal döndür: kaynak (x sağ, y yukarı) -> tuval
        sa,sb=(vx,-vy),(-vy*-1 if False else vy*0,0); e1=(vx,-vy); f1=(dx,-dy); co=e1[0]*f1[0]+e1[1]*f1[1]; si=e1[0]*f1[1]-e1[1]*f1[0]; nx=N[...,0]*co-N[...,1]*si; ny=N[...,0]*si+N[...,1]*co; tl=NP.uniform(-.28,.28,2); N=np.stack([nx+tl[0],ny+tl[1],N[...,2]],-1)
        v=(slice(y0,y1),slice(x0,x1)); m=np.clip((A-.3)*2.5,0,1)[...,None]
        sh=nd.gaussian_filter(m[...,0],ln*.045); s.c[v]*=(1-.38*sh)[...,None]; s.c[v]=s.c[v]*(1-m)+C*m; s.n[v]=s.n[v]*(1-m)+N*m; s.a[v]=np.maximum(s.a[v],m[...,0])
    def stem(s,P,w0,w1,col=(.23,.17,.10)):
        P=np.array(P,float); t=np.linspace(0,1,120); L=np.linspace(0,1,len(P)); X=np.interp(t,L,P[:,0]);Y=np.interp(t,L,P[:,1])
        for x,y,k in zip(X,Y,t):
            r=w0+(w1-w0)*k; y0,y1,x0,x1=int(max(0,y-r-2)),int(min(s.S,y+r+3)),int(max(0,x-r-2)),int(min(s.S,x+r+3)); yy,xx=np.mgrid[y0:y1,x0:x1]; d=np.clip(r+.7-np.hypot(xx-x,yy-y),0,1); v=(slice(y0,y1),slice(x0,x1)); s.c[v]=s.c[v]*(1-d[...,None])+np.array(col)*d[...,None]; s.a[v]=np.maximum(s.a[v],d)
def spray(S,L,axis,n,ln,seed,curve=.12):
    """Tek dalcık kartı: ana sap ve yan sürgünler, yapraklar arkadan öne."""
    r=random.Random(seed); cv=Cv(S); main=[(S*.5+S*curve*math.sin(t*2.4)*t,S*.985-t*S*.80) for t in np.linspace(0,1,12)]; jobs=[]; stems=[(main,S*.006,S*.002)]
    for i in range(n):
        t=.10+.80*i/(n-1); k=t*11; a=np.array(main[int(k)])*(1-k%1)+np.array(main[min(11,int(k)+1)])*(k%1); sg=1 if i%2 else -1; an=sg*(1.12-.55*t+r.uniform(-.15,.15)); l=S*(.40-.20*t)*r.uniform(.85,1.1); b=a+np.array([math.sin(an),-math.cos(an)])*l; b[1]-=l*.10; stems.append(([a,(a+b)/2+[0,-l*.03],b],S*.0035,S*.0015)); m=max(2,int(l/(ln*.36)))
        for j in range(m+1): q=a+(b-a)*(.12+.88*j/m); s2=1 if j%2 else -1; aa=an+(s2*r.uniform(.55,1.0) if j<m else 0); jobs.append((r.random()+ (0 if j<m else .4),q,aa,ln*r.uniform(.72,1.12)))
    jobs.append((1.5,np.array(main[-1]),r.uniform(-.2,.2),ln*1.05)); 
    for q in stems: cv.stem(*q)
    jobs.sort(key=lambda j:j[0]); N=len(jobs)
    for i,(d,q,aa,l) in enumerate(jobs): g=.62+.48*i/N; cv.put(r.choice(L),q,aa,l,axis,g*r.uniform(.9,1.08),np.array([r.uniform(.9,1.12),1,r.uniform(.85,1.05)]))
    return cv
def textures():
    S=1024; L24,L23,L19,L2=load('24'),load('23'),load('19'),load('2'); print([tuple(l[2].shape) for l in L2]); L2=[l for l in L2 if l[2].shape[0]/l[2].shape[1]>1.45 and l[2].shape[0]>200]; print('yaprak',len(L24),len(L23),len(L19),len(L2))
    A=[spray(S,L24,'b',11,S*.155,3),spray(S,L23,'l',10,S*.165,4),spray(S,L19,'r',9,S*.30,5,.05),spray(S,L2,'b',11,S*.19,6)]
    # koni dalları: sap sağdaysa ters çevrilmiş olur; renk düzeltme (limon yeşilini kır)
    G=[(.80,.78,.78),(.76,.68,.86),(.98,.90,.95),(.80,.76,.84)]; W=2*S; c=np.zeros((W,W,3),np.float32);n=np.zeros((W,W,3),np.float32);a=np.zeros((W,W),np.float32)
    for i,(v,g) in enumerate(zip(A,G)):
        cc=v.c*np.array(g,np.float32); m=v.a>.5; mean=cc[m].mean(0); idx=nd.distance_transform_edt(~m,return_distances=False,return_indices=True); cc=cc[idx[0],idx[1]]; nn=v.n[idx[0],idx[1]]; s=(slice((i//2)*S,(i//2+1)*S),slice((i%2)*S,(i%2+1)*S)); c[s]=cc;n[s]=nn;a[s]=v.a
    n/=np.linalg.norm(n,axis=-1,keepdims=True); D='../Assets/_Game/Art/Textures/'; Image.fromarray((np.dstack([c,a]).clip(0,1)*255).astype(np.uint8),'RGBA').save(D+'yaprak_d.png'); Image.fromarray(((n*.5+.5)*255).clip(0,255).astype(np.uint8)).save(D+'yaprak_n.png'); bg=np.array([.5,.6,.75]); pv=c*a[...,None]+bg*(1-a[...,None]); Image.fromarray((pv.clip(0,1)*255).astype(np.uint8)).resize((1200,1200)).save('out/shots/yaprak.jpg')
# ---- ağaç iskeleti: uzay kolonileştirme
def skeleton(trunk,crown,npts,step,infl,kill,seed,it=90,up=.12):
    rng=np.random.default_rng(seed); P=crown(rng,npts); N=[np.array([0,0,0.])];Pa=[-1]; y=0.; wob=rng.uniform(-1,1,2)*.05
    while y<trunk: y+=step; N.append(np.array([wob[0]*math.sin(y*1.3)*y*.5,y,wob[1]*math.sin(y*1.1+1)*y*.5])); Pa.append(len(N)-2)
    for _ in range(it):
        if len(P)==0: break
        A=np.array(N); d,i=cKDTree(A).query(P); m=d<infl; 
        if not m.any(): break
        D={}; 
        for q,j in zip(P[m],i[m]): D.setdefault(j,[]).append(nrm(q-A[j]))
        add=0
        for j,l in D.items():
            v=nrm(np.sum(l,0)+np.array([0,up,0])*len(l)+rng.normal(0,.08,3)); q=A[j]+v*step
            if min(np.linalg.norm(q-A,axis=1))>step*.55: N.append(q);Pa.append(j);add+=1
        if not add: break
        d,_i=cKDTree(np.array(N)).query(P); P=P[d>kill]
    N=np.array(N);Pa=np.array(Pa); ch=[[] for _ in N]; [ch[p].append(i) for i,p in enumerate(Pa) if p>=0]; return N,Pa,ch
def radii(N,Pa,ch,tip,exp=.15):
    lo,hi=1.1,3.5
    for _ in range(22): # gövde yarıçapı hedefe (exp) otursun diye üs aranır
        e=(lo+hi)/2; r=np.zeros(len(N))
        for i in range(len(N)-1,-1,-1): r[i]=tip if not ch[i] else sum(r[c]**e for c in ch[i])**(1/e)
        if r[0]>exp: lo=e
        else: hi=e
    return r
def limbs(N,Pa,ch,r,rmin,seg,flare):
    """Kalın kollardan sürekli tüpler (her düğümde en kalın çocuk devam eder)."""
    out=[]; st=[(0,None)]
    while st:
        i,p=st.pop(); path=[] if p is None else [p]; path.append(i); k=i
        while ch[k]:
            c=sorted(ch[k],key=lambda c:-r[c]); st+= [(q,k) for q in c[1:] if r[q]>rmin]; k=c[0]
            if r[k]<=rmin: break
            path.append(k)
        if len(path)<2: continue
        P=N[path]; Rr=r[path].copy(); 
        if p is not None: Rr[0]=min(Rr[0],Rr[1]*1.15)
        if p is None: Rr=Rr*(1+flare*np.exp(-P[:,1]/.28))
        sg=max(4,int(round(seg*min(1,(Rr.max()/r[0])**.45)))); T=nrm(np.gradient(P,axis=0)); u=nrm(np.cross(T[0],[.31,.2,.93])); V=[];Nn=[];U=[];L=0.; circ=max(1,round(2*math.pi*Rr.max()/.8))
        for a in range(len(P)):
            if a: L+=np.linalg.norm(P[a]-P[a-1])
            u=nrm(u-T[a]*(u@T[a])); w=np.cross(T[a],u)
            for s in range(sg+1): an=2*math.pi*s/sg; d=u*math.cos(an)+w*math.sin(an); V.append(P[a]+d*Rr[a]);Nn.append(d);U.append((s/sg*circ,L/.9))
        m=sg+1; ii=(np.arange(len(P)-1)[:,None]*m+np.arange(sg)).ravel(); F_=np.vstack([np.c_[ii,ii+1,ii+m+1],np.c_[ii,ii+m+1,ii+m]]); out.append(orient(Mesh(V,Nn,F_,U,'kabuk')))
    return merge(out)
def cards(N,Pa,ch,r,cells,size,n,seed,cen,rad,droop,bend=True,tipr=.03):
    rng=np.random.default_rng(seed); cand=np.where(r<tipr)[0]; cand=cand[N[cand][:,1]>1.2]; pick=rng.choice(cand,n,replace=n>len(cand)); V=[];Nn=[];U=[];F_=[]
    for i in pick:
        d=nrm(N[i]-N[Pa[i]]) if Pa[i]>=0 else np.array([0,1.,0]); out=nrm((N[i]-cen)/rad); d=nrm(d*.7+out*.75+rng.normal(0,.38,3)-np.array([0,droop,0])); s=size*rng.uniform(.75,1.2); side=nrm(np.cross(d,out+rng.normal(0,.55,3))); up=np.cross(side,d); c=cells[rng.integers(len(cells))]; u0,v0=(c%2)/2,1-(c//2+1)/2; b=N[i]-d*s*.12; o=len(V); K=3 if bend else 2; fl=rng.random()<.5
        for k in range(K):
            t=k/(K-1); p=b+d*s*t-up*0-np.array([0,1,0])*s*.16*t*t
            for sg in(-1,1): q=p+side*sg*s*.5-up*(s*.07 if bend else 0); V.append(q); Nn.append(nrm(nrm((q-cen)/rad)*1.0+up*.35+[0,.25,0])); uu=(sg*.5+.5) if fl else (.5-sg*.5); U.append((u0+.002+uu*.496,v0+.002+t*.496))
        for k in range(K-1): a=o+k*2; F_+=[(a,a+1,a+3),(a,a+3,a+2)]
    return Mesh(V,Nn,F_,U,'yaprak')
def ell(cx,cy,cz,rx,ry,rz,hollow=.35,flat=.25):
    def f(rng,n):
        q=rng.normal(size=(n*4,3)); q/=np.linalg.norm(q,axis=1)[:,None]; q*=(rng.uniform(hollow**3,1,(n*4,1)))**(1/3); q=q[q[:,1]>-1+flat][:n]; return q*[rx,ry,rz]+[cx,cy,cz]
    return f
def cone(h0,h1,r0): # servi: ince uzun
    def f(rng,n): t=rng.random(n)**.85; y=h0+(h1-h0)*t; rr=r0*np.minimum(1,(t+.06)*5)**.6*(1-t)**.55; a=rng.uniform(0,2*np.pi,n); k=np.sqrt(rng.uniform(.25,1,n)); return np.c_[np.cos(a)*rr*k,y,np.sin(a)*rr*k]
    return f
def models():
    nodes=[]
    def add(nm,sk,tip,cells,sz,cnt,cen,rad,droop,flare=.55,seg=12,tr=.17):
        N,Pa,ch=sk; r=radii(N,Pa,ch,tip,tr); print(nm,'düğüm',len(N),'gövde r',round(r[0],3),'tepe',round(N[:,1].max(),2)); a=[]
        for l,(rm,sg,cs,cn,bd) in enumerate(((tip*1.7,seg,1.,1.,True),(tip*4,7,1.9,.27,False),(r[0]*.42,5,3.4,.075,False))):
            m=[limbs(N,Pa,ch,r,rm,sg,flare),cards(N,Pa,ch,r,cells,sz*cs,int(cnt*cn),7,np.array(cen),np.array(rad),droop,bd,tip*2.4)]; m=[q for q in m if q is not None]; nodes.append((f'{nm}_{l}',(0,0,0),m)); a.append(sum(len(q.f) for q in m))
        print('  üçgen',a)
    add('agac0',skeleton(2.3,ell(0,5.6,0,2.9,2.9,2.8),520,.30,2.2,.55,3),.012,[0,0,3],.70,1500,(0,5.0,0),(2.9,2.9,2.8),.10)
    add('agac1',skeleton(2.0,ell(0,4.7,0,2.2,2.5,2.3),420,.28,2.0,.50,8),.012,[1,1,0],.66,1250,(0,4.2,0),(2.2,2.6,2.3),.22,.5,12,.14)
    add('agac2',skeleton(.6,cone(.5,8.2,.95),420,.26,1.4,.42,5,up=1.2),.011,[2],.62,1050,(0,3.2,0),(.95,5,.95),-.95,.3,9,.085)
    print('ağaç',save('out/trees.ymesh',nodes,{}))
if __name__=='__main__':
    if 'doku' in sys.argv or len(sys.argv)<2: textures()
    if 'model' in sys.argv or len(sys.argv)<2: models()
