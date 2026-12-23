"""Dokuların ortalama yansıtıcılığını ölçülü gerçek değerlere çeker (doğrusal uzayda), yeniden çalıştırılabilir."""
import numpy as np, glob, concurrent.futures as cf; from PIL import Image
T=dict(asphalt_02=(.135,.8),worn_asphalt=(.155,.8),asphalt_06=(.09,.8),white_stucco=(.62,1),plastered_wall_04=(.55,.9),yellow_plaster_02=(.50,.9),grey_plaster_02=(.44,.8),worn_plaster_wall=(.55,.6),painted_plaster_wall=(.55,.5),plastered_wall_02=(.55,.6),red_brick=(.24,.85),beige_wall_001=(.48,.85),rectangular_facade_tiles=(.46,.8),concrete_floor_worn_001=(.34,.8),granular_concrete=(.38,.8),interlocking_concrete_pavers=(.27,.55),concrete_pavers_02=(.32,.7),sparse_grass=(.15,.9),brown_mud_leaves_01=(.17,.8),bitumen=(.13,.8),clay_roof_tiles_02=(.24,.62),marble_tiles=(.6,.8),painted_metal_shutter=(.45,.7),worn_shutter=(.40,.7),bark_brown_02=(.13,.9))
D='../Assets/_Game/Art/Textures/'
def one(kv):
    n,(t,sat)=kv; src=glob.glob(f'../raw/tex/{n}/diffuse.jpg')
    if not src: return n+' YOK'
    im=Image.open(src[0]).convert('RGB'); a=(np.asarray(im).astype(np.float32)/255)**2.2; w=np.array([.2126,.7152,.0722],np.float32); L=a@w; m=L.mean(); g=L[...,None]; a=g+(a-g)*sat; k=t/m; hi=np.percentile(L,99.5)*k
    a=a*k
    if hi>.92: a=np.where(a>.6,.6+.35*(1-np.exp(-(a-.6)/.35)),a)
    old=Image.open(D+n+'_d.jpg').size; Image.fromarray(((a.clip(0,1)**(1/2.2))*255).astype(np.uint8)).resize(old).save(D+n+'_d.jpg',quality=93); return f'{n} {m:.3f}->{t}'
if __name__=='__main__':
    with cf.ProcessPoolExecutor(8) as ex: print(' | '.join(ex.map(one,T.items())))
