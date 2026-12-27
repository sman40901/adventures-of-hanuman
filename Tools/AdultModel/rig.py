"""rig.py: gives adult_hanuman_v5.glb its bones and saves bones.blend beside this file. Same bone names as the child."""
import bpy,os,sys,numpy as np,bmesh
from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components as cc; from scipy.spatial import cKDTree
HERE=os.path.dirname(os.path.abspath(__file__)); TOP=os.path.join(HERE,'..','..','ArtSource','adult-hanuman'); OUT=os.path.join(HERE,'bones.blend')
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=os.path.join(TOP,'adult_hanuman_v5.glb')); s=bpy.context.scene
o=[o for o in bpy.data.objects if o.type=='MESH'][0]; o.name='adult'; mw=o.matrix_world.copy(); o.parent=None; o.matrix_world=mw
bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.transform_apply()
for q in list(bpy.data.objects):
    if q is not o: bpy.data.objects.remove(q)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=2e-6); bpy.ops.object.mode_set(mode='OBJECT')
me=o.data; V=np.empty(len(me.vertices)*3,'f4'); me.vertices.foreach_get('co',V); V=V.reshape(-1,3).astype(float); nV=len(V); print('points',nV,V.min(0),V.max(0))
# how metallic each point is, from the picture on the model
m=me.materials[0]; nt=m.node_tree; tex=[n for n in nt.nodes if n.type=='TEX_IMAGE']; b_=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
def up(sock):
    n=sock.links[0].from_node
    while n.type!='TEX_IMAGE': n=[i for i in n.inputs if i.links][0].links[0].from_node
    return n.image
im=up(b_.inputs['Metallic']); W_,H_=im.size; A=np.empty(W_*H_*4,'f4'); im.pixels.foreach_get(A); A=A.reshape(H_,W_,4)
li=np.empty(len(me.loops),'i4'); me.loops.foreach_get('vertex_index',li); uv=np.empty(len(me.loops)*2,'f4'); me.uv_layers[0].data.foreach_get('uv',uv); uv=uv.reshape(-1,2)
met=np.zeros(nV); np.maximum.at(met,li,A[(uv[:,1]*H_).astype(int)%H_,(uv[:,0]*W_).astype(int)%W_,2]); gold=met>.45
e=np.array([q.vertices[:] for q in me.edges]); D=coo_matrix((np.ones(len(e)*2),(np.r_[e[:,0],e[:,1]],np.r_[e[:,1],e[:,0]])),shape=(nV,nV)).tocsr(); dg=np.maximum(np.asarray(D.sum(1)).ravel(),1)
_i=up(b_.inputs['Base Color']); A_=np.empty(W_*H_*4,'f4'); _i.pixels.foreach_get(A_); A_=A_.reshape(H_,W_,4)[(uv[:,1]*H_).astype(int)%H_,(uv[:,0]*W_).astype(int)%W_,:3]; A_red=np.zeros(nV); np.maximum.at(A_red,li,A_[:,0]-1.0*A_[:,1]-.3*A_[:,2])
# the dent on his back, left from the gold drop, is smoothed out
bk=(abs(V[:,0])<.0215)&(V[:,1]>.0)&(V[:,2]>.225)&(V[:,2]<.2865)&~gold; print('dent points',bk.sum())
for _ in range(1500): V[bk]=((D@V)/dg[:,None])[bk]
np_=(abs(V[:,0])>.035)&(abs(V[:,0])<.105)&(V[:,2]>.165)&(V[:,2]<.25)&(V[:,1]<-.06)&~gold; print('chest smoothed',np_.sum())
for _ in range(30): V[np_]=.5*V[np_]+.5*((D@V)/dg[:,None])[np_]
spot=np.zeros(nV,bool)
for k in (-1,1):
    c=(k*V[:,0]>.045)&(k*V[:,0]<.10)&(V[:,2]>.19)&(V[:,2]<.25)&(V[:,1]<-.05); q=np.where(c)[0]; R=V[q]-((D@V)/dg[:,None])[q]; cen=V[q][np.argsort(-A_red[q])[:12]].mean(0); d_=np.linalg.norm(V-cen,axis=1)<.021; spot|=d_&(V[:,1]<-.04); print('chest spot',k,cen.round(3),d_.sum())
