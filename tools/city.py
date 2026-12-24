"""Mahalle üreticisi: yol ağı, kaldırım, apartmanlar, dükkânlar, sokak eşyası yerleşimi."""
import numpy as np, json, math, random
from shapely.geometry import Polygon,LineString,Point,MultiPolygon,box as sbox; from shapely.ops import unary_union; from shapely import affinity, prepared
import triangle as tr; from geo import *
R=random.Random(34); NP=np.random.default_rng(34)
def H(x,z): x=np.asarray(x,float);z=np.asarray(z,float); return 2.3*np.sin(x/88+.6)*np.cos(z/84-.3)+1.5*np.sin((x+z)/120)+.9*np.cos((x-1.7*z)/70)
def HN(x,z): e=.05; return nrm(np.stack([-(H(x+e,z)-H(x-e,z))/(2*e),np.ones_like(np.asarray(x,float)),-(H(x,z+e)-H(x,z-e))/(2*e)],-1))
def cr(P,closed=False,step=3.0):
    P=np.array(P,float); n=len(P); out=[]
    rng=range(n) if closed else range(n-1)
    for i in rng:
        p=[P[(i+k)%n] if closed else P[np.clip(i+k,0,n-1)] for k in(-1,0,1,2)]; m=max(2,int(np.linalg.norm(p[2]-p[1])/step))
        for t in np.linspace(0,1,m,endpoint=False): out.append(.5*((2*p[1])+(-p[0]+p[2])*t+(2*p[0]-5*p[1]+4*p[2]-p[3])*t*t+(-p[0]+3*p[1]-3*p[2]+p[3])*t**3))
    if not closed: out.append(P[-1])
    return np.array(out)
RING=cr([(-200,-20),(-208,60),(-196,132),(-140,162),(-50,160),(60,150),(150,162),(200,135),(210,60),(202,-14),(210,-90),(192,-146),(130,-162),(20,-150),(-110,-164),(-180,-150),(-206,-90)],True)
ST={'cadde':(cr([(-201,-20),(-90,-8),(0,0),(100,4),(203,-14)]),13.0),'s1':(cr([(-110,-10),(-114,80),(-106,161)]),7.4),'s2':(cr([(0,0),(5,75),(0,155)]),7.4),'s3':(cr([(100,4),(103,80),(112,156)]),7.4),
 's4':(cr([(-207,84),(-113,80),(4,75),(103,80),(208,86)]),7.4),'s5':(cr([(-110,-10),(-104,-80),(-108,-164)]),7.4),'s6':(cr([(0,0),(-3,-75),(20,-150)]),7.4),'s7':(cr([(100,4),(97,-75),(102,-158)]),7.4),'s8':(cr([(-207,-84),(-104,-80),(-3,-75),(97,-75)]),7.4)}
LINES=[(np.vstack([RING,RING[:1]]),9.5)]+list(ST.values())
road=unary_union([LineString(p).buffer(w/2,quad_segs=8) for p,w in LINES]+[Point(0,0).buffer(19,quad_segs=24)])
LOT=affinity.rotate(sbox(112,-128,190,-52),1.5); lotgate=unary_union([sbox(98,-104,116,-90),sbox(184,-96,208,-82)]); 
road=unary_union([road,LOT,lotgate]).buffer(4.5,quad_segs=8).buffer(-4.5,quad_segs=8); island=Point(0,0).buffer(7.0,quad_segs=24); road=road.difference(island)
ext=Polygon(road.exterior); walk=road.buffer(2.6,quad_segs=8).difference(road); walk=unary_union([walk,island.difference(Point(0,0).buffer(5.4,quad_segs=20))])
paved=unary_union([road,walk]); outer=Polygon(ext.buffer(2.6).exterior).buffer(70).difference(Polygon(paved.exterior)); blocks=[Polygon(i) for i in paved.interiors if Polygon(i).area>300]
isl_in=Point(0,0).buffer(5.4,quad_segs=20)
def tri(poly,area,flags='pq28'):
    V=[];S=[];Hh=[]
    src=poly.simplify(.01).buffer(0); src=unary_union([g for g in (src.geoms if hasattr(src,'geoms') else [src]) if g.area>.05]); poly=src
    for g in (src.geoms if hasattr(src,'geoms') else [src]):
        for ring in [g.exterior]+list(g.interiors):
            c=np.array(ring.segmentize(2.2).coords)[:-1]; c=c[np.linalg.norm(c-np.roll(c,1,0),axis=1)>.012]; o=len(V)
            V+=c.tolist(); S+=[(o+i,o+(i+1)%len(c)) for i in range(len(c))]
        for i in g.interiors:
            Hh.append(list(Polygon(i).representative_point().coords[0]))
    V=np.array(V); u,inv=np.unique(np.round(V,3),axis=0,return_inverse=True); inv=inv.ravel(); S=np.unique(np.sort(inv[np.array(S)],1),axis=0); S=S[S[:,0]!=S[:,1]]; d=dict(vertices=u,segments=S); 
    if Hh: d['holes']=np.array(Hh)
    t=tr.triangulate(d,f'{flags}a{area}'); v=t['vertices']; f=t['triangles']; c=v[f].mean(1); from shapely import contains_xy; from shapely import prepare; pb=poly.buffer(.01); prepare(pb); k=contains_xy(pb,c[:,0],c[:,1]); return v,f[k]
def surf(poly,dy,mat,area=6.,uvs=1.0):
    v,f=tri(poly,area); y=H(v[:,0],v[:,1])+dy; return orient(Mesh(np.c_[v[:,0],y,v[:,1]],HN(v[:,0],v[:,1]),f,v*uvs,mat))
def curbs(poly,h=.14,inn=.16):
    """Yol kenarında pahlı bordür taşı."""
    out=[]
    for g in (poly.geoms if hasattr(poly,'geoms') else [poly]):
        for ring in [g.exterior]+list(g.interiors):
            c=np.array(ring.segmentize(1.0).coords)[:-1]; n=len(c); t=nrm(np.roll(c,-1,0)-np.roll(c,1,0)); q=np.c_[t[:,1],-t[:,0]]; test=Point(*(c[0]+q[0]*.05)); q=q if not g.contains(test) else -q; L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(np.vstack([c,c[:1]]),axis=0),axis=1))]
            prof=[(0,-.05),(0.0,h*.72),(.035,h),(inn,h)]; ns=[(-1,0),(-.85,.5),(-.4,.9),(0,1)]; V=[];N=[];U=[]
            for i in range(n+1):
                k=i%n; hy=float(H(*c[k]))
                for (o,y),(a,b) in zip(prof,ns): V.append((c[k][0]+q[k][0]*o,hy+y,c[k][1]+q[k][1]*o)); N.append((q[k][0]*a,b,q[k][1]*a)); U.append((L[i],o+y))
            m=4; i=np.arange(n)[:,None]*m; F_=np.vstack([np.c_[i+a,i+a+1,i+m+a+1] for a in range(3)]+[np.c_[i+a,i+m+a+1,i+m+a] for a in range(3)]); out.append(orient(Mesh(V,nrm(np.array(N)),F_,U,'curb')))
    return merge(out)
