import numpy as np; from PIL import Image,ImageDraw,ImageFilter; from make_tex import font
O='../Assets/_Game/Art/Textures/'; W,H=2048,640
def layer(w,blur,txt=True):
    im=Image.new('L',(W,H),0); d=ImageDraw.Draw(im); f=font('DIN Condensed Bold.ttf',430); d.text((W/2,300),'YANLAMA',font=f,fill=0,stroke_width=w,stroke_fill=255,anchor='mm'); d2=Image.new('L',(W,H),0); q=ImageDraw.Draw(d2); q.text((W/2,300),'YANLAMA',font=f,fill=255,stroke_width=max(0,w-13),stroke_fill=255,anchor='mm'); a=np.clip(np.asarray(im).astype(int)-np.asarray(d2),0,255).astype(np.uint8); im=Image.fromarray(a); q=ImageDraw.Draw(im); q.line([(170,560),(W-170,560)],fill=255,width=13); return np.asarray(im.filter(ImageFilter.GaussianBlur(blur))).astype(float)/255
t=layer(18,1.4); g=layer(18,16)*.55+layer(18,46)*.8; c=np.array([255,96,34]); im=np.clip(t[...,None]*np.array([255,214,190])+g[...,None]*c*.55,0,255); Image.fromarray(im.astype(np.uint8)).save(O+'neonyazi_d.png'); print('neon yazı')
