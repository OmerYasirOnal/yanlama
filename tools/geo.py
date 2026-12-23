"""Küçük geometri kütüphanesi. Eksenler Unity ile aynı: x sağ, y yukarı, z ileri (metre)."""
import numpy as np, json, struct
from skimage import measure
import mapbox_earcut as earcut
F=np.float64
def nrm(a): return a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1e-12)
class Mesh:
    def __init__(s,v,n,f,uv=None,mat='paint'):
        s.v=np.asarray(v,F).reshape(-1,3); s.n=np.asarray(n,F).reshape(-1,3); s.f=np.array(f,np.int64).reshape(-1,3)
        s.uv=boxuv(s.v,s.n) if uv is None else np.asarray(uv,F).reshape(-1,2); s.mat=mat
    def copy(s,mat=None): return Mesh(s.v.copy(),s.n.copy(),s.f.copy(),s.uv.copy(),mat or s.mat)
    def compact(s):
        u,i=np.unique(s.f.ravel(),return_inverse=True); return Mesh(s.v[u],s.n[u],i.reshape(-1,3),s.uv[u],s.mat)
    def move(s,x=0,y=0,z=0): s.v=s.v+np.array([x,y,z],F); return s
    def scale(s,x,y=None,z=None):
        y=x if y is None else y; z=x if z is None else z; k=np.array([x,y,z],F)
        s.v=s.v*k; s.n=nrm(s.n/k)
        if x*y*z<0: s.f=s.f[:,::-1]
        return s
    def rot(s,axis,deg):
        R=rotm(axis,deg); s.v=s.v@R.T; s.n=s.n@R.T; return s
    def mirror(s): return s.copy().scale(-1,1,1)
    def flip(s): s.n=-s.n; s.f=s.f[:,::-1]; return s
    def offset(s,d): s.v=s.v+s.n*(d if np.isscalar(d) else np.asarray(d)[:,None]); return s
    def tint(s,m): s.mat=m; return s
def rotm(axis,deg):
    a=np.radians(deg); c,s_=np.cos(a),np.sin(a)
    return {'x':np.array([[1,0,0],[0,c,-s_],[0,s_,c]]),'y':np.array([[c,0,s_],[0,1,0],[-s_,0,c]]),'z':np.array([[c,-s_,0],[s_,c,0],[0,0,1]])}[axis]
def boxuv(v,n):
    a=np.abs(n); k=np.argmax(a,1); uv=np.empty((len(v),2))
    uv[:,0]=np.where(k==0,v[:,2],v[:,0]); uv[:,1]=np.where(k==1,v[:,2],v[:,1]); return uv
def orient(m):
    a,b,c=(m.v[m.f[:,i]] for i in range(3)); g=np.cross(b-a,c-a); d=(g*(m.n[m.f].sum(1))).sum(1)
    m.f[d<0]=m.f[d<0][:,::-1]; return m
def merge(ms,mat=None):
    ms=[m for m in ms if m is not None and len(m.f)]
    if not ms: return None
    o=np.cumsum([0]+[len(m.v) for m in ms[:-1]])
    return Mesh(np.vstack([m.v for m in ms]),np.vstack([m.n for m in ms]),np.vstack([m.f+k for m,k in zip(ms,o)]),np.vstack([m.uv for m in ms]),mat or ms[0].mat)
