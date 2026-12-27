"""Makes the picture and the 3D model of a figure with a running ComfyUI (Z-Image Turbo and TRELLIS.2, ComfyUI's own nodes).

    python make.py picture name seed [seed...]           writes output/chapters/<name>_<seed>_00001_.png
    python make.py model   name picture.png tag [seed]   picture.png lies in ComfyUI's input folder; writes output/3d/chapters_<name>_<tag>_00001_.glb
"""
import json,sys,time,urllib.request as u
A='http://127.0.0.1:8188'
def n(t,**k): return {'class_type':t,'inputs':k}
def post(g):
    try: return json.load(u.urlopen(u.Request(A+'/prompt',json.dumps({'prompt':g}).encode(),{'Content-Type':'application/json'})))['prompt_id']
    except u.HTTPError as e: print(e.read().decode()); raise SystemExit(1)
def wait(p):
    while 1:
        h=json.load(u.urlopen(A+'/history/'+p))
        if p in h:
            x=h[p]; s=x['status']['status_str']; print(s,flush=True)
            if s!='success': print([m[1].get('exception_message') for m in x['status']['messages'] if m[0]=='execution_error'])
            for o in x['outputs'].values():
                for q in o.values():
                    if isinstance(q,list): print([i.get('filename') if isinstance(i,dict) else str(i)[:120] for i in q],flush=True)
            return
        time.sleep(1)
