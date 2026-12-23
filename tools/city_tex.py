import numpy as np, random; from PIL import Image,ImageDraw,ImageFilter; from make_tex import font,nmap,O; from scipy.ndimage import gaussian_filter
R=random.Random(5); NP=np.random.default_rng(5)
def save(im,n): im.save(O+n)
def signs():
    N=[('MAHALLE FIRINI','Taze ekmek, simit','8C3B12','FFF3D6'),('ŞİRİN MANAV','Günlük sebze meyve','1E6B2C','FFFFFF'),('USTA LASTİK','Rot, balans, jant','141414','FFC400'),('ÇINAR KIRAATHANESİ','Çay, oralet, tavla','23395B','F4E9CD'),('USTA DÖNER','Ekmek arası, dürüm','B3131A','FFFFFF'),('YILDIZ BERBER','Saç, sakal','F2F2F2','C1121F'),('DEMİR NALBUR','Boya, hırdavat','E07A00','101010'),('ÖZEN ECZANESİ','Eczane','FFFFFF','C8102E'),('GÜL TUHAFİYE','İplik, düğme, yün','B23A78','FFFFFF'),('ŞİMŞEK ELEKTRİK','Tesisat, avize','0B3C8C','FFE100'),('BEREKET MARKET','Süt, yumurta, su','C4161C','FFFFFF'),('KARDEŞLER OTO','Kaporta, boya, elektrik','1A1A1A','FF4A1C'),('SAHİL ÇAY OCAĞI','Tost, limonata','0F5E5A','F7F3E3'),('NUR TERZİ','Tadilat, dikiş','F4EBDD','5B2A1A'),('BİLGE KIRTASİYE','Okul, ofis, fotokopi','FFD400','1B2A6B'),('PAMUK KURU TEMİZLEME','Halı, perde, takım','2D9CDB','FFFFFF'),('CAN TELEFON','Tamir, aksesuar','2B2B2B','4CE0B3'),('EMEK EMLAK','Satılık, kiralık','163A24','F0D27A')]
    w,h=1360,300; im=Image.new('RGB',(w*3,h*6)); em=None
    for i,(a,b,bg,fg) in enumerate(N):
        t=Image.new('RGB',(w,h),'#'+bg); d=ImageDraw.Draw(t); s=170; 
        while font('DIN Condensed Bold.ttf',s).getlength(a)>w-90: s-=6
        d.text((w/2,120),a,font=font('DIN Condensed Bold.ttf',s),fill='#'+fg,anchor='mm'); d.text((w/2,250),b,font=font('Arial.ttf',48),fill='#'+fg,anchor='mm'); d.rectangle((6,6,w-7,h-7),outline='#'+fg,width=5); im.paste(t,((i%3)*w,(i//3)*h))
    n=gaussian_filter(NP.normal(0,1,(h*6//8,w*3//8)),4); n=np.asarray(Image.fromarray(n.astype(np.float32)).resize((w*3,h*6))); a=np.asarray(im).astype(float)*(1-np.clip(n*1.2,0,.16)[...,None]); save(Image.fromarray(a.astype(np.uint8)),'tabela_d.jpg')
def windows():
    S=512; im=Image.new('RGB',(S*4,S*4)); em=Image.new('RGB',(S*4,S*4))
    for i in range(16):
        k=R.random(); base=(22,25,28); t=Image.new('RGB',(S,S),base); d=ImageDraw.Draw(t); lit=R.random()<.42; warm=R.choice([(255,196,120),(255,214,160),(230,235,255),(255,180,96)])
        if k<.55: # tül
            c=R.choice([(176,174,168),(160,158,150),(186,180,166)]); x=np.arange(S); f=(np.sin(x/9.+np.sin(x/37.)*2)*.10+.86)*(1 if True else 0); a=np.array(c)[None,None]*f[None,:,None]*np.linspace(1,.86,S)[:,None,None]; t=Image.fromarray(a.astype(np.uint8)); d=ImageDraw.Draw(t); 
            if R.random()<.5: g=R.randint(150,330); d.rectangle((g,0,g+R.randint(40,120),S),fill=base)
        elif k<.8:
            c=R.choice([(120,70,52),(70,86,108),(140,126,96),(92,104,80)]); x=np.arange(S); f=np.sin(x/14.+np.sin(x/50.))*.18+.8; a=np.array(c)[None,None]*f[None,:,None]*np.ones((S,1,1)); t=Image.fromarray(a.astype(np.uint8)); d=ImageDraw.Draw(t); d.rectangle((R.randint(110,170),0,R.randint(330,400),S),fill=base)
        im.paste(t,((i%4)*S,(i//4)*S)); a=np.asarray(t).astype(float)/190.; y,x=np.mgrid[0:S,0:S]/S; g=np.exp(-((x-.5)**2+(y-.25)**2)*2.2)[...,None]; e=(np.clip(a*.9+.10,0,1)*g*np.array(warm)*(1 if lit else 0)); em.paste(Image.fromarray(np.clip(e,0,255).astype(np.uint8)),((i%4)*S,(i//4)*S))
    save(im,'wglass_d.jpg'); save(em,'wglass_e.jpg')
def shops():
    W,H=1024,1024; im=Image.new('RGB',(W*4,H)); em=Image.new('RGB',(W*4,H))
    for k in range(4):
        t=Image.new('RGB',(W,H),(38,34,30)); d=ImageDraw.Draw(t); d.rectangle((0,0,W,130),fill=(96,94,90)); d.rectangle((0,860,W,H),fill=(74,68,62)); 
        for i in range(4): d.rectangle((90+i*240,40,230+i*240,66),fill=(255,250,235))
        for r in range(5):
            y=230+r*125; d.rectangle((40,y,W-40,y+10),fill=(120,112,100)); x=50
            while x<W-80:
                w=R.randint(18,54);h=R.randint(40,96); c=R.choice([(180,50,40),(210,160,60),(60,110,150),(90,140,80),(200,196,188),(120,70,120),(220,120,50)]); f=R.uniform(.55,1); d.rectangle((x,y-h,x+w,y),fill=tuple(int(v*f) for v in c)); d.rectangle((x+3,y-h*.7,x+w-3,y-h*.35),fill=tuple(int(v*f*.6+70) for v in c)); x+=w+R.randint(2,14)
        d.rectangle((R.randint(100,500),700,R.randint(620,900),900),fill=(88,60,40)); t=t.filter(ImageFilter.GaussianBlur(2.2)); im.paste(t,(k*W,0)); em.paste(Image.fromarray((np.asarray(t).astype(float)*np.array([1,.90,.72])).clip(0,255).astype(np.uint8)),(k*W,0))
    save(im,'vitrin_d.jpg'); save(em,'vitrin_e.jpg')
def rails():
    im=Image.new('RGBA',(512,512),(26,26,28,0)); d=ImageDraw.Draw(im)
    for i in range(8): x=i*64+32; d.rectangle((x-6,0,x+6,511),fill=(28,28,30,255)); d.ellipse((x-22,150,x+22,194),outline=(28,28,30,255),width=9)
    for y in(0,498,330,344): d.rectangle((0,y,511,y+13),fill=(28,28,30,255))
    save(im,'korkuluk_d.png')
def lines():
    n=NP.random((512,512)); n=gaussian_filter(n,1.2); n=(n-n.min())/(n.max()-n.min()); m=gaussian_filter(NP.random((512,512)),14); m=(m-m.min())/(m.max()-m.min()); a=np.clip((n*.6+m*.9-.42)*5,0,1)*.92; im=np.dstack([np.full((512,512),226)]*2+[np.full((512,512),220),a*255]).astype(np.uint8); save(Image.fromarray(im,'RGBA'),'cizgi_d.png')
    y,x=np.mgrid[0:1024,0:1024]/1024.; h=gaussian_filter(NP.normal(0,1,(1024,1024)),2); e=np.minimum.reduce([x,1-x,y,1-y]); e=e+gaussian_filter(NP.normal(0,1,(1024,1024)),6)*.05; al=np.clip((e-.012)*60,0,1)*.80; c=28+h*26; save(Image.fromarray(np.dstack([c,c,c+1,al*255]).clip(0,255).astype(np.uint8),'RGBA'),'yama_d.png')
    r=np.hypot(x-.5,y-.5); q=gaussian_filter(NP.normal(0,1,(1024,1024)),30)*30; q2=gaussian_filter(NP.normal(0,1,(1024,1024)),8)*8; al=np.clip((.40-r+q*.10+q2*.04)*3.2,0,1)*.62; save(Image.fromarray(np.dstack([np.full_like(al,12),np.full_like(al,11),np.full_like(al,11),al*255]).astype(np.uint8),'RGBA'),'leke_d.png')
    im=Image.new('RGB',(512,512),(214,170,20)); d=ImageDraw.Draw(im); 
    for i in range(-1,3): d.polygon([(i*256,0),(i*256+128,0),(i*256+128,512),(i*256,512)],fill=(24,24,25))
    a=np.asarray(im).astype(float)*(1-np.clip(gaussian_filter(NP.normal(0,1,(512,512)),3)*1.8,0,.4)[...,None]); save(Image.fromarray(a.astype(np.uint8)),'kasis_d.jpg')
def plates():
    S=512; im=Image.new('RGBA',(S*4,S*2),(150,152,156,0)); 
    def cell(k): t=Image.new('RGBA',(S,S),(150,152,156,0)); return t,ImageDraw.Draw(t)
    import math
    t,d=cell(0); P=[(256+246*math.cos(math.radians(22.5+45*i)),256+246*math.sin(math.radians(22.5+45*i))) for i in range(8)]; d.polygon(P,fill=(255,255,255,255)); d.polygon([(256+(x-256)*.93,256+(y-256)*.93) for x,y in P],fill=(196,18,28,255)); d.text((256,262),'DUR',font=font('DIN Condensed Bold.ttf',250),fill='white',anchor='mm'); im.paste(t,(0,0))
    for k,tx in((1,'30'),(2,'20')): t,d=cell(k); d.ellipse((8,8,504,504),fill=(200,18,28,255)); d.ellipse((62,62,450,450),fill=(255,255,255,255)); d.text((256,268),tx,font=font('DIN Condensed Bold.ttf',300),fill=(15,15,16,255),anchor='mm'); im.paste(t,(k*S,0))
    t,d=cell(3); d.polygon([(256,20),(500,470),(12,470)],fill=(200,18,28,255)); d.polygon([(256,96),(436,430),(76,430)],fill=(255,255,255,255)); d.arc((150,300,362,480),180,360,fill=(15,15,16,255),width=34); d.rectangle((110,376,402,404),fill=(15,15,16,255)); im.paste(t,(3*S,0))
    t,d=cell(7); d.ellipse((30,30,482,482),fill=(140,142,146,255)); im.paste(t,(3*S,S)); save(im,'levha_d.png')
def tentes():
    for i,(a,b) in enumerate((((178,28,30),(236,230,218)),((24,92,60),(236,230,218)),((28,58,120),(228,228,224)))):
        im=Image.new('RGB',(512,256),a); d=ImageDraw.Draw(im); d.rectangle((256,0,511,255),fill=b); save(im,f'tente{i+1}_d.jpg')
if __name__=='__main__':
    import multiprocessing as mp
    with mp.get_context('fork').Pool(7) as p: [r.get() for r in [p.apply_async(f) for f in(signs,windows,shops,rails,lines,plates,tentes)]]
    print('sokak dokuları tamam')