def both(m): return merge([m,m.mirror()],m.mat)
# ---- temel parçalar
def rbox(sx,sy,sz,r=0.01,seg=3,mat='plastic'):
    """Kenarı yuvarlatılmış kutu, tam normaller."""
    h=np.array([sx,sy,sz],F)/2; r=min(r,h.min()*0.999); inn=h-r
    t=np.tan(np.linspace(-np.pi/4,np.pi/4,2*seg+1)) if seg>0 else np.array([-1.,1.])
    V=[];Q=[];N=[];o=0; k=len(t)
    for ax in range(3):
        for sg in(-1,1):
            a,b=np.meshgrid(t,t,indexing='ij'); p=np.empty((k,k,3)); p[...,ax]=sg; p[...,(ax+1)%3]=a; p[...,(ax+2)%3]=b
            d=nrm(p); s_=np.where(np.abs(p)<1e-9,0,np.sign(p)); 
            # iç kutuya izdüşüm: her eksende köşe kutucuğu
            c=np.empty_like(p); c[...,ax]=sg*inn[ax]
            for q,g in(((ax+1)%3,a),((ax+2)%3,b)): c[...,q]=np.where(g>0,1,np.where(g<0,-1,0))*inn[q]
            V.append((c+d*r).reshape(-1,3)); N.append(d.reshape(-1,3))
            i=np.arange(k*k).reshape(k,k)+o; q1=np.stack([i[:-1,:-1],i[1:,:-1],i[1:,1:]],-1).reshape(-1,3); q2=np.stack([i[:-1,:-1],i[1:,1:],i[:-1,1:]],-1).reshape(-1,3)
            Q+= [q1,q2]; o+=k*k
    return orient(Mesh(np.vstack(V),np.vstack(N),np.vstack(Q),mat=mat))
def revolve(prof,seg=48,axis='x',mat='metal',sharp=30,a0=0,a1=360):
    """prof: (a: eksen boyunca, r: yarıçap) noktaları; keskin kırıklarda normal bölünür."""
    P=np.asarray(prof,F); d=np.diff(P,axis=0); keep=np.r_[True,np.linalg.norm(d,axis=1)>1e-7]; P=P[keep]; d=np.diff(P,axis=0); sn=nrm(np.c_[-d[:,1],d[:,0]])
    A=[];R=[];NN=[];segs=[]
    for i in range(len(d)):
        n0=sn[i];n1=sn[i]
        if i>0 and sn[i-1]@sn[i]>np.cos(np.radians(sharp)): n0=nrm(sn[i-1]+sn[i])
        if i<len(d)-1 and sn[i+1]@sn[i]>np.cos(np.radians(sharp)): n1=nrm(sn[i+1]+sn[i])
        k=len(A); A+=[P[i,0],P[i+1,0]];R+=[P[i,1],P[i+1,1]];NN+=[n0,n1];segs.append((k,k+1))
    A=np.array(A);R=np.array(R);NN=np.array(NN); full=abs(a1-a0-360)<1e-6
    th=np.radians(np.linspace(a0,a1,seg+1)); c,s_=np.cos(th)[:,None],np.sin(th)[:,None]
    V=np.stack([np.broadcast_to(A,(seg+1,len(A))),R*c,R*s_],-1); N=np.stack([np.broadcast_to(NN[:,0],(seg+1,len(A))),NN[:,1]*c,NN[:,1]*s_],-1)
    L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(np.c_[A,R],axis=0),axis=1))]
    U=np.stack([np.broadcast_to(th[:,None]/(2*np.pi),(seg+1,len(A))),np.broadcast_to(L,(seg+1,len(A)))],-1)
    m=len(A); T=[]
    for (p,q) in segs:
        i=np.arange(seg)[:,None]*m; T+= [np.c_[i+p,i+q,i+m+q],np.c_[i+p,i+m+q,i+m+p]]
    M=orient(Mesh(V.reshape(-1,3),N.reshape(-1,3),np.vstack(T),U.reshape(-1,2),mat))
    if axis=='y': M.v=M.v[:,[1,0,2]];M.n=M.n[:,[1,0,2]];M.f=M.f[:,::-1]
    if axis=='z': M.v=M.v[:,[1,2,0]];M.n=M.n[:,[1,2,0]]
    return orient(M)
