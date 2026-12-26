"""draw.py folder frame [frame...]: draws frames of the game sheets as colour + direction/shine, both 8 bit."""
import sys; OUT=sys.argv.pop(1); import os; D_=os.path.dirname(os.path.abspath(sys.argv[0])); exec(open(os.path.join(D_,'poses.py')).read())
SC=4; PX=76*SC/.985; GROUND=-.497
m=o.data.materials[0]; nt=m.node_tree; b_=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); ou=next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL'); src=lambda k:b_.inputs[k].links[0].from_socket
e=nt.nodes.new('ShaderNodeEmission'); P=dict(paint=src('Base Color'),nor=src('Normal'),met=src('Metallic')); nt.links.new(e.outputs[0],ou.inputs[0])
# the stone he throws
import random; random.seed(4); bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4,radius=.05); st=bpy.context.object
from mathutils import noise
for v in st.data.vertices: q=v.co.normalized(); v.co=v.co*(1+.28*noise.noise(q*1.7)+.08*noise.noise(q*5))
bpy.ops.object.shade_smooth(); sm=bpy.data.materials.new('stone'); sm.use_nodes=True; sn=sm.node_tree; sn.nodes.clear(); se=sn.nodes.new('ShaderNodeEmission'); so=sn.nodes.new('ShaderNodeOutputMaterial'); sn.links.new(se.outputs[0],so.inputs[0]); st.data.materials.append(sm); sg=sn.nodes.new('ShaderNodeNewGeometry'); tn=sn.nodes.new('ShaderNodeTexNoise'); tn.inputs['Scale'].default_value=30; cr=sn.nodes.new('ShaderNodeValToRGB'); cr.color_ramp.elements[0].color=(.10,.09,.085,1); cr.color_ramp.elements[0].position=.35; cr.color_ramp.elements[1].color=(.36,.33,.30,1); cr.color_ramp.elements[1].position=.7; tc=sn.nodes.new('ShaderNodeTexCoord'); sn.links.new(tc.outputs['Object'],tn.inputs['Vector']); sn.links.new(tn.outputs[0],cr.inputs[0])
r=s.render; r.engine='CYCLES'; s.cycles.samples=16; s.cycles.use_denoising=False; s.cycles.max_bounces=0; r.film_transparent=True; s.view_settings.view_transform='Raw'; r.image_settings.file_format,r.image_settings.color_depth='OPEN_EXR','32'; r.use_persistent_data=True; r.threads_mode='FIXED'; r.threads=1
cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; co=bpy.data.objects.new('c',cam); s.collection.objects.link(co); s.camera=co
TURN=math.radians(-62); d=Vector((math.sin(TURN),-math.cos(TURN),0)); co.rotation_euler=d.to_track_quat('Z','Y').to_euler(); R=np.array(co.rotation_euler.to_matrix()); RX=Vector(R[:,0])
rest=np.array([v.co[:] for v in o.data.vertices]); sole=np.where(rest[:,2]<-.43)[0]; enc=lambda c: np.where(c<.0031,c*12.92,1.055*np.clip(c,1e-6,1)**(1/2.4)-.055)
def verts():
    bpy.context.view_layer.update(); g=bpy.context.evaluated_depsgraph_get(); q=o.evaluated_get(g); a=np.empty(len(q.data.vertices)*3,np.float32); q.data.vertices.foreach_get('co',a); return a.reshape(-1,3)
exec(open(os.path.join(D_,'mouth.py')).read())
for n in poses:
    lift=pose(n); c=n.split('_')[0]; V=verts(); face=c=='face'
    M=Matrix.Rotation(math.radians(YAW[0]),4,'Z')
    if lift is not None: M=Matrix.Translation((0,0,GROUND-V[sole,2].min()+lift))@M
    elif c in('spin','fly','jump','fall','hurt','climb'):
        near=V if c=='spin' else V[rest[:,0]<9]; mid={'spin':.46,'fly':.47,'jump':None,'fall':None,'hurt':None,'climb':None}[c]
        if mid: ctr=(near.min(0)+near.max(0))/2; M=Matrix.Translation((0,0,GROUND+mid))@Matrix.Rotation(math.radians(ROLL[0]),4,-d)@Matrix.Translation((-ctr[0],-ctr[1],-ctr[2]))@M
        else: M=Matrix.Translation((0,0,GROUND-V[sole,2].min()+(.03 if c!='hurt' else .0)))@M
    ao.matrix_world=M; st.hide_render=not(c=='throw' and n[-1] in '01')
    if not st.hide_render:
        bpy.context.view_layer.update(); q=ao.pose.bones['haR']; pal=(q.matrix@ao.data.bones['haR'].matrix_local.inverted()).to_3x3()@Vector((0,-1,0)); st.location=M@(q.tail+pal*.05)
    if face: W,H,FX,FY,px=1640,1440,600,470,2350; hb=ao.pose.bones['head']; bpy.context.view_layer.update(); at=M@(hb.head.lerp(hb.tail,.5)); mouth(int(n[-1])/4)
    else: W,H,FX,FY,px=640,560,320,420,PX; at=Vector((0,0,GROUND))
    r.resolution_x,r.resolution_y=W,H; cam.ortho_scale=max(W,H)/px; co.location=at+RX*((W/2-FX)/px)+Vector((0,0,1))*((FY-H/2)/px)+d*5; D={}
    for k,so_ in P.items():
        nt.links.new(so_,e.inputs[0])
        if k=='met': [sn.links.remove(l) for l in list(se.inputs[0].links)]; se.inputs[0].default_value=(.05,)*3+(1,)
        else: sn.links.new(cr.outputs[0] if k=='paint' else sg.outputs['Normal'],se.inputs[0])
        f=f'{os.path.abspath(OUT)}/{n}_{k}.exr'; r.filepath=f; bpy.ops.render.render(write_still=True); im=bpy.data.images.load(f); a=np.empty(W*H*4,np.float32); im.pixels.foreach_get(a); D[k]=a.reshape(H,W,4)[::-1]; bpy.data.images.remove(im); os.remove(f)
    A=np.clip(D['paint'][...,3],0,1); un=lambda a:a[...,:3]/np.maximum(a[...,3:],1e-3); N=un(D['nor'])@R; N/=np.linalg.norm(N,axis=2,keepdims=True)+1e-6
    q8=lambda a:(np.clip(a,0,1)*255+.5).astype(np.uint8); A[A<.02]=0
    np.savez(f'{os.path.abspath(OUT)}/{n}.npz',c=q8(np.dstack([enc(np.clip(un(D['paint']),0,1)),A])),s=q8(np.dstack([N[...,0]*.494+.502,-N[...,1]*.494+.502,(.08+.8*np.clip(un(D['met'])[...,0],0,1))*.88,(A>0)*1.])),at=(FX,FY))
