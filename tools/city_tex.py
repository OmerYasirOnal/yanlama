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
    """Her dükkân kendi vitrinini gösterir: sıra tabelalarla (signs) aynı, 3 sütun 6 satır."""
    W,H=1366,683; A=Image.new('RGB',(W*3,H*6)); E=Image.new('RGB',(W*3,H*6)); r=random.Random(18)
    def col(c,f): return tuple(int(min(255,v*f)) for v in c)
    def arka(duvar,zemin=(92,84,76)):
        y=np.linspace(0,1,H)[:,None,None]; x=np.abs(np.linspace(-1,1,W))[None,:,None]
        t=Image.fromarray((np.array(duvar)[None,None]*(1.05-.35*y)*(1-.25*x**2)).clip(0,255).astype(np.uint8)); d=ImageDraw.Draw(t)
        d.polygon([(0,H),(W,H),(W-150,520),(150,520)],fill=zemin); d.rectangle((0,0,W,58),fill=col(duvar,.55))
        for i in range(5): d.rectangle((110+i*250,18,250+i*250,36),fill=(255,250,236))
        return t,d
    def raf(d,x0,x1,ys,ciz,renk=(126,104,80)):
        for y in ys:
            x=x0+8
            while x<x1-30: x+=ciz(d,x,y)+r.randint(2,8)
            d.rectangle((x0,y,x1,y+11),fill=renk); d.rectangle((x0,y+11,x1,y+17),fill=col(renk,.5))
    def kutu(ren,w=(22,58),h=(36,88)):
        def f(d,x,y):
            a,b=r.randint(*w),r.randint(*h); c=col(r.choice(ren),r.uniform(.7,1.05)); d.rectangle((x,y-b,x+a,y),fill=c); d.rectangle((x+4,y-b*.7,x+a-4,y-b*.4),fill=col(c,1.5 if sum(c)<380 else .6)); return a
        return f
    def tezgah(d,x0,x1,y,c,h=170): d.rectangle((x0,y,x1,y+h),fill=c); d.rectangle((x0-8,y-14,x1+8,y+4),fill=col(c,1.45)); d.rectangle((x0,y+h-16,x1,y+h),fill=col(c,.5))
    def yuvar(d,x,y,a,b,c): d.ellipse((x-a,y-b,x+a,y+b),fill=col(c,.72)); d.ellipse((x-a*.86,y-b*.92,x+a*.72,y+b*.6),fill=c)
    def teker(d,x,y,q): d.ellipse((x-q,y-q,x+q,y+q),fill=(24,24,26)); d.ellipse((x-q*.88,y-q*.88,x+q*.88,y+q*.88),outline=(52,52,55),width=3); d.ellipse((x-q*.6,y-q*.6,x+q*.6,y+q*.6),fill=(168,170,174)); [d.line((x,y,x+q*.56*np.cos(k*1.2566),y+q*.56*np.sin(k*1.2566)),fill=(70,72,76),width=int(q*.16)) for k in range(5)]
    def masa(d,x,y,s=1.): 
        d.rectangle((x-70*s,y-6,x+70*s,y+6),fill=(150,40,34)); d.line((x-52*s,y,x-58*s,y+110*s),fill=(44,38,34),width=8); d.line((x+52*s,y,x+58*s,y+110*s),fill=(44,38,34),width=8)
        for u in(-34,20): d.polygon([(x+(u-8)*s,y-34*s),(x+(u+8)*s,y-34*s),(x+(u+6)*s,y-7),(x+(u-6)*s,y-7)],fill=(176,58,18)); d.ellipse((x+(u-14)*s,y-10,x+(u+14)*s,y-4),fill=(236,234,228))
    def iskemle(d,x,y,s=1.,c=(120,78,44)): d.rectangle((x-26*s,y,x+26*s,y+9),fill=c); [d.line((x+u*s,y,x+u*1.15*s,y+66*s),fill=col(c,.7),width=6) for u in(-22,22)]; d.rectangle((x-26*s,y-66*s,x-18*s,y),fill=c); d.rectangle((x-26*s,y-66*s,x+26*s,y-46*s),fill=c)
    def yazi(d,x,y,s,q,c): d.text((x,y),s,font=font('DIN Condensed Bold.ttf',q),fill=c,anchor='mm')
    def elbise(d,x,y,c,L=210,w=52): d.arc((x-10,y-30,x+10,y-8),180,60,fill=(190,190,190),width=4); d.polygon([(x-10,y-8),(x+10,y-8),(x+w,y+26),(x+w*.86,y+L),(x-w*.86,y+L),(x-w,y+26)],fill=c); d.line((x,y,x,y+L),fill=col(c,.65),width=4)
    MEYVE=[(206,44,30),(236,138,26),(238,202,60),(96,150,50),(120,40,86),(170,196,80)]; CANLI=[(196,48,40),(228,170,50),(50,104,170),(84,150,80),(214,212,204),(128,70,140),(232,126,44)]
    def firin(t,d):
        def ekmek(d,x,y): a=r.randint(38,50); yuvar(d,x+a,y-20,a,20,(206,142,72)); [d.line((x+a+u,y-34,x+a+u+12,y-12),fill=(240,200,140),width=4) for u in(-18,0,18)]; return 2*a
        raf(d,70,W-70,(190,290,390),ekmek,(150,110,70)); tezgah(d,120,W-120,500,(130,84,48),150)
        for i in range(16): x=190+i*66; d.ellipse((x-30,452,x+30,486),outline=(178,104,44),width=11)
    def manav(t,d):
        for s in range(3):
            for i in range(6):
                x=60+i*210;y=250+s*130; c=MEYVE[(i*2+s*3+i//3)%6]; d.polygon([(x,y),(x+196,y),(x+204,y+110),(x-8,y+110)],fill=(150,112,66))
                for k in range(46): yuvar(d,x+16+(k%9)*20.5+r.uniform(-4,4),y+12+(k//9)*17,13,12,col(c,r.uniform(.85,1.12)))
                d.rectangle((x-8,y+92,x+204,y+112),fill=(176,136,84)); d.rectangle((x+70,y-34,x+126,y-2),fill=(250,248,236)); yazi(d,x+98,y-17,str(r.randint(12,60)),30,(180,20,20))
    def lastik(t,d):
        for i in range(9): teker(d,110+i*144,190,64)
        for i in range(7):
            x=110+i*190
            for k in range(5): d.rounded_rectangle((x-72,600-k*52,x+72,650-k*52),20,fill=(26,26,28)); d.line((x-66,626-k*52,x+66,626-k*52),fill=(58,58,62),width=5)
    def kiraat(t,d):
        d.rectangle((0,300,W,520),fill=(98,62,36)); [d.line((x,300,x,520),fill=(70,42,24),width=5) for x in range(0,W,64)]
        d.rectangle((590,110,790,230),fill=(20,22,26)); d.rectangle((602,122,778,218),fill=(60,120,90)); [ (d.rectangle((x,100,x+130,240),fill=(210,190,140)),d.rectangle((x+12,112,x+118,228),fill=(110,130,120))) for x in(170,1040)]
        for x in(190,520,850,1180): iskemle(d,x-110,520); iskemle(d,x+116,520); masa(d,x,500)
    def doner(t,d):
        for x in(80,470,980): d.rectangle((x,90,x+300,250),fill=(26,24,24)); yazi(d,x+150,125,'MENÜ',44,(250,200,60)); [d.line((x+24,160+k*24,x+276,160+k*24),fill=(220,220,214),width=6) for k in range(4)]
        d.rectangle((820,270,960,480),fill=(178,180,184)); d.line((890,250,890,490),fill=(210,210,214),width=8)
        for k in range(18): w=66-abs(k-5)*2.6; d.rounded_rectangle((890-w,282+k*10,890+w,294+k*10),5,fill=col((150,76,36),r.uniform(.75,1.2)))
        tezgah(d,60,W-60,500,(166,24,26),160); [yuvar(d,140+i*70,474,26,14,(222,168,96)) for i in range(8)]; [d.rectangle((1040+i*50,430,1076+i*50,486),fill=c) for i,c in enumerate(CANLI[:5])]
    def berber(t,d):
        for i in range(4):
            x=90+i*320; d.rectangle((x,120,x+230,350),fill=(206,218,224)); d.rectangle((x+14,134,x+216,336),fill=(150,170,180)); d.polygon([(x+30,336),(x+110,134),(x+160,134),(x+80,336)],fill=(190,206,212)); d.rectangle((x-6,352,x+236,370),fill=(236,234,230)); [d.rectangle((x+16+k*34,318,x+34+k*34,352),fill=CANLI[(k+i)%7]) for k in range(6)]
            d.rounded_rectangle((x+50,400,x+180,520),22,fill=(128,24,28)); d.rounded_rectangle((x+34,510,x+196,550),14,fill=(96,18,22)); d.rectangle((x+106,550,x+124,620),fill=(190,192,196)); d.ellipse((x+60,610,x+170,636),fill=(150,152,156))
        for k in range(9): d.polygon([(1326,150+k*30),(1356,135+k*30),(1356,150+k*30),(1326,165+k*30)],fill=((196,30,36),(240,240,240),(30,60,150))[k%3])
    def nalbur(t,d):
        d.rectangle((60,90,760,330),fill=(176,140,92)); 
        for i in range(13): x=96+i*52; h=r.randint(90,190); d.line((x,110,x,110+h),fill=(70,60,50),width=9); d.rectangle((x-18,102,x+18,130),fill=r.choice([(170,172,176),(190,40,34),(40,40,44)]))
        def teneke(d,x,y): d.rectangle((x,y-84,x+72,y),fill=(196,198,202)); d.rectangle((x,y-66,x+72,y-14),fill=r.choice(CANLI)); d.ellipse((x,y-92,x+72,y-76),fill=(222,224,228)); return 74
        raf(d,800,W-50,(200,310),teneke); raf(d,50,W-50,(450,560,660),teneke,(96,98,102))
    def eczane(t,d):
        raf(d,60,W-60,(160,235,310,385),kutu([(240,242,244),(206,226,236),(220,236,220),(244,210,206),(180,206,226)],(26,52),(30,54)),(236,238,240)); tezgah(d,240,W-240,480,(214,222,226),150)
        d.rectangle((600,90,766,256),fill=(255,255,255)); yazi(d,683,182,'E',170,(206,20,34))
    def tuhaf(t,d):
        def yumak(d,x,y): q=r.randint(26,36); c=col(r.choice(CANLI+[(230,120,160),(240,220,190)]),r.uniform(.85,1.1)); yuvar(d,x+q,y-q,q,q,c); [d.arc((x+k*7,y-2*q+4,x+2*q-k*3,y-4),20,200,fill=col(c,.7),width=3) for k in range(3)]; return 2*q
        raf(d,50,W-50,(190,285,380),yumak)
        for i in range(24): x=60+i*52; c=r.choice(CANLI); d.rectangle((x,440,x+42,640),fill=col(c,.95)); d.ellipse((x,428,x+42,452),fill=(236,230,214))
    def elektrik(t,d):
        raf(d,50,W-50,(420,520,620),kutu([(240,240,236),(250,214,60),(40,80,160),(200,40,40)],(40,80),(40,76)),(150,152,156))
        for i in range(11): x=90+i*118; y=r.randint(130,250); d.line((x,58,x,y),fill=(30,30,30),width=4); c=r.choice([(255,226,150),(255,244,214),(250,190,110)]); d.pieslice((x-46,y-10,x+46,y+76),180,360,fill=r.choice([(60,60,64),(190,150,60),(200,200,200)])); d.ellipse((x-24,y+14,x+24,y+60),fill=c)
    def market(t,d):
        raf(d,40,960,(180,280,380,480,580),kutu(CANLI)); d.rectangle((1000,90,1330,640),fill=(214,218,222)); d.rectangle((1016,130,1314,620),fill=(176,206,220))
        def sise(d,x,y): c=r.choice([(120,60,30),(210,60,40),(240,240,240),(230,150,30),(60,130,70)]); d.rounded_rectangle((x,y-62,x+24,y),6,fill=c); d.rectangle((x+7,y-80,x+17,y-60),fill=c); d.rectangle((x,y-42,x+24,y-22),fill=(240,236,226)); return 24
        raf(d,1020,1312,(230,330,430,530,612),sise,(236,238,240))
    def oto(t,d):
        [teker(d,130+i*170,170,70) for i in range(3)]; d.rounded_rectangle((640,110,1300,190),36,fill=(160,30,30)); d.rounded_rectangle((640,215,1300,285),32,fill=(44,60,110)); d.rectangle((760,240,1180,262),fill=(24,24,26))
        raf(d,50,W-50,(400,500),kutu([(30,30,32),(200,60,30),(230,190,40),(150,152,156)],(40,90),(40,80)),(80,82,86)); [ (d.ellipse((90+i*200,540,230+i*200,640),fill=(206,214,220)),d.ellipse((112+i*200,556,208+i*200,624),fill=(244,246,240))) for i in range(6)]
    def cay(t,d):
        d.rectangle((0,58,W,250),fill=(38,104,98)); raf(d,90,W-90,(230,),kutu([(240,238,230),(200,120,40),(180,40,36)],(24,40),(36,70)))
        for x in(520,800): d.rectangle((x,300,x+150,470),fill=(196,150,70)); d.ellipse((x,280,x+150,320),fill=(226,184,100)); yuvar(d,x+75,262,40,30,(214,216,220)); d.rectangle((x+66,400,x+84,430),fill=(90,60,30))
        tezgah(d,440,W-420,480,(120,82,52),130); [ (iskemle(d,x-104,540),iskemle(d,x+110,540),masa(d,x,520)) for x in(210,1160)]
    def terzi(t,d):
        for i,x in enumerate((180,420,960,1200)): c=[(40,48,72),(150,40,52),(208,196,170),(60,90,70)][i]; d.ellipse((x-22,150,x+22,204),fill=(216,190,160)); elbise(d,x,226,c,240,74); d.line((x,466,x,610),fill=(70,60,50),width=10); d.line((x-50,612,x+50,612),fill=(70,60,50),width=10)
        tezgah(d,540,840,470,(140,100,62),150); d.rounded_rectangle((610,390,770,456),12,fill=(26,28,30)); d.rectangle((610,360,770,392),fill=(26,28,30)); yuvar(d,785,376,18,18,(190,170,90)); [d.rectangle((570+k*38,110,600+k*38,300),fill=CANLI[k%7]) for k in range(7)]
    def kirtas(t,d):
        raf(d,50,W-50,(170,270,370),kutu(CANLI,(14,30),(60,86)),(190,170,140))
        for i in range(9): x=80+i*140; d.rectangle((x,430,x+104,570),fill=CANLI[i%7]); d.rectangle((x+16,454,x+88,486),fill=(248,246,236)); [d.line((x+12+k*10,570,x+12+k*10,640),fill=CANLI[(k+i)%7],width=6) for k in range(8)]
        yuvar(d,683,110,40,40,(60,120,180))
    def kuru(t,d):
        d.line((40,110,W-40,110),fill=(200,202,206),width=8)
        for i in range(12): elbise(d,95+i*107,130,col(r.choice([(36,42,60),(232,230,224),(90,60,44),(150,150,156),(120,30,40),(190,170,130)]),r.uniform(.9,1.1)),r.randint(230,300),50)
        for i in range(5): d.rounded_rectangle((120+i*230,530,310+i*230,620),16,fill=[(170,40,46),(60,90,130),(190,160,100)][i%3]); d.arc((170+i*230,540,260+i*230,610),0,360,fill=(236,226,200),width=6)
    def telefon(t,d):
        for s in range(3):
            for i in range(15): x=70+i*84;y=110+s*130; d.rounded_rectangle((x,y,x+52,y+100),8,fill=(20,20,24)); d.rectangle((x+5,y+8,x+47,y+90),fill=r.choice([(60,120,210),(230,120,70),(90,190,160),(200,90,160),(40,44,60)]))
        tezgah(d,90,W-90,540,(228,230,232),110); yazi(d,683,600,'KILIF   ŞARJ   EKRAN',62,(30,120,100))
    def emlak(t,d):
        for s in range(3):
            for i in range(9): x=60+i*142;y=90+s*146; d.rectangle((x,y,x+118,y+130),fill=(246,244,236)); d.rectangle((x+8,y+8,x+110,y+74),fill=r.choice([(150,180,200),(190,170,140),(170,190,150),(200,150,120)])); d.rectangle((x+30,y+34,x+84,y+74),fill=(214,206,190)); yazi(d,x+59,y+100,r.choice(['SATILIK','KİRALIK']),32,(180,26,30))
        tezgah(d,380,980,560,(110,76,50),100)
    KOY=[(firin,(206,176,136)),(manav,(120,150,110)),(lastik,(150,152,156)),(kiraat,(196,178,140)),(doner,(214,206,196)),(berber,(196,202,206)),(nalbur,(170,160,146)),(eczane,(222,232,236)),(tuhaf,(204,180,190)),(elektrik,(176,184,200)),(market,(200,196,186)),(oto,(140,142,148)),(cay,(190,196,180)),(terzi,(206,194,174)),(kirtas,(222,214,180)),(kuru,(196,212,222)),(telefon,(190,200,206)),(emlak,(180,196,180))]
    for i,(f,c) in enumerate(KOY):
        t,d=arka(c); f(t,d); t=t.filter(ImageFilter.GaussianBlur(1.6)); p=((i%3)*W,(i//3)*H); A.paste(t,p)
        a=np.asarray(t).astype(float); y=np.linspace(1.05,.6,H)[:,None,None]; E.paste(Image.fromarray((a*y*np.array([1,.90,.74])).clip(0,255).astype(np.uint8)),p)
    save(A.resize((2048,2048),Image.LANCZOS),'vitrin_d.jpg'); save(E.resize((2048,2048),Image.LANCZOS),'vitrin_e.jpg')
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
def alan():
    """Yanlama alanı: silik park çizgisi ve eski lastik izi (saydam)."""
    def norm(a): return (a-a.min())/(a.max()-a.min())
    q=np.random.default_rng(71); ince=norm(gaussian_filter(q.random((512,512)),1.1,mode='wrap')); kaba=norm(gaussian_filter(q.random((512,512)),18,mode='wrap'))
    a=np.clip((ince*.7+kaba*1.1-.86)*3.2,0,1)*.80; im=np.dstack([np.full((512,512),k,np.float32) for k in(176,175,168)]+[a*255]); save(Image.fromarray(im.astype(np.uint8),'RGBA'),'cizgi_eski_d.png')
    x=np.linspace(0,1,512)[None,:]; kenar=np.clip(np.minimum(x,1-x)*7,0,1); boyuna=norm(gaussian_filter(q.random((512,512)),(60,4),mode='wrap')); a=kenar*np.clip(boyuna*1.3-.25,0,1)*(.55+.45*ince)*.62
    save(Image.fromarray(np.dstack([np.full((512,512),k,np.float32) for k in(16,16,17)]+[a*255]).astype(np.uint8),'RGBA'),'iz_eski_d.png')
if __name__=='__main__':
    import multiprocessing as mp
    with mp.get_context('fork').Pool(7) as p: [r.get() for r in [p.apply_async(f) for f in(signs,windows,shops,rails,lines,plates,tentes,alan)]]
    print('sokak dokuları tamam')
