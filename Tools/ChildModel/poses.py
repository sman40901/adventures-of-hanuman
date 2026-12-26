"""The bones of the child Hanuman and every pose of the game. draw.py reads this file."""
import bpy,sys,math,numpy as np,os
from mathutils import Vector,Matrix
poses=sys.argv[1:]; HERE=os.path.dirname(os.path.abspath(sys.argv[0])); GLB=os.path.join(HERE,'..','..','ArtSource','child-hanuman','child_hanuman_v4.glb'); RIG=os.path.join(HERE,'bones.blend')   # bones.blend is made on the first run; delete it after changing the model
if not os.path.exists(RIG):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=GLB); s=bpy.context.scene
    o=[o for o in bpy.data.objects if o.type=='MESH'][0]; o.name='kid'
    mw=o.matrix_world.copy(); o.parent=None; o.matrix_world=mw; bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.transform_apply()
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=2e-6); bpy.ops.object.mode_set(mode='OBJECT')
    A=bpy.data.armatures.new('a'); ao=bpy.data.objects.new('rig',A); s.collection.objects.link(ao); bpy.context.view_layer.objects.active=ao; bpy.ops.object.mode_set(mode='EDIT')
    def b(n,h,t,p=None):
        e=A.edit_bones.new(n); e.head,e.tail=h,t
        if p: e.parent=A.edit_bones[p]
    b('hip',(0,-.05,-.13),(0,-.05,-.05)); b('spine',(0,-.05,-.05),(0,-.05,.04),'hip'); b('chest',(0,-.05,.04),(0,-.045,.135),'spine'); b('neck',(0,-.045,.135),(0,-.05,.18),'chest'); b('head',(0,-.05,.18),(0,-.05,.46),'neck')
    for k,n in ((-1,'R'),(1,'L')):
        b('cl'+n,(k*.02,-.05,.125),(k*.095,-.055,.125),'chest'); b('up'+n,(k*.095,-.055,.125),(k*.235,-.055,.125),'cl'+n); b('fo'+n,(k*.235,-.055,.125),(k*.355,-.055,.125),'up'+n); b('ha'+n,(k*.355,-.055,.125),(k*.43,-.057,.125),'fo'+n); b('fi'+n,(k*.43,-.057,.122),(k*.458,-.058,.122),'ha'+n); b('fj'+n,(k*.458,-.058,.122),(k*.495,-.06,.122),'fi'+n)
        b('th'+n,(k*.06,-.055,-.15),(k*.09,-.075,-.30),'hip'); b('sh'+n,(k*.09,-.075,-.30),(k*.115,-.055,-.435),'th'+n); b('ft'+n,(k*.115,-.055,-.435),(k*.15,-.16,-.485),'sh'+n)
    tl=[(0,.02,-.16),(.05,.06,-.28),(.13,.10,-.375),(.24,.13,-.405),(.35,.16,-.36),(.41,.18,-.25),(.395,.19,-.14),(.33,.18,-.095)]
    for i in range(7): b(f't{i}',tl[i],tl[i+1],'hip' if i==0 else f't{i-1}')
    bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.object.select_all(action='DESELECT')
    px=o.copy(); px.data=o.data.copy(); s.collection.objects.link(px); bpy.context.view_layer.objects.active=px; px.select_set(True)
    md=px.modifiers.new('r','REMESH'); md.mode='VOXEL'; md.voxel_size=.009; bpy.ops.object.modifier_apply(modifier='r')
    # keep the biggest closed piece, ten times larger, which the weight solver likes better
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components as cc; import bmesh
    n=len(px.data.vertices); E=np.array([e.vertices[:] for e in px.data.edges]); _,l=cc(coo_matrix((np.ones(len(E)),(E[:,0],E[:,1])),shape=(n,n))); big=np.bincount(l).argmax()
    bm=bmesh.new(); bm.from_mesh(px.data); bmesh.ops.delete(bm,geom=[v for v in bm.verts if l[v.index]!=big],context='VERTS'); bm.to_mesh(px.data); bm.free(); print('proxy',n,len(px.data.vertices))
    ao.scale=(10,)*3; px.scale=(10,)*3; ao.select_set(True); bpy.context.view_layer.objects.active=ao; bpy.ops.object.transform_apply(scale=True)
    print('parent',bpy.ops.object.parent_set(type='ARMATURE_AUTO')); names=[g.name for g in px.vertex_groups]; pv=np.array([v.co[:] for v in px.data.vertices])/10; W=np.zeros((len(pv),len(names)))
    for v in px.data.vertices:
        for g in v.groups: W[v.index,g.group]=g.weight
    print('unweighted',(W.sum(1)<1e-3).sum(),'of',len(W)); good=W.sum(1)>1e-3
    from scipy.spatial import cKDTree
    V=np.array([v.co[:] for v in o.data.vertices]); d,i=cKDTree(pv[good]).query(V,6); w=1/(d+1e-4)**2; w/=w.sum(1,keepdims=True); F=(W[good][i]*w[...,None]).sum(1); F/=F.sum(1,keepdims=True)
    bpy.data.objects.remove(px); un=[]
    for k in A.bones: k.name
    G={n:o.vertex_groups.new(name=n) for n in names}
    for j,n in enumerate(names):
        for i in np.where(F[:,j]>.004)[0]: G[n].add([int(i)],float(F[i,j]),'REPLACE')
    ao.select_set(True); bpy.context.view_layer.objects.active=ao; ao.scale=(.1,)*3; bpy.ops.object.select_all(action='DESELECT'); ao.select_set(True); bpy.ops.object.transform_apply(scale=True)
    o.parent=ao; md=o.modifiers.new('a','ARMATURE'); md.object=ao
    for k,n in ((-1,'R'),(1,'L')):   # the four fingers curl together; the thumb stays with the palm
        for i in np.where((k*V[:,0]>.40)&(V[:,2]>.05))[0]:
            r=float(np.clip((k*V[i,0]-.420)/.014,0,1)); q=float(np.clip((k*V[i,0]-.452)/.012,0,1)); i=int(i)
            for g,w in (('fo',0),('ha',1-r),('fi',r*(1-q)),('fj',r*q)):
                if w>0: G[g+n].add([i],w,'REPLACE')
                else: G[g+n].remove([i])
    # head pieces move as one: hair, ears, earrings, band
    G={g.name:g for g in o.vertex_groups}; hd=np.where((V[:,2]>.215)|((V[:,2]>.165)&(np.hypot(V[:,0],V[:,1]+.05)>.075)&(np.abs(V[:,0])<.17)&(V[:,2]>.17)))[0].tolist()
    for g in o.vertex_groups: g.remove(hd)
    G['head'].add(hd,1,'REPLACE')
    # the whole jaw belongs to the head too; the throat below it blends softly
    q=np.clip((V[:,2]-(.136+(V[:,1]+.15)*.36)+.003)/.013,0,1); q=q*q*(3-2*q)*(np.abs(V[:,0])<.13); done=set(hd); names_={g.index:g for g in o.vertex_groups}
    for i in np.where(q>0)[0]:
        if int(i) in done: continue
        k=float(q[i]); old=[(names_[e.group],e.weight) for e in o.data.vertices[int(i)].groups]; t=sum(w for _,w in old) or 1
        for g,w in old: g.add([int(i)],w/t*(1-k),'REPLACE')
        G['head'].add([int(i)],k+(1-k)*sum(w for g,w in old if g.name=='head')/t,'REPLACE')
    if un:
        seg=[(n,np.array(A.bones[n].head_local),np.array(A.bones[n].tail_local)) for n in G]
        for i in un:
            if i in set(hd): continue
            p=V[i]; dd=[(np.linalg.norm(p-(h+(t-h)*np.clip((p-h)@(t-h)/((t-h)@(t-h)),0,1))),n) for n,h,t in seg]; G[min(dd)[1]].add([i],1,'REPLACE')
    bpy.ops.wm.save_as_mainfile(filepath=RIG)
