"""Draws the creatures of the look "film" from their 3D models: colour, direction and shine, never light.

    python draw.py folder creature frame [frame...]        for example: draw.py drawings boar walk_0 walk_1

Each creature below says which parts can turn (its bones), where they hang, and how it moves. Coordinates are those of the
model: it looks towards -y, x is its left, z is up. A bone takes its share of the points from the bone it hangs on.
"""
import bpy,sys,os,math; import numpy as np; from mathutils import Vector,Matrix
OUT,WHO=os.path.abspath(sys.argv[1]),sys.argv[2]; FRAMES=sys.argv[3:]; HERE=os.path.dirname(os.path.abspath(__file__)); SC=4
S,C,PI=math.sin,math.cos,math.pi
def ramp(a,b,t): q=np.clip((t-a)/(b-a),0,1); return q*q*(3-2*q)
class Creature:
    file=''; bones=[]; tint=[]; turn=-62; size=72; canvas=(480,400,240,300); ground=None; spin=0      # size: game pixels per unit of the model; spin: turns a model that does not look towards -y
    def pose(self,clip,i): return {}
    def after(self,clip,i,colour): return colour
class Boar(Creature):
    def after(self,c,i,col): return np.clip(col*1.18+.01,0,1)
    file='enemies/boar_v2.glb'; turn=-66; size=74; canvas=(480,360,240,300); ground=-.392
    tint=[((k*.082,-.31,.123),(.05,.07,.045),(1.,.55,.08),'white') for k in (1,-1)]
    def leg(sx,y0): return lambda x,y,z:ramp(-.12,-.235,z)*ramp(-.02,.03,sx*x)*ramp(.17,.10,np.abs(y-y0))
    def shin(x,y,z): return ramp(-.27,-.325,z)
    bones=[('head','body',(0,-.16,.08),lambda x,y,z:ramp(-.13,-.27,y)*ramp(-.26,-.16,z)),('tail','body',(0,.40,.13),lambda x,y,z:ramp(.415,.455,y)*ramp(-.34,-.28,z)*ramp(.23,.18,np.abs(x)))]
    for n,sx,y0 in (('fl',1,-.17),('fr',-1,-.17),('bl',1,.33),('br',-1,.33)): bones+=[(n,'body',(sx*.08,y0,-.13),leg(sx,y0)),(n+'2',n,(sx*.08,y0+(.0 if y0<0 else .03),-.30),shin)]
    def pose(self,c,i):
        t=i/8*2*PI; P={}
        if c=='walk':
            for n,ph in (('fl',0),('br',.25),('fr',.5),('bl',.75)): a=t+ph*2*PI; P[n]=[('X',-20*S(a))]; P[n+'2']=[('X',(1 if n[0]=='f' else 1)*24*max(0,C(a)))]
            P['body']=[('move',(0,0,.006*C(2*t)))]; P['head']=[('X',3*S(2*t)),('Z',3*S(t))]; P['tail']=[('Y',14*S(t))]
        else:
            for n,ph in (('fl',.0),('fr',.12),('bl',.52),('br',.62)): a=t+ph*2*PI; P[n]=[('X',-40*S(a))]; P[n+'2']=[('X',46*max(0,C(a)))]
            P['body']=[('X',5*S(t+.8)),('move',(0,0,.035*max(0,S(t+2.2))))]; P['head']=[('X',15-4*S(t+.8))]; P['tail']=[('X',9+7*S(2*t))]
        return P
