import numpy as np; from PIL import Image,ImageDraw,ImageFont,ImageFilter
O='../Assets/_Game/Art/Textures/'; F_='/System/Library/Fonts/Supplemental/'
def font(n,s): return ImageFont.truetype(F_+n,s)
def nmap(h,k): 
    gx=(np.roll(h,-1,1)-np.roll(h,1,1))*k; gy=(np.roll(h,1,0)-np.roll(h,-1,0))*k; n=np.dstack([-gx,-gy,np.ones_like(h)]); n/=np.linalg.norm(n,axis=2,keepdims=True); return Image.fromarray(((n*.5+.5)*255).astype(np.uint8))
def ribs():
    y,x=np.mgrid[0:1024,0:1024]/1024.; h=np.abs(np.sin(x*np.pi*64))*.5+np.abs(np.sin(y*np.pi*32))*.5; nmap(h*6,1).save(O+'ribs_n.png')
def plate(txt='34 YANLA 61'):
    im=Image.new('RGB',(1040,226),(238,238,236)); d=ImageDraw.Draw(im); d.rounded_rectangle((4,4,1035,221),18,outline=(20,20,20),width=7); d.rounded_rectangle((8,8,100,217),12,fill=(18,60,150)); f=font('Arial Bold.ttf',44); d.text((54,176),'TR',font=f,fill='white',anchor='mm'); f=font('DIN Condensed Bold.ttf',214); d.text((572,128),txt,font=f,fill=(16,16,18),anchor='mm'); im.save(O+'plate_d.png')
def strip(txt='YANLAMA'):
    im=Image.new('RGB',(2048,200),(10,10,12)); d=ImageDraw.Draw(im); f=font('Impact.ttf',150); w=sum(d.textlength(c,font=f)+46 for c in txt); x=1024-w/2
    for c in txt: d.text((x,96),c,font=f,fill=(235,235,238),anchor='lm'); x+=d.textlength(c,font=f)+46
    im.save(O+'sunstrip_d.png')
