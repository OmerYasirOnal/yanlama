"""Poly Haven (CC0) malzemelerini indirir. Kullanım: python fetch_assets.py"""
import json, os, sys, urllib.request, concurrent.futures as cf, hashlib
RAW=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','raw')
UA={'User-Agent':'asset-fetch'}
TEX2K="""asphalt_02 worn_asphalt asphalt_06 interlocking_concrete_pavers concrete_pavers_02 square_concrete_pavers granular_concrete
white_stucco painted_plaster_wall plastered_wall_04 beige_wall_001 worn_plaster_wall yellow_plaster_02 grey_plaster_02 plastered_wall_02
clay_roof_tiles_02 ceramic_roof_01 red_brick concrete_wall_006 garage_floor concrete_floor_worn_001 painted_metal_shutter worn_shutter
rectangular_facade_tiles fine_grained_wood bitumen sparse_grass forest_leaves_03 brown_mud_leaves_01 corrugated_iron marble_tiles""".split()
TEX1K="""fabric_pattern_05 dirty_carpet fabric_leather_01 fabric_leather_02 brown_leather poly_wool_herringbone rubber_tiles bark_brown_02 metal_plate rust_coarse_01 scuba_suede""".split()
MODELS="""street_lamp_01 modular_electricity_poles exterior_aircon_unit metal_trash_can trashbag plastic_monobloc_chair_01 water_manhole_cover
utility_box_01 utility_box_02 power_box_01 modular_street_seating painted_wooden_bench planter_box_01 planter_box_02 concrete_road_barrier_02
jacaranda_tree shrub_03 shrub_04 shrub_02 old_tyre rollershutter_door security_light tool_cart metal_tool_chest metal_toolbox steel_frame_shelves_01
plastic_crate_01 cardboard_box_01 potted_plant_01 small_lpg_tank mounted_fluorescent_lights metal_jerrycan bench_vice_01 standing_chalkboard_01 wooden_crate_01 modular_chainlink_fence""".split()
HDRI="kloofendal_48d_partly_cloudy_puresky qwantani_late_afternoon_puresky belfast_sunset_puresky qwantani_night_puresky autoshop_01".split()
def get(u):
    for i in range(4):
        try:
            return urllib.request.urlopen(urllib.request.Request(u,headers=UA),timeout=60).read()
        except Exception as e: err=e
    raise err
jobs=[]
def add(e,dst): jobs.append((e['url'],e.get('md5'),dst))
def plan_tex(a,res):
    d=json.loads(get('https://api.polyhaven.com/files/'+a))
    for key in ('Diffuse','nor_gl','arm'):
        if key in d: add(d[key][res]['jpg'],f'{RAW}/tex/{a}/{key.lower()}.jpg')
        else: print('eksik',a,key,list(d))
def plan_model(a,res='1k'):
    d=json.loads(get('https://api.polyhaven.com/files/'+a))
    add(d['fbx'][res]['fbx'],f'{RAW}/models/{a}/{a}.fbx')
    for p,e in d['gltf'][res]['gltf']['include'].items():
        if p.endswith(('.jpg','.png')): add(e,f'{RAW}/models/{a}/{p}')
def plan_hdri(a):
    d=json.loads(get('https://api.polyhaven.com/files/'+a)); add(d['hdri']['4k']['hdr'],f'{RAW}/hdri/{a}.hdr')
def dl(j):
    u,md5,dst=j
    if os.path.exists(dst): return 0
    b=get(u)
    if md5 and hashlib.md5(b).hexdigest()!=md5: raise Exception('md5 '+u)
    os.makedirs(os.path.dirname(dst),exist_ok=True); open(dst,'wb').write(b); return len(b)
with cf.ThreadPoolExecutor(16) as ex:
    fs=[ex.submit(plan_tex,a,'2k') for a in TEX2K]+[ex.submit(plan_tex,a,'1k') for a in TEX1K]+[ex.submit(plan_model,a) for a in MODELS]+[ex.submit(plan_hdri,a) for a in HDRI]
    for f in fs:
        try: f.result()
        except Exception as e: print('plan hata',e)
    n=0
    for f in [ex.submit(dl,j) for j in jobs]:
        try: n+=f.result()
        except Exception as e: print('indirme hata',e)
print(len(jobs),'dosya',round(n/1e6),'MB')
