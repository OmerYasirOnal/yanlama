"""raw/tex -> Unity: _d (renk), _n (normal), _m (HDRP maske: metal, AO, detay, pürüzsüzlük)."""
import os,glob,shutil,concurrent.futures as cf; from PIL import Image
R='../raw/tex';O='../Assets/_Game/Art/Textures'; os.makedirs(O,exist_ok=True)
def one(d):
    k=os.path.basename(d); 
    if os.path.exists(f'{O}/{k}_m.png') and os.path.exists(f'{O}/{k}_n.jpg'): return
    if os.path.exists(d+'/diffuse.jpg'): shutil.copy(d+'/diffuse.jpg',f'{O}/{k}_d.jpg')
    if os.path.exists(d+'/nor_gl.jpg'): shutil.copy(d+'/nor_gl.jpg',f'{O}/{k}_n.jpg')
    if os.path.exists(d+'/arm.jpg'):
        im=Image.open(d+'/arm.jpg').convert('RGB'); im=im.resize((1024,1024),Image.LANCZOS) if im.width>1024 else im; a,r,m=im.split(); Image.merge('RGBA',(m,a,Image.new('L',im.size,128),r.point(lambda v:255-v))).save(f'{O}/{k}_m.png')
if __name__=='__main__':
    with cf.ProcessPoolExecutor(8) as ex: list(ex.map(one,glob.glob(R+'/*')))
    os.makedirs('../Assets/_Game/Art/Sky',exist_ok=True)
    for h in glob.glob('../raw/hdri/*.hdr'): shutil.copy(h,'../Assets/_Game/Art/Sky/') if not os.path.exists('../Assets/_Game/Art/Sky/'+os.path.basename(h)) else None
    print(len(os.listdir(O)),'doku')
