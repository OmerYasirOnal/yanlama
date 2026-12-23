"""Birim jantlar (yarıçap 1, genişlik 1; dış yüz +x), disk ve kaliper."""
import numpy as np; from geo import *
def loft(secs,mat,cap=True):
    P=np.array(secs); m=grid(np.concatenate([P,P[:,:1]],1),mat); c=P.mean(1); d=((m.v-np.repeat(c,P.shape[1]+1,0))*m.n).sum()
    if d<0: m.flip()
    m=orient(m); out=[m]
    if cap:
        for e in(0,-1):
            v=np.vstack([c[e],P[e]]); t=nrm(c[e]-c[1 if e==0 else -2]); k=P.shape[1]; out.append(orient(Mesh(v,np.repeat(t[None],k+1,0),[[0,i+1,(i+1)%k+1] for i in range(k)],mat=mat)))
    return merge(out,mat)
def section(w,d,n=5,p=3.2):
    a=np.linspace(0,2*np.pi,4*n,endpoint=False)+np.pi/(4*n); c,s=np.cos(a),np.sin(a); return np.c_[np.sign(c)*np.abs(c)**(2/p)*w/2,np.sign(s)*np.abs(s)**(2/p)*d/2]
def spoke(r0,r1,w0,w1,d0,d1,x0,x1,a0=0,a1=0,mat='rim',n=9,bow=0,p=3.2):
    S=[]
    for t in np.linspace(0,1,n):
        r=r0+(r1-r0)*t; a=np.radians(a0+(a1-a0)*t); sec=section(w0+(w1-w0)*t,d0+(d1-d0)*t,p=p); x=x0+(x1-x0)*t+bow*np.sin(np.pi*t); rad=np.array([0,np.cos(a),np.sin(a)]); tan=np.array([0,-np.sin(a),np.cos(a)]); S.append(np.array([x,0,0])+rad*r+sec[:,:1]*tan+sec[:,1:]*np.array([1,0,0]))
    return loft(S,mat)
def ring(ms,n,off=0): return [q.copy().rot('x',off+360*i/n) for i in range(n) for q in ms]
def barrel(lip='rimlip',depth=.18,mat='rim'):
    o=[revolve([(-.50,1.0),(-.50,.945),(-.46,.925),(-.38,.925),(-.30,.865),(.18,.865),(.30,.90),(.44,.93)],72,'x',mat,sharp=40)]
    o.append(revolve([(.5-depth-.10,.885),(.5-depth,.905),(.46,.945),(.485,.950),(.50,.965),(.505,.985),(.495,1.0),(.46,1.005)],72,'x',lip,sharp=50)); o.append(revolve([(.46,1.0),(.44,.93),(-.46,.925),(-.5,1.0)],72,'x','steel',sharp=30)); return o
def nuts(n,r,x,s=.030,mat='chrome'): return ring([cyl(s,.05,6,'x',mat,.004).move(x,r,0)],n)
def cap(r,x,mat='black'): return [revolve([(x,r*1.12),(x+.02,r*1.08),(x+.045,r*.9),(x+.055,r*.5),(x+.057,1e-4)],32,'x',mat)]
def steel():
    o=barrel('rim',.10); prof=[(.12,.90),(.20,.84),(.28,.70),(.30,.60),(.26,.48),(.22,.36),(.24,.28),(.30,.24),(.31,.20)]
    d=revolve(prof,72,'x','rim',sharp=60); o+=[d,revolve([(a-.03,r) for a,r in prof],72,'x','under',sharp=60).flip()]
    o+=ring([cyl(.062,.02,20,'x','void').scale(1,1,1).move(.292,.655,0),torus(.062,.010,20,6,'x','rim').move(.295,.655,0)],12); o+=nuts(4,.34,.25); o+=cap(.20,.31,'chrome'); return o
def yildiz():
    o=barrel('rimlip',.22); s=[spoke(.10,.90,.34,.20,.16,.13,.20,.10,bow=.05,p=4)]; o+=ring(s,5); o+=[revolve([(.10,.26),(.24,.25),(.27,.20),(.27,1e-4)],40,'x','rim',sharp=40)]; o+=nuts(5,.185,.285); o+=cap(.105,.27); return o
def orgu():
    o=barrel('rimlip',.30); s=[]
    for sg in(-1,1): s.append(spoke(.24,.885,.060,.040,.09,.055,.16,.09,0,sg*22,p=2.6,bow=.03))
    o+=ring(s,14); o+=[revolve([(.02,.30),(.17,.29),(.21,.25),(.21,1e-4)],48,'x','rim',sharp=40),revolve([(.05,.90),(.135,.895),(.15,.872),(.135,.85),(.05,.845)],72,'x','rim',sharp=40)]; o+=ring([cyl(.011,.03,8,'x','chrome',.004).move(.150,.872,0)],28); o+=nuts(5,.20,.215,.026); o+=cap(.11,.21); return o
def alti():
    o=barrel('rim',.14,); s=[spoke(.12,.905,.24,.215,.17,.12,.17,.27,bow=-.035,p=5)]; o+=ring(s,6); o+=[revolve([(.05,.27),(.19,.26),(.22,.22),(.22,1e-4)],40,'x','rim',sharp=40)]; o+=nuts(5,.185,.24,.028,'neonnut'); o+=cap(.10,.22); return o
def disc():
    o=[]; 
    for x in(-.010,.010): o.append(revolve([(x-.004,.60*.12+.02),(x-.004,.145),(x+.004,.145),(x+.004,.60*.12+.02),(x-.004,.092)],56,'x','disc',sharp=20))
    o+=ring([rbox(.014,.045,.004,.001,1,'castiron').move(0,.118,0)],30); o.append(revolve([(-.012,.094),(.032,.090),(.040,.080),(.040,1e-4)],40,'x','castiron',sharp=30)); o+=ring([cyl(.0045,.0285,8,'x','void').move(0,.125,0),cyl(.0045,.0285,8,'x','void').rot('x',0).move(0,.108,.012)],18); return o
def caliper():
    f=lambda x,y,z:rmax(rmax(np.abs(np.hypot(y,z)-.124)-.030,np.abs(x)-.040,.010),np.abs(np.arctan2(y,z))*.13-.062,.010); m=polygonize(f,(-.05,-.08,.07),(.05,.08,.17),.006,'caliper'); g=clip(clip(m,np.abs(m.v[:,0])-.016,False,0),clip(m,np.abs(m.v[:,0])-.016,False,0).v[:,2],True,1); return [g]+[cyl(.015,.012,16,'x','steel',.003).move(sg*.038,np.sin(a)*.124,np.cos(a)*.124) for sg in(-1,1) for a in(-.22,.22)]
if __name__=='__main__':
    N=[('rim_sac',(0,0,0),steel()),('rim_yildiz',(0,0,0),yildiz()),('rim_orgu',(0,0,0),orgu()),('rim_alti',(0,0,0),alti()),('disc',(0,0,0),disc()),('caliper',(0,0,0),caliper())]; print('jant',save('out/wheels.ymesh',N))
