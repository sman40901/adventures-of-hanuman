"""animate.py: puts every move into the model as a named animation and writes ../adult_hanuman_v5_moves.glb (30 pictures a second)"""
from poses import *
STEP=dict(idle=15,run=2,throw=4,climb=6,fly=10,spin=2); LOOP={'idle','run','climb','fly','spin'}; s.render.fps=30
pb=ao.pose.bones; [setattr(p,'rotation_mode','QUATERNION') for p in pb]; ed=bpy.context.preferences.edit; ad=ao.animation_data_create(); acts=[]
for c,n in CLIPS.items():
    keys=[]; prev={}
    for i in range(n):
        ad.action=None; place(f'{c}_{i}'); K={}
        for p in pb:
            l,q,_=p.matrix_basis.decompose(); 
            if p.name in prev and prev[p.name].dot(q)<0: q=-q
            prev[p.name]=q.copy(); K[p.name]=(l.copy(),q.copy())
        keys.append(K)
    st=STEP.get(c,10); times=[1+i*st for i in range(n)]
    if c in LOOP or n==1:
        K={k:(l.copy(),(-q if prev[k].dot(q)<0 else q.copy())) for k,(l,q) in keys[0].items()}; keys.append(K); times.append(1+n*st)
    act=bpy.data.actions.new(c); act.use_fake_user=True; ad.action=act; ed.keyframe_new_interpolation_type='LINEAR' if c in('run','spin') else 'BEZIER'
    for t,K in zip(times,keys):
        for p in pb:
            p.location,p.rotation_quaternion=K[p.name]; p.scale=(1,1,1); p.keyframe_insert('rotation_quaternion',frame=t)
            if p.name in('root','hip'): p.keyframe_insert('location',frame=t)
    acts.append((c,act,times[-1])); ad.action=None
for c,act,end in acts:
    tr=ad.nla_tracks.new(); tr.name=c; st_=tr.strips.new(c,1,act); st_.name=c; tr.mute=True
for p in pb: p.matrix_basis.identity()
s.frame_start,s.frame_end=1,max(a[2] for a in acts); bpy.ops.object.select_all(action='SELECT')
f=os.path.join(TOP,'adult_hanuman_v5_moves.glb')
bpy.ops.export_scene.gltf(filepath=f,export_format='GLB',export_animations=True,export_animation_mode='NLA_TRACKS',export_force_sampling=True,export_optimize_animation_size=True,export_skins=True,export_yup=True,export_image_format='AUTO',export_def_bones=False,export_rest_position_armature=True)
print('written',os.path.getsize(f))