def cyl(r,h,seg=24,axis='x',mat='metal',bev=0.0):
    b=min(bev,r*.5,h*.25); p=[(-h/2,1e-5),(-h/2,r-b),(-h/2+b,r),(h/2-b,r),(h/2,r-b),(h/2,1e-5)] if b>0 else [(-h/2,1e-5),(-h/2,r),(h/2,r),(h/2,1e-5)]
    return revolve(p,seg,axis,mat)
def torus(R,r,seg=64,rs=14,axis='x',mat='plastic'):
    t=np.linspace(0,2*np.pi,rs+1); return revolve(np.c_[r*np.sin(t),R+r*np.cos(t)][::-1],seg,axis,mat,sharp=80)
def tube(path,r,seg=10,mat='metal',closed=False,caps=True):
    P=np.asarray(path,F); n=len(P); r=np.broadcast_to(np.asarray(r,F),(n,)); T=np.gradient(P,axis=0); T=nrm(T)
    up=np.array([0,1,0.]) if abs(T[0][1])<.9 else np.array([1.,0,0]); u=nrm(np.cross(T[0],up)); U=[u]
    for i in range(1,n): u=u-T[i]*(u@T[i]); u=u/np.linalg.norm(u); U.append(u)
    U=np.array(U); W=np.cross(T,U); a=np.linspace(0,2*np.pi,seg+1); c,s_=np.cos(a),np.sin(a)
    N=U[:,None]*c[None,:,None]+W[:,None]*s_[None,:,None]; V=P[:,None]+N*r[:,None,None]
    L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))]; uv=np.stack([np.broadcast_to(a/(2*np.pi),(n,seg+1)),np.broadcast_to(L[:,None],(n,seg+1))],-1)
    i=np.arange(n*(seg+1)).reshape(n,seg+1); F1=np.stack([i[:-1,:-1],i[1:,:-1],i[1:,1:]],-1).reshape(-1,3); F2=np.stack([i[:-1,:-1],i[1:,1:],i[:-1,1:]],-1).reshape(-1,3)
    M=orient(Mesh(V.reshape(-1,3),N.reshape(-1,3),np.vstack([F1,F2]),uv.reshape(-1,2),mat)); out=[M]
    if caps:
        for e,sg in((0,-1),(n-1,1)):
            vv=np.vstack([P[e],V[e]]); nn=np.repeat((T[e]*sg)[None],len(vv),0); ff=np.array([[0,k,k+1] for k in range(1,seg+1)]); out.append(orient(Mesh(vv,nn,ff,mat=mat)))
    return merge(out,mat)
def extrude(poly,h,holes=(),bev=0.0,mat='metal'):
    """xy düzleminde çokgen, z boyunca -h/2..h/2."""
    P=np.asarray(poly,F)[:,:2]; rings=[P]+[np.asarray(q,F) for q in holes]; allp=np.vstack(rings); ends=np.cumsum([len(r) for r in rings]).astype(np.uint32)
    t=np.asarray(earcut.triangulate_float64(allp,ends)).reshape(-1,3).astype(np.int64); out=[]
    for sg in(-1,1): out.append(orient(Mesh(np.c_[allp,np.full(len(allp),sg*h/2)],np.tile([0,0,sg],(len(allp),1)),t,allp,mat)))
    for k,r in enumerate(rings):
        q=np.roll(r,-1,0); d=q-r; n=nrm(np.c_[d[:,1],-d[:,0]]); area=np.sum(r[:,0]*q[:,1]-q[:,0]*r[:,1]); sg=(1 if area>0 else -1)*(1 if k==0 else -1); n=n*sg; m=len(r)
        # yumuşak kenar normali (30 derece altı)
        pn=np.roll(n,1,0); nn=np.roll(n,-1,0); n0=np.where(((pn*n).sum(1)>.8)[:,None],nrm(pn+n),n); n1=np.where(((nn*n).sum(1)>.8)[:,None],nrm(nn+n),n)
        V=np.vstack([np.c_[r,np.full(m,-h/2)],np.c_[q,np.full(m,-h/2)],np.c_[q,np.full(m,h/2)],np.c_[r,np.full(m,h/2)]]); N=np.vstack([np.c_[n0,np.zeros(m)],np.c_[n1,np.zeros(m)],np.c_[n1,np.zeros(m)],np.c_[n0,np.zeros(m)]])
        i=np.arange(m); out.append(orient(Mesh(V,N,np.vstack([np.c_[i,i+m,i+2*m],np.c_[i,i+2*m,i+3*m]]),mat=mat)))
    return merge(out,mat)
