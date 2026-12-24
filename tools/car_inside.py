"""Kokpit, koltuklar, motor bölmesi."""
import numpy as np; from geo import *; from car_body import *; import wheels
IN=dict(atmaca=dict(eye=(-.355,1.135,-.13),seaty=.47,style=0),poyraz=dict(eye=(-.355,1.030,-.21),seaty=.37,style=1),lodos=dict(eye=(-.375,1.140,-.15),seaty=.47,style=2))
def seat(fab,style,bucket=False):
    """Yerel: minder üstü y=0, sırtlık arkası z eksi."""
    bol=.035 if style==0 else .055
    if bucket: bol=.10
    def cush(x,y,z): t=np.clip((np.abs(x)-.15)/.09,0,1); return rmax(rbox3(x,y+.055-bol*t*t*(3-2*t)-.02*np.clip(z/.25,-1,1),z,.250,.075,.255,.05),-(z+.30),.01)
    a=np.radians(17); ca,sa=np.cos(a),np.sin(a)
    def back(x,y,z):
        yy=(y-.0)*ca-(z+.205)*sa; zz=(y-.0)*sa+(z+.205)*ca; t=np.clip((np.abs(x)-.14)/.09,0,1); w=.245-.05*np.clip((yy-.32)/.30,0,1)*(0 if bucket else 1); h=.31 if not bucket else .40
        return rbox3(x*(.245/w),yy-h,zz+.04-bol*t*t*(3-2*t)-.018*np.sin(np.clip(yy/.62,0,1)*np.pi),.245,h,.060,.050)
    def head(x,y,z):
        yy=y*ca-(z+.205)*sa; zz=y*sa+(z+.205)*ca; return rbox3(x,yy-.715,zz+.035,.135,.075,.045,.035)
    o=[]
    for f,lo,hi,k in((cush,(-.30,-.17,-.30),(.30,.14,.30),0),(back,(-.30,-.08,-.56),(.30,.92,.02),1)):
        m=polygonize(f,lo,hi,.0125,'seatside%d'%style); w=.145; ins=clip(m,np.abs(m.v[:,0]),True,w); ins=clip(ins,(ins.n[:,1] if k==0 else ins.n[:,2]),False,.35); 
        rest=[clip(m,np.abs(m.v[:,0]),False,w)]; q=clip(m,np.abs(m.v[:,0]),True,w); rest.append(clip(q,(q.n[:,1] if k==0 else q.n[:,2]),True,.35)); ins.mat=fab; o+=[ins]+rest
        for sg in(-1,1):
            e=boundary(ins)
    if not bucket: o.append(polygonize(head,(-.2,.55,-.56),(.2,.88,-.1),.012,fab)); o+= [tube([(sx,.60,-.40),(sx,.70,-.43)],.006,8,'chrome') for sx in(-.06,.06)]
    else: o+= [rbox(.10,.030,.02,.008,2,'black').rot('x',-17).move(sx,.60,-.365) for sx in(-.10,.10)]
    o+= [rbox(.03,.05,.50,.006,2,'black').move(sx,-.155,0) for sx in(-.19,.19)]
    return o
def steering(sport,st):
    """Yerel: direksiyon düzlemi xy, yüzü -z (sürücüye)."""
    R=.185 if not sport else .172; o=[]
    f=lambda x,y,z:np.sqrt((np.hypot(x,y)-R)**2+z*z)-(.0145 if sport else .0125); o.append(torus(R,.0150 if sport else .0125,72,14,'z','leather%d'%st))
    if sport:
        for a in(0,180,270): q=extrude([(.030,-.020),(R-.004,-.014),(R-.004,.014),(.030,.020)],.004,mat='alu').rot('z',a).move(0,0,.012); o.append(q); o+= [cyl(.007,.006,14,'z','void').rot('z',0).move(np.cos(np.radians(a))*r,np.sin(np.radians(a))*r,.010) for r in(.075,.105,.135)]
        o+=[revolve([(.02,.045),(-.012,.044),(-.020,.036),(-.022,1e-4)],32,'z','black',sharp=40),revolve([(-.020,.026),(-.024,.024),(-.025,1e-4)],24,'z','caliper')]
    else:
        def hub(x,y,z): return rmin(rbox3(x,y+.012,z-.012,.085,.058,.020,.018),rmin(rbox3(np.abs(x)-.115,y-.004+np.abs(x)*.10,z-.010,.070,.020,.010,.009),rbox3(np.abs(x)-.055,y+.10,z-.010,.020+.0*x,.075,.010,.009),.02),.02)
        m=polygonize(hub,(-.20,-.20,-.02),(.20,.08,.05),.007,'dash%d'%st); m=clip(m,np.hypot(m.v[:,0],m.v[:,1]),True,R+.004); o.append(m); o.append(cyl(.018,.004,24,'z','chrome',.001).move(0,-.012,-.009))
    return o