for _ in range(900): V[spot]=.5*V[spot]+.5*((D@V)/dg[:,None])[spot]
me.vertices.foreach_set('co',V.astype('f4').ravel()); me.update()
bpy.context.view_layer.objects.active=o; bpy.ops.mesh.customdata_custom_splitnormals_clear(); me.polygons.foreach_set('use_smooth',np.ones(len(me.polygons),bool)); me.update()
x,y,z=V.T; ax=abs(x)
# ---- bones; limb centres are measured from slices through the model
def centre(p,d,sel,r=.012):
    p=np.array(p,float); d=np.array(d,float); d/=np.linalg.norm(d); W=V*np.array([1,1,1]); q=W[sel&(abs((W-p)@d)<r)&(np.linalg.norm(W-p,axis=1)<.085)]; c=(q.min(0)+q.max(0))/2; return p+(c-p)-d*((c-p)@d)
armL=(x>.10)&(y<.068)&(z>-.10)
sh=np.array([.118,.004,.255]); el=centre((.205,0,.160),(.75,0,-.66),armL); wr=centre((.306,-.05,.062),(.7,-.3,-.66),armL&(z>.0)); kn=centre((.352,-.09,-.018),(.3,-.1,-.95),armL&(z<.02)); tip=np.array([.366,-.098,-.086]); md=(kn+tip)/2
print('elbow',el.round(3),'wrist',wr.round(3),'knuckle',kn.round(3))
AR=bpy.data.armatures.new('a'); ao=bpy.data.objects.new('rig',AR); s.collection.objects.link(ao); bpy.context.view_layer.objects.active=ao; bpy.ops.object.mode_set(mode='EDIT')
def b(n,h,t,p=None):
    e=AR.edit_bones.new(n); e.head,e.tail=[tuple(map(float,v)) for v in (h,t)]
    if p: e.parent=AR.edit_bones[p]
b('root',(0,0,-.5),(0,.12,-.5)); b('hip',(0,-.03,-.06),(0,-.03,.04),'root'); b('spine',(0,-.03,.04),(0,-.025,.135),'hip'); b('chest',(0,-.025,.135),(0,-.005,.285),'spine'); b('neck',(0,-.005,.285),(0,-.012,.335),'chest'); b('head',(0,-.012,.335),(0,-.02,.478),'neck')
for k,n in ((-1,'R'),(1,'L')):
    f=np.array([k,1,1]); b('cl'+n,f*(.022,-.01,.262),f*sh,'chest'); b('up'+n,f*sh,f*el,'cl'+n); b('fo'+n,f*el,f*wr,'up'+n); b('ha'+n,f*wr,f*kn,'fo'+n); b('fi'+n,f*kn,f*md,'ha'+n); b('fj'+n,f*md,f*tip,'fi'+n); b('tm'+n,f*(.352,-.083,.045),f*(.398,-.100,.035),'ha'+n)
    hp,ke,ak,to=(.056,-.032,-.085),(.099,-.052,-.258),(.120,-.006,-.436),(.165,-.110,-.487); b('th'+n,f*hp,f*ke,'hip'); b('sh'+n,f*ke,f*ak,'th'+n); b('ft'+n,f*ak,f*to,'sh'+n)
tl=[(0,.045,-.035),(.010,.100,-.165),(.066,.131,-.275),(.155,.135,-.340),(.250,.131,-.338),(.338,.118,-.255),(.346,.100,-.155),(.290,.078,-.125)]
for i in range(7): b(f't{i}',tl[i],tl[i+1],'hip' if i==0 else f't{i-1}')
bpy.ops.object.mode_set(mode='OBJECT'); AR.bones['root'].use_deform=False; bpy.ops.object.select_all(action='DESELECT')
# ---- weights are solved on a closed copy, ten times larger, then carried over
px=o.copy(); px.data=me.copy(); s.collection.objects.link(px); bpy.context.view_layer.objects.active=px; px.select_set(True)
mo=px.modifiers.new('r','REMESH'); mo.mode='VOXEL'; mo.voxel_size=.0075; bpy.ops.object.modifier_apply(modifier='r')
n=len(px.data.vertices); E=np.array([e.vertices[:] for e in px.data.edges]); _,l=cc(coo_matrix((np.ones(len(E)),(E[:,0],E[:,1])),shape=(n,n))); big=np.bincount(l).argmax()
bm=bmesh.new(); bm.from_mesh(px.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[v for v in bm.verts if l[v.index]!=big],context='VERTS'); bm.to_mesh(px.data); bm.free(); print('closed copy',n,len(px.data.vertices))
ao.scale=(10,)*3; px.scale=(10,)*3; ao.select_set(True); bpy.context.view_layer.objects.active=ao; bpy.ops.object.transform_apply(scale=True)
print('solve',bpy.ops.object.parent_set(type='ARMATURE_AUTO')); names=[g.name for g in px.vertex_groups]; pv=np.array([v.co[:] for v in px.data.vertices])/10; W=np.zeros((len(pv),len(names)))
for v in px.data.vertices:
    for g in v.groups: W[v.index,g.group]=g.weight