bpy.ops.wm.open_mainfile(filepath=RIG); s=bpy.context.scene; ao=bpy.data.objects['rig']; o=bpy.data.objects['kid']
def rot(n,ax,deg):
    if not deg: return
    bpy.context.view_layer.update(); p=ao.pose.bones[n]; h=p.matrix.translation.copy(); p.matrix=Matrix.Translation(h)@Matrix.Rotation(math.radians(deg),4,ax)@Matrix.Translation(-h)@p.matrix
def arm(n,down,swing,bend,twist=0):
    k=1 if n=='L' else -1
    rot('up'+n,'Y',k*down); rot('up'+n,'X',-swing); 
    # bend the elbow forward around the arm's own side axis
    bpy.context.view_layer.update(); p=ao.pose.bones['fo'+n]; d=(p.tail-p.head).normalized(); ax=d.cross(Vector((0,-1,.15)) if abs(d.y)<.8 else Vector((0,0,1))).normalized(); rot('fo'+n,ax,bend)
def fist(n,a):
    bpy.context.view_layer.update(); p=ao.pose.bones['fi'+n]; q=ao.pose.bones['ha'+n]; d=(q.tail-q.head).normalized(); side=(q.matrix@ao.data.bones['ha'+n].matrix_local.inverted()).to_3x3()@Vector((0,-1,0))
    k=1 if n=='L' else -1
    for _ in range(1): rot('fi'+n,side,-k*a); rot('fj'+n,side,-k*a*1.1)
