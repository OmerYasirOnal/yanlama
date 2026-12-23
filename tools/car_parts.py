"""Gövde yüzeyini panellere böler, far, cam, tampon, çıta ve modifiye parçalarını üretir."""
import numpy as np
from geo import *
from car_body import *
DET={}
DET['atmaca']=dict(grille=[(0-.1,.612),(.405,.612),(.405,.758),(-.1,.758)], head=[(.425,.606),(.710,.606),(.710,.764),(.425,.764)], ind=[(.722,.606),(.95,.606),(.95,.764),(.722,.764)],
  bulbs=[(.568,.685,.066)], tail=[(.470,.612),(.95,.612),(.95,.796),(.470,.796)], tsplit=[(.540,'tail_white'),(.630,'tail_amber'),(1.2,'tail_red')], hoody=.782, mouth=[(-.1,.235),(.46,.235),(.46,.325),(-.1,.325)],
  plateF=(.445,2.128),plateR=(.700,-2.118), slats=7, trim='chrome', strip=(.520,.020), exhaust=[(-.42,.215,.021)], handles=[(-.08,.795),(-.93,.795)], fuel=(-1.62,.80))
DET['poyraz']=dict(grille=[(-.1,.552),(.285,.552),(.285,.590),(-.1,.590)], head=[(.345,.542),(.360,.612),(.660,.624),(.790,.598),(.800,.538)], ind=None,
  bulbs=[(.455,.579,.030),(.565,.581,.030)], tail=[(.460,.632),(.95,.632),(.95,.760),(.460,.760)], tsplit=[(.530,'tail_white'),(.625,'tail_amber'),(1.2,'tail_red')], hoody=.55, mouth=[(-.1,.225),(.40,.225),(.44,.395),(-.1,.395)],
  duct=[(.515,.250),(.700,.250),(.690,.375),(.535,.375)], plateF=(.455,2.205),plateR=(.500,-2.287), slats=2, trim='black', strip=None, exhaust=[(-.50,.225,.036)], handles=[(-.455,.770)], fuel=(-1.55,.735))
DET['lodos']=dict(grille=[(-.1,.575),(.325,.575),(.325,.688),(-.1,.688)], head=[(.345,.570),(.735,.570),(.735,.693),(.345,.693)], ind=[(.747,.570),(.98,.570),(.98,.693),(.747,.693)],
  bulbs=[(.440,.632,.052),(.640,.632,.056)], tail=[(.485,.642),(.99,.642),(.99,.822),(.485,.822)], tsplit=[(.565,'tail_white'),(.665,'tail_amber'),(1.2,'tail_red')], hoody=.712, mouth=[(-.1,.300),(.42,.300),(.42,.420),(-.1,.420)],
  duct=[(.500,.310),(.680,.310),(.680,.410),(.500,.410)], plateF=(.480,2.290),plateR=(.735,-2.405), slats=5, trim='chrome', strip=(.470,.022), exhaust=[(-.46,.225,.028),(-.39,.225,.028)], handles=[(-.10,.800),(-1.05,.810)], fuel=(-1.72,.80))
