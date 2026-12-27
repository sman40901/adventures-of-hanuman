"""poses.py: every move of the adult Hanuman, one picture at a time. pose('run_3') sets the bones; place('run_3') also puts him on the ground."""
import bpy,os,math,numpy as np
from mathutils import Vector,Matrix
HERE=os.path.dirname(os.path.abspath(__file__)); TOP=os.path.join(HERE,'..','..','ArtSource','adult-hanuman'); RIG=os.path.join(HERE,'bones.blend')   # rig.py makes bones.blend; run it again after changing the model
CLIPS=dict(idle=4,run=10,jump=1,fall=1,throw=4,climb=4,hurt=1,fly=4,spin=8); GROUND=-.5; ALL=[f'{c}_{i}' for c,n in CLIPS.items() for i in range(n)]
bpy.ops.wm.open_mainfile(filepath=RIG); s=bpy.context.scene; ao=bpy.data.objects['rig']; o=bpy.data.objects['adult']
rest=np.array([v.co[:] for v in o.data.vertices]); sole=np.where(rest[:,2]<-.44)[0]; legs=np.where((rest[:,2]<-.12)&(rest[:,1]<.03))[0]
upd=lambda: bpy.context.view_layer.update()
# which way the thumb side of the hand looks before any move
THUMB={}
for k,n in ((-1,'R'),(1,'L')):
    q=ao.data.bones['ha'+n]; d=(q.tail_local-q.head_local).normalized(); v=Vector((k,-.25,.25)); THUMB[n]=(v-d*v.dot(d)).normalized()
def rot(n,ax,deg):
    if not deg: return
    upd(); p=ao.pose.bones[n]; h=p.matrix.translation.copy(); p.matrix=Matrix.Translation(h)@Matrix.Rotation(math.radians(deg),4,ax)@Matrix.Translation(-h)@p.matrix
def turned(n): upd(); return (ao.pose.bones['ha'+n].matrix@ao.data.bones['ha'+n].matrix_local.inverted()).to_3x3()@THUMB[n]
def fist(n,a):
    k=1 if n=='L' else -1; t=turned(n); f=(ao.pose.bones['ha'+n].tail-ao.pose.bones['ha'+n].head).normalized(); palm=(Matrix.Rotation(math.radians(-k*90),3,t)@f)
    rot('fi'+n,t,-k*a); rot('fj'+n,t,-k*a*1.1); g=a/78; p=ao.pose.bones['tm'+n]; now=(p.tail-p.head).normalized(); aim('tm'+n,now.lerp((f*.75+palm*.75-t*.15).normalized(),min(1,g*g)).normalized())   # the thumb folds over the fingers
def leg(n,swing,knee,foot=0,close=3):
    k=1 if n=='L' else -1; rot('th'+n,'Y',k*close); rot('th'+n,'X',-swing); rot('sh'+n,'X',knee); rot('ft'+n,'X',-foot)
def tail(a,w=0):
    for i in range(7): rot(f't{i}','X',a*(1 if i<3 else .3)); rot(f't{i}','Z',w*math.sin(i*.9))
def dirv(k,v): return Vector((k*v[0],-v[1],v[2])).normalized()      # (outwards, forwards, up)
def aim(b,d):
    upd(); p=ao.pose.bones[b]; q=(p.tail-p.head).normalized().rotation_difference(d); h=p.matrix.translation.copy(); p.matrix=Matrix.Translation(h)@q.to_matrix().to_4x4()@Matrix.Translation(-h)@p.matrix
def reach(n,up,fore,thumb=None,fist_=0,collar=.35):
    """points the upper arm and forearm, then turns the thumb side. Directions are (outwards, forwards, up) of a figure that faces ahead"""
    k=1 if n=='L' else -1; u,f=dirv(k,up),dirv(k,fore)
    aim('cl'+n,(Vector((k,0,0))+u*collar).normalized()); aim('up'+n,u); aim('fo'+n,f); aim('ha'+n,f)
    if thumb:
        for part,share in (('up',.2),('fo',.45),('ha',1.)):
            now=turned(n); w=dirv(k,thumb); w=(w-f*w.dot(f)).normalized(); now=(now-f*now.dot(f)).normalized()
            upd(); p=ao.pose.bones[part+n]; ax=(p.tail-p.head).normalized(); rot(part+n,ax,math.degrees(math.atan2(now.cross(w).dot(f),now.dot(w)))*share); 
            if part=='up': aim('fo'+n,f); aim('ha'+n,f)
    if fist_: fist(n,fist_)
def swing_arm(n,a,bend,out=.42,lean=0):
    """running arm: a = degrees forward of hanging down, bend = elbow"""
    r=math.radians; u=(out,math.sin(r(a)),-math.cos(r(a))); g=a+bend; reach(n,u,(.02,math.sin(r(g)),-math.cos(r(g))),(-.25,math.sin(r(g+90)),-math.cos(r(g+90))),78)