class Vulture(Creature):
    def after(self,c,i,col): return np.clip(col*1.4+.02,0,1)      # near black by nature, lifted so that he shows against the shrine wall
    file='enemies/vulture.glb'; turn=-52; size=78; canvas=(480,480,240,240)
    side=lambda k,a,b:(lambda x,y,z:ramp(a,b,k*x))
    bones=[('head','body',(0,-.09,.02),lambda x,y,z:ramp(-.06,-.14,y)*ramp(-.03,.02,z)*ramp(.11,.07,np.abs(x))),('tail','body',(0,.07,-.10),lambda x,y,z:ramp(.06,.12,y)*ramp(-.05,-.10,z)*ramp(.13,.10,np.abs(x))),
        ('legs','body',(0,.0,-.13),lambda x,y,z:ramp(-.135,-.16,z)*ramp(.07,.04,y)*ramp(.1,.08,np.abs(x)))]
    for n,k in (('L',1),('R',-1)): bones+=[('w'+n,'body',(k*.055,0,.0),side(k,.045,.12)),('v'+n,'w'+n,(k*.22,0,.06),side(k,.18,.27)),('t'+n,'v'+n,(k*.35,0,.09),side(k,.31,.40))]
    def pose(self,c,i):
        t=i/8*2*PI; P={'body':[('X',30),('move',(0,0,-.03*S(t)))],'head':[('X',-24)],'tail':[('X',-14+5*S(t))],'legs':[('X',50)]}
        for n,k in (('L',1),('R',-1)): P['w'+n]=[('Y',-k*(-14+40*S(t)))]; P['v'+n]=[('Y',-k*(-10+26*S(t-.7)))]; P['t'+n]=[('Y',-k*(-6+24*S(t-1.3)))]
        return P
class Rahu(Creature):
    file='enemies/rahu.glb'; turn=48; size=146; canvas=(800,840,330,520)
    piv=(0,-.03,-.10)
    def jaw(x,y,z): a=np.degrees(np.arctan2(-(z+.10),-(y+.03))); return ramp(12,24,a)*ramp(-.02,-.10,y)*ramp(.27,.20,np.abs(x))*(z<-.10)
    bones=[('jaw','body',piv,jaw)]
    tint=[((k*.115,-.3,.03),(.085,.2,.075),(1.,.62,.10),'white') for k in (1,-1)]
    def pose(self,c,i):
        if c=='hurt': return {'jaw':[('X',-9)],'body':[('X',-9),('Y',6)]}
        return {'jaw':[('X',-27*(1-i/3))],'body':[('X',2-4*i/3)]}
    def after(self,c,i,col): return np.clip(col*np.array([1.2,.8,.85])+np.array([.10,.02,.02]),0,1) if c=='hurt' else col
class Indra(Creature):
    file='enemies/indra.glb'; turn=60; size=166; canvas=(960,900,480,480)
    tint=[((.2,.13,-.26),(.2,.10,.055),(.70,.655,.62),'fill')]
class Anjana(Creature):
    file='anjana/anjana.glb'; turn=-56; size=97; canvas=(560,480,280,430); ground=-.5
    arm=lambda k:(lambda x,y,z:ramp(-.012,.022,k*x-.103-.42*np.clip(.18-z,0,.16))*ramp(-.17,-.12,z)*ramp(.33,.28,z)); fore=lambda k:(lambda x,y,z:ramp(.165,.215,k*x)); leg=lambda k:(lambda x,y,z:ramp(-.06,-.34,z)*ramp(-1,1,k*(x+.035*ramp(-.445,-.455,z))/(.004+.04*ramp(-.455,-.445,z))))
    bones=[('tail','body',(.07,.07,-.34),lambda x,y,z:ramp(.095,.125,x)*ramp(-.17,-.21,z)),('head','body',(0,.02,.25),lambda x,y,z:ramp(.235,.30,z)*ramp(.19,.17,np.abs(x)))]
    for n,k in (('L',1),('R',-1)): bones+=[('arm'+n,'body',(k*.10,0,.235),arm(k)),('fore'+n,'arm'+n,(k*.19,0,.105),fore(k)),('leg'+n,'body',(k*.04,0,-.03),leg(k)),('foot'+n,'leg'+n,(k*.045,.02,-.36),lambda x,y,z:ramp(-.37,-.46,z))]
    tint=[((.275,.05,-.285),(.035,.2,.035),(.42,.22,.08),'fill')]
    def pose(self,c,i):
        t=i/8*2*PI; P={'body':[('X',2),('Z',4*S(t)),('move',(0,0,.007*C(2*t)))],'head':[('X',-2+1.2*S(2*t)),('Z',-3*S(t))],'tail':[('X',5*S(t+.6)),('Z',7*S(t))]}
        for n,k,ph in (('L',1,0),('R',-1,PI)): a=t+ph; P['leg'+n]=[('X',-13*S(a))]; P['foot'+n]=[('X',30*max(0,C(a)))]; P['arm'+n]=[('Y',k*25),('X',17*S(a)-3)]; P['fore'+n]=[('X',-16+7*S(a))]
        return P