def grid(P,mat='plastic',flip=False,uv=None):
    """(a,b,3) nokta ızgarasından yumuşak yüzey."""
    P=np.asarray(P,F); a,b=P.shape[:2]; du=np.gradient(P,axis=0); dv=np.gradient(P,axis=1); N=nrm(np.cross(du,dv)); N=-N if flip else N
    i=np.arange(a*b).reshape(a,b); f=np.vstack([np.stack([i[:-1,:-1],i[1:,:-1],i[1:,1:]],-1).reshape(-1,3),np.stack([i[:-1,:-1],i[1:,1:],i[:-1,1:]],-1).reshape(-1,3)])
    return orient(Mesh(P.reshape(-1,3),N.reshape(-1,3),f,uv,mat))
# ---- işaretli mesafe alanları
def rmax(a,b,r):
    return np.minimum(np.maximum(a,b),-r)+np.hypot(np.maximum(a+r,0),np.maximum(b+r,0)) if np.all(np.asarray(r)>0) else np.maximum(a,b)
def rmin(a,b,r): return -rmax(-a,-b,r)
def sdpoly(px,py,poly,r=0.0):
    """Köşeleri r ile yuvarlatılmış çokgene işaretli uzaklık (içerisi eksi)."""
    P=np.asarray(poly,F)
    if r>0:
        from shapely.geometry import Polygon
        P=np.array(Polygon(P).buffer(-r,join_style=2).exterior.coords)[:-1]
    d=np.full(px.shape,1e18); s_=np.ones(px.shape); n=len(P); j=n-1
    for i in range(n):
        ex,ey=P[j]-P[i]; wx,wy=px-P[i,0],py-P[i,1]; t=np.clip((wx*ex+wy*ey)/(ex*ex+ey*ey+1e-18),0,1); bx,by=wx-ex*t,wy-ey*t; d=np.minimum(d,bx*bx+by*by)
        c1=py>=P[i,1];c2=py<P[j,1];c3=ex*wy>ey*wx; fl=(c1&c2&c3)|(~c1&~c2&~c3); s_=np.where(fl,-s_,s_); j=i
    return s_*np.sqrt(d)-r
def rbox3(x,y,z,hx,hy,hz,r):
    qx,qy,qz=np.abs(x)-hx+r,np.abs(y)-hy+r,np.abs(z)-hz+r
    return np.sqrt(np.maximum(qx,0)**2+np.maximum(qy,0)**2+np.maximum(qz,0)**2)+np.minimum(np.maximum(qx,np.maximum(qy,qz)),0)-r
def grad(f,v,e=4e-4):
    g=np.empty_like(v)
    for k in range(3):
        a=v.copy();b=v.copy();a[:,k]+=e;b[:,k]-=e; g[:,k]=f(a[:,0],a[:,1],a[:,2])-f(b[:,0],b[:,1],b[:,2])
    return g/(2*e)