def pose(n):
    """sets one picture. Returns how far the lowest foot is above the ground, or None for poses in the air"""
    for p in ao.pose.bones: p.matrix_basis.identity()
    ao.matrix_world=Matrix.Identity(4); S,C=math.sin,math.cos; c,i=(n.rsplit('_',1)+['0'])[:2]; i=int(i); w=S(i/4*2*math.pi)
    if c=='idle':
        rot('chest','X',-1.5*w); rot('head','X',1*w); leg('L',8,8,0,2); leg('R',-5,6,-1,2); tail(3,5*w)
        for q,fo in (('L',.10),('R',-.02)): reach(q,(.46+.03*w,fo,-1),(.20+.02*w,fo+.30,-1),(-.45,1,.1),34)
        return 0
    if c=='run':
        t=i/10*2*math.pi; rot('hip','X',13); rot('hip','Z',8*S(t)); rot('spine','Z',-8*S(t)); rot('chest','X',5); rot('chest','Z',-16*S(t)); rot('head','X',-15); rot('head','Z',16*S(t))
        for q,ph in (('L',0),('R',math.pi)): a=t+ph; leg(q,10+44*S(a),18+74*max(0,C(a+.35)),16*S(a)-5)
        swing_arm('L',-8-46*S(t),88); swing_arm('R',-8+46*S(t),88); tail(9,4*S(t)); return .035*abs(S(t))**2
    if c=='jump':
        rot('hip','X',6); rot('chest','X',-4); leg('L',68,92,-20); leg('R',-20,40,-35); reach('L',(.5,.5,1),(.1,.45,1),(-.3,-1,.3),78); reach('R',(.7,-.6,-.6),(.35,.35,-.9),(-.3,1,.3),78); rot('head','X',-10); tail(-8); return None
    if c=='fall':
        rot('hip','X',-2); leg('L',44,42,-18); leg('R',-12,56,-25); reach('L',(1,.35,.45),(.55,.5,1),(-.3,-.6,.6)); reach('R',(1,.05,.35),(.8,.35,1),(-.3,-.6,.6)); rot('head','X',8); tail(-12); return None
    if c=='throw':
        leg('L',34,30,4); leg('R',-24,22,-16); tail(8)
        if i==0: rot('hip','Z',-24); rot('chest','Z',-24); rot('chest','X',-8); reach('R',(.85,-.65,.25),(.35,-.45,1),(-.6,-.4,.3),45); reach('L',(.5,1,.05),(.05,1,.25),(-1,0,.2),20); rot('head','Z',40)
        if i==1: rot('hip','Z',-6); rot('chest','Z',-4); reach('R',(.7,.05,.85),(.1,-.25,1),(-1,-.1,.2),45); reach('L',(.65,.8,-.25),(.25,1,.05),(-1,0,.2),20); rot('head','Z',8)
        if i==2: rot('hip','Z',22); rot('hip','X',9); rot('chest','Z',24); rot('chest','X',9); reach('R',(.25,1,.2),(.0,1,.05),(-1,.1,.1)); reach('L',(.75,-.7,-.5),(.5,-.1,-.9),(-.3,1,0),65); rot('head','Z',-40); rot('head','X',-15)
        if i==3: rot('hip','Z',16); rot('hip','X',8); rot('chest','Z',16); rot('chest','X',8); reach('R',(.25,.9,-.5),(-.15,1,-.4),(-.8,.2,.6),35); reach('L',(.65,-.5,-.75),(.35,.3,-.9),(-.3,1,0),65); rot('head','Z',-28); rot('head','X',-12)
        return 0
    if c=='climb':
        a=S(i/4*2*math.pi+.6); rot('head','X',-14); tail(-5,5*a)
        for q,k in (('R',1),('L',-1)): reach(q,(.65,.6,.5+.4*k*a),(-.05,.45,1),(-1,.2,0),62); leg(q,50-24*k*a,62-32*k*a,-10,-6)
        return None
    if c=='hurt':
        rot('hip','X',-15); rot('chest','X',-9); leg('L',42,26,14); leg('R',2,18,-10); reach('L',(.9,.65,.1),(.5,1,.5),(-.4,-.3,1)); reach('R',(1,.15,-.45),(.75,.8,-.1),(-.4,-.2,1)); rot('head','X',15); tail(-10); return None
    if c=='fly':
        rot('hip','X',74); leg('L',-6+5*w,8,-50,3); leg('R',-12-5*w,22+6*w,-50,3); rot('chest','X',-6); reach('L',(.4,1,.30),(.08,1,.24),(-1,0,-.2),80); reach('R',(.55,-.9,-.1),(.15,-1,.05),(-.2,0,-1),70); rot('neck','X',-22); rot('head','X',-32); tail(11,5*w); return None
    if c=='kneel':      # on one knee, palms together
        rot('chest','X',5); rot('neck','X',6); rot('head','X',9); leg('L',86,88,0,4); leg('R',-6,86,-48,2); tail(26,4)
        for q in 'LR': reach(q,(.02,.42,-1),(-.70,.42,.55),(-.2,-1,.3)); aim('ha'+q,dirv(1 if q=='L' else -1,(-.06,.30,1)))
        return 0
    if c=='spin':
        rot('hip','X',4); rot('spine','X',30); rot('chest','X',28); rot('neck','X',16); rot('head','X',14); leg('L',122,132,-25,0); leg('R',116,134,-25,0); reach('L',(.6,.38,-1),(-.32,-.05,-1),(-.3,1,0),70); reach('R',(.6,.30,-1),(-.32,-.10,-1),(-.3,1,0),70); tail(24); return None
def verts():
    upd(); q=o.evaluated_get(bpy.context.evaluated_depsgraph_get()); a=np.empty(len(q.data.vertices)*3,'f4'); q.data.vertices.foreach_get('co',a); return a.reshape(-1,3)
def place(n):
    lift=pose(n); c,i=(n.split('_')+['0'])[:2]; V=verts()
    if c in('spin','fly'):
        q=(V.min(0)+V.max(0))/2; M=Matrix.Translation((0,0,GROUND+.5))@Matrix.Rotation(math.radians(int(i)*45 if c=='spin' else 0),4,'X')@Matrix.Translation(-Vector(q.tolist()))
    elif c=='kneel': M=Matrix.Translation((0,0,GROUND-V[legs,2].min()))
    else: M=Matrix.Translation((0,0,GROUND-V[sole,2].min()+(lift if lift is not None else .03 if c!='hurt' else 0)))
    r=ao.pose.bones['root']; r.matrix=M@ao.data.bones['root'].matrix_local; upd(); return V