class Leopard(Creature):
    file='forest/leopard.glb'; spin=45; turn=-68; size=84; canvas=(560,340,290,280); ground=-.355
    def after(self,c,i,col): return col*np.array([.80,.78,.80])
    fore=lambda k:(lambda x,y,z:ramp(.0,-.13,z)*ramp(.17,.11,np.abs(y+.26))*ramp(-.03,.03,k*(x-.05))); shin=lambda x,y,z:ramp(-.17,-.24,z)
    bones=[('head','body',(.04,-.36,.2),lambda x,y,z:ramp(-.27,-.42,y)*ramp(.0,.12,z)),('tail','body',(.0,.33,.12),lambda x,y,z:ramp(-.005,.015,y-.375-.45*np.maximum(0,-z))*ramp(.17,-.04,z)),
        ('br','body',(-.10,.13,-.0),lambda x,y,z:ramp(.03,-.12,z)*ramp(.0,.04,y)*ramp(.27,.23,y)*np.maximum(ramp(.0,-.06,x),ramp(-.08,-.14,z))),('bl','body',(.04,.30,.02),lambda x,y,z:ramp(.03,-.12,z)*ramp(.17,.25,y)*np.maximum(ramp(-.05,.0,x),ramp(-.08,-.14,z)*ramp(.23,.27,y))*ramp(.0,.03,.41+.45*np.maximum(0,-z)-y))]
    bones=[bones[0],bones[1],('tail2','tail',(.0,.45,-.09),lambda x,y,z:ramp(.42,.52,y)*ramp(.0,-.14,z)),('fl','body',(.15,-.25,-.0),fore(1)),('fl2','fl',(.15,-.24,-.20),shin),('fr','body',(-.05,-.27,-.0),fore(-1)),('fr2','fr',(-.05,-.26,-.20),shin),bones[2],('br2','br',(-.10,.19,-.20),shin),bones[3],('bl2','bl',(.04,.41,-.19),shin)]
    def pose(self,c,i):
        t=i/8*2*PI; P={}
        if c=='walk':
            for n,ph in (('fl',0),('br',.25),('fr',.5),('bl',.75)): a=t+ph*2*PI; P[n]=[('X',-20*S(a))]; P[n+'2']=[('X',(1 if n[0]=='f' else .8)*26*max(0,C(a)))]
            P['body']=[('move',(0,0,.006*C(2*t)))]; P['head']=[('X',14+3*S(2*t))]; P['tail']=[('X',5*S(t)),('Y',8*S(t))]
        else:
            for n,ph in (('fl',.0),('fr',.1),('bl',.5),('br',.6)): a=t+ph*2*PI; P[n]=[('X',-46*S(a)+(-6 if n[0]=='f' else 8))]; P[n+'2']=[('X',52*max(0,C(a)))]
            P['body']=[('X',7*S(t+.8)),('move',(0,0,.03+.05*max(0,S(t+2.2))))]; P['head']=[('X',16-6*S(t+.8))]; P['tail']=[('X',26+6*S(t))]; P['tail2']=[('X',24+9*S(t-.7))]
        return P
