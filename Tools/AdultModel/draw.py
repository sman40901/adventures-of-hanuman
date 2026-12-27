"""python draw.py folder pose [pose...]: draws poses of the adult Hanuman as colour + direction/shine, never light. Run rig.py once before."""
import sys,os; OUT=os.path.abspath(sys.argv[1]); WANT=sys.argv[2:]; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from poses import *
from mathutils import noise
SC=4; TALL=86; PX=TALL*SC/float(np.ptp(rest[:,2])); W,H,FX,FY=880,760,440,580
m=o.data.materials[0]; nt=m.node_tree; b_=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); ou=next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL'); src=lambda k:b_.inputs[k].links[0].from_socket if b_.inputs[k].links else None
e=nt.nodes.new('ShaderNodeEmission'); P=dict(paint=src('Base Color'),nor=src('Normal') or nt.nodes.new('ShaderNodeNewGeometry').outputs['Normal'],met=src('Metallic')); nt.links.new(e.outputs[0],ou.inputs[0])
# the stone he throws
bpy.ops.object.select_all(action='DESELECT'); bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4,radius=.05); st=bpy.context.object
for v in st.data.vertices: q=v.co.normalized(); v.co=v.co*(1+.28*noise.noise(q*1.7)+.08*noise.noise(q*5))
bpy.ops.object.shade_smooth(); sm=bpy.data.materials.new('stone'); sm.use_nodes=True; sn=sm.node_tree; sn.nodes.clear(); se=sn.nodes.new('ShaderNodeEmission'); so=sn.nodes.new('ShaderNodeOutputMaterial'); sn.links.new(se.outputs[0],so.inputs[0]); st.data.materials.append(sm); sg=sn.nodes.new('ShaderNodeNewGeometry'); tn=sn.nodes.new('ShaderNodeTexNoise'); tn.inputs['Scale'].default_value=30; cr=sn.nodes.new('ShaderNodeValToRGB'); cr.color_ramp.elements[0].color=(.10,.09,.085,1); cr.color_ramp.elements[0].position=.35; cr.color_ramp.elements[1].color=(.36,.33,.30,1); cr.color_ramp.elements[1].position=.7; tc=sn.nodes.new('ShaderNodeTexCoord'); sn.links.new(tc.outputs['Object'],tn.inputs['Vector']); sn.links.new(tn.outputs[0],cr.inputs[0])
r=s.render; r.engine='CYCLES'; s.cycles.samples=16; s.cycles.use_denoising=False; s.cycles.max_bounces=0; r.film_transparent=True; s.view_settings.view_transform='Raw'; r.image_settings.file_format,r.image_settings.color_depth='OPEN_EXR','32'; r.threads_mode='FIXED'; r.threads=2
cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; co=bpy.data.objects.new('c',cam); s.collection.objects.link(co); s.camera=co; at=Vector((0,0,GROUND))
r.resolution_x,r.resolution_y=W,H; cam.ortho_scale=max(W,H)/PX; enc=lambda c: np.where(c<.0031,c*12.92,1.055*np.clip(c,1e-6,1)**(1/2.4)-.055); q8=lambda a:(np.clip(a,0,1)*255+.5).astype(np.uint8); un=lambda a:a[...,:3]/np.maximum(a[...,3:],1e-3)
for n in WANT:
    place(n); c=n.split('_')[0]; t=math.radians(180-66 if c=='climb' else -62); d=Vector((math.sin(t),-math.cos(t),0)); co.rotation_euler=d.to_track_quat('Z','Y').to_euler(); R=np.array(co.rotation_euler.to_matrix()); co.location=at+Vector(R[:,0])*((W/2-FX)/PX)+Vector((0,0,1))*((FY-H/2)/PX)+d*5; D={}
    st.hide_render=n not in('throw_0','throw_1')
    if not st.hide_render:
        upd(); q=ao.pose.bones['fiR']; th=turned('R'); f=(ao.pose.bones['haR'].tail-ao.pose.bones['haR'].head).normalized(); palm=Matrix.Rotation(math.radians(90),3,th)@f; st.location=q.head+palm*.052+f*.02
    for k,so_ in P.items():
        for l in list(e.inputs[0].links): nt.links.remove(l)
        if so_: nt.links.new(so_,e.inputs[0])
        else: e.inputs[0].default_value=(0,0,0,1)
        if k=='met': [sn.links.remove(l) for l in list(se.inputs[0].links)]; se.inputs[0].default_value=(.05,)*3+(1,)
        else: sn.links.new(cr.outputs[0] if k=='paint' else sg.outputs['Normal'],se.inputs[0])
        f_=f'{OUT}/hanuman_adult_{n}_{k}.exr'; r.filepath=f_; bpy.ops.render.render(write_still=True); im=bpy.data.images.load(f_); a=np.empty(W*H*4,np.float32); im.pixels.foreach_get(a); D[k]=a.reshape(H,W,4)[::-1]; bpy.data.images.remove(im); os.remove(f_)
    A=np.clip(D['paint'][...,3],0,1); A[A<.02]=0; N=un(D['nor'])@R; N/=np.linalg.norm(N,axis=2,keepdims=True)+1e-6
    np.savez(f'{OUT}/hanuman_adult_{n}.npz',c=q8(np.dstack([enc(np.clip(un(D['paint']),0,1)),A])),s=q8(np.dstack([N[...,0]*.494+.502,-N[...,1]*.494+.502,(.08+.8*np.clip(un(D['met'])[...,0],0,1))*.88,(A>0)*1.])),at=(FX,FY)); print('drawn',n)