def gauge_quad(w,h,mat): v=np.array([[-w/2,-h/2,0],[w/2,-h/2,0],[w/2,h/2,0],[-w/2,h/2,0]]); return orient(Mesh(v,np.tile([0,0,-1.],(4,1)),[[0,1,2],[0,2,3]],[[0,0],[1,0],[1,1],[0,1]],mat))
def needle(l): return [extrude([(-.0022,-.012),(.0022,-.012),(.0009,l),(-.0009,l)],.0016,mat='needle').move(0,0,-.004),cyl(.0075,.006,20,'z','black',.0015).move(0,0,-.005)]
def inside(k):
    b=Body(k);p=b.p;I=IN[k];st=I['style'];N=[];o=[]; zc,yc=p['cowl']; zc-=.03; ex,ey,ez=I['eye']; fab='seatfab%d'%st; X0=ex
    lim=lambda y,z:np.minimum(b.half(z,np.minimum(y,.90))-.085,p['gb']-.03)
    # torpido
    if st==0: prof=[(zc-.0,yc-.01),(zc-.33,yc+.002),(zc-.445,yc-.045),(zc-.455,yc-.135),(zc-.40,yc-.225),(zc-.27,yc-.30),(zc,yc-.30)]
    elif st==1: prof=[(zc,yc-.01),(zc-.30,yc+.018),(zc-.42,yc-.010),(zc-.475,yc-.085),(zc-.455,yc-.170),(zc-.36,yc-.27),(zc-.2,yc-.32),(zc,yc-.32)]
    else: prof=[(zc,yc-.01),(zc-.34,yc+.010),(zc-.465,yc-.035),(zc-.49,yc-.120),(zc-.45,yc-.215),(zc-.30,yc-.31),(zc,yc-.31)]
    bz=zc-.40; by=yc+.0; bw=.205
    def dash(x,y,z):
        d=rmax(sdpoly(np.broadcast_to(z,np.broadcast_shapes(x.shape,y.shape,z.shape)),np.broadcast_to(y,np.broadcast_shapes(x.shape,y.shape,z.shape)),prof,.022 if st==0 else .035),np.abs(x)-lim(y,z),.02)
        hood=rmax(rbox3(x-X0,y-by-.002,z-bz-.0415,bw,.062,.1135,.030 if st==0 else .045),-(y-by+.12),.01); d=rmin(d,hood,.025)
        d=rmax(d,-rbox3(x-X0,y-by+.014,z-(bz-.10),bw-.018,.062,.085,.012),.004)      # gösterge oyuğu; siper kısa ki sürücü kadranın tepesini görsün
        cs=rbox3(x,y-(yc-.31),z-(zc-.30),.135,.225,.160,.02); d=rmin(d,cs,.02)
        d=rmax(d,-rbox3(x,y-(yc-.165),z-(zc-.47),.098,.030,.030,.004),.003)              # radyo yuvası
        gl=np.maximum(np.abs(rbox3(x-.42,y-(yc-.185),0*z,.205,.062,1,.015))-.0015,-(z*-1+zc-.40)); return rmax(d,-gl,.002) if False else d
    m=polygonize(dash,(-.80,yc-.56,zc-.55),(.80,yc+.09,zc+.01),.0085,'dash%d'%st,relax=2); lowd=clip(m,m.v[:,1],True,yc-.085); up=clip(m,m.v[:,1],False,yc-.085); lowd.mat='dashlow%d'%st; o+=[up,lowd]
    o.append(gauge_quad((bw-.02)*2,.108,'gauges%d'%st).move(X0,by-.020,bz-.017)); gz=bz-.0205; gy=by-.018
    N.append(('interior/needle_rpm',(X0-.085,gy,gz),[q.move(X0-.085,gy,gz) for q in needle(.036)])); N.append(('interior/needle_speed',(X0+.040,gy,gz),[q.move(X0+.040,gy,gz) for q in needle(.036)]))
    for nm,dx,dy in(('fuel',.135,.018),('temp',.135,-.026)): N.append((f'interior/needle_{nm}',(X0+dx,gy+dy,gz),[q.move(X0+dx,gy+dy,gz) for q in needle(.015)]))
    zr=zc-.462 if st==0 else zc-.478; zr=min(zr,zc-.30-.160)-.0
    o.append(gauge_quad(.188,.052,'radio').move(0,yc-.165,zr+.012)); o+= [cyl(.012,.018,20,'z','black',.003).move(sx,yc-.165,zr+.002) for sx in(-.082,.082)]
    for i,sx in enumerate((-.075,0,.075)): o.append(cyl(.019,.020,24,'z','black',.004).move(sx,yc-.235,zr-.004)); o.append(rbox(.003,.016,.004,.001,1,'needlew').move(sx,yc-.230,zr-.0145))
    o.append(rbox(.20,.055,.012,.004,2,'wood' if st==2 else 'black').move(0,yc-.30,zr+.002)); o.append(rbox(.032,.016,.012,.003,1,'caliper').move(0,yc-.30,zr-.006))
    def vent(x,y,z,w=.075,h=.042): return [rbox(w*2,h*1.35,.012,.006,2,'black').move(x,y,z+.004),rbox(w*2-.014,h*1.35-.014,.004,.001,1,'void').move(x,y,z-.0025)]+[rbox(w*2-.016,.003,.010,.001,1,'blackplastic').rot('x',18).move(x,y+t,z-.004) for t in np.linspace(-.016,.016,5)]
    zf=zc-.452 if st==0 else zc-.462
    for sx in(-.052,.052): o+=vent(sx,yc-.100,zf-.004,.047)
    o+=vent(.615,yc-.090,zf+.004,.05); o+=vent(-.625,yc-.090,zf+.004,.05)
    # torpido gözü çizgisi
    g=[(.235,yc-.135),(.560,yc-.135),(.560,yc-.225),(.235,yc-.225)]; o.append(rbox(.335,.095,.02,.010,2,'dashlow%d'%st).rot('x',-24 if st else -18).move(.40,yc-.185,zf+.022)); o.append(rbox(.05,.012,.012,.003,1,'chrome').move(.40,yc-.150,zf-.004))
    if st==2: o.append(rbox(.34,.020,.008,.003,2,'wood').move(.40,yc-.126,zf-.004))
    # kolon, kollar
    wy=yc-.192; wz=zc-.600; tilt=22; col=lambda q:q.rot('x',tilt).move(X0,wy,wz); wz=max(wz,ez+.36)
    o.append(col(rbox(.105,.085,.24,.025,3,'dash%d'%st).move(0,-.004,.16))); o+= [col(tube([(sg*.04,.01,.075),(sg*.13,.028,.055),(sg*.165,.030,.050)],[.007,.006,.007],8,'black')) for sg in(-1,1)]
    N.append(('interior/steer',(X0,wy,wz),[col(q) for q in steering(False,st)],'tilt%d'%tilt)); N.append(('interior/steer_sport',(X0,wy,wz),[col(q) for q in steering(True,st)],'tilt%d'%tilt))
    # tünel, vites, el freni, pedallar, zemin
    fy=p['sill']+.055; ty=I['seaty']-.055
    tun=lambda x,y,z:rmax(rbox3(x,y-(fy+ty)/2+.03,z+.32,.105,(ty-fy)/2+.03,.95,.035),-(y-fy+.05),.005); o.append(polygonize(tun,(-.13,fy-.05,-1.3),(.13,ty+.02,.66),.014,'carpet%d'%st))
    cz=(zc-.36+ez)/2+.02; o.append(rbox(.185,.030,.46,.012,2,'dashlow%d'%st).move(0,ty+.006,cz-.05)); sx=.0; sz=cz+.075
    o.append(revolve([(ty+.018,.052),(ty+.045,.040),(ty+.060,.030),(ty+.085,.020),(ty+.110,.013)],24,'y','leather%d'%st).move(sx,0,sz)); N.append(('interior/shifter',(sx,ty+.02,sz),[tube([(sx,ty+.02,sz),(sx,ty+.165,sz-.012)],.0065,10,'chrome'),polygonize(lambda x,y,z:np.sqrt(x*x+((y)*.86)**2+z*z)-.0235,(-.04,)*3,(.04,)*3,.005,'black').move(sx,ty+.180,sz-.013)]))
    hz=cz-.10; N.append(('interior/handbrake',(.045,ty+.02,hz-.13),[tube([(.045,ty+.02,hz-.13),(.045,ty+.045,hz-.04),(.045,ty+.060,hz+.08)],[.012,.012,.014],12,'black'),cyl(.006,.02,12,'z','chrome',.002).move(.045,ty+.060,hz+.090)]))
    pz=zc-.17; 
    for i,(dx,w,h) in enumerate(((-.105,.055,.060),(-.015,.060,.055),(.075,.042,.105))): o.append(rbox(w,h,.012,.004,2,'rubber').rot('x',-28).move(X0+dx,fy+.125-(.015 if i==2 else 0),pz)); o.append(tube([(X0+dx,fy+.13,pz+.005),(X0+dx,fy+.28,pz+.07)],.006,8,'steel'))
    z0=p['rwb'][0]+.30; W=.70; xs=np.linspace(-W,W,3); zs=np.array([z0,zc-.02]); P=np.array([[(x,fy,z) for z in zs] for x in xs]); q=grid(P,'carpet%d'%st); q=q if q.n[0,1]>0 else orient(q.flip()); o.append(q)
    fw=grid(np.array([[(x,y,zc+.005+(.10 if y<yc-.2 else 0)*0) for y in(fy,yc-.02)] for x in(-.74,.74)]),'carpet%d'%st); fw=fw if fw.n[0,2]<0 else orient(fw.flip()); o.append(fw); fl=grid(np.array([[(x,y,zc-.02-(.30*(1-(y-fy)/.18))) for y in(fy,fy+.18)] for x in(-.70,.70)]),'carpet%d'%st); fl=fl if fl.n[0,2]<0 else orient(fl.flip()); o.append(fl)
    # koltuklar
    szc=ez-.02; 
    for nm,bk in(('seats',False),('seats_sport',True)):
        ms=[]; 
        for sx in(ex,-ex): ms+=[q.copy().move(sx,I['seaty'],szc) for q in seat(fab if not bk else 'seatsport',st,bk)]
        N.append((f'interior/{nm}',(0,I['seaty'],szc),ms))
    # arka koltuk
    ry=I['seaty']+(.0 if st!=1 else .02); rz=p['rwb'][0]+(.52 if st!=1 else .66); wR=.60
    cu=lambda x,y,z:rbox3(x,y-(ry-.07)-.015*np.cos(np.clip((np.abs(x)-.31)/.25,-1,1)*np.pi)*-1,z-rz,wR,.085,.235,.05); a=np.radians(22); ca,sa=np.cos(a),np.sin(a); bh=.27 if st!=1 else .22
    def bk(x,y,z): yy=(y-ry)*ca-(z-rz+.20)*sa; zz=(y-ry)*sa+(z-rz+.20)*ca; return rbox3(x,yy-bh,zz+.03+.012*np.cos((np.abs(x)-.31)/.25*np.pi)*-1,wR,bh,.065,.05)
    rs=[polygonize(cu,(-.65,ry-.2,rz-.28),(.65,ry+.08,rz+.28),.016,fab),polygonize(bk,(-.65,ry-.1,rz-.60),(.65,ry+.60,rz+.0),.016,fab)]; N.append(('interior/rearseat',(0,ry,rz),rs))
    sy=p['rwb'][1]-.035; q=grid(np.array([[(x,sy,z) for z in(p['rwb'][0]+.04,p['rwb'][0]+.46)] for x in(-.72,.72)]),'dashlow%d'%st); q=q if q.n[0,1]>0 else orient(q.flip()); o.append(q); q=grid(np.array([[(x,y,p['rwb'][0]+.30) for y in(fy,sy)] for x in(-.74,.74)]),'dashlow%d'%st); q=q if q.n[0,2]>0 else orient(q.flip()); o.append(q)
    if st!=1: o+=[cyl(.075,.012,28,'y','black',.003).move(sg*.45,sy+.006,p['rwb'][0]+.22) for sg in(-1,1)]
    # kapı içleri
    z1=zc-.06; ys=np.r_[np.linspace(fy,p['cowl'][1]-.02,26)]; zs=np.linspace(z0-.05,z1,60); by_=p['win'][0][0][1]-.012; ys=np.linspace(fy,by_,28)
    P=np.empty((len(ys),len(zs),3)); 
    for i,y in enumerate(ys):
        t=np.clip((y-(by_-.05))/.05,0,1); arm=.055*np.exp(-((y-(fy+.34))/.035)**4)*(np.clip((zs-(ez-.35))/.05,0,1)*np.clip((ez+.42-zs)/.05,0,1)); P[i,:,0]=np.minimum(b.half(zs,min(y,.88))-.075,p['gb']-.045)-arm+.02*t*t; P[i,:,1]=y; P[i,:,2]=zs
    q=grid(P,'doorcard%d'%st); q=q if q.n[:,0].mean()<0 else orient(q.flip()); mid=np.abs(q.v[:,1]-(fy+.455))<.075; ins=clip(q,np.abs(q.v[:,1]-(fy+.46)),True,.07); ins.mat=fab; q=clip(q,np.abs(q.v[:,1]-(fy+.46)),False,.07); led=np.array([[P[-1,j]+[t*.05,.0,0] for j in range(len(zs))] for t in(0,1)]); l=grid(led,'dashlow%d'%st); l=l if l.n[0,1]>0 else orient(l.flip()); dc=[q,ins,l]
    zh=ez+.40; xh=float(min(b.half(np.array([zh]),np.array([.7]))[0]-.075,p['gb']-.045)); dc+= [rbox(.018,.030,.10,.006,2,'black').move(xh-.004,fy+.46,zh),rbox(.012,.014,.07,.004,2,'chrome').move(xh-.016,fy+.46,zh)]
    if st!=2: dc+=[cyl(.020,.018,20,'x','black',.004).move(xh-.008,fy+.27,zh-.12),tube([(xh-.018,fy+.27,zh-.12),(xh-.028,fy+.30,zh-.07),(xh-.030,fy+.32,zh-.035)],.006,8,'chrome'),cyl(.011,.028,14,'x','black',.004).move(xh-.040,fy+.32,zh-.035)]
    dc.append(cyl(.070,.010,30,'x','black',.003).move(xh-.004,fy+.13,zh+.02)); N.append(('interior/kapi',(0,0,0),[both(q) for q in dc]))
    # tavan döşemesi ve direkler (cam boşlukları açık)
    sk=polygonize(b,(0,.90,p['rwb'][0]-.05),(.90,1.45,zc+.10),.018,half=True,relax=2); sk=clip(sk,sk.v[:,1],False,p['cowl'][1]+.012)
    f=np.maximum(sdpoly(sk.v[:,0],sk.v[:,1],p['ws'],.035),.02-sk.v[:,2]); sk=clip(sk,f,False,-.019); f=np.maximum(sdpoly(sk.v[:,0],sk.v[:,1],p['rw'],.045),sk.v[:,2]+.62); sk=clip(sk,f,False,-.019)
    for w in p['win']: f=np.maximum(sdpoly(sk.v[:,2],sk.v[:,1],w,.028),.42-np.abs(sk.v[:,0])); sk=clip(sk,f,False,-.015)
    lin=sk.copy('headliner%d'%st).offset(-.019).flip(); e=boundary(sk); e=e[~((np.abs(sk.v[e[:,0],0])<2e-4)&(np.abs(sk.v[e[:,1],0])<2e-4))]; A,B=sk.v[e[:,0]]-sk.n[e[:,0]]*.004,sk.v[e[:,1]]-sk.n[e[:,1]]*.004; C,D=lin.v[e[:,1]],lin.v[e[:,0]]; nn=nrm(np.cross(B-A,D-A)); m1=orient(Mesh(np.vstack([A,B,C,D]),np.tile(nn,(4,1)),np.vstack([np.c_[np.arange(len(e)),np.arange(len(e))+len(e),np.arange(len(e))+2*len(e)],np.c_[np.arange(len(e)),np.arange(len(e))+2*len(e),np.arange(len(e))+3*len(e)]]),mat='trim2%d'%st))
    o+=[both(lin),both(m1),both(m1.copy().flip())]
    my=p['wst'][1]-.105; mz=p['wst'][0]+.075; o.append(rbox(.235,.066,.024,.012,3,'black').rot('x',4).rot('y',-14).move(0,my,mz)); o.append(tube([(0,my+.02,mz+.01),(0,my+.075,mz+.03)],.006,8,'black')); a=gauge_quad(.219,.050,'mirror_in').rot('x',4).rot('y',-14).move(0,my,mz-.0125); N.append(('interior/mirror_in',(0,my,mz),[a]))
    # güneşlik: ön camın üst kenarını izler, tavana katlanmış durur
    U,V=np.meshgrid(np.sin(np.linspace(-1,1,41)*np.pi/2),np.sin(np.linspace(-1,1,21)*np.pi/2),indexing='ij'); X=.325+.165*U; Z=p['wst'][0]-.115-p['wsc']*X*X+.062*V; q=np.c_[X.ravel(),np.asarray(b.R(Z.ravel()),F)-p['roofc']*(X.ravel()/.6)**2,Z.ravel()]
    for _ in range(4): q=q-grad(b,q)*(b(q[:,0],q[:,1],q[:,2])[:,None])
    r=np.clip((np.abs(U)**8+np.abs(V)**6),0,1); hh=.0160+.018*np.sqrt(1-r).ravel(); q=(q-grad(b,q)*hh[:,None]).reshape(41,21,3); vis=grid(q,'visor%d'%st); vis=vis if vis.n[:,1].mean()<0 else orient(vis.flip()); o.append(both(vis))
    pv=q[2,18]; o.append(both(rbox(.024,.008,.012,.003,2,'black').move(pv[0]-.004,pv[1]-.002,pv[2]+.010)))
    # turbo göstergesi (parça)
    gx,gy2,gz2=-(p['gb']-.115),yc+.050,zc-.34; pod=[revolve([(.03,.012),(.022,.027),(-.012,.030),(-.018,.028),(-.016,.025),(-.004,.0245)],32,'z','black',sharp=40),gauge_quad(.049,.049,'gauge_boost').move(0,0,-.003)]; ang=np.degrees(np.arctan2(gx-ex,gz2-ez)); N.append(('interior/boost',(gx,gy2,gz2),[q.rot('y',ang).move(gx,gy2,gz2) for q in pod],'yaw%.1f'%ang)); N.append(('interior/boost/needle_boost',(gx,gy2,gz2),[q.scale(.55).rot('y',ang).move(gx,gy2,gz2) for q in needle(.036)]))
    # kafes (yarış)
    cg=[]; r=.019; xw=.60*(p['gb']/.772); yr=float(b.R(-.35))-.085; 
    for sg in(-1,1): cg.append(tube([(sg*(xw+.06),fy,-.42+ez+.10),(sg*(xw+.05),.90,-.42+ez+.08),(sg*(xw-.04),yr-.06,-.42+ez+.06),(sg*(xw-.10),yr,-.42+ez+.06),(0,yr+.012,-.42+ez+.06)],r,10,'cage')); cg.append(tube([(sg*(xw-.10),yr,-.42+ez+.06),(sg*(xw-.06),ry+.10,p['rwb'][0]+.40)],r,10,'cage'))
    cg.append(tube([(-(xw),.62,-.42+ez+.09),(xw,.62,-.42+ez+.09)],r,10,'cage')); cg.append(tube([(-(xw+.02),fy+.1,-.42+ez+.10),(xw-.10,yr-.02,-.42+ez+.06)],r,10,'cage')); N.append(('interior/cage',(0,0,0),cg))
    N.insert(0,('interior',(0,0,0),o)); N+=engine(b,p,k); return N,I