class Cobra(Creature):
    file='forest/cobra.glb'; turn=-62; size=60; canvas=(560,340,250,290); ground=-.5
    bones=[('b1','body',(0,-.36,-.30),lambda x,y,z:ramp(-.38,-.08,z)),('b2','b1',(0,-.33,.0),lambda x,y,z:ramp(-.16,.16,z)),('b3','b2',(0,-.18,.26),lambda x,y,z:ramp(.16,.36,z)),('head','b3',(0,-.20,.43),lambda x,y,z:ramp(-.18,-.27,y)*ramp(.35,.41,z))]
    def after(self,c,i,col): return np.clip(col*1.2+.01,0,1)
    def pose(self,c,i):
        t=i/8*2*PI
        if c=='walk': return {'b1':[('X',5*S(t)),('Y',4*C(t))],'b2':[('X',-6*S(t+.5)),('Y',5*C(t-.6))],'b3':[('X',5*S(t)),('Y',-6*C(t-.6))],'head':[('X',-4*S(t+.3)),('Z',6*C(t))]}
        a=[(-14,-10,6,14),(16,8,0,-14),(34,30,2,-54),(27,22,2,-42)][i]; return {n:[('X',v)] for n,v in zip(('b1','b2','b3','head'),a)}
CREATURE=dict(leopard=Leopard,cobra=Cobra,boar=Boar,vulture=Vulture,rahu=Rahu,indra=Indra,anjana=Anjana)
K=CREATURE[WHO]()
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=os.path.join(HERE,'..','..','ArtSource',K.file)); s=bpy.context.scene
o=[o for o in bpy.data.objects if o.type=='MESH'][0]; w=o.matrix_world.copy(); o.parent=None; o.matrix_world=w; bpy.context.view_layer.objects.active=o; o.select_set(True); o.matrix_world=Matrix.Rotation(math.radians(K.spin),4,'Z')@o.matrix_world; bpy.ops.object.transform_apply(); me=o.data
V=np.array([v.co[:] for v in me.vertices]); L=np.empty(len(me.loops),int); me.loops.foreach_get('vertex_index',L); N0=np.empty(len(L)*3,np.float32); me.corner_normals.foreach_get('vector',N0); N0=N0.reshape(-1,3); X,Y,Z=V.T
W={'body':np.ones(len(V))}; UP={'body':None}; PV={'body':(0,0,0)}
for n,p,pv,f in K.bones: q=np.clip(f(X,Y,Z),0,1)*np.ones(len(V)); W[n]=W[p]*q; W[p]=W[p]*(1-q); UP[n]=p; PV[n]=pv
def matrices(P):
    M={}
    for n in UP:
        m=Matrix.Identity(4)
        for a,v in P.get(n,[]): m=(Matrix.Translation(v) if a=='move' else Matrix.Rotation(math.radians(v),4,a))@m
        m=Matrix.Translation(PV[n])@m@Matrix.Translation(-Vector(PV[n])); M[n]=(M[UP[n]]@m) if UP[n] else m
    return {n:np.array(m) for n,m in M.items()}
def shape(P):
    M=matrices(P); A=np.zeros_like(V); R=np.zeros((len(V),3,3))
    for n,m in M.items(): A+=W[n][:,None]*(V@m[:3,:3].T+m[:3,3]); R+=W[n][:,None,None]*m[:3,:3]
    me.vertices.foreach_set('co',A.astype(np.float32).ravel()); n_=np.einsum('nij,nj->ni',R[L],N0); n_/=np.linalg.norm(n_,axis=1,keepdims=True)+1e-9; me.update(); me.normals_split_custom_set(n_.tolist()); return A