GAP=.0060
class Pair(list): pass
def flat(l): return [y for x in l for y in (x if isinstance(x,list) else [x])]
def merge2(a,b): return Pair([q for q in(a,b) if q is not None])
class Car:
    def __init__(s,k,h=.0150):
        s.k=k; s.b,sk=build_skin(k,h); s.p=s.b.p; s.d=DET[k]; s.skin=sk; s.nodes=[]; s.kit=[]; s.wrap=s.p['bowF']+.075
    seam=staticmethod(lambda v:np.abs(v[:,0])<2e-4)
    def ren(s,m): m.n=nrm(grad(s.b,m.v)); return m
    def sideF(s,m,poly,r=.02): return np.maximum(sdpoly(m.v[:,2],m.v[:,1],poly,r),.42-np.abs(m.v[:,0]))
    def frontF(s,m,poly,r=.012,front=True): return np.maximum(sdpoly(np.abs(m.v[:,0]),m.v[:,1],poly,r),(s.p['front'][2][1]-s.wrap-m.v[:,2]) if front else (m.v[:,2]-(s.p['rear'][2][1]+s.wrap)))
    def cut(s,m,f,gap=GAP): return clip(m,f,True,-gap/2),clip(m,f,False,gap/2)
    def pan(s,m,depth=.012,mat=None): return [m,flange(m,depth,mat or m.mat,skip=s.seam)]
    def side_x(s,z,y): return s.b.half(np.asarray(z,F),np.asarray(y,F))
    def window(s,m,f,rubber=.011,trim=None):
        """m içindeki f<0 bölgesini fitil ve cama çevirir; (delikli panel, [fitil..], cam)"""
        hole=clip(m,f,False,0); inn=clip(m,f,True,0); fi=inn_f=None
        return hole,inn
    def split_window(s,m,fn,rubber=.012,trim=None):
        f=fn(m); hole=clip(m,f,False,0.); ins=clip(m,f,True,0.); fi=fn(ins); band=clip(ins,fi,False,-rubber); glass=clip(ins,fi,True,-rubber+.001); band.mat='rubber'; band.offset(-.0012); glass.mat='glass'; glass.offset(-.0042); ex=[band]
        ex.append(flange(band,.012,'rubber',skip=s.seam))
        if trim: 
            fh=fn(hole); t=clip(clip(hole,fh,True,.009),fn(clip(hole,fh,True,.009)),False,.0005); t.mat=trim; t.offset(.0022); ex+= [t,flange(t,.004,trim,skip=s.seam)]
        return hole,ex,glass
    def run(s):
        p,d,b=s.p,s.d,s.b; m=s.skin; R=p['archR']
        for c in(p['axF'],p['axR']): m=clip(m,np.where(m.v[:,0]>.40,np.hypot(m.v[:,2]-c,m.v[:,1]-p['tyreR'])-R,1.),False,0)
        under=clip(m,m.v[:,1],True,p['sill']+.004); under.mat='under'; m=clip(m,m.v[:,1],False,p['sill']+.004)
        full=m.copy(); N=s.nodes; tr='chrome' if d['trim']=='chrome' else 'black'
        # ön ve arka cam
        wsf=lambda q:np.maximum(sdpoly(q.v[:,0],q.v[:,1],p['ws'],.035),.02-q.v[:,2]); rwf=lambda q:np.maximum(sdpoly(q.v[:,0],q.v[:,1],p['rw'],.045),q.v[:,2]+.62)
        m,wsx,wsg=s.split_window(m,wsf,.016,None); m,rwx,rwg=s.split_window(m,rwf,.016,None)
        # ızgara, farlar
        front=[];lens=[]
        def lamp(m,poly,r,mat,depth,back='lampback'):
            f=s.frontF(m,poly,r); a,m=s.cut(m,f,.003); a.mat=mat; bk=a.copy(back); bk.v=bk.v-np.array([0,0,depth]); w=a.copy(back); fl=flange(w,.003,'black',skip=s.seam); e=boundary(a); e=e[~(s.seam(a.v[e[:,0]])&s.seam(a.v[e[:,1]]))]
            q=np.vstack([a.v[e[:,0]],a.v[e[:,1]],a.v[e[:,1]]-[0,0,depth],a.v[e[:,0]]-[0,0,depth]]); c=a.v.mean(0); nn=c-q; nn[:,2]=0; i=np.arange(len(e)); k=len(e); wall=orient(Mesh(q,nrm(nn),np.vstack([np.c_[i,i+k,i+2*k],np.c_[i,i+2*k,i+3*k]]),mat=back))
            return a,m,[bk,wall,fl]
        gl,m,gx=lamp(m,d['grille'],.012,'void',.05,'black'); front+=gx; yy=[q[1] for q in d['grille']]; xm=max(q[0] for q in d['grille'])
        for y in np.linspace(min(yy),max(yy),d['slats']+2)[1:-1]:
            x=np.linspace(0,xm-.004,14); z=np.array([s.front_z(a,y) for a in x])-.012; front.append(tube(np.c_[x,np.full(14,y),z],.0042,6,'chrome' if tr=='chrome' and False else 'blackgloss'))
        if tr=='chrome':
            f=s.frontF(m,d['grille'],.012); t=clip(m,f,True,.010); t=t.copy('chrome').offset(.004); front+=[t,flange(t,.006,'chrome',skip=s.seam)]
        hl,m,hx=lamp(m,d['head'],.018,'lens',.085); lens.append(hl); front+=hx
        for bx,by,br in d['bulbs']:
            z=s.front_z(bx,by)-.012; t=np.linspace(.0,1,12); prof=np.c_[-.060+.060*t**2,np.maximum(br*t,1e-4)]; front.append(revolve(prof[::-1],32,'z','reflector').flip().move(bx,by,z-.004)); front.append(torus(br,.004,32,8,'z','chrome').move(bx,by,z-.004)); front.append(cyl(br*.30,.03,16,'z','bulb_head',.006).move(bx,by,z-.040))
        if d['ind']: il,m,ix=lamp(m,d['ind'],.014,'tail_amber',.02,'lampback'); lens.append(il); front+=ix[2:]
        # kaput
        z0,z1,hw,_=p['hood']; zf=min(z1,2.06) if s.k=='poyraz' else z1
        hf=lambda q:np.maximum(sdpoly(q.v[:,2],np.abs(q.v[:,0]),[(z0,-1),(z0,hw-.01),(1.6,hw),(zf,hw-.045),(zf,-1)],.03),np.maximum(d['hoody']-q.v[:,1],.60-q.v[:,2]))
        hood,m=s.cut(m,hf(m))
        # stoplar
        f=s.frontF(m,d['tail'],.016,False); tl,m=s.cut(m,f,.004); tails=[]; prev=0
        for xe,mt in d['tsplit']:
            q=clip(clip(tl,tl.v[:,0],False,prev+.001),clip(tl,tl.v[:,0],False,prev+.001).v[:,0],True,xe-.001); q.mat=mt; q.offset(-.001); q.uv=np.c_[q.v[:,0]-q.v[:,2]*(np.abs(q.n[:,0])>.6),q.v[:,1]]; tails+= [q]; prev=xe
        blk=tl.copy('black').offset(-.006); tails+=[blk,flange(tl,.006,'black')]
        # bagaj
        tw1,tw0,ty,tb=p['trunkw']; poly=[(-1,ty),(tw0,ty),(tw0,tb),(tw1,tb+.012),(tw1,2),(-1,2)]; tf=lambda q:np.maximum(sdpoly(np.abs(q.v[:,0]),q.v[:,1],poly,.018),q.v[:,2]-p['trunkz']); trunk,m=s.cut(m,tf(m))
        # tamponlar
        yb=p['bumpY'][1]; bf=br_=None; bfx=[];brx=[]
        if p['bumper']=='skin':
            f=np.maximum(m.v[:,1]-yb,(p['axF']+.20)-m.v[:,2]); bf,m=s.cut(m,f); f=np.maximum(m.v[:,1]-yb,m.v[:,2]-(p['axR']-.20)); br_,m=s.cut(m,f)
            q,bf,x=lamp(bf,d['mouth'],.03,'void',.07,'black'); bfx+=x; x=np.linspace(0,max(a[0] for a in d['mouth'])-.03,10); ys=[a[1] for a in d['mouth']]
            for y in np.linspace(min(ys),max(ys),6)[1:-1]: bfx.append(tube(np.c_[x,np.full(10,y),[s.front_z(a,y)-.035 for a in x]],.004,6,'black'))
            if 'duct' in d:
                q,bf,x=lamp(bf,d['duct'],.02,'void',.05,'black'); bfx+=x; c=np.mean(d['duct'],0); z=s.front_z(*c); bfx.append(cyl(.038,.03,24,'z','lens',.006).move(c[0],c[1],z-.018)); bfx.append(cyl(.034,.02,24,'z','reflector',.004).move(c[0],c[1],z-.036))
            f=np.maximum(np.abs(br_.v[:,1]-.255)-.055,np.maximum(np.abs(br_.v[:,0])-.50,br_.v[:,2]+1.9)); q,br_=s.cut(br_,f,.001); q.mat='black'; brx+= [q.offset(-.012),flange(br_,.014,'black',skip=s.seam)]
        else:
            q,m,x=lamp(m,d['mouth'],.02,'void',.05,'black'); front+=x
            for sg,cz in((1,1.62),(-1,-1.66)):
                y0,y1=p['bumpY']; fb=lambda x,y,z:rmax(rmax(b.lower(x,np.clip(y,.40,.52),z)-.050,np.abs(y-(y0+y1)/2)-(y1-y0)/2,.018),(cz-z)*sg,.02)
                w=polygonize(fb,(0,y0-.03,min(cz-.03,sg*2.2)),(1.0,y1+.03,max(cz+.03,sg*2.2)),.012,'blackplastic',half=True); w=clip(w,np.where(b.lower(w.v[:,0],np.clip(w.v[:,1],.40,.52),w.v[:,2])<.004,-1.,1.),False,0)
                yc=(y0+y1)/2; mid=clip(w,np.abs(w.v[:,1]-yc-.012),True,.026); mid=clip(mid,np.where(b.lower(mid.v[:,0],np.full(len(mid.v),yc),mid.v[:,2])>.040,-1.,1.),True,0); mid=mid.copy('chrome').offset(.0025); g=[w,mid,flange(mid,.005,'chrome',skip=s.seam)]
                if sg>0: bf=merge([w]);bfx=g[1:]
                else: br_=merge([w]);brx=g[1:]
        # kapılar ve yan camlar
        doors=[]
        for i,poly in enumerate([p['door1'],p['door2']]):
            if not poly: continue
            dr,m=s.cut(m,s.sideF(m,poly,.03)); doors.append(dr)
        out=[]; wins=list(p['win'])
        for i,dr in enumerate(doors):
            dr,ex,gls=s.split_window(dr,lambda q,w=wins[i]:s.sideF(q,w,.028),.011,tr if tr=='chrome' else None); out.append((dr,ex,gls))
        qx=[]; qg=None
        if len(wins)>len(doors): m,qx,qg=s.split_window(m,lambda q:s.sideF(q,wins[-1],.030),.011,None)
        # yakıt kapağı (yalnız sağ)
        body=[m]; bodyR=[]
        z,y=d['fuel']; f=np.maximum(rbox3(m.v[:,2]-z,m.v[:,1]-y,0*m.v[:,0],.075,.070,1,.02),.4-m.v[:,0]); fc,mr=s.cut(m,f,.003)
        L=mirror_nodes=[]
        fl=lambda q,dep=.012:merge2(flange(q,.0022,'paint',skip=s.seam),flange(q.copy().offset(-.0018),dep,'void',skip=s.seam,roll=.0016))
        arch=s.liners(); shell=[mr,fl(mr),fc,fl(fc),m.mirror(),[q.mirror() for q in fl(m)]]
        extra=both(merge([under],'under')); N.append(('body',(0,0,0),flat(shell)+[extra]+[both(q) for q in arch+tails+front+qx if q is not None]+[both(q) for q in rwx+wsx if q is not None]+s.trims()))
        N.append(('body/lens',(0,0,0),[both(q) for q in lens])); N.append(('body/glass_ws',(0,.93,.9),[both(wsg)])); N.append(('body/glass_rw',(0,.95,-1.4),[both(rwg)]))
        if qg is not None: N.append(('body/glass_qr',(0,0,0),[qg]));N.append(('body/glass_ql',(0,0,0),[qg.mirror()]))
        under_h=hood.copy('under').offset(-.018).flip(); N.append(('hood',(0,p['cowl'][1]-.01,p['hood'][0]+.01),[both(hood)]+[both(q) for q in fl(hood)]+[both(under_h)]))
        under_t=trunk.copy('under').offset(-.018).flip(); N.append(('trunk',(0,.94,p['trunkz']),[both(trunk)]+[both(q) for q in fl(trunk)]+[both(under_t)]+s.trunk_ex()))
        for (nm,bm,bx) in(('bumper_f',bf,bfx),('bumper_r',br_,brx)):
            ms=[both(bm),both(flange(bm,.02,bm.mat,skip=s.seam)) if p['bumper']=='skin' else None]+[both(q) for q in bx if q is not None]; ms=[q for q in ms if q is not None]
            ms.append(s.plate(nm=='bumper_f')) if nm=='bumper_f' or s.k=='poyraz' else None
            N.append((nm,(0,.45,(p['front'][2][1] if nm[-1]=='f' else p['rear'][2][1])),ms))
        for i,(dr,ex,gls) in enumerate(out):
            hz=max(q[0] for q in (p['door1'] if i==0 else p['door2'])); h=s.handle(*d['handles'][i]); ms=flat([dr,fl(dr)])+[q for q in ex if q is not None]+h
            if i==0: ms+=s.mirror_part()
            if d['strip']: ms+=s.strip(dr)
            for sd,fn in(('r',lambda q:q),('l',lambda q:q.mirror())):
                nm=f"door_{'f' if i==0 else 'r'}{sd}"; px=float(s.side_x(hz,.6))*(1 if sd=='r' else -1); N.append((nm,(px,.6,hz),[fn(q) for q in ms if q is not None])); N.append((nm+'/glass',(px,.6,hz),[fn(gls)]))
        s.full=full; s.shellR=m; s.make_kit(); return s
    def front_z(s,x,y,front=True):
        z=2.6 if front else -2.7; sg=1 if front else -1; x=float(x);y=float(y)
        for _ in range(60):
            dd=float(s.b.lower(np.array([x]),np.array([y]),np.array([z]))[0]); z-=sg*dd*.8
            if abs(dd)<1e-5: break
        return z
    def liners(s):
        p=s.p; out=[]
        for c in(p['axF'],p['axR']):
            th=np.radians(np.linspace(-25,205,40)); r=p['archR']+.004; Z=c+r*np.cos(th);Y=p['tyreR']+r*np.sin(th); k=np.linspace(0,1,8)[:,None]; xo=s.side_x(Z,np.maximum(Y,.17))-.006; X=.40+(xo-.40)*k
            g=grid(np.stack([X,np.broadcast_to(Y,X.shape),np.broadcast_to(Z,X.shape)],-1),'under'); cen=np.array([0,p['tyreR'],c]); q=g.v-cen; q[:,0]=0
            if (q*g.n).sum()>0: g.flip()
            out.append(orient(g)); t=np.linspace(0,2*np.pi,48,endpoint=False); d_=extrude(np.c_[r*np.cos(t),r*np.sin(t)],.004,mat='under').rot('y',90).move(.40,p['tyreR'],c); out.append(clip(d_,d_.v[:,1],False,.16))
        return out
    def strip(s,m):
        y,h=s.d['strip']; q=clip(m,np.abs(m.v[:,1]-y),True,h); q=clip(q,np.where(q.v[:,0]>.5,-1.,1.),True,0); a=s.p['archR']+.075; q=clip(q,np.maximum(q.v[:,2]-(s.p['axF']-a),(s.p['axR']+a)-q.v[:,2]),True,0)
        if not len(q.f): return []
        q=q.copy('blackplastic').offset(.007); c=clip(q,np.abs(q.v[:,1]-y),True,.005).copy('chrome').offset(.0012); return [q,flange(q,.009,'blackplastic')]+([c,flange(c,.002,'chrome')] if s.k=='atmaca' else [])
    def handle(s,z,y):
        x=float(s.side_x(z,y)); return [rbox(.012,.030,.145,.005,2,'black').move(x-.002,y,z),rbox(.014,.016,.118,.006,3,'chrome' if s.d['trim']=='chrome' else 'black').move(x+.020,y+.002,z),rbox(.022,.014,.014,.004,2,'black').move(x+.008,y+.002,z+.052),rbox(.022,.014,.014,.004,2,'black').move(x+.008,y+.002,z-.052),cyl(.008,.006,14,'x','chrome',.001).move(x+.003,y-.004,z-.092)]
    def mirror_part(s):
        p=s.p; z=p['cowl'][0]-.235; y=p['cowl'][1]+.085; x=float(p['gb']-p['tum']*(y-.93)); mat='black' if s.k=='atmaca' else 'paint'
        f=lambda X,Y,Z:rmax(rbox3(X,Y,Z,.098,.060,.055,.030),-(Z+.035),.006); sh=polygonize(f,(-.12,-.08,-.07),(.12,.08,.07),.007,mat); sh=clip(sh,sh.v[:,2],False,-.0345) if False else sh
        gl=rbox(.172,.098,.004,.0019,1,'mirror').move(0,0,-.0355); g=merge([sh]); 
        out=[sh,gl,rbox(.186,.110,.004,.0018,1,'black').move(0,0,-.0335)]
        for q in out: q.rot('y',-10).move(x+.150,y+.005,z)
        return out+[tube([(x-.01,y-.035,z+.02),(x+.05,y-.03,z+.015),(x+.09,y-.02,z+.01)],[.022,.016,.014],12,'black'),rbox(.012,.085,.10,.005,2,'black').rot('z',-8).move(x+.004,y-.025,z+.02)]
    def plate(s,front):
        y,z=s.d['plateF' if front else 'plateR']; sg=1 if front else -1; z=s.front_z(0,y,front)+sg*(.012 if s.p['bumper']=='skin' or not front else .062); q=rbox(.52,.112,.004,.0015,1,'black').move(0,y,z); w,h=.2575,.0535; zz=z+sg*.0026
        v=np.array([[-w,y-h,zz],[w,y-h,zz],[w,y+h,zz],[-w,y+h,zz]]); u=np.array([[1,0],[0,0],[0,1],[1,1.]]) if front else np.array([[0,0],[1,0],[1,1],[0,1.]]); return merge([orient(Mesh(v,np.tile([0,0,sg],(4,1)),[[0,1,2],[0,2,3]],u,'plate'))]) if False else [q,orient(Mesh(v,np.tile([0,0,sg],(4,1)),[[0,1,2],[0,2,3]],u,'plate'))][1]
    def trunk_ex(s): return [] if s.k=='poyraz' else [s.plate(False)]
    def trims(s):
        p,d=s.p,s.d; o=[]
        # silecekler
        a=p['cowl']; n=s.b.plw[1]
        for x0,x1 in((-.50,.02),(.05,.55)):
            pts=[]; 
            for t in np.linspace(0,1,8):
                x=x0+(x1-x0)*t; y=a[1]+.035+.030*np.sin(t*np.pi*.5); z=a[0]-(y-a[1])*n[1]/n[0]-p['wsc']*x*x; pts.append((x,y+n[1]*.012,z+n[0]*.012))
            o.append(tube(pts,.004,6,'black')); q=np.array(pts); q[:,1]-=.006; q[:,2]+=.003; o.append(tube([(x0-.03,a[1]+.0,a[0]-p['wsc']*x0*x0+.03),tuple(q[3]),tuple(q[4])],.0055,6,'black'))
        o.append(rbox(1.18,.012,.085,.005,2,'black').rot('x',4).move(0,a[1]+.002,a[0]+.012))
        for x,y,r in d['exhaust']:
            z=s.front_z(x,.30,False); o.append(revolve([(-.10,r*.86),(.10,r*.86),(.10,r),(-.10,r)],24,'z','chrome').move(x,y,z+.055)); o.append(cyl(r*.84,.01,20,'z','black').move(x,y,z+.03)); o.append(rbox(.36,.15,.30,.06,4,'underm').move(x*.6,.235,z+.36))
        o.append(cyl(.010,.02,12,'y','black').move(-.60,float(s.b.R(-.5))-.035,.18) if False else rbox(.01,.01,.01,.002,1,'black').move(0,.5,0))
        # alt takım: şaft, diferansiyel, kollar
        o.append(tube([(0,.22,p['axF']-.45),(0,.235,p['axR']+.12)],.036,14,'underm')); o.append(polygonize(lambda x,y,z:np.sqrt(x*x+y*y+z*z*.6)-.105,(-.14,)*3,(.14,)*3,.02,'underm').move(0,.25,p['axR']))
        for ax_ in(p['axF'],p['axR']): o.append(tube([(-.62,.24,ax_),(.62,.24,ax_)],.030,12,'underm')); 
        for sg in(-1,1): o.append(tube([(sg*.30,.20,p['axF']+.35),(sg*.62,.20,p['axF'])],.018,8,'underm')); o.append(tube([(sg*.34,.21,p['axR']+.55),(sg*.60,.22,p['axR'])],.020,8,'underm'))
        o.append(tube([(.20,.20,p['axF']-.35),(.18,.185,0),(.12,.20,-.9),(-.10,.24,p['axR']-.2),(-.40,.23,p['axR']-.55)],.026,10,'underm'))
        if d['strip']:
            q=s.strip(s.fenders()); o+= [both(w) for w in q if w is not None]
        # damla oluğu / tavan çıtası
        for sg in(-1,1):
            z=np.linspace(p['wst'][0]-.02,p['rwt'][0]+.02,20); y=np.array([1.0]*20)*0+s.b.R(z)-p['roofc']*.85-.012; x=(p['gb']-p['tum']*(y-.93)-p['gbow']*((z+.25)/1.2)**2-.05*(y-1.1)**2)-.012; q=np.c_[x,y,z]
            for i in range(20):
                v=q[i].copy(); g=grad(s.b,v[None])[0]; dd=float(s.b(np.array([v[0]]),np.array([v[1]]),np.array([v[2]]))[0]); q[i]=v-g*dd
            q[:,0]*=sg; o.append(tube(q,.0045,6,'chrome' if d['trim']=='chrome' else 'black'))
        return o
    def fenders(s): return s.shell_half
    # ---- modifiye parçaları
    def make_kit(s):
        p,b=s.p,s.b; N=s.nodes; full=s.full; R=p['archR']
        # vidalı çamurluk genişletme
        for tag,c in(('f',p['axF']),('r',p['axR'])):
            rho=lambda q:np.hypot(q.v[:,2]-c,q.v[:,1]-p['tyreR']); q=clip(full,np.where(full.v[:,0]>.45,rho(full),9.),True,R+.085); q=clip(q,q.v[:,1],False,p['sill']+.03); q=clip(q,np.where(np.abs(q.n[:,0])>.35,-1.,1.),True,0)
            t=np.clip((rho(q)-R)/.085,0,1); lift=.004+.050*(1-t)**1.6+.006*(t<.97); inner=q.copy('kit'); inner.v=inner.v+np.c_[lift,0*lift,0*lift]; nn=np.c_[np.full(len(t),.86),(inner.v[:,1]-p['tyreR'])*0,0*t]; rad=nrm(np.c_[0*t,inner.v[:,1]-p['tyreR'],inner.v[:,2]-c]); slope=.050*1.6*(1-t)**.6/.085; inner.n=nrm(np.c_[np.ones(len(t)),0*t,0*t]+rad*slope[:,None]); inner=orient(inner)
            rv=[inner,flange(inner,.03,'kit',roll=.003)]
            for a in np.radians(np.linspace(20,160,7)):
                r=R+.068; z=c+r*np.cos(a); y=p['tyreR']+r*np.sin(a); rv.append(cyl(.007,.008,8,'x','metal',.002).move(float(s.side_x(z,y))+.012,y,z))
            N.append((f'kit_flares/{tag}' if False else f'kit_flares_{tag}',(0,0,0),[both(w) for w in rv if w is not None]))
        # ön lip
        zf=lambda x,y,z:rmax(rmax(b.lower(x,np.maximum(y,.24)*0+.26,z)-.045,np.abs(y-(p['sill']-.012))-.007,.004),(p['axF']+R+.03)-z,.01); q=polygonize(zf,(0,.10,1.4),(1.0,.24,2.5),.009,'kit',half=True); st=[tube([(x,p['sill']-.01,s.front_z(x,.26)+.028),(x,p['sill']+.12,s.front_z(x,.33)+.004)],.004,8,'metal') for x in(.28,.52)]; N.append(('kit_lip',(0,0,0),[both(q)]+[both(w) for w in st]))
        # marşpiyel
        z0,z1=p['axR']+R+.04,p['axF']-R-.04; f=lambda x,y,z:rmax(rmax(rmax(x-(b.half(z,.30)+.020+.03*np.clip((.26-y)/.12,0,1)),np.abs(y-(p['sill']+.02))-.055,.012),z-z1,.02),z0-z,.02); q=polygonize(lambda x,y,z:rmax(f(x,y,z),.70-x,.005),(.68,.06,z0-.03),(1.0,.32,z1+.03),.011,'kit'); N.append(('kit_skirt',(0,0,0),[both(q)]))
        # difüzör
        zr=p['rear'][2][1]; fs=[rbox(.86,.010,.34,.004,2,'kit').rot('x',12).move(0,p['sill']+.005,zr+.12)]+[rbox(.008,.085,.30,.003,1,'kit').rot('x',12).move(x,p['sill']-.02,zr+.10) for x in(-.36,-.18,0,.18,.36)]; N.append(('kit_diffuser',(0,0,0),fs))
        # bagaj üstü kanatlar
        zt=p['rear'][3][1]+.10; yt=float(b.T(zt))-.004
        x=np.linspace(-.66,.66,40); prof=[(-.10,.0),(-.02,.055),(.02,.066),(.045,.060),(.050,.046),(.0,.0)]; P=np.array([[(a,yt-p['crown']*(a/.8)**2+h*(1-(abs(a)/.70)**6*.8),zt-zz+p['bowR']*(abs(a)/.8)**2.6) for a in x] for zz,h in prof]); q=grid(P,'paint'); q=split_normals(q); N.append(('kit_ducktail',(0,0,0),[q]))
        def airfoil(ch,th,n=14):
            t=np.linspace(0,1,n); up=th*np.sin(np.pi*t**.6)+.12*ch*t**2; lo=-th*.15*np.sin(np.pi*t)+.12*ch*t**2-.0; return np.r_[np.c_[t*ch,up],np.c_[t*ch,lo][::-1][1:-1]]
        w=extrude(airfoil(.27,.028),1.52,mat='kit').rot('y',90); zmax=w.v[:,2].max(); w.move(0,0,0); hw=w.v[:,1].max(); w.move(0,yt+.235,zt+.10-w.v[:,2].mean()); ms=[w]
        for sg in(-1,1):
            ms.append(extrude([(-.15,-.055),(.13,-.040),(.13,.040),(-.15,.060)],.006,mat='kit').rot('y',90).move(sg*.763,yt+.25,zt+.02)); ms.append(extrude([(-.05,0),(.10,0),(.045,.24),(-.02,.24)],.010,mat='metal').rot('y',90).move(sg*.42,yt-.004,zt+.07)); ms.append(rbox(.05,.008,.19,.003,1,'metal').move(sg*.42,yt,zt+.045))
        N.append(('kit_wing',(0,0,0),ms))
        # cam üstü güneşlik bandı
        q=clip(s.skin,np.maximum(sdpoly(s.skin.v[:,0],s.skin.v[:,1],p['ws'],.035),.02-s.skin.v[:,2]),True,-.014); yb=p['ws'][2][1]-.105; q=clip(q,q.v[:,1],False,yb).copy('sunstrip').offset(-.0008); q2=both(q); w=q2.v[:,0].max(); q2.uv=np.c_[.5-q2.v[:,0]/(2*w),(q2.v[:,1]-yb)/(.105)]; N.append(('kit_sunstrip',(0,0,0),[q2]))
        # tavan rayı yerine: neon tüpleri
        nn=[tube([(sg*.70,p['sill']-.03,z0+.05),(sg*.70,p['sill']-.03,z1-.05)],.010,8,'neon') for sg in(-1,1)]; N.append(('kit_neon',(0,0,0),nn))
        # kaput havalandırması
        o=[]; zc=p['axF']+.02
        for sg in(-1,1):
            y0=float(b.T(zc))-p['crown']*(.30/.8)**2; fr=rbox(.23,.016,.30,.006,2,'black').move(0,0,0); sl=[rbox(.20,.006,.040,.002,1,'blackplastic').rot('x',-28).move(0,.010,-.11+.055*i) for i in range(5)]
            for q in [fr]+sl: ang=np.degrees(np.arctan((float(b.T(zc+.1))-float(b.T(zc-.1)))/.2)); q.rot('x',-ang).move(sg*.36,y0+.006,zc); o.append(q)
        N.append(('hood/kit_vents',(0,p['cowl'][1]-.01,p['hood'][0]+.01),o))