def engine(b,p,k):
    o=[]; zf=p['axF']; six=k=='lodos'; n=6 if six else 4; L=.095*n; z0=p['cowl'][0]+(.13 if n==4 else .06); z1=z0+L; hy=min(float(b.T(zf)),float(b.T(z1+.13)))-p['crown']*.25-.075; o.append(rbox(.30,.34,L+.05,.02,2,'castiron').move(0,hy-.27,(z0+z1)/2)); o.append(rbox(.23,.10,L+.03,.025,3,'valvecover').move(0,hy-.055,(z0+z1)/2)); o+= [rbox(.012,.012,L-.03,.004,1,'alu').move(x,hy-.003,(z0+z1)/2) for x in(-.06,-.03,0,.03,.06)]; o.append(cyl(.022,.022,20,'y','black',.004).move(.05,hy+.005,z0+.06)); o.append(rbox(.20,.36,.05,.01,2,'black').move(0,hy-.24,z1+.045)); o+= [cyl(r,.03,28,'z','steel',.003).move(x,y,z1+.080) for x,y,r in((0,hy-.36,.075),(-.10,hy-.20,.05),(.11,hy-.17,.04))]
    for i in range(n): z=z0+.05+.095*i; o.append(tube([(.12,hy-.09,z),(.20,hy-.05,z),(.27,hy-.075,z)],.021,12,'alu')); o.append(tube([(-.12,hy-.10,z),(-.19,hy-.13,z),(-.22,hy-.24,z+(1.5-i)*.03)],.018,10,'rusty')); o.append(tube([(-.02,hy+.004,z),(.03,hy+.018,z-.02),(.10,hy+.012,z0-.02)],.0045,6,'hose_red'))
    o.append(cyl(.045,L,20,'z','alu',.012).move(.30,hy-.08,(z0+z1)/2)); zr=min(p['front'][3][1]-.20,z1+.36); o.append(rbox(.62,.36,.045,.006,2,'black').move(0,hy-.24,zr)); o.append(rbox(.56,.30,.050,.002,1,'radcore').move(0,hy-.24,zr)); o.append(tube([(.20,hy-.10,zr-.02),(.16,hy-.04,zr-.12),(.06,hy-.08,z1+.06)],.020,12,'rubber')); W=float(b.half(np.array([zf]),np.array([.55]))[0])
    for sg in(-1,1): xx=[(sg*x,y,z) for x,y,z in()]; q=grid(np.array([[(sg*(W-.30+.13*t),y,z) for z in np.linspace(p['cowl'][0]+.05,zr+.05,6)] for t,y in((0,.30),(0,hy-.16),(.3,hy-.10),(1.2,hy-.03))]),'under'); o.append(q); o.append(cyl(.075,.05,28,'y','under',.01).move(sg*(W-.24),hy-.045,zf)); o.append(cyl(.030,.02,20,'y','steel',.004).move(sg*(W-.24),hy-.018,zf))
    o.append(rbox(.24,.19,.17,.012,2,'black').move(W-.34,hy-.12,zr-.16)); o+= [cyl(.010,.02,10,'y','steel').move(W-.34+dx,hy-.020,zr-.16) for dx in(-.08,.08)]; o.append(rbox(.12,.16,.16,.02,2,'reservoir').move(-(W-.34),hy-.13,zr-.18)); o.append(rbox(.30,.012,.40,.004,1,'under').move(0,.20,zf)) ; q=grid(np.array([[(x,y,p['cowl'][0]+.06) for y in(.28,p['cowl'][1]-.03)] for x in(-.72,.72)]),'under'); o.append(q); na=[revolve([(-.05,.09),(.05,.09),(.06,.07),(.06,1e-4)],28,'y','black').move(.33,hy-.02,z1+.08)]
    t=[]; tx,ty_,tz=-.30,hy-.20,z1-.05; t.append(torus(.050,.024,36,12,'z','alu').move(tx,ty_,tz+.05)); t.append(revolve([(.02,.074),(.035,.060),(.05,.034),(.075,.032),(.09,.036)],32,'z','alu').move(tx,ty_,tz+.05)); t.append(torus(.046,.026,36,12,'z','rusty').move(tx,ty_,tz-.04)); t.append(cyl(.030,.10,24,'z','castiron',.006).move(tx,ty_,tz)); t.append(cyl(.032,.004,20,'z','void').move(tx,ty_,tz+.142))
    fz=p['front'][1][1]-.13; t.append(rbox(.74,.17,.055,.008,2,'alu').move(0,.315,fz)); t.append(rbox(.60,.155,.060,.002,1,'radcore').move(0,.315,fz)); t.append(tube([(tx+.06,ty_+.05,tz+.05),(tx-.02,ty_+.03,tz+.18),(tx-.08,.40,zr+.03),(-.42,.33,fz-.03)],.030,16,'alu')); t.append(tube([(.42,.33,fz-.03),(.44,.42,zr+.02),(.36,hy-.06,zr-.10),(.30,hy-.05,z1+.03)],.032,16,'alu')); t.append(tube([(.43,.40,zr+.0),(.425,.45,zr-.01)],.037,16,'hose_red')); t.append(cyl(.026,.07,20,'y','caliper',.006).move(.37,hy-.02,zr-.08))
    return [('engine',(0,hy-.2,z0),o),('engine_na',(0,hy,z1),na),('kit_turbo',(0,0,0),t)]