def leg(n,swing,knee,foot=0,close=9):
    k=1 if n=='L' else -1
    rot('th'+n,'Y',k*close); rot('th'+n,'X',-swing); rot('sh'+n,'X',knee); rot('ft'+n,'X',-foot)
def tail(a,w=0):
    for i in range(7): rot(f't{i}','X',a*(1 if i<3 else .3)); rot(f't{i}','Z',w*math.sin(i*.9))

YAW,ROLL=[0.],[0.]
def dirv(k,v): return Vector((k*v[0],-v[1],v[2])).normalized()      # (outwards, forwards, up)
def aim(b,d):
    bpy.context.view_layer.update(); p=ao.pose.bones[b]; q=(p.tail-p.head).normalized().rotation_difference(d); h=p.matrix.translation.copy(); p.matrix=Matrix.Translation(h)@q.to_matrix().to_4x4()@Matrix.Translation(-h)@p.matrix
def reach(n,up,fore,palm=None,fist_=0):
    """Points the upper arm and forearm, then turns the palm. All directions are (outwards, forwards, up) of a figure that faces ahead."""
    k=1 if n=='L' else -1; u,f=dirv(k,up),dirv(k,fore); s_=(u+Vector((k,0,0))*.0)
    aim('cl'+n,(Vector((k,0,0))+u*.45).normalized()); aim('up'+n,u); aim('fo'+n,f); aim('ha'+n,f)
    if palm:
        for part,share in (('fo',.45),('ha',1.)):
            bpy.context.view_layer.update(); q=ao.pose.bones['ha'+n]; now=(q.matrix@ao.data.bones['ha'+n].matrix_local.inverted()).to_3x3()@Vector((0,-1,0)); w=dirv(k,palm); w=(w-f*w.dot(f)).normalized(); now=(now-f*now.dot(f)).normalized()
            rot(part+n,f,math.degrees(math.atan2(now.cross(w).dot(f),now.dot(w)))*share)
    if fist_: fist(n,fist_)