def split_normals(m,ang=35):
    v=m.v[m.f].reshape(-1,3); fn=nrm(np.cross(m.v[m.f[:,1]]-m.v[m.f[:,0]],m.v[m.f[:,2]]-m.v[m.f[:,0]])); acc={}; key=np.round(v,5); u,inv=np.unique(key,axis=0,return_inverse=True); inv=inv.ravel(); fi=np.repeat(np.arange(len(m.f)),3); order=np.argsort(inv); N_=np.zeros_like(v); b=np.searchsorted(inv[order],np.arange(len(u)+1)); c=np.cos(np.radians(ang))
    for i in range(len(u)):
        ids=order[b[i]:b[i+1]]; f=fn[fi[ids]]; w=(f@f.T>c).astype(float); N_[ids]=w@f
    return Mesh(v,nrm(N_),np.arange(len(v)).reshape(-1,3),mat=m.mat)
Car.shell_half=property(lambda s:clip(s.full,np.maximum(s.sideF(s.full,s.p['door1'],.03),-9.) if not s.p['door2'] else np.minimum(s.sideF(s.full,s.p['door1'],.03),s.sideF(s.full,s.p['door2'],.03)),False,.002))
def _run(k):
    import time; t=time.time(); c=Car(k)
    c.full=None
    # trims() full yüzeye ihtiyaç duyar
    m=c.skin
    for a in(c.p['axF'],c.p['axR']): m=clip(m,np.where(m.v[:,0]>.40,np.hypot(m.v[:,2]-a,m.v[:,1]-c.p['tyreR'])-c.p['archR'],1.),False,0)
    c.full=clip(m,m.v[:,1],False,c.p['sill']+.004); c.run(); return c
if __name__=='__main__':
    import os,sys,time; os.makedirs('out',exist_ok=True)
    from concurrent.futures import ProcessPoolExecutor
    def one(k):
        t=time.time(); c=_run(k); n=save(f'out/car_{k}.ymesh',c.nodes,{'title':c.p['title'],'axF':c.p['axF'],'axR':c.p['axR'],'tyreR':c.p['tyreR'],'track':c.p['track']}); return k,n,len(c.nodes),round(time.time()-t,1)
    for k in SPECS: print(one(k))