good=W.sum(1)>1e-3; print('without weight',(~good).sum(),'of',len(W)); d,i=cKDTree(pv[good]).query(V,6); w=1/(d+1e-4)**2; w/=w.sum(1,keepdims=True); F=(W[good][i]*w[...,None]).sum(1); F/=F.sum(1,keepdims=True)
bpy.data.objects.remove(px); I={n:j for j,n in enumerate(names)}; print(names)
ss=lambda v,a,c:(lambda t:t*t*(3-2*t))(np.clip((v-a)/(c-a),0,1))
def put(q,**to):
    """moves the share q of each point's weight to the named bones"""
    q=np.broadcast_to(np.asarray(q,float),(nV,)); F[:]*=(1-q)[:,None]
    for n,sh_ in to.items(): F[:,I[n]]+=q*sh_
def only(sel,keep):
    """inside sel, only the bones in keep may pull"""
    k=np.array([n in keep for n in names]); G=F[sel]*k; t=G.sum(1,keepdims=True); G=np.where(t>1e-4,G/np.maximum(t,1e-9),0); G[t[:,0]<=1e-4,I[keep[0]]]=1; F[sel]=G
# tail: the piece behind him that hangs free of the legs
lo=(z<-.18); ee=e[lo[e].all(1)]; _,l=cc(coo_matrix((np.ones(len(ee)),(ee[:,0],ee[:,1])),shape=(nV,nV)))
tailp=np.zeros(nV,bool); c=l[np.where((x>.30)&(z<-.2))[0][0]]; tailp=lo&(l==c); up_=(~lo)&(ax<.045)&(y>.062)&(z<-.03); print('tail points',tailp.sum(),up_.sum()); T=[f't{i}' for i in range(7)]
only(tailp|up_,T); only(~(tailp|up_)&~((ax<.05)&(y>.03)),[n for n in names if n not in T])
# arms and torso do not pull on each other across the gap
for k,n in ((-1,'R'),(1,'L')):
    a=(k*x>.13)&(z<.20)&(y<.068)&~tailp&(k*x>.125+.0*z); a&=(z>-.10); a&=~((k*x<.135)&(z<.14)); only(a&(k*x>.15),['up'+n,'fo'+n,'ha'+n,'fi'+n,'fj'+n])
    # fingers: along the hand
    kn_,wr_,tp=kn*[k,1,1],wr*[k,1,1],tip*[k,1,1]; dr=(tp-kn_)/np.linalg.norm(tp-kn_); L=np.linalg.norm(tp-kn_); t=(V-kn_)@dr/L; hand=(k*x>.28)&(z<.075)&(y<.0)&~tailp; hand&=(V-wr_)@((kn_-wr_)/np.linalg.norm(kn_-wr_))>.012
    r=np.clip((t-.02)/.22,0,1); q=np.clip((t-.44)/.18,0,1); F[hand]=0; F[hand,I['ha'+n]]=(1-r)[hand]; F[hand,I['fi'+n]]=(r*(1-q))[hand]; F[hand,I['fj'+n]]=(r*q)[hand]; th=(k*x>.345)&(z>.012)&(z<.09)&(y<0); u=np.clip((k*x-.357)/.014,0,1); F[th]=0; F[th,I['ha'+n]]=(1-u)[th]; F[th,I['tm'+n]]=u[th]