def icte(k,N,pay=.007):
    """Kaportadan ve camdan taşan iç parçaları yüzeyin pay kadar içine çeker (kapı üstü çıtası, ayna sapı, torpido ucu)."""
    b=Body(k); f=lambda x,y,z:b(np.abs(x),y,z)
    for ad,piv,ms,*_ in N:
        if not ad.startswith('interior'): continue
        for m in ms:
            if m is None: continue
            for _ in range(4):
                d=f(m.v[:,0],m.v[:,1],m.v[:,2])+pay; i=np.where(d>0)[0]
                if not len(i): break
                m.v[i]-=nrm(grad(f,m.v[i]))*d[i,None]
    return N
def sol_ampul(n):
    """Sol farın ampulü ayrı malzeme: farlar tek tek kırılıp sönebilsin."""
    ad,piv,ms,*ex=n; o=[]
    for m in ms:
        if m is None or m.mat!='bulb_head': o.append(m); continue
        x=m.v[m.f].mean(1)[:,0]
        for f,mat in((m.f[x>=0],'bulb_head'),(m.f[x<0],'bulb_head_l')):
            if len(f): q=m.copy(mat); q.f=f; o.append(q.compact())
    return (ad,piv,o,*ex)
if __name__=='__main__':
    import car_parts,sys,time,multiprocessing as mp
    def one(k):
        t=time.time(); c=car_parts._run(k); N,I=inside(k); N=icte(k,N); c.nodes=[sol_ampul(q) for q in c.nodes]; p=c.p; n=save(f'out/car_{k}.ymesh',c.nodes+N,{'title':p['title'],'axF':p['axF'],'axR':p['axR'],'tyreR':p['tyreR'],'track':p['track'],'archR':p['archR'],'eye':list(I['eye'])}); return k,n,len(c.nodes+N),round(time.time()-t,1)
    with mp.get_context('fork').Pool(3) as q:
        for r in q.imap_unordered(one,sys.argv[1:] or list(SPECS)): print(r)