FEET=None
def pose(n):
    """Sets one picture of the game, such as run_3. Returns how far the lowest foot is above the ground, or None for poses in the air."""
    for p in ao.pose.bones: p.matrix_basis.identity()
    ao.matrix_world=Matrix.Identity(4); YAW[0]=ROLL[0]=0.; S,C=math.sin,math.cos; c,i=n.rsplit('_',1); i=int(i); w=S(i/4*2*math.pi)
    if c=='idle':
        rot('chest','X',1.5*w); rot('head','X',-2-1.5*w); rot('head','Z',8); rot('hip','Z',-8); leg('L',12,12,2,2); leg('R',-10,8,-2,2); tail(4,6*w)
        reach('L',(.42+.02*w,.0,-1),(.12,.62,-.9),(-1,.1,-.2),38); reach('R',(.42+.02*w,-.25,-1),(.12,.42,-1),(-1,.1,-.2),38); return 0
    if c=='run':
        t=i/10*2*math.pi; rot('hip','X',12); rot('hip','Z',9*S(t)); rot('chest','X',6); rot('chest','Z',-20*S(t)); rot('head','X',-14); rot('head','Z',11*S(t))
        for q,ph in (('L',0),('R',math.pi)): a=t+ph; leg(q,8+44*S(a),20+72*max(0,C(a+.35)),18*S(a)-5)
        arm('L',72,-48*S(t),78); arm('R',72,48*S(t),78); tail(9,4*S(t)); fist('L',70); fist('R',70); return .035*abs(S(t))**2
    if c=='jump':
        rot('hip','X',6); leg('L',72,95,-20); leg('R',-22,38,-35); reach('L',(.35,.5,1),(.1,.75,1),(0,1,-.3),75); reach('R',(.6,-.7,-.5),(.4,.3,-.8),(-1,0,0),75); rot('head','X',-10); tail(-10); return None
    if c=='fall':
        rot('hip','X',-2); leg('L',46,40,-18); leg('R',-14,58,-25); reach('L',(.8,.45,.7),(.35,.6,1),(0,1,-.2)); reach('R',(1,.2,.55),(.6,.4,1),(0,1,-.2)); rot('head','X',8); tail(-14); return None
    if c=='throw':
        leg('L',36,30,4); leg('R',-24,22,-16); tail(8)
        if i==0: rot('hip','Z',-26); rot('chest','Z',-26); rot('chest','X',-8); reach('R',(.75,-.75,.35),(.3,-.5,1),(0,.3,1),30); reach('L',(.4,1,.1),(0,1,.25),(0,0,-1)); rot('head','Z',44)
        if i==1: rot('hip','Z',-6); rot('chest','Z',-4); reach('R',(.45,.05,1),(.1,-.05,1),(0,1,.2),30); reach('L',(.6,.8,-.2),(.2,1,.1),(0,0,-1)); rot('head','Z',8)
        if i==2: rot('hip','Z',22); rot('hip','X',8); rot('chest','Z',24); rot('chest','X',8); reach('R',(.15,1,.3),(-.05,1,.1),(0,-.2,-1)); reach('L',(.7,-.7,-.4),(.5,-.2,-.8),(-1,0,0),50); rot('head','Z',-40); rot('head','X',-14)
        if i==3: rot('hip','Z',16); rot('hip','X',6); rot('chest','Z',16); rot('chest','X',6); reach('R',(.15,.9,-.45),(-.2,1,-.35),(-.4,0,-1),30); reach('L',(.6,-.5,-.7),(.3,.3,-.9),(-1,0,0),50); rot('head','Z',-28); rot('head','X',-10)
        return 0
    if c=='climb':
        a=S(i/4*2*math.pi+.6); YAW[0]=114; rot('head','X',-14); tail(-6,5*a)
        for q,k in (('R',1),('L',-1)): reach(q,(.55,.55,.55+.4*k*a),(-.12,.45,1),(0,1,0),80); leg(q,52-26*k*a,62-34*k*a,-10,-6)
        return None
    if c=='hurt':
        rot('hip','X',-16); rot('chest','X',-10); leg('L',44,24,14); leg('R',2,18,-10); reach('L',(.8,.7,.3),(.5,1,.7),(0,1,0)); reach('R',(1,.15,-.45),(.7,.8,-.15),(0,1,0)); rot('head','X',16); tail(-12); return None
    if c=='fly':
        rot('hip','X',74); leg('L',-6+5*w,8,-50,7); leg('R',-14-5*w,24+6*w,-50,7); rot('chest','X',-6); reach('L',(.3,1,.34),(.1,1,.26),(0,0,-1),88); reach('R',(.45,-.9,-.05),(.1,-1,.05),(-1,0,-.3),70); rot('head','X',-56); tail(12,5*w); return None
    if c=='spin':
        ROLL[0]=i/8*360; rot('hip','X',14); rot('spine','X',26); rot('chest','X',26); rot('head','X',4); leg('L',122,128,-15,2); leg('R',112,132,-15,2); reach('L',(.5,.8,-.9),(-.3,.9,-.35),(-1,-.5,0),60); reach('R',(.5,.7,-1),(-.3,.9,-.45),(-1,-.5,0),60); tail(26); return None
    if c=='face':
        rot('head','X',-4-5*i/4); rot('head','Z',-30); rot('chest','X',4); reach('L',(.35,1,.10),(-.05,1,.16),(0,0,-1)); reach('R',(.3,1,-.25),(-.1,1,-.12),(0,0,-1)); tail(-14); return None
