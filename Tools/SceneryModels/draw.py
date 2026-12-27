"""Draws scenery of the game from its 3D models: colour, direction and shine, never light.

    python draw.py outfolder model.glb name height [turn] [tilt]      for example: draw.py drawings ../../ArtSource/forest/fern.glb fern 40

height is in game pixels (a map cell is 32). turn spins the model, tilt looks down on it, both in degrees. The drawing has 4 picture pixels per game pixel.
"""
import bpy,sys,os,math; import numpy as np; from mathutils import Vector,Matrix
OUT,FILE,NAME,HIGH=os.path.abspath(sys.argv[1]),os.path.abspath(sys.argv[2]),sys.argv[3],float(sys.argv[4]); TURN=float(sys.argv[5]) if len(sys.argv)>5 else 0; TILT=float(sys.argv[6]) if len(sys.argv)>6 else 0; SC=4
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=FILE); s=bpy.context.scene
o=[o for o in bpy.data.objects if o.type=='MESH'][0]; w=o.matrix_world.copy(); o.parent=None; o.matrix_world=w; bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.transform_apply(); me=o.data
V=np.array([v.co[:] for v in me.vertices]); t,a=math.radians(TURN),math.radians(TILT); d=Vector((math.sin(t)*math.cos(a),-math.cos(t)*math.cos(a),math.sin(a)))
R=np.array(d.to_track_quat('Z','Y').to_matrix()); P=V@R; lo,hi=P.min(0),P.max(0); px=HIGH*SC/(hi[1]-lo[1]); pad=4; W,H=[int(math.ceil((hi[i]-lo[i])*px))+2*pad for i in (0,1)]; W+=W%2; H+=H%2
m=me.materials[0]; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); ou=next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL'); src=lambda k:b.inputs[k].links[0].from_socket if b.inputs[k].links else None
em=nt.nodes.new('ShaderNodeEmission'); nt.links.new(em.outputs[0],ou.inputs[0]); T=dict(paint=src('Base Color'),nor=src('Normal') or nt.nodes.new('ShaderNodeNewGeometry').outputs['Normal'],met=src('Metallic'))
r=s.render; r.engine='CYCLES'; s.cycles.samples=12; s.cycles.use_denoising=False; s.cycles.max_bounces=0; r.film_transparent=True; s.view_settings.view_transform='Raw'; r.image_settings.file_format,r.image_settings.color_depth='OPEN_EXR','32'; r.use_persistent_data=True; r.threads_mode='FIXED'; r.threads=1
cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; co=bpy.data.objects.new('c',cam); s.collection.objects.link(co); s.camera=co; co.rotation_euler=d.to_track_quat('Z','Y').to_euler(); r.resolution_x,r.resolution_y=W,H; cam.ortho_scale=max(W,H)/px; co.location=Vector((R@np.array([(lo[0]+hi[0])/2,(lo[1]+hi[1])/2,hi[2]+2])).tolist())
enc=lambda c: np.where(c<.0031,c*12.92,1.055*np.clip(c,1e-6,1)**(1/2.4)-.055); q8=lambda a:(np.clip(a,0,1)*255+.5).astype(np.uint8); un=lambda a:a[...,:3]/np.maximum(a[...,3:],1e-3); D={}
for k,so in T.items():
    for l in list(em.inputs[0].links): nt.links.remove(l)
    if so: nt.links.new(so,em.inputs[0])
    else: em.inputs[0].default_value=(0,0,0,1)
    f=f'{OUT}/{NAME}_{k}.exr'; r.filepath=f; bpy.ops.render.render(write_still=True); im=bpy.data.images.load(f); q=np.empty(W*H*4,np.float32); im.pixels.foreach_get(q); D[k]=q.reshape(H,W,4)[::-1]; bpy.data.images.remove(im); os.remove(f)
al=np.clip(D['paint'][...,3],0,1); al[al<.02]=0; nn=un(D['nor'])@R; nn/=np.linalg.norm(nn,axis=2,keepdims=True)+1e-6; col=enc(np.clip(un(D['paint']),0,1))
np.savez(f'{OUT}/{NAME}.npz',c=q8(np.dstack([col,al])),s=q8(np.dstack([nn[...,0]*.494+.502,-nn[...,1]*.494+.502,(.08+.8*np.clip(un(D['met'])[...,0],0,1))*.88,(al>0)*1.]))); print(NAME,W,H)