class B:
    """Düz yüzlü parça biriktirici."""
    def __init__(s): s.q={}
    def quad(s,p,n,uv,mat): s.q.setdefault(mat,[]).append((np.array(p,float),np.array(n,float),np.array(uv,float)))
    def box(s,c,sz,mat,skip='',uvs=1.):
        c=np.array(c,float);h=np.array(sz,float)/2
        for ax in range(3):
            for sg in(-1,1):
                tag='xyz'[ax]+('+' if sg>0 else '-')
                if tag in skip: continue
                a,b=(ax+1)%3,(ax+2)%3; P=[]
                for i,j in((-1,-1),(1,-1),(1,1),(-1,1)): p=c.copy(); p[ax]+=sg*h[ax]; p[a]+=i*h[a]; p[b]+=j*h[b]; P.append(p)
                P=np.array(P); n=np.zeros(3); n[ax]=sg; u=P[:,2 if ax==0 else 0]; v=P[:,2 if ax==1 else 1]; s.quad(P,n,np.c_[u,v]*uvs,mat)
    def out(s):
        o=[]
        for mat,l in s.q.items():
            P=np.vstack([a[0] for a in l]); N=np.repeat(np.array([a[1] for a in l]),4,0); U=np.vstack([a[2] for a in l]); i=np.arange(len(l))[:,None]*4; o.append(orient(Mesh(P,N,np.vstack([np.c_[i,i+1,i+2],np.c_[i,i+2,i+3]]),U,mat)))
        return o
def xf(ms,x,y,z,ry):
    for m in ms: m.rot('y',ry).move(x,y,z)
    return ms