STYLE='Cinematic 3D animated film character, original design, rich fabric and metal, clear simple shapes, soft even neutral lighting without shadows, plain light grey background, '
BODY='single figure, full body from top of head to feet, front view, centred with empty space on all sides, standing upright, legs apart, feet flat on the ground, both arms held well away from the body, '
FIGURES=dict(
 rakshasa_guard=(960,1280,BODY+'a strong night guard of a golden island city, tall broad demon warrior from Indian epic, dark blue-grey skin, stern face with small lower tusks, thick black moustache, pointed ears, bronze helmet, bronze breastplate over a dark red knee-length tunic, bronze arm guards and shin guards, sandals, holding a long upright spear in his right hand, the other hand open and empty'),
 kinkara=(1120,1280,BODY+'a huge heavy demon soldier from Indian epic, very wide body with a big round belly fully covered by a long-sleeved dark blue tunic and a bronze scale armour vest, brick-red skin, broad stern face with a long black beard and two big curved boar tusks, small horns, black hair in a topknot, big gold earrings, wide black and gold belt, long ochre dhoti to the shins, iron bracelets, sandals, holding a big iron mallet with a short handle in his right hand, the other hand open and empty'),
 rakshasa_archer=(1120,1280,BODY+'a lean demon archer from Indian epic, dark violet-grey skin, sharp stern face with small tusks, pointed ears, long black hair tied back, bronze circlet, dark green long-sleeved tunic with leather chest armour, a quiver of arrows on his back, knee-length dhoti, sandals, his left arm stretched straight out to the side holding a tall wooden bow upright, his right hand open and empty'),
 lanka_spirit=(1120,1280,BODY+'the guardian spirit of a golden city, a mighty tall stern demon woman warrior, deep teal skin, fierce proud face with small tusks, high golden crown shaped like city towers, long thick black hair, full golden breastplate over a long-sleeved dark red blouse, long dark red and gold skirt to the ankles, heavy golden bracelets, both hands open and empty with spread fingers'),
 indrajit=(1120,1280,BODY+'a proud young demon prince archer from Indian epic, bronze-grey skin, handsome stern face, thin moustache, tall silver and dark blue crown, dark blue and silver plate armour over a long tunic, blue sash, his left arm stretched straight out to the side holding a great dark silver bow upright, his right hand open and empty, a quiver on his back'),
 chariot_dark=(1280,960,'side view, a single empty ancient Indian war chariot with two big spoked wheels, open platform with a curved front wall, dark blue and silver metal with serpent ornaments, a dark banner pole at the back, a long straight pole reaching forward to the right, no animals, no people, whole object visible'),
 tiger=(1280,960,'side view facing right, a single strong tiger standing, orange with black stripes, all four legs apart and fully visible, dark blue leather harness with silver studs, long tail held out behind, whole animal visible'),
 chariot_broken=(1280,960,'three quarter view, a single broken ancient Indian war chariot in dark blue and silver metal, lying tilted on its side on the ground, one big spoked wheel broken off and leaning on it, snapped pole, no people, no animals, whole object visible'),
 ravana=(1280,1280,BODY+'a mighty ten-headed demon king from Indian epic, exactly one body with a row of ten crowned heads side by side, the big middle head in front and smaller heads to the left and right, black moustaches, dark bronze skin, five pairs of arms fanned out to both sides holding a sword, a mace, a trident, a bow, a discus and a spear, full golden armour, dark red cape, long purple and gold dhoti'),
 surasa=(1120,1280,'the giant head and long neck of a fearsome sea serpent demoness from Indian epic, three quarter front view, a stern woman-like demon face with green and gold scales, strong brows, blazing amber eyes, her mouth opened enormously wide like a cave with long white fangs and a dark red throat, wide dark green cobra hood behind the head, high golden crown with red gems, thick scaled neck rising straight up from a flat cut base, heavy golden collar, no arms, no coils, whole head and neck visible, centred'),
 simhika=(1120,1280,'a giant dark sea demoness rising from the water, seen from the waist up, front view, deep blue-black skin, long wild hair like dark seaweed falling behind the shoulders, glowing pale green eyes, her mouth opened enormously wide like a cave with pointed teeth and a dark throat, high-necked closed robe of dark seaweed and shells covering shoulders, chest and body completely, two long strong arms stretched out to both sides with open clawed hands, flat cut base at the waist, centred, whole figure visible'),
 rama=(1120,1280,BODY+'a noble gentle young prince from Indian epic, blue skin, calm kind face, long black hair in a high topknot with simple flowers, forest hermit dress, an ochre-yellow cloth over one shoulder covering the chest, ochre dhoti to the ankles, sacred bead necklace, a quiver of arrows on his back, his left hand holding a great golden bow upright beside him, his right hand open'),
 lakshmana=(1120,1280,BODY+'a loyal brave young prince from Indian epic, fair golden skin, alert kind face, long black hair in a topknot, forest hermit dress, an orange-brown cloth over one shoulder covering the chest, brown dhoti to the ankles, bead necklace, a quiver of arrows on his back, his left hand holding a wooden bow upright beside him, his right hand open'),
 sita=(1120,1120,'a single noble gentle young woman from Indian epic sitting on the ground with folded legs, hands resting in her lap, sad but dignified calm face looking ahead, long black hair in one simple braid, one worn plain yellow robe covering her fully with a veil over the back of her head, long sleeves, no crown, one small jewel in her hair, front three-quarter view, whole figure visible, centred'),
 jambavan=(1120,1280,BODY+'a very old wise bear king from Indian epic, big upright bear, dark brown fur turning silver-grey, white muzzle and white eyebrows, a long white beard down to the chest, tired kind old eyes, small golden crown, closed long orange robe over the chest and a golden necklace, long ochre dhoti with a wide belt, both paws open and empty'),
 vanara=(1120,1280,BODY+'a brave young monkey soldier from Indian epic, light brown fur, friendly monkey face, ancient Indian warrior of the forest, engraved bronze breastplate over the whole chest and belly, a leaf green cloth sash draped over one shoulder and tied around the waist, pleated ochre yellow dhoti down to the knees, thin bronze circlet with one green leaf on the head, bronze bangles and anklets, wooden bead necklace, a long monkey tail held out to one side, both hands open and empty, bare feet, no buttons, no collar, no modern clothes'),
 sage=(1120,1280,BODY+'an old wise Indian hermit, long white beard, white hair in a topknot, kind wrinkled face, long saffron robe covering the whole body to the ankles, wooden bead necklace, wooden sandals, holding a tall wooden walking staff upright in his right hand, the other hand open'),
 brahma=(1120,1280,'a single venerable Indian creator god sitting cross-legged on a big pink lotus flower, one body with four faces looking in four directions, each with a long white beard, golden crown, red and gold robes covering the body, four arms holding a book, a bead chain, a water pot and a ladle, calm kind face, front view, centred, whole figure and lotus visible'),
 surya=(1280,960,'three quarter view from the front right, the Indian sun god standing in a small golden chariot with one big spoked wheel, golden skin, golden crown with a round sun disc behind his head, red and gold robes, holding two lotus flowers, the chariot is drawn by a team of white horses with golden harness galloping to the right, whole group visible, centred'),
 mainaka=(1280,960,'a single steep golden mountain peak rising out of the sea, glowing warm golden rock with several sharp summits, a few small green trees and little waterfalls, flat bottom, front view, whole mountain visible, isolated object, no water around, centred'),
 herb_mountain=(1280,960,'a single small floating mountain peak broken off flat at the bottom, dark rock and rich green grass, many trees and bushes, clusters of glowing turquoise and golden healing herbs all over it, front view, whole peak visible, isolated object, centred'),
 lanka_house=(1280,960,'the front of a single two-storey golden palace house of an ancient Indian island city, carved golden walls, pillars, a closed dark red wooden door in the middle, two arched windows, small domes and flags on a flat roof, straight front view, symmetrical, whole building visible, isolated object, flat bottom, centred'))
def picture(name,seed):
    w,h,t=FIGURES[name]
    return {'1':n('UNETLoader',unet_name='z_image_turbo_int8_convrot.safetensors',weight_dtype='default'),'2':n('CLIPLoader',clip_name='qwen_3_4b_fp4_mixed.safetensors',type='lumina2',device='default'),
    '3':n('VAELoader',vae_name='ae.safetensors'),'4':n('CLIPTextEncode',clip=['2',0],text=(STYLE if w!=1280 or name in('ravana','surya') else STYLE.replace(' character,',' prop or animal,'))+t),'5':n('ConditioningZeroOut',conditioning=['4',0]),
    '6':n('EmptySD3LatentImage',width=w,height=h,batch_size=1),'7':n('ModelSamplingAuraFlow',model=['1',0],shift=3),
    '8':n('KSampler',model=['7',0],positive=['4',0],negative=['5',0],latent_image=['6',0],seed=seed,steps=8,cfg=1,sampler_name='res_multistep',scheduler='simple',denoise=1),
    '9':n('VAEDecode',samples=['8',0],vae=['3',0]),'10':n('SaveImage',images=['9',0],filename_prefix=f'chapters/{name}_{seed}')}