# feet, hands and head: no far pulls
only((z<-.12)&~tailp&~up_&(x>0),['thL','shL','ftL','hip']); only((z<-.12)&~tailp&~up_&(x<0),['thR','shR','ftR','hip'])
fe=1-ss(z,-.455,-.425); 
for k,n in ((-1,'R'),(1,'L')): put(fe*((k*x>0)&~tailp),**{'ft'+n:1})
# head with jaw, side beard and hair; the neck under it blends
hz=np.where(y<-.045,.302,.318); inh=(ax<.085)|(z>.35); q=ss(z,hz-.004,hz+.016)*inh*~(gold&(z<.352)&(ax<.082)&(y>-.2)&(z<.35)); shoulder=(ax>.066)&(z<.335)&(y>-.04); q=np.where(shoulder,0,q); put(q,head=1); only((z>.352),['head'])
# cloth: the side parts follow the thigh of their side, the front strip hangs between both
im2=up(b_.inputs['Base Color']); A=np.empty(W_*H_*4,'f4'); im2.pixels.foreach_get(A); A=A.reshape(H_,W_,4); col=np.zeros((nV,3)); cnt=np.zeros(nV); cc_=A[(uv[:,1]*H_).astype(int)%H_,(uv[:,0]*W_).astype(int)%W_,:3]; np.add.at(col,li,cc_); np.add.at(cnt,li,1); col/=cnt[:,None]
red=(col[:,0]>.3)&(col[:,1]<.42*col[:,0])&(col[:,2]<.42*col[:,0])&(z<.09)&(z>-.24)&(ax<.16)&~tailp; print('cloth points',red.sum())
drop=ss(-z,-.0,.13); side=ss(ax,.0,.045); front=red&(y<-.085)&(ax<.042); 
for k,n in ((-1,'R'),(1,'L')):
    s1=np.where(k*x>0,.5+.5*side,.5-.5*side)
    if k<0: sR=s1
    else: sL=s1
F[red]=0; F[red,I['hip']]=(1-.85*drop)[red]; F[red,I['thL']]=(.85*drop*sL)[red]; F[red,I['thR']]=(.85*drop*sR)[red]
# gold moves with the part it sits on
def rigid(sel,n): F[sel]=0; F[sel,I[n]]=1; print('rigid',n,sel.sum())
rigid(gold&(ax<.125)&(z>-.02)&(z<.10),'hip'); rigid((y<-.118)&(ax<.06)&(z>-.03)&(z<.09),'hip'); rigid(gold&(ax<.10)&(z>.19)&(z<.352),'chest')
for k,n in ((-1,'R'),(1,'L')): rigid(gold&(k*x>.125)&(z>.13),'up'+n); rigid(gold&(k*x>.24)&(z>-.02)&(z<.13),'fo'+n)
F/=F.sum(1,keepdims=True)
# a light smoothing of the soft parts
soft=~(gold|(z>.34)|(ax>.28)&(y<.0)|tailp); print('chest pulls',[(n_,round(float(F[(ax<.09)&(y<-.05)&(z>.13)&(z<.25),I[n_]].max()),2)) for n_ in names if F[(ax<.09)&(y<-.05)&(z>.13)&(z<.25),I[n_]].max()>.05])
for _ in range(6): F=np.where(soft[:,None],.5*F+.5*(D@F)/dg[:,None],F)
tl_=tailp|up_
for _ in range(60): F=np.where(tl_[:,None],.5*F+.5*(D@F)/dg[:,None],F)
pec=(ax<.115)&(y<-.045)&(z>.13)&(z<.27)&~gold
for _ in range(60): F=np.where(pec[:,None],.5*F+.5*(D@F)/dg[:,None],F)
for _ in range(900): F=np.where(spot[:,None],.5*F+.5*(D@F)/dg[:,None],F) if _%3==0 else F
# at most four bones for each point, as games want
o4=np.argsort(-F,1)[:,4:]; np.put_along_axis(F,o4,0,1); F[F<.004]=0; F/=F.sum(1,keepdims=True)
for n in names: o.vertex_groups.new(name=n)
for j,n in enumerate(names):
    q=np.where(F[:,j]>0)[0]; vals=np.round(F[q,j],3); g=o.vertex_groups[n]
    for v in np.unique(vals): g.add(q[vals==v].tolist(),float(v),'REPLACE')
bpy.ops.object.select_all(action='DESELECT'); ao.scale=(.1,)*3; ao.select_set(True); bpy.context.view_layer.objects.active=ao; bpy.ops.object.transform_apply(scale=True)
o.parent=ao; mo=o.modifiers.new('a','ARMATURE'); mo.object=ao; bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=OUT,compress=True); print('saved')