m=me.materials[0]; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); ou=next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL'); src=lambda k:b.inputs[k].links[0].from_socket if b.inputs[k].links else None
em=nt.nodes.new('ShaderNodeEmission'); nt.links.new(em.outputs[0],ou.inputs[0]); T=dict(paint=src('Base Color'),nor=src('Normal') or nt.nodes.new('ShaderNodeNewGeometry').outputs['Normal'],met=src('Metallic'))
if K.tint:      # small repairs of the paint, by place on the model
    white=nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(T['paint'],white.inputs[0]); lo=nt.nodes.new('ShaderNodeMath'); lo.operation='MINIMUM'; nt.links.new(white.outputs[0],lo.inputs[0]); nt.links.new(white.outputs[2],lo.inputs[1]); mr=nt.nodes.new('ShaderNodeMapRange'); mr.inputs[1].default_value=.32; mr.inputs[2].default_value=.5; nt.links.new(lo.outputs[0],mr.inputs[0])
    for j,(c0,r0,col,kind) in enumerate(K.tint):
        a=me.attributes.new(f't{j}','FLOAT','POINT'); a.data.foreach_set('value',ramp(1.,.5 if kind=='fill' else .75,np.sqrt((((V-np.array(c0))/np.array(r0))**2).sum(1))).astype(np.float32)); at=nt.nodes.new('ShaderNodeAttribute'); at.attribute_name=f't{j}'
        f=at.outputs['Fac']
        if kind=='white': mu=nt.nodes.new('ShaderNodeMath'); mu.operation='MULTIPLY'; nt.links.new(f,mu.inputs[0]); nt.links.new(mr.outputs[0],mu.inputs[1]); f=mu.outputs[0]
        mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY' if kind=='white' else 'MIX'; k_=[i for i in mx.inputs if i.enabled]; nt.links.new(f,k_[0]); nt.links.new(T['paint'],k_[1]); k_[2].default_value=(*col,1); T['paint']=[q for q in mx.outputs if q.enabled][0]
r=s.render; r.engine='CYCLES'; s.cycles.samples=16; s.cycles.use_denoising=False; s.cycles.max_bounces=0; r.film_transparent=True; s.view_settings.view_transform='Raw'; r.image_settings.file_format,r.image_settings.color_depth='OPEN_EXR','32'; r.use_persistent_data=True; r.threads_mode='FIXED'; r.threads=1
cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; co=bpy.data.objects.new('c',cam); s.collection.objects.link(co); s.camera=co
t=math.radians(K.turn); d=Vector((S(t),-C(t),0)); co.rotation_euler=d.to_track_quat('Z','Y').to_euler(); R=np.array(co.rotation_euler.to_matrix()); RX=Vector(R[:,0]); w_,h_,fx,fy=K.canvas; px=K.size*SC
r.resolution_x,r.resolution_y=w_,h_; cam.ortho_scale=max(w_,h_)/px; at=Vector((0,0,K.ground or 0)); co.location=at+RX*((w_/2-fx)/px)+Vector((0,0,1))*((fy-h_/2)/px)+d*5
enc=lambda c: np.where(c<.0031,c*12.92,1.055*np.clip(c,1e-6,1)**(1/2.4)-.055); q8=lambda a:(np.clip(a,0,1)*255+.5).astype(np.uint8); un=lambda a:a[...,:3]/np.maximum(a[...,3:],1e-3)
for n in FRAMES:
    c,i=(n.rsplit('_',1)+['0'])[:2] if '_' in n else (n,'0'); A=shape(K.pose(c,int(i))); D={}
    for k,so in T.items():
        for l in list(em.inputs[0].links): nt.links.remove(l)
        if so: nt.links.new(so,em.inputs[0])
        else: em.inputs[0].default_value=(0,0,0,1)
        f=f'{OUT}/{WHO}_{n}_{k}.exr'; r.filepath=f; bpy.ops.render.render(write_still=True); im=bpy.data.images.load(f); a=np.empty(w_*h_*4,np.float32); im.pixels.foreach_get(a); D[k]=a.reshape(h_,w_,4)[::-1]; bpy.data.images.remove(im); os.remove(f)
    al=np.clip(D['paint'][...,3],0,1); al[al<.02]=0; nn=un(D['nor'])@R; nn/=np.linalg.norm(nn,axis=2,keepdims=True)+1e-6; col=K.after(c,int(i),enc(np.clip(un(D['paint']),0,1)))
    np.savez(f'{OUT}/{WHO}_{n}.npz',c=q8(np.dstack([col,al])),s=q8(np.dstack([nn[...,0]*.494+.502,-nn[...,1]*.494+.502,(.08+.8*np.clip(un(D['met'])[...,0],0,1))*.88,(al>0)*1.])),at=(fx,fy))