NSIGN=18
class Bld:
    def __init__(s,W,D,fl,kind,rng): s.W,s.D,s.n,s.kind,s.r=W,D,fl,kind,rng; s.b=B(); s.ex=[]; s.wall=rng.choice(['w_krem','w_beyaz','w_sari','w_gri','w_somon','w_yesil','w_mavi','w_btb','w_tugla','w_bej']); s.wall2=rng.choice(['w_beyaz','w_gri','w_krem']); s.rail=rng.choice('dddpc'); s.trim=rng.choice(['trimw','trimw','trimg']); s.fr=rng.choice(['pvc','pvc','pvcb'])
    # yerel eksen: ön yüz z=+D/2, dışarı +z ; f(u,v,o) duvar koordinatından noktaya
    def side(s,k):
        W,D=s.W,s.D; return {'f':(np.array([-W/2,0,D/2]),np.array([1.,0,0]),np.array([0,0,1.]),W),'b':(np.array([W/2,0,-D/2]),np.array([-1.,0,0]),np.array([0,0,-1.]),W),'r':(np.array([W/2,0,D/2]),np.array([0,0,-1.]),np.array([1.,0,0]),D),'l':(np.array([-W/2,0,-D/2]),np.array([0,0,1.]),np.array([-1.,0,0]),D)}[k]
    def wq(s,fr,u0,u1,v0,v1,o,mat,uv=None,n=None):
        O,U,N,_=fr; P=[O+U*u+np.array([0,v,0])+N*o for u,v in((u0,v0),(u1,v0),(u1,v1),(u0,v1))]; s.b.quad(P,N if n is None else n,[(u0,v0),(u1,v0),(u1,v1),(u0,v1)] if uv is None else uv,mat)
    def bx(s,fr,u,v,o,su,sv,so,mat,skip=''):
        O,U,N,_=fr; c=O+U*u+np.array([0,v,0])+N*o; sz=np.abs(U)*su+np.array([0,sv,0])+np.abs(N)*so; s.b.box(c,sz,mat,skip)
    def cell(s,fr,u0,u1,v0,v1,a,b,c,d,wall,dep=.17):
        s.wq(fr,u0,a,v0,v1,0,wall);s.wq(fr,b,u1,v0,v1,0,wall);s.wq(fr,a,b,v0,c,0,wall);s.wq(fr,a,b,d,v1,0,wall); O,U,N,_=fr; Y=np.array([0,1.,0])
        for (p,q,n) in(((a,c),(a,d),U),((b,c),(b,d),-U),((a,c),(b,c),Y),((a,d),(b,d),-Y)):
            P=[O+U*p[0]+Y*p[1],O+U*q[0]+Y*q[1],O+U*q[0]+Y*q[1]-N*dep,O+U*p[0]+Y*p[1]-N*dep]; s.b.quad(P,n,[(0,0),(1,0),(1,dep),(0,dep)],'trimw')
    def window(s,fr,a,b,c,d,dep=.13,shut=True,mull=1,sill=True):
        r=s.r; lo=s.low; k=r.randrange(16); u,v=(k%4)/4,(k//4)/4; e=.004; s.wq(fr,a,b,c,d,-dep,'wglass',[(u+e,v+e),(u+.25-e,v+e),(u+.25-e,v+.25-e),(u+e,v+.25-e)]); t=.055; o=-dep+.02
        bk={'f':'z-','b':'z+','r':'x-','l':'x+'}[s.cur]
        if lo: s.bx(fr,(a+b)/2,(c+d)/2,o,.05,d-c,.045,s.fr,bk+'y+y-'); return
        s.bx(fr,a+t/2,(c+d)/2,o,t,d-c,.05,s.fr,bk+'y+y-');s.bx(fr,b-t/2,(c+d)/2,o,t,d-c,.05,s.fr,bk+'y+y-');s.bx(fr,(a+b)/2,c+t/2,o,b-a-2*t,t,.05,s.fr,bk+'y-');s.bx(fr,(a+b)/2,d-t/2,o,b-a-2*t,t,.05,s.fr,bk+'y+')
        for i in range(mull): s.bx(fr,a+(b-a)*(i+1)/(mull+1),(c+d)/2,o,.05,d-c-2*t,.045,s.fr,bk+'y+y-')
        if sill: s.bx(fr,(a+b)/2,c-.025,.02,b-a+.14,.05,.14,'mermer')
        if shut and r.random()<.55: h=r.choice([.16,.16,.35,.7,d-c-.02]); s.bx(fr,(a+b)/2,d-h/2,-dep+.075,b-a-.02,h,.03,'panjur')
    def rail_(s,fr,u0,u1,v,o,typ):
        O,U,N,_=fr; L=u1-u0
        if typ=='d':
            s.bx(fr,(u0+u1)/2,v+.98,o,L,.045,.045,'demir'); s.wq(fr,u0,u1,v+.06,v+.98,o,'korkuluk',[(0,0),(L,0),(L,1),(0,1)])
        elif typ=='p': s.bx(fr,(u0+u1)/2,v+.47,o,L,.94,.10,s.wall2); s.bx(fr,(u0+u1)/2,v+.97,o,L+.03,.05,.16,'mermer')
        else:
            s.bx(fr,(u0+u1)/2,v+.98,o,L,.05,.05,'alu2'); s.bx(fr,(u0+u1)/2,v+.52,o,L,.80,.012,'camkoyu'); n=max(1,int(L/1.2))
            for i in range(n+1): s.bx(fr,u0+L*i/n,v+.50,o,.04,.98,.04,'alu2')
    def balcony(s,fr,u0,u1,v,typ,dep=1.15):
        O,U,N,_=fr; s.bx(fr,(u0+u1)/2,v-.07,dep/2,u1-u0,.15,dep,'trimw'); s.rail_(fr,u0+.03,u1-.03,v,dep-.05,typ)
        for u in(u0+.03,u1-.03):
            f2=(O+U*u+N*0,N,U if u>(u0+u1)/2 else -U,dep); s.rail_(f2,0.02,dep-.03,v,0,typ)
        r=s.r
        if r.random()<.30:
            y=v+1.35; 
            for j in range(2): s.bx(fr,(u0+u1)/2,y,dep+.10+j*.13,u1-u0,.008,.008,'demir')
            u=u0+.2
            while u<u1-.6: w=r.uniform(.28,.62); h=r.uniform(.35,.8); s.wq(fr,u,u+w,y-h,y,dep+.10,r.choice(['bez1','bez2','bez3','bez4'])); u+=w+r.uniform(.04,.3)
        if r.random()<.5:
            for i in range(r.randint(1,4)): u=r.uniform(u0+.2,u1-.2); s.ex.append(revolve([(0,.07),(.16,.10),(.17,.11),(.15,.09)],10,'y','saksi').move(*(O+U*u+N*(dep-.22)+np.array([0,v,0])))); 
        if r.random()<.35: s.dish(fr,r.choice([u0+.4,u1-.4]),v+1.35,dep+.02)
    def dish(s,fr,u,v,o):
        O,U,N,_=fr; t=np.linspace(0,1,7); m=revolve([(.10*a*a,.36*a+1e-4) for a in t[::2]],12,'z','canak'); m2=m.copy().flip(); ry=math.degrees(math.atan2(N[0],N[2])); g=[m,m2,tube([(0,-.05,.03),(0,-.16,.30)],.010,5,'canak'),rbox(.05,.05,.08,.01,1,'canak').move(0,-.15,.30),tube([(0,0,-.02),(0,-.1,-.12),(0,-.35,-.12)],.018,6,'demir')]
        for q in g: q.rot('x',-22).rot('y',ry+s.r.uniform(-15,15)).move(*(O+U*u+N*(o+.18)+np.array([0,v,0]))); s.ex.append(q)
    def klima(s,fr,u,v): s.pr.append(('exterior_aircon_unit',fr,u,v))
    def face(s,k,detail,g0,shop):
        s.cur=k; s.low=k=='b'; fr=s.side(k); W=fr[3]; r=s.r; nb=max(2,round(W/3.3)); bw=W/nb; g=3.7; fh=2.95; pat=[]
        for i in range(nb): pat.append('w')
        if detail:
            for i in range(nb):
                if r.random()<.5: pat[i]='b'
            if nb>=3 and r.random()<.6: j=r.randrange(nb-1); pat[j]=pat[j+1]='b'
        # zemin
        wall0=s.wall2 if shop or r.random()<.4 else s.wall
        if not shop or k!='f':
            for i in range(nb):
                u0=i*bw;u1=u0+bw
                if k=='f' and i==nb//2: s.cell(fr,u0,u1,-g0,g,u0+bw/2-.75,u0+bw/2+.75,.10,2.55,wall0); s.door(fr,u0+bw/2-.75,u0+bw/2+.75,.10,2.55)
                elif detail or k=='b': s.cell(fr,u0,u1,-g0,g,u0+bw/2-.65,u0+bw/2+.65,1.25,2.6,wall0); s.window(fr,u0+bw/2-.65,u0+bw/2+.65,1.25,2.6); s.bars(fr,u0+bw/2-.65,u0+bw/2+.65,1.25,2.6)
                else: s.wq(fr,u0,u1,-g0,g,0,wall0)
        else: s.shops(fr,W,g,g0,wall0)
        if detail or k=='b': s.bx(fr,W/2,g+.02,.05,W+.0,.16,.14,s.trim if s.trim!='trimg' else 'trimg')
        for f in range(1,s.n):
            v0=g+(f-1)*fh; v1=v0+fh
            for i in range(nb):
                u0=i*bw;u1=u0+bw;m=(u0+u1)/2
                if not(detail or k=='b'):
                    if i==nb//2: s.cell(fr,u0,u1,v0,v1,m-.35,m+.35,v0+1.3,v0+2.0,s.wall); s.window(fr,m-.35,m+.35,v0+1.3,v0+2.0,mull=0,shut=False)
                    else: s.wq(fr,u0,u1,v0,v1,0,s.wall)
                    continue
                if pat[i]=='b': s.cell(fr,u0,u1,v0,v1,m-.95,m+.95,v0+.06,v0+2.3,s.wall); s.window(fr,m-.95,m+.95,v0+.06,v0+2.3,sill=False,mull=1)
                else: w=.78; s.cell(fr,u0,u1,v0,v1,m-w,m+w,v0+.92,v0+2.3,s.wall); s.window(fr,m-w,m+w,v0+.92,v0+2.3)
                if pat[i]!='b' and r.random()<.13: s.klima(fr,u0+.05,v0+.45)
            i=0
            while i<nb:
                if pat[i]=='b':
                    j=i
                    while j+1<nb and pat[j+1]=='b': j+=1
                    s.balcony(fr,i*bw+.12,(j+1)*bw-.12,v0+.02,s.rail,1.15); i=j+1
                else: i+=1
        if detail: s.bx(fr,W-.12,(g+s.n*fh)/2-.6,.06,.09,(s.n-1)*fh+g-.4,.09,'boru')
    def bars(s,fr,a,b,c,d):
        s.wq(fr,a-.03,b+.03,c-.03,d+.03,.035,'korkuluk',[(0,0),(b-a,0),(b-a,1),(0,1)])
    def door(s,fr,a,b,c,d):
        s.wq(fr,a,b,c,d,-.15,'demirkapi'); s.bx(fr,(a+b)/2,(c+d)/2,-.12,.05,d-c,.04,'alu2'); s.bx(fr,(a+b)/2+.12,c+1.1,-.09,.03,.5,.04,'alu2'); s.bx(fr,(a+b)/2,.03,.35,b-a+.8,.16,.9,'mermer'); s.bx(fr,(a+b)/2,d+.28,.45,b-a+.7,.08,.95,'trimw'); s.wq(fr,a+.1,(a+b)/2-.06,c+1.2,d-.15,-.145,'camkoyu'); s.wq(fr,(a+b)/2+.06,b-.1,c+1.2,d-.15,-.145,'camkoyu')
    def shops(s,fr,W,g,g0,wall0):
        r=s.r; ne=1.7; n=max(1,round((W-ne)/5.2)); sw=(W-ne)/n; eu=0 if r.random()<.5 else W-ne; off=ne if eu==0 else 0; s.cell(fr,eu,eu+ne,-g0,g,eu+.2,eu+ne-.2,.10,2.5,wall0); s.door(fr,eu+.2,eu+ne-.2,.10,2.5)
        for i in range(n):
            u0=off+i*sw;u1=u0+sw; a,b,c,d=u0+.22,u1-.22,.12,2.72; s.cell(fr,u0,u1,-g0,g,a,b,c,d,wall0,.24); closed=r.random()<.28; sg=Bld.cnt%NSIGN; Bld.cnt+=1
            if closed: s.wq(fr,a,b,c,d,-.16,'kepenk')
            else:
                r.randrange(4); e=.002; x0,x1=(sg%3)/3+e,(sg%3+1)/3-e; y0,y1=1-(sg//3+1)/6+e,1-(sg//3)/6-e; s.wq(fr,a,b,c,d,-.22,'vitrin',[(x1,y0),(x0,y0),(x0,y1),(x1,y1)]); m=max(2,int((b-a)/1.25))
                for j in range(m+1): s.bx(fr,a+.03+(b-a-.06)*j/m,(c+d)/2,-.18,.06,d-c,.07,'alu2')
                s.bx(fr,(a+b)/2,c+.12,-.18,b-a,.24,.06,'alu2'); s.bx(fr,(a+b)/2,2.15,-.18,b-a,.06,.07,'alu2')
            s.bx(fr,(u0+u1)/2,3.17,.09,sw-.24,.80,.16,'alu2'); s.wq(fr,u0+.16,u1-.16,2.80,3.54,.175,'tabela',[((sg%3+1)/3-.002,1-(sg//3+1)/6+.004),((sg%3)/3+.002,1-(sg//3+1)/6+.004),((sg%3)/3+.002,1-(sg//3)/6-.004),((sg%3+1)/3-.002,1-(sg//3)/6-.004)])
            if not closed and r.random()<.6:
                O,U,N,_=fr; Y=np.array([0,1.,0]); mt=r.choice(['tente1','tente2','tente3']); A=[O+U*(u0+.2)+Y*2.76+N*.18,O+U*(u1-.2)+Y*2.76+N*.18,O+U*(u1-.2)+Y*2.28+N*1.45,O+U*(u0+.2)+Y*2.28+N*1.45]; nn=nrm(np.array(Y*1.3+N*.5)); L=sw-.4; s.b.quad(A,nn,[(0,0),(L,0),(L,1.36),(0,1.36)],mt); s.b.quad(A,-nn,[(0,0),(L,0),(L,1.36),(0,1.36)],mt); s.wq(fr,u0+.2,u1-.2,2.08,2.28,1.45,mt)
                for u in(u0+.22,u1-.22): s.ex.append(tube([O+U*u+Y*2.1+N*.2,O+U*u+Y*2.29+N*1.43],.012,5,'demir'))
            s.front.append((sg,closed,(u0+u1)/2,sw))
    cnt=0
    def roof(s,g0):
        g=3.7;fh=2.95;h=g+(s.n-1)*fh;W,D=s.W,s.D;r=s.r;b=s.b; top=np.array([[-W/2,h,-D/2],[W/2,h,-D/2],[W/2,h,D/2],[-W/2,h,D/2]]); s.h=h
        if r.random()<.55:
            o=.55;e=h+.06;b.box((0,h,0),(W+2*o,.14,D+2*o),'trimw'); k=min(W,D)/2+o; rh=k*.46; a,c=W/2+o,D/2+o
            if W>=D: A,B_=np.array([-(a-k),e+rh,0]),np.array([a-k,e+rh,0])
            else: A,B_=np.array([0,e+rh,-(c-k)]),np.array([0,e+rh,c-k])
            c0,c1,c2,c3=[np.array(q) for q in((-a,e,-c),(a,e,-c),(a,e,c),(-a,e,c))]; F_=[(c0,c1,B_,A),(c2,c3,A,B_),(c1,c2,B_,B_),(c3,c0,A,A)] if W>=D else [(c1,c2,B_,A),(c3,c0,A,B_),(c0,c1,A,A),(c2,c3,B_,B_)]
            for P in F_:
                P=np.array(P); n=np.cross(P[1]-P[0],P[2]-P[0]); n=n/np.linalg.norm(n); n=n if n[1]>0 else -n; u=nrm(P[1]-P[0]); w=np.cross(n,u); s.b.quad(P,n,np.c_[(P-P[0])@u,-np.abs((P-P[0])@w)],'kiremit')
            for q in[(A,B_)]+[(A,c0),(A,c3),(B_,c1),(B_,c2)]: 
                if W<D: pass
                s.ex.append(tube([q[0]+[0,.03,0],q[1]+[0,.03,0]],.085,6,'kiremit')) if np.linalg.norm(q[0]-q[1])>.3 and (W>=D) else None
            for i in range(r.randint(1,2)): x,z=r.uniform(-W*.25,W*.25),r.uniform(-D*.2,D*.2); b.box((x,e+rh*.8,z),(.55,1.5,.55),s.wall2); b.box((x,e+rh*.8+.80,z),(.7,.09,.7),'trimw')
        else:
            s.b.quad(top,(0,1,0),top[:,[0,2]],'cati'); 
            for k in 'fbrl': fr=s.side(k); s.bx(fr,fr[3]/2,h+.40,-.09,fr[3],.80,.18,s.wall); s.bx(fr,fr[3]/2,h+.83,-.09,fr[3]+.06,.06,.26,'mermer')
            b.box((W*.18,h+1.2,-D*.12),(2.8,2.4,3.2),s.wall2)
            for i in range(r.randint(1,3)): x=-W/2+1.4+i*2.3; s.ex+= [cyl(.27,1.5,16,'x','canak',.05).move(x,h+1.75,-D*.05),rbox(1.7,.05,1.9,.01,1,'gunes').rot('x',38).move(x,h+.95,D*.05+.55)]; [s.b.box((x+q,h+.8,-D*.05),(.05,1.6,.05),'demir') for q in(-.7,.7)]
            if r.random()<.6: s.ex.append(tube([(W*.3,h,D*.25),(W*.3,h+3.4,D*.25)],.02,5,'demir')); [b.box((W*.3,h+2.6+.2*i,D*.25),(1.1-.15*i,.02,.02),'demir') for i in range(4)]
    def build(s,g0,shop,open_sides):
        s.pr=[];s.front=[]; s.face('f',True,g0,shop); s.face('b',False,g0,False)
        for k in 'lr': s.face(k,k in open_sides,g0,False)
        s.roof(g0); return s.b.out()+s.ex
def place():
    nodes=[];props=[];cols=[];used=[];shopfronts=[]
    park=max((b for b in blocks if b.centroid.x<-20 and b.centroid.y>20 and b.centroid.x>-110),key=lambda b:b.area)
    def run(ring_poly,inside,outward,depthmax,skip=None):
        c=ring_poly; L=c.length; s=0.; miss=0
        while s<L-6:
            W=R.uniform(10.5,16.5); D=R.uniform(10,12.5); p0=np.array(c.interpolate(s).coords[0]); p1=np.array(c.interpolate(min(s+W,L)).coords[0]); t=p1-p0
            if np.linalg.norm(t)<W*.93: s+=2.0; continue
            t=nrm(t); mid=(p0+p1)/2; n=np.array([t[1],-t[0]]); 
            if not outward(mid,n): n=-n
            # n: sokağa bakan yön
            off=0.15; ce=mid-n*(D/2+off); q=np.array([ce+t*a*W/2+n*b*D/2 for a,b in((-1,-1),(1,-1),(1,1),(-1,1))]); pg=Polygon(q)
            if not inside.buffer(.35).contains(pg) or any(pg.buffer(-.12).intersects(u) for u in used) : s+=1.5; continue
            near=[u for u in used if u.distance(pg)<.6]; used.append(pg); fl=R.choice([3,4,4,5,5,6]); ry=math.degrees(math.atan2(n[0],n[1])); hs=[float(H(*k)) for k in q]; gy=float(H(*(mid)))+.16; g0=gy-min(hs)+.6
            shop=R.random()<(.62 if min(LineString(ST['cadde'][0]).distance(Point(*mid)),99)<14 else .28); b=Bld(W-.02,D,fl,0,R); opens='' if len(near)>=2 else 'lr' if not near else ('l' if R.random()<.5 else 'r')
            ms=xf(b.build(g0,shop,opens),ce[0],gy,ce[1],ry); i=len(nodes); nodes.append((f'bina_{i:03d}',(ce[0],gy,ce[1]),ms)); cols.append(dict(x=ce[0],y=gy+b.h/2,z=ce[1],ry=ry,sx=W,sy=b.h+2,sz=D)); Rm=rotm('y',ry)
            for nm,fr,u,v in b.pr: O,U,N,_=fr; pw=Rm@(O+U*u+np.array([0,v,0])+N*.02)+[ce[0],gy,ce[1]]; nn=Rm@N; props.append(dict(p=nm,x=pw[0],y=pw[1],z=pw[2],ry=math.degrees(math.atan2(nn[0],nn[2])),k='s'))
            for sg,cl,u,sw in b.front: pw=Rm@np.array([-W/2+u,0,D/2])+[ce[0],gy,ce[1]]; shopfronts.append((sg,cl,pw,n,t,sw))
            s+=W+(0 if R.random()<.8 else R.uniform(2.5,4.5))
    for bl in blocks:
        if bl.equals(park): continue
        inner=bl.buffer(-.2); run(LineString(bl.exterior.coords),inner,lambda m,n,bl=bl:not bl.contains(Point(*(m+n*1.0))),12)
    og=Polygon(paved.exterior); out_area=outer; run(LineString(og.exterior.coords),out_area,lambda m,n:og.contains(Point(*(m+n*1.5))),12)
    return nodes,props,cols,used,shopfronts,park
def ribbon(line,w,dy,mat,uvs=1.,dash=None,off=0.):
    p=np.array(LineString(line).segmentize(1.0).coords); t=nrm(np.gradient(p,axis=0)); q=np.c_[t[:,1],-t[:,0]]; p=p+q*off; L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]; a=p-q*w/2;b=p+q*w/2; V=np.vstack([np.c_[a[:,0],H(a[:,0],a[:,1])+dy,a[:,1]],np.c_[b[:,0],H(b[:,0],b[:,1])+dy,b[:,1]]]); n=len(p); i=np.arange(n-1); 
    if dash: i=i[(L[:-1]%(dash[0]+dash[1]))<dash[0]]
    return orient(Mesh(V,np.vstack([HN(a[:,0],a[:,1]),HN(b[:,0],b[:,1])]),np.vstack([np.c_[i,i+1,i+1+n],np.c_[i,i+1+n,i+n]]),np.vstack([np.c_[np.zeros(n),L],np.c_[np.full(n,w),L]])*uvs,mat))
def patch(cx,cz,ry,w,l,dy,mat,uv=None,n=4):
    a=np.radians(ry); t=np.array([np.sin(a),np.cos(a)]); s_=np.array([np.cos(a),-np.sin(a)]); P=np.array([[np.array([cx,cz])+s_*(i/n-.5)*w+t*(j/n-.5)*l for j in range(n+1)] for i in range(n+1)]); Y=H(P[...,0],P[...,1])+dy; U=np.array([[(i/n,j/n) for j in range(n+1)] for i in range(n+1)]).reshape(-1,2); U=U if uv is None else U*np.array(uv); g=grid(np.stack([P[...,0],Y,P[...,1]],-1),mat,uv=U); 
    if g.n[:,1].mean()<0: g.flip()
    return orient(g)
def park_yerleri(gecit,dogus,kasis):
    """Kaldırım kenarında duran arabaların yerleri (sabit tohum). Ara sokakta tek yana, caddede seyrek iki yana.
    Kavşak ağzı, yaya geçidi, kasis, drift alanı girişi ve oyuncunun doğduğu yer boş kalır; çevre yolu dar, orada araba durmaz.
    Üçte biri iki tekeri kaldırımda durur, aralıklar ve açılar cetvel gibi değildir."""
    Q=random.Random(47); out=[]; dolu=[]
    RENK=[('E4E3DE',26),('B4B7BA',18),('6E7276',14),('1B1C1F',18),('F2F1EC',8),('8E1F1C',5),('233F6B',5),('B9A98A',6)]
    for ad,yan,ara in (('cadde',1,26),('cadde',-1,26),('s1',1,13),('s2',-1,13),('s3',1,13),('s4',1,16),('s5',-1,13),('s6',1,13),('s7',-1,13),('s8',1,16)):
        p,w=ST[ad]; ln=LineString(p); diger=unary_union([LineString(q).buffer(v/2) for q,v in LINES if not np.array_equal(q,p)]+[Point(0,0).buffer(19)]); s=9.
        while s<ln.length-9:
            e=np.array(ln.interpolate(s).coords[0]); b=np.array(ln.interpolate(s+.5).coords[0]); t=nrm(b-e); n=np.array([t[1],-t[0]])*yan
            usul=ad!='cadde' and Q.random()<.36; c=e+n*(w/2-(.28 if usul else 1.10)+Q.uniform(-.16,.06)); P=Point(*c); s+=1.2
            if diger.distance(P)<13 or lotgate.distance(P)<9 or LOT.distance(P)<5: continue
            if np.linalg.norm(c-dogus)<30 or any(np.linalg.norm(c-np.array(g[0]))<8 for g in gecit) or any(np.linalg.norm(c-k)<6 for k in kasis): continue
            if any(np.linalg.norm(c-q)<5.0 for q in dolu): continue
            if Q.random()<.42: s+=Q.uniform(5,ara); continue
            if usul and any(np.linalg.norm(c-np.array([k['x'],k['z']]))<max(k['sx'],k['sz'])/2+2.3 for k in park_engel): continue
            d=t*yan; ry=math.degrees(math.atan2(d[0],d[1]))+Q.gauss(0,2.4 if usul else 1.7)
            # iki teker kaldırımda: araba .14 m'lik bordüre yan yatar (iz genişliği 1,45 m), ortası yarısı kadar yükselir
            nn=HN(*c); nn=nrm(nn-np.array([n[0],0,n[1]])*(.14/1.45)) if usul else nn
            dolu.append(c); out.append(dict(x=float(c[0]),y=float(H(*c))+(.07 if usul else 0),z=float(c[1]),ry=float(ry),nx=float(nn[0]),ny=float(nn[1]),nz=float(nn[2]),i=Q.randrange(1000),renk=Q.choices([r for r,_ in RENK],[k for _,k in RENK])[0],kaldirim=usul))
            s+=4.4+abs(Q.gauss(0,.9))
    # en çok 60: fazlası sokağa eşit dağılarak çıkar
    while len(out)>58: out.pop(Q.randrange(len(out)))
    print('park etmiş araba',len(out),'kaldırımda',sum(o['kaldirim'] for o in out)); return out
def main():
    import os,sys,pickle; pk='out/place.pkl'
    if os.path.exists(pk) and '--yeni' not in sys.argv: dat,st=pickle.load(open(pk,'rb')); R.setstate(st)
    else: dat=place(); pickle.dump((dat,R.getstate()),open(pk,'wb'))
    nodes,props,cols,used,fronts,park=dat; G_=0; print('bina',len(nodes),'park alanı',round(park.area)); G=[]
    import city_alan; al=city_alan.kur(sys.modules[__name__],LOT.buffer(-1.5).intersection(road))
    lotp=LOT.buffer(-1.5); roadA=road.difference(lotp); G.append(('zemin_yol',(0,0,0),[surf(roadA,0,'asfalt',7.)]+al.zemin)); G.append(('zemin_kaldirim',(0,0,0),[surf(walk.buffer(-.0),.14,'parke',5.),curbs(road)])); 
    kucuk=[q for q in map(Polygon,paved.interiors) if q.area<=300 and not q.contains(Point(0,0))]; inn=[b for b in blocks if not b.equals(park)]; G.append(('zemin_arsa',(0,0,0),[surf(unary_union(inn+kucuk),.13,'beton',25.),surf(outer,.13,'toprak',60.)])); pth=unary_union([LineString([park.centroid.coords[0],p]).buffer(1.3) for p in np.array(park.exterior.coords)[::max(1,len(park.exterior.coords)//7)]]+[park.centroid.buffer(7)]).intersection(park); G.append(('zemin_park',(0,0,0),[surf(park.difference(pth),.15,'cim',8.),surf(pth,.16,'parke2',6.),surf(isl_in,.24,'cim',2.)]))
    # çizgiler
    mk=[]; keep=lambda ln:ln
    def lane(p,w,dash,off=0,ww=.12):
        ln=LineString(p); others=unary_union([LineString(q).buffer(v/2+4) for q,v in LINES if not np.array_equal(q,p)]+[Point(0,0).buffer(23)]); d=ln.difference(others); 
        for g in(d.geoms if hasattr(d,'geoms') else [d]):
            if g.length>6: mk.append(ribbon(np.array(g.coords),ww,.012,'cizgi',1.,dash,off))
    lane(ST['cadde'][0],13,None,.12);lane(ST['cadde'][0],13,None,-.12); lane(ST['cadde'][0],13,(3,5),3.25);lane(ST['cadde'][0],13,(3,5),-3.25); lane(LINES[0][0],9.5,(3,5))
    cross=[]
    for (p,w) in LINES[1:]:
        ln=LineString(p); 
        for s in(0,ln.length):
            for d in(0,):
                e=ln.interpolate(s); oth=unary_union([LineString(q).buffer(v/2) for q,v in LINES if not np.array_equal(q,p)]+[Point(0,0).buffer(19)]); k=0
                while k<40:
                    k+=.5; q=ln.interpolate(k if s==0 else ln.length-k)
                    if oth.distance(q)>3.4: break
                a=ln.interpolate((k if s==0 else ln.length-k)+.5); b=ln.interpolate((k if s==0 else ln.length-k)-.5); t=nrm(np.array(a.coords[0])-np.array(b.coords[0])); n=np.array([t[1],-t[0]]); ry=math.degrees(math.atan2(t[0],t[1])); c=np.array(q.coords[0]); m=int((w-.8)/1.0)
                for i in range(m): cc=c+n*(-(m-1)/2+i)*1.0; mk.append(patch(cc[0],cc[1],ry,.5,3.0,.012,'cizgi',(.5,3)))
                sg=1 if s==0 else -1; cc=c+t*sg*2.6+n*sg*(w/4); mk.append(patch(cc[0],cc[1],ry,w/2-.5,.35,.012,'cizgi',(3,.35))); cross.append((c,t*sg,n*sg,w))
    lc=np.array(LOT.centroid.coords[0]); la=1.5
    mk+=al.cizgi
    # kasisler (fiziği olan)
    hump=[]; hp=[('s1',.45),('s2',.6),('s3',.4),('s5',.5),('s6',.45),('s8',.30),('s4',.18),('s4',.82),('s7',.3)]
    for k,f in hp:
        p,w=ST[k]; ln=LineString(p); e=ln.interpolate(f,normalized=True); a=ln.interpolate(f+.004,normalized=True); t=nrm(np.array(a.coords[0])-np.array(e.coords[0])); n=np.array([t[1],-t[0]]); X=np.linspace(-w/2+.15,w/2-.15,16); S_=np.linspace(-.95,.95,15); P=[]
        for x in X: P.append([(lambda q:(q[0],float(H(*q))+.075*math.cos(s_/.95*math.pi/2)**1.3+.004,q[1]))(np.array(e.coords[0])+n*x+t*s_) for s_ in S_])
        U=np.array([[(x,s_) for s_ in S_] for x in X]).reshape(-1,2); g=grid(np.array(P),'kasis',uv=U); 
        if g.n[:,1].mean()<0:g.flip()
        hump.append(orient(g))
    G.append(('zemin_kasis',(0,0,0),hump)); G.append(('cizgiler',(0,0,0),mk))
    # onarım yamaları, rögarlar
    pt=[]
    for p,w in LINES:
        ln=LineString(p); s=8.
        while s<ln.length-8:
            e=ln.interpolate(s);a=ln.interpolate(s+.5);t=nrm(np.array(a.coords[0])-np.array(e.coords[0]));n=np.array([t[1],-t[0]]);o=R.uniform(-w/2+1.4,w/2-1.4);c=np.array(e.coords[0])+n*o;ry=math.degrees(math.atan2(t[0],t[1])); r=R.random()
            if r<.45: ww,ll=R.uniform(.9,2.0),R.uniform(1.6,7.0); pt.append(patch(c[0],c[1],ry+R.choice([0,0,90]),ww,ll,.004,'yama',(ww/3,ll/3)))
            elif r<.75: props.append(dict(p='water_manhole_cover',x=c[0],y=float(H(*c))-.052,z=c[1],ry=R.uniform(0,360),k='g'))
            else: ww=R.uniform(1.2,2.6); pt.append(patch(c[0],c[1],R.uniform(0,360),ww,ww,.006,'leke'))
            s+=R.uniform(9,22)
    G.append(('yamalar',(0,0,0),pt))
    # direkler, lambalar, ağaçlar, eşyalar
    lamps=[];poles=[];built=unary_union(used)
    def along(p,w,step,off,start=0.):
        ln=LineString(p); s=start
        while s<ln.length:
            e=np.array(ln.interpolate(s).coords[0]); a=np.array(ln.interpolate(min(s+.5,ln.length)).coords[0]); b=np.array(ln.interpolate(max(s-.5,0)).coords[0]); t=nrm(a-b); n=np.array([t[1],-t[0]]); yield s,e,t,n; s+=step
    okw=lambda c,m=.35:walk.buffer(-.05).contains(Point(*c)) and road.distance(Point(*c))>m
    taken=[]
    def free(c,d): return all((c[0]-q[0])**2+(c[1]-q[1])**2>d*d for q in taken)
    for (p,w) in LINES:
        big=w>9; k=0
        for s,e,t,n in along(p,w,27 if big else 24,0,12):
            sg=1 if k%2==0 else -1; k+=1; c=e+n*sg*(w/2+.55)
            if okw(c) and free(c,6): taken.append(c); lamps.append((c,-n*sg,8.2 if big else 6.4))
    for nm in('s1','s2','s3','s4','s5','s6','s8'):
        p,w=ST[nm]; prev=None
        for s,e,t,n in along(p,w,21,0,14):
            c=e+n*(w/2+2.15)
            if okw(c,.3) and free(c,1.5): 
                taken.append(c); poles.append(c)
                if prev is not None and np.linalg.norm(c-prev)<48:
                    for j,(dx,dy) in enumerate(((-.45,7.1),(0,7.3),(.45,7.1),(.05,6.2))):
                        A=np.array([prev[0]+n[0]*dx,H(*prev)+dy,prev[1]+n[1]*dx]);B2=np.array([c[0]+n[0]*dx,H(*c)+dy,c[1]+n[1]*dx]); u=np.linspace(0,1,9); W_=A+(B2-A)*u[:,None]; W_[:,1]-=.55*4*u*(1-u)*(1.2 if j==3 else 1); G_w.append(tube(W_,.011 if j<3 else .02,4,'kablo',caps=False))
                prev=c
            else: prev=None
    fur=[]
    for c in poles:
        y=float(H(*c)); fur+= [revolve([(0,.15),(7.6,.095),(7.62,1e-4)],12,'y','betondirek').move(c[0],y,c[1]),rbox(1.15,.09,.09,.01,1,'demir').move(c[0],y+7.05,c[1])]+[cyl(.035,.12,8,'y','canak').move(c[0]+dx,y+7.15,c[1]) for dx in(-.45,.45)]
    lj=[]
    for c,d,h in lamps:
        y=float(H(*c)); a=np.array([c[0],y,c[1]]); D3=np.array([d[0],0,d[1]]); fur+= [revolve([(0,.09),(.6,.085),(.62,.06),(h,.042)],12,'y','lambadirek').move(*a),tube([a+[0,h-.1,0],a+[0,h+.25,0]+D3*.25,a+[0,h+.42,0]+D3*.9,a+[0,h+.45,0]+D3*1.6],.032,8,'lambadirek')]; ry=math.degrees(math.atan2(d[0],d[1])); q=a+[0,h+.42,0]+D3*1.85; fur+= [rbox(.24,.10,.62,.03,2,'lambadirek').rot('y',ry).move(*q),rbox(.18,.02,.46,.008,1,'lambacam').rot('y',ry).move(q[0],q[1]-.05,q[2])]; lj.append(dict(x=q[0],y=q[1]-.12,z=q[2]))
    G.append(('direkler',(0,0,0),fur)); G.append(('kablolar',(0,0,0),G_w))
    def prop(p,c,ry,k='s',dy=.14,s=1.): props.append(dict(p=p,x=float(c[0]),y=float(H(*c))+dy,z=float(c[1]),ry=float(ry),k=k,s=s)); taken.append(np.array(c[:2]))
    tree=lambda c,s:prop('agac%d'%R.randrange(3),c,R.uniform(0,360),'t',.10,s)
    for (p,w) in [LINES[0],ST['cadde']]:
        for sg in(-1,1):
            for s,e,t,n in along(p,w,13.5,0,6 if sg>0 else 12):
                c=e+n*sg*(w/2+.95)
                if okw(c,.6) and free(c,4.5) and R.random()<.8: tree(c,R.uniform(.75,1.05))
    for i in range(400):
        x0,z0,x1,z1=park.bounds; c=np.array([R.uniform(x0,x1),R.uniform(z0,z1)])
        if park.buffer(-2.5).contains(Point(*c)) and pth.distance(Point(*c))>1.2 and free(c,6.5): tree(c,R.uniform(.9,1.35))
    tree(np.array([0.,0.]),1.5); pc=np.array(park.centroid.coords[0])
    for i in range(8): a=i*math.pi/4+.2; prop('painted_wooden_bench' if i%2 else 'modular_street_seating_x',pc+np.array([math.sin(a),math.cos(a)])*5.6,math.degrees(a)+180,'s',.17) if i%2 else prop('painted_wooden_bench',pc+np.array([math.sin(a),math.cos(a)])*5.6,math.degrees(a)+180,'s',.17)
    for i in range(260):
        x0,z0,x1,z1=outer.bounds; c=np.array([R.uniform(x0,x1),R.uniform(z0,z1)])
        if outer.buffer(-2).contains(Point(*c)) and built.distance(Point(*c))>4 and free(c,8): tree(c,R.uniform(1.0,1.6))
    for bl in inn:
        for i in range(14):
            x0,z0,x1,z1=bl.bounds; c=np.array([R.uniform(x0,x1),R.uniform(z0,z1)])
            if bl.contains(Point(*c)) and built.distance(Point(*c))>3 and free(c,6): tree(c,R.uniform(.8,1.2))
    small=['metal_trash_can','trashbag','utility_box_01','utility_box_02','power_box_01','planter_box_02','potted_plant_01','wooden_crate_01','cardboard_box_01','plastic_crate_01','old_tyre']
    for (p,w) in LINES:
        for s,e,t,n in along(p,w,11,0,5):
            sg=R.choice([-1,1]); kd=R.choice(small); c=e+n*sg*(w/2+2.15)
            if okw(c,.4) and free(c,1.6) and R.random()<.62:
                ry=math.degrees(math.atan2(-n[0]*sg,-n[1]*sg)); fixd=kd.startswith(('utility','power','planter','metal_trash')); prop(kd,c,ry+(0 if fixd else R.uniform(-60,60)),'s' if fixd else 'd')
    for sg,cl,pw,n,t,sw in fronts:
        if cl: continue
        base=np.array([pw[0],pw[2]])
        if sg in(3,4,12):   # kıraathane, çay ocağı, dönerci: sandalye
            for i in range(3): c=base+n*R.uniform(.8,1.5)+t*R.uniform(-sw*.4,sw*.4); (free(c,.75) and okw(c,.3)) and prop('plastic_monobloc_chair_01',c,R.uniform(0,360),'d')
        elif sg in(1,10): 
            for i in range(4): c=base+n*R.uniform(.35,.7)+t*(-sw*.35+i*.5); prop('plastic_crate_01',c,R.uniform(-8,8)+math.degrees(math.atan2(n[0],n[1])),'d')
        elif sg==2:
            for i in range(3): c=base+n*.5+t*(sw*.2+i*.18); prop('old_tyre',c,0,'d')
        elif R.random()<.4: c=base+n*.8+t*sw*.35; prop('standing_chalkboard_01',c,math.degrees(math.atan2(n[0],n[1])),'d')
    # dükkân önü: işe göre tezgâh, masa ya da ayaklı tabela. Hepsi duvardan en çok 1,25 m, kaldırımın kalanı ve yol boş.
    rr=random.Random(31); onu=[]
    for sg,cl,pw,n,t,sw in fronts:
        if cl: continue
        base=np.array([pw[0],pw[2]]); ry=math.degrees(math.atan2(n[0],n[1])); x_=np.array([math.cos(math.radians(ry)),-math.sin(math.radians(ry))]); ms=[]
        def koy(m,x,z=0.,don=0.):
            c=base+x_*x+n*z; ms.extend(q.rot('y',ry+don).move(c[0],float(H(*c))+.14,c[1]) for q in m); return c
        def engel(c,sx,sy,sz): cols.append(dict(x=float(c[0]),y=float(H(*c))+.14+sy/2,z=float(c[1]),ry=ry,sx=sx,sy=sy,sz=sz)); taken.append(c)
        if sg in SERGI:
            w=min(2.3,sw*.5); x=(sw*.5-w*.5-.35)*rr.choice([-1,1]); koy(sergi(w,atlas(sg,*SERGI[sg])),x); engel(base+x_*x+n*.7,w,1.,.9)
        elif sg in(3,4,12):
            for i in(-1,1): x=i*sw*.24; koy(masa(rr),x,.8,rr.uniform(-8,8)); engel(base+x_*x+n*.8,.6,.74,.6)
        if sg not in(1,3,12) and rr.random()<.55: koy(ayakli(sg),sw*.36*rr.choice([-1,1]) if sg not in SERGI else 0,1.0,rr.uniform(-14,14))
        if ms: onu.append((sg,pw,ms))
    for sg,pw,ms in onu: nodes.append(('onu',(pw[0],0,pw[2]),ms))
    print('dükkân önü',len(onu),'/',len(fronts))
    a=np.radians(la)
    for i in range(16):
        side=R.choice([-1,1]); x=R.uniform(-36,36); c=lc+np.array([x*np.cos(a)-side*37*np.sin(a),x*np.sin(a)+side*37*np.cos(a)]); prop('concrete_road_barrier_02',c,R.choice([0,0,4,-6]),'s',0) if free(c,2.2) else None
    # tabelalar (levha)
    sg_=[]
    for i,(c,t,n,w) in enumerate(cross):
        k=0 if i%2==0 else R.choice([1,2,3]); q=c+t*3.2+n*(w/2+.45); 
        if not okw(q,.2): continue
        y=float(H(*q)); ry=math.degrees(math.atan2(t[0],t[1])); sg_+= [cyl(.028,2.5,10,'y','alu2').move(q[0],y+1.25,q[1])]; g=patch_v(.62,.62,k); sg_.append(g.rot('y',ry).move(q[0]+t[0]*.035,y+2.35,q[1]+t[1]*.035)); bk=patch_v(.62,.62,7); sg_.append(bk.rot('y',ry+180).move(q[0]+t[0]*.030,y+2.35,q[1]+t[1]*.030)); taken.append(q)
    G.append(('levhalar',(0,0,0),sg_))
    # bahçe duvarları: dış halka açıklıkları
    og=LineString(Polygon(paved.exterior).buffer(.4).exterior.coords); gaps=og.difference(built.buffer(.6)); wl=[]
    for g in(gaps.geoms if hasattr(gaps,'geoms') else [gaps]):
        if g.length<.5: continue
        pts=np.array(g.segmentize(2.).coords)
        for i in range(len(pts)-1):
            a_,b_=pts[i],pts[i+1]; L=np.linalg.norm(b_-a_); m=(a_+b_)/2; ry=math.degrees(math.atan2((b_-a_)[0],(b_-a_)[1])); y=float(H(*m)); wl+= [rbox(.22,2.6,L+.02,.01,1,'w_gri').rot('y',ry).move(m[0],y+.9,m[1]),rbox(.32,.08,L+.02,.01,1,'mermer').rot('y',ry).move(m[0],y+2.24,m[1])]; cols.append(dict(x=m[0],y=y+2.,z=m[1],ry=ry,sx=.3,sy=6.,sz=L+.1))
    G.append(('duvarlar',(0,0,0),wl))
    props[:]=[q for q in props if q['p']!='concrete_road_barrier_02']  # eski rastgele bariyerlerin yerini city_alan aldı
    nodes.append(('alan',(lc[0],0,lc[1]),al.esya)); props+=al.props; cols+=al.cols; save('out/alan.ymesh',[('duba',(0,0,0),city_alan.duba())],{})
    for c in poles: cols.append(dict(x=c[0],y=float(H(*c))+3,z=c[1],ry=0,sx=.26,sy=6,sz=.26))
    for c,d,h in lamps: cols.append(dict(x=c[0],y=float(H(*c))+3,z=c[1],ry=0,sx=.18,sy=6,sz=.18))
    global park_engel; park_engel=[k for k in cols if k['sx']<9]+[dict(x=q['x'],z=q['z'],sx=.6,sz=.6) for q in props if q['p']!='water_manhole_cover' and q['k']!='s']
    parkli=park_yerleri(cross,np.array([-62.,-12.]),[np.array(LineString(ST[k][0]).interpolate(f,normalized=True).coords[0]) for k,f in hp])
    sp=np.array([-60.,-8.]); ln=LineString(ST['cadde'][0]); s=ln.project(Point(*sp)); a_=np.array(ln.interpolate(s).coords[0]);b_=np.array(ln.interpolate(s+1).coords[0]); t=nrm(b_-a_); n=np.array([t[1],-t[0]]); sp=a_+n*4.6
    meta=dict(props=props,cols=cols,parkli=parkli,projeler=al.isik,lamps=lj,spawn=dict(x=float(sp[0]),y=float(H(*sp))+.1,z=float(sp[1]),ry=float(math.degrees(math.atan2(t[0],t[1])))),lot=dict(x=float(lc[0]),y=float(H(*lc)),z=float(lc[1])),park=dict(x=float(pc[0]),y=float(H(*pc)),z=float(pc[1])),ring=[[float(q[0]),float(H(*q)),float(q[1])] for q in RING[::4]])
    n1=save('out/city_ground.ymesh',G,{}); cell={}
    # İnce parçalar (doğrama, çanak, saksı, demir) üçgenlerin üçte ikisi ama uzaktan görünmez: ayrı ve küçük bölmelere konur,
    # oyun bunları uzaklığa göre çizmez (Goruntu.cs, ince parça uzaklığı).
    ince={'pvc','pvcb','canak','saksi','demir','alu2','boru','gunes','bez1','bez2','bez3','bez4'}
    for nm,pv,ms in nodes:
        for m in ms: d=m.mat in ince; k=28. if d else 55.; cell.setdefault(('ince' if d else 'binalar',k,int(pv[0]//k),int(pv[2]//k)),[]).append(m)
    n2=save('out/city_bld.ymesh',[(f'{ad}_{a}_{b}',(a*k+k/2,0,b*k+k/2),ms) for (ad,k,a,b),ms in cell.items()],{}); json.dump(meta,open('out/city.json','w'),default=float); print('zemin üçgen',n1,'bina üçgen',n2,'eşya',len(props),'çarpışma',len(cols),'lamba',len(lj))
# dükkân önü tezgâhı: vitrin resminin hangi satırı sergilenir (o dükkânın karesinde soldan, alttan başlayan oranlar)
SERGI={0:(.06,.42,.94,.60),1:(.04,.10,.96,.66),6:(.04,.05,.96,.40),8:(.04,.05,.96,.38),10:(.04,.20,.66,.68),14:(.06,.05,.94,.40)}
def atlas(sg,u0,v0,u1,v1): a=(sg%3)/3; b=1-(sg//3+1)/6; return [(a+u1/3,b+v0/6),(a+u0/3,b+v0/6),(a+u0/3,b+v1/6),(a+u1/3,b+v1/6)]
def dort(P,uv,mat): P=np.array(P,float); n=nrm(np.cross(P[1]-P[0],P[2]-P[0])); return orient(Mesh(P,np.tile(n if n[2]>0 else -n,(4,1)),[[0,1,2],[0,2,3]],uv,mat))
def sergi(w,uv):
    h=w/2; g=[]
    def tahta(sx,sy,sz,x,y,z,ax=0): g.append(rbox(sx,sy,sz,.008,1,'g_ahsap').rot('x',ax).move(x,y,z))
    al,on,ar=.46,1.08,.32; yu=1.02; eg=math.degrees(math.atan2(yu-al,on-ar)); L=math.hypot(yu-al,on-ar)
    tahta(w,.03,L,0,(al+yu)/2-.02,(on+ar)/2,eg)
    for x in(-h+.02,h-.02): tahta(.04,.09,L+.02,x,(al+yu)/2+.02,(on+ar)/2,eg); tahta(.05,al,.05,x,al/2,on-.04); tahta(.05,yu,.05,x,yu/2,ar+.03)
    tahta(w,.14,.03,0,al-.01,on+.01); tahta(w,.05,.03,0,.14,on-.04)
    g.append(dort([(-h+.04,al+.015,on-.01),(h-.04,al+.015,on-.01),(h-.04,yu+.015,ar+.01),(-h+.04,yu+.015,ar+.01)],uv,'vitrin')); return g
def ayakli(sg):
    g=[]
    for k,(z,ax) in enumerate(((.16,-12),(-.16,12))):
        g.append(rbox(.62,.98,.03,.008,1,'demir').rot('x',ax).move(0,.50,z))
    q=dort([(-.28,-.10,.02),(.28,-.10,.02),(.28,.12,.02),(-.28,.12,.02)],atlas(sg,.01,.03,.99,.97),'tabela').rot('x',-12).move(0,.72,.16); g.append(q); return g
def masa(r):
    g=[rbox(.68,.03,.68,.012,1,r.choice(['bez2','bez3','g_ahsap'])).move(0,.72,0)]+[rbox(.035,.71,.035,.005,1,'demir').move(x,.355,z) for x in(-.29,.29) for z in(-.29,.29)]
    for i in range(3): x,z=r.uniform(-.22,.22),r.uniform(-.22,.22); g+= [revolve([(0,.045),(.006,.052),(.01,.03)],12,'y','canak').move(x,.735,z),revolve([(0,.018),(.03,.017),(.07,.026),(.071,1e-4)],10,'y','saksi').move(x,.743,z)]
    return g
def patch_v(w,h,k):
    u=(k%4)/4;v=1-(k//4+1)/2; return orient(Mesh([[-w/2,-h/2,0],[w/2,-h/2,0],[w/2,h/2,0],[-w/2,h/2,0]],np.tile([0,0,1.],(4,1)),[[0,1,2],[0,2,3]],[[u+.25,v],[u,v],[u,v+.5],[u+.25,v+.5]],'levha'))
G_w=[]
if __name__=='__main__': main()
