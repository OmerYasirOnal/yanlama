"""raw/models -> Assets/_Game/Art/Models: fbx + renk/normal/maske dokuları (tek ad düzeni: <önek>_d/_n/_m)."""
import os,glob,shutil,re,concurrent.futures as cf; from PIL import Image
R='../raw/models';O='../Assets/_Game/Art/Models'
SKIP={'modular_electricity_poles','modular_chainlink_fence','street_lamp_01','shrub_02','rollershutter_door','jacaranda_tree'}
def one(d):
    k=os.path.basename(d)
    if k in SKIP: return
    o=f'{O}/{k}'; os.makedirs(o,exist_ok=True)
    if not os.path.exists(f'{o}/{k}.fbx'): shutil.copy(f'{d}/{k}.fbx',o)
    for t in glob.glob(d+'/textures/*'):
        b=os.path.basename(t); m=re.match(r'(.+)_(diff|nor_gl|arm|rough|metal|opacity|alpha|emissive)_\dk\.(jpg|png)',b)
        if not m: print('?',b); continue
        p,kd=m[1],m[2]
        if kd=='diff': shutil.copy(t,f'{o}/{p}_d.{m[3]}')
        elif kd=='nor_gl': shutil.copy(t,f'{o}/{p}_n.jpg')
        elif kd=='arm': a,r,mt=Image.open(t).convert('RGB').split(); Image.merge('RGBA',(mt,a,Image.new('L',a.size,128),r.point(lambda v:255-v))).save(f'{o}/{p}_m.png')
        else: print(k,b)
if __name__=='__main__':
    with cf.ProcessPoolExecutor(8) as ex: list(ex.map(one,glob.glob(R+'/*')))