def polygonize(f,lo,hi,h,mat='paint',relax=3,half=False):
    """f(x,y,z)<0 katısının yüzeyi; köşeler alana tam oturtulur, normaller gradyandan gelir."""
    lo=np.asarray(lo,F);hi=np.asarray(hi,F); ax=[np.arange(lo[k],hi[k]+h,h) for k in range(3)]
    X,Y,Z=np.meshgrid(*ax,indexing='ij',sparse=True); D=np.broadcast_to(f(X,Y,Z),(len(ax[0]),len(ax[1]),len(ax[2]))).astype(np.float32)
    if D.min()>0: return None
    v,t,_,_=measure.marching_cubes(D,0.0); v=v.astype(F)*h+lo; t=t.astype(np.int64)
    def proj(v,it=3):
        for _ in range(it):
            g=grad(f,v); d=f(v[:,0],v[:,1],v[:,2]); st=g*(d/np.maximum((g*g).sum(1),.05))[:,None]
            if half: st[seam,0]=0
            v=v-np.clip(st,-h,h)
        return v
    seam=np.abs(v[:,0])<1e-7 if half else None; bnd=np.zeros(len(v),bool)
    if half: bnd=seam
    v=proj(v)
    e=np.vstack([t[:,[0,1]],t[:,[1,2]],t[:,[2,0]]]); 
    for _ in range(relax):
        s_=np.zeros_like(v); c=np.zeros(len(v)); np.add.at(s_,e[:,0],v[e[:,1]]); np.add.at(s_,e[:,1],v[e[:,0]]); np.add.at(c,e[:,0],1); np.add.at(c,e[:,1],1)
        d=s_/np.maximum(c,1)[:,None]-v; n=nrm(grad(f,v)); d-=n*(d*n).sum(1)[:,None]
        if half: d[bnd,0]=0
        v=proj(v+d*.6,1)
    n=nrm(grad(f,v)); return orient(Mesh(v,n,t,mat=mat))
def clip(m,s_,keep_neg=True,level=0.0,f=None):
    """Üçgenleri s_=level eş çizgisi boyunca tam keser."""
    s_=(s_-level)*(1 if keep_neg else -1); s_=np.where(np.abs(s_)<1e-7,-1e-7,s_); ins=s_<0; cnt=ins[m.f].sum(1); full=m.f[cnt==3]
    V=[m.v];N=[m.n];U=[m.uv]; new=[full]; base=len(m.v); cache_k=[];
    part=m.f[(cnt==1)|(cnt==2)]
    if len(part):
        pi=ins[part]; one=pi.sum(1)==1; lone=np.where(one,np.argmax(pi,1),np.argmin(pi,1)); r=np.arange(len(part)); a=part[r,lone];b=part[r,(lone+1)%3];c=part[r,(lone+2)%3]
        ek=np.vstack([np.c_[a,b],np.c_[a,c]]); ks=np.sort(ek,1); uq,inv=np.unique(ks,axis=0,return_inverse=True); inv=inv.ravel()
        t=(s_[uq[:,0]]/(s_[uq[:,0]]-s_[uq[:,1]]))[:,None]; V.append(m.v[uq[:,0]]*(1-t)+m.v[uq[:,1]]*t); N.append(nrm(m.n[uq[:,0]]*(1-t)+m.n[uq[:,1]]*t)); U.append(m.uv[uq[:,0]]*(1-t)+m.uv[uq[:,1]]*t)
        ab=base+inv[:len(part)]; ac=base+inv[len(part):]
        new.append(np.c_[a,ab,ac][one]); o2=~one; new.append(np.c_[ab,b,c][o2]); new.append(np.c_[ab,c,ac][o2])
    return Mesh(np.vstack(V),np.vstack(N),np.vstack(new),np.vstack(U),m.mat).compact()
def boundary(m):
    e=np.vstack([m.f[:,[0,1]],m.f[:,[1,2]],m.f[:,[2,0]]]); k=np.sort(e,1); u,i,c=np.unique(k,axis=0,return_index=True,return_counts=True); return e[i[c==1]]
