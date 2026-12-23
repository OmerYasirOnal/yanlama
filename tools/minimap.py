import json,numpy as np; from PIL import Image,ImageDraw; import city as C
S=2048;K=S/520.; f=lambda p:[((x+260)*K,(260-z)*K) for x,z in p]
im=Image.new('RGBA',(S,S),(0,0,0,0)); d=ImageDraw.Draw(im); d.polygon(f(C.outer.exterior.coords),fill=(20,22,26,235)) if not hasattr(C.outer,'geoms') else None
for b in C.blocks: d.polygon(f(b.exterior.coords),fill=(38,42,48,235))
pk=max((b for b in C.blocks if b.centroid.x<-20 and b.centroid.y>20 and b.centroid.x>-110),key=lambda b:b.area); d.polygon(f(pk.exterior.coords),fill=(44,84,52,240))
r=C.road; d.polygon(f(r.exterior.coords),fill=(150,156,166,255)); [d.polygon(f(i.coords),fill=(38,42,48,235)) for i in r.interiors]; d.polygon(f(pk.exterior.coords),fill=(44,84,52,240)); d.polygon(f(C.LOT.exterior.coords),fill=(255,122,46,255)); im.resize((1024,1024),Image.LANCZOS).save('../Assets/_Game/Resources/UI/harita.png')