def model(name,png,tag,seed=56,res=1024,faces=150000):
    ks=lambda m,c,s,steps,cfg,sch='normal',lat=None:n('KSampler',model=[m,0],positive=[c,0],negative=[c,1],latent_image=lat or [c,2],seed=s,steps=steps,cfg=cfg,sampler_name='euler',scheduler=sch,denoise=1)
    return {'1':n('LoadImage',image=png),'2':n('LoadBackgroundRemovalModel',bg_removal_name='birefnet.safetensors'),'3':n('RemoveBackground',bg_removal_model=['2',0],image=['1',0]),
    '4':n('ImageCropToMask',images=['1',0],masks=['3',0],width=1024,height=1024,pad_factor=1.0,grow_mask=0,background='#000000'),
    '6':n('CLIPVisionLoader',clip_name='dino_v3_vit_l.safetensors'),'7':n('Trellis2Conditioning',clip_vision_model=['6',0],image=['4',0]),
    '10':n('UNETLoader',unet_name='trellis_2_int8_convrot.safetensors',weight_dtype='default'),
    '11':n('CFGOverride',model=['10',0],cfg=1,start_percent=0.667,end_percent=1),'12':n('RescaleCFG',model=['11',0],multiplier=0.7),'13':n('ModelSamplingSD3',model=['12',0],shift=5),
    '14':n('CFGOverride',model=['10',0],cfg=1,start_percent=0.769,end_percent=1),'15':n('RescaleCFG',model=['14',0],multiplier=0.5),
    '20':n('VAELoader',vae_name='trellis_2_shape_vae_bf16.safetensors'),'21':n('VAELoader',vae_name='trellis_2_texture_vae_bf16.safetensors'),
    '30':n('EmptyTrellis2LatentStructure',batch_size=1),'31':ks('13','7',seed,12,7.5,lat=['30',0]),
    '32':n('VaeDecodeStructureTrellis2',samples=['31',0],vae=['20',0],resolution='32'),
    '33':n('Trellis2ShapeStage',positive=['7',0],negative=['7',1],voxel=['32',0]),'34':ks('15','33',42,20,7.5),
    '35':n('Trellis2UpsampleStage',positive=['33',0],negative=['33',1],shape_latent=['34',0],vae=['20',0],target_resolution=res),'36':ks('15','35',42,12,7.5,'simple'),
    '40':n('VaeDecodeShapeTrellis',samples=['36',0],vae=['20',0]),'41':n('Trellis2TextureStage',positive=['35',0],negative=['35',1],shape_latent=['36',0]),
    '42':ks('10','41',43,12,1),'43':n('VaeDecodeTextureTrellis',samples=['42',0],vae=['21',0],shape_subdivides=['40',1]),'50':n('GetMeshInfo',mesh=['40',0]),
    '51':n('RemeshMesh',**{'mesh':['50',0],'resolution':768,'sign_mode':'solid','sign_mode.fill':20,'sign_mode.qef':False,'band':1,'project_back':0,'fix_poles':False,'smooth_iters':2,'drop_small_components':0.01,'precluster_max_verts':20000000}),
    '52':n('DecimateMesh',mesh=['51',0],target_face_count=faces,placement_mode='midpoint'),'53':n('MeshSmoothNormals',mesh=['52',0],crease_angle=180),
    '54':n('UnwrapMesh',mesh=['53',0],segmenter='pec',resolution=2048,padding=2,weld_distance=0.0002),
    '55':n('BakeTextureFromVoxel',mesh=['54',0],voxel_colors=['43',0],reference_mesh=['40',0],texture_size=2048),
    '56':n('BakeNormalMapFromMesh',low_poly=['54',0],high_poly=['51',0],resolution=2048,cage_distance=0.05,ignore_backfaces=True),
    '58':n('ApplyTextureToMesh',mesh=['54',0],base_color=['55',0],metallic=['55',1],roughness=['55',2],normal_map=['56',0]),
    '59':n('MeshSmoothNormals',mesh=['58',0],crease_angle=180),'60':n('GetMeshInfo',mesh=['59',0]),'61':n('MeshToFile3D',mesh=['60',0]),
    '62':n('Save3DAdvanced',model_3d=['61',0],filename_prefix=f'3d/chapters_{name}_{tag}',viewport_state='',width=1024,height=1024)}
if __name__=='__main__':
    if sys.argv[1]=='picture': jobs=[picture(sys.argv[2],int(s)) for s in sys.argv[3:]]
    else: jobs=[model(sys.argv[2],sys.argv[3],sys.argv[4],int((sys.argv[5:]+['56'])[0]))]
    for g in jobs: wait(post(g))