def flange(m,depth,mat=None,skip=None,roll=0.0015):
    """Açık kenarlardan içeri kıvrım; sac kalınlığı hissi verir."""
    e=boundary(m)
    if skip is not None: e=e[~(skip(m.v[e[:,0]])&skip(m.v[e[:,1]]))]
    if not len(e): return None
    a,b=e[:,0],e[:,1]; T=nrm(m.v[b]-m.v[a]); 
    acc=np.zeros_like(m.v); o=nrm(np.cross(T,m.n[a]+m.n[b])); np.add.at(acc,a,o);np.add.at(acc,b,o); acc=nrm(acc)
    u,inv=np.unique(e.ravel(),return_inverse=True); inv=inv.reshape(-1,2); k=len(u); p=m.v[u]; n=m.n[u]; ou=acc[u]
    # dışa bakan yönü üçgenin karşı köşesinden bul
    tri={}; f=m.f; cen=np.zeros_like(m.v); cc=np.zeros(len(m.v)); tc=m.v[f].mean(1)
    for q in range(3): np.add.at(cen,f[:,q],tc); np.add.at(cc,f[:,q],1)
    cen=cen[u]/np.maximum(cc[u],1)[:,None]; sg=np.sign(((p-cen)*ou).sum(1))[:,None]; ou=ou*np.where(sg==0,1,sg)
    V=np.vstack([p,p+ou*roll-n*roll,p+ou*roll-n*depth]); N=np.vstack([n,nrm(ou+n*.3),ou]); i0,i1=inv[:,0],inv[:,1]
    T_=np.vstack([np.c_[i0,i1,i1+k],np.c_[i0,i1+k,i0+k],np.c_[i0+k,i1+k,i1+2*k],np.c_[i0+k,i1+2*k,i0+2*k]]); return orient(Mesh(V,N,T_,mat=mat or m.mat))
def smooth1d(pts,sig=0.03,step=0.004,pad=0.4):
    P=np.array(sorted(pts),F); x=np.arange(P[0,0]-pad,P[-1,0]+pad,step); y=np.interp(x,P[:,0],P[:,1])
    s0=(P[1,1]-P[0,1])/(P[1,0]-P[0,0]); s1=(P[-1,1]-P[-2,1])/(P[-1,0]-P[-2,0]); y=np.where(x<P[0,0],P[0,1]+s0*(x-P[0,0]),np.where(x>P[-1,0],P[-1,1]+s1*(x-P[-1,0]),y))
    from scipy.ndimage import gaussian_filter1d; y=gaussian_filter1d(y,sig/step,mode='nearest'); return lambda q:np.interp(q,x,y)
# ---- dışa yazım
def save(path,nodes,meta=None):
    """nodes: [(ad, pivot, [Mesh,...], ek)]"""
    head=[];blob=bytearray()
    for name,piv,ms,*ex in nodes:
        ms=[m for m in ms if m is not None and len(m.f)]
        if not ms: continue
        g={}
        for m in ms: g.setdefault(m.mat,[]).append(m)
        subs=[];V=[];N=[];U=[];I=[];o=0;io=0
        for mat,l in g.items():
            q=merge(l,mat).compact(); V.append(q.v-np.asarray(piv,F));N.append(q.n);U.append(q.uv);I.append(q.f+o);subs.append({'mat':mat,'start':io,'count':int(q.f.size)});o+=len(q.v);io+=q.f.size
        h={'name':name,'pivot':[float(c) for c in piv],'nv':o,'ni':int(io),'subs':subs,'offset':len(blob),'extra':ex[0] if ex else ''}
        blob+=np.nan_to_num(np.vstack(V)).astype('<f4').tobytes()+np.nan_to_num(np.vstack(N)).astype('<f4').tobytes()+np.nan_to_num(np.vstack(U)).astype('<f4').tobytes()+np.vstack(I).astype('<i4').tobytes(); head.append(h)
    j=json.dumps({'nodes':head,'meta':json.dumps(meta or {})}).encode(); open(path,'wb').write(b'YMSH'+struct.pack('<i',len(j))+j+bytes(blob))
    return sum(h['ni'] for h in head)//3