import __main__ as _M
if __name__=="__main__": ribs();plate();strip()
def dial(d,cx,cy,R,mx,step,lab,sub,f,red=None,fmt=str,col=(238,238,232),a0=-130,a1=130,minor=2):
    import math
    P=lambda a,r:(cx+r*math.sin(math.radians(a)),cy-r*math.cos(math.radians(a)))
    if red is not None: d.arc((cx-R,cy-R,cx+R,cy+R),a0+(a1-a0)*red/mx-90,a1-90,fill=(220,40,30),width=int(R*.05))
    n=int(mx/step)*minor
    for i in range(n+1):
        a=a0+(a1-a0)*i/n; M=i%minor==0; d.line((*P(a,R*.98),*P(a,R*(.86 if M else .91))),fill=col,width=int(R*(.022 if M else .012)))
        if M: d.text(P(a,R*.70),fmt(i//minor*step),font=f,fill=col,anchor='mm')
    d.text((cx,cy+R*.42),lab,font=font('DIN Condensed Bold.ttf',int(R*.17)),fill=col,anchor='mm'); 
    if sub: d.text((cx,cy-R*.32),sub,font=font('DIN Condensed Bold.ttf',int(R*.15)),fill=(200,200,196),anchor='mm')
def glow(im,name,lo=90,hi=150):
    """Işıma maskesi: yalnız yazı, çizgi ve kırmızı bölge; kadran zemini ışımaz."""
    a=np.asarray(im).astype(float); k=np.clip((a.max(2)-lo)/(hi-lo),0,1); Image.fromarray((a*k[...,None]).astype(np.uint8)).save(O+name+'.png')
def gauges():
    S=6000
    for st,(smax,sst,rmax_,red,col,bg) in enumerate(((220,20,8,6.2,(236,236,228),(13,13,14)),(260,20,9,7.4,(255,150,60),(9,9,11)),(260,20,8,6.4,(244,244,244),(11,11,12)))):
        W,H=int(.37*S),int(.108*S); im=Image.new('RGB',(W,H),bg); d=ImageDraw.Draw(im); cy=H/2-.002*S; R=.0475*S
        for cx in(W/2-.085*S,W/2+.040*S): d.ellipse((cx-R*1.05,cy-R*1.05,cx+R*1.05,cy+R*1.05),fill=(5,5,6),outline=(70,70,74),width=5)
        dial(d,W/2-.085*S,cy,R,rmax_,1,'x1000 d/dk','',font('DIN Alternate Bold.ttf',int(R*.21)),red,col=col); dial(d,W/2+.040*S,cy,R,smax,sst,'km/h','',font('DIN Alternate Bold.ttf',int(R*(.145 if smax>220 else .155))),col=col)
        for dy,l,a,b in((.018,'YAKIT','B','D'),(-.026,'ISI','S','H')): 
            cx=W/2+.135*S; c=cy-dy*S; r=.019*S; d.arc((cx-r,c-r,cx+r,c+r),190,350,fill=col,width=5); d.arc((cx-r,c-r,cx+r,c+r),190,215 if l=='YAKIT' else 190,fill=(220,40,30),width=9); d.arc((cx-r,c-r,cx+r,c+r),325 if l=='ISI' else 350,350,fill=(220,40,30),width=9); d.text((cx,c+r*.55),l,font=font('DIN Condensed Bold.ttf',34),fill=col,anchor='mm')
        im.save(O+f'gauges{st}_d.png'); glow(im,f'gauges{st}_e')
    im=Image.new('RGB',(512,512),(9,9,10)); d=ImageDraw.Draw(im); import math; f=font('DIN Alternate Bold.ttf',46)
    dial(d,256,256,236,2.0,.5,'BAR','TURBO',f,1.6,fmt=lambda v:('%.1f'%v),col=(255,255,255),minor=5); im.save(O+'gauge_boost_d.png'); glow(im,'gauge_boost_e')
    im=Image.new('RGB',(1504,416),(14,14,15)); d=ImageDraw.Draw(im); d.rounded_rectangle((250,60,1254,236),14,fill=(8,20,14),outline=(50,50,52),width=6); d.text((752,150),'FM 94.7   MAHALLE',font=font('DIN Alternate Bold.ttf',104),fill=(90,255,150),anchor='mm')
    for i in range(6): d.rounded_rectangle((250+i*170,272,250+i*170+150,352),10,fill=(32,32,34),outline=(66,66,70),width=4); d.text((325+i*170,312),str(i+1),font=font('DIN Alternate Bold.ttf',50),fill=(210,210,210),anchor='mm')
    im.save(O+'radio_d.png'); a=np.asarray(im).astype(int); g=(a[...,1]>120)&(a[...,1]-a[...,0]>60); Image.fromarray((np.dstack([a[...,k]*g for k in range(3)])).astype(np.uint8)).save(O+'radio_e.png')
def tyre():
    W,H=2048,1024; h=np.zeros((H,W)); y,x=np.mgrid[0:H,0:W]; v=y/H; u=x/W; tr=(v>.25)&(v<.75); t=(v-.25)/.5
    n=14; s=(u*n+np.abs(t-.5)*1.6)%1; blk=((s>.10)).astype(float); fine=(((u*n*3+np.abs(t-.5)*4.8)%1)>.10).astype(float); h=np.where(tr,blk*1.0+fine*.25,.6+.05*np.sin(v*H*.35))
    im=Image.new('L',(W,H),0); d=ImageDraw.Draw(im); f=font('Impact.ttf',120); 
    for yy,fl in((124,False),(900,True)): d.text((540,yy),'YANLAMA SPORT',font=f,fill=255,anchor='mm'); d.text((1560,yy),'195/50 R15',font=font('Arial Bold.ttf',70),fill=200,anchor='mm')
    h=h+np.asarray(im.filter(ImageFilter.GaussianBlur(1.5)))/255.*.8; from scipy.ndimage import gaussian_filter; nmap(gaussian_filter(h,1.6),2.2).save(O+'tyre_n.png'); c=np.full((H,W,3),255,np.uint8); c[np.asarray(im)>90]=(255,255,255); 
def flakes():
    r=np.random.default_rng(3); a=r.normal(0,1,(1024,1024,2)); from scipy.ndimage import zoom; a=np.repeat(np.repeat(a[:512,:512],2,0),2,1); n=np.dstack([a*.35,np.ones((1024,1024))]); n/=np.linalg.norm(n,axis=2,keepdims=True); Image.fromarray(((n*.5+.5)*255).astype(np.uint8)).save(O+'flake_n.png')
def grids():
    y,x=np.mgrid[0:512,0:512]; g=((x%32)<5)|((y%64)<8); Image.fromarray(np.where(g[...,None],60,16).repeat(3,2).astype(np.uint8)).save(O+'radcore_d.png'); nmap(g*2.,1).save(O+'radcore_n.png')
def siyrik():
    """Boya sıyrığı: uzun ince çizikler, astar grisi ve çıplak sac; saydam yerde boya görünür."""
    from scipy.ndimage import gaussian_filter as G
    r=np.random.default_rng(11); S=1024; u=lambda s:(lambda a:(a-a.mean())/a.std())(G(r.normal(0,1,(S,S)),s,mode='wrap'))
    ince=u((1.1,70)); orta=u((3.5,110)); leke=u((26,60))+.45*u((1.5,14))+.30*ince; a=np.clip((ince-.75)/.5,0,1)*.85+np.clip((orta-.9)/.4,0,1)*.9; a=np.clip(a*np.clip(.75+leke*.5,0,1)+np.clip((leke-1.7)/.25,0,1)*.8,0,1)
    v=np.clip(.55+.16*ince*.5+.14*orta*.5,.12,.9); c=np.dstack([v*1.0,v*.99,v*.96]); k=np.clip((leke-1.65)/.25,0,1)[...,None]; c=c*(1-k)+np.array([.34,.335,.33])*k
    Image.fromarray((np.dstack([c,a]).clip(0,1)*255).astype(np.uint8),'RGBA').save(O+'siyrik_d.png')
if __name__=="__main__": gauges();tyre();flakes();grids();siyrik()
