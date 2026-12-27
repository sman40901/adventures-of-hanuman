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
    stands=True; lift=0; scale=1; place=(0,0,0); team=None      # scale and place: for the parts of a team, which are drawn alone and joined by their depth
    def after(self,clip,i,colour): return colour
    def prepare(self,V,E): pass
class Biped(Creature):
    """A figure on two legs. Give the joints of its arms (shoulder, elbow, middle of the hand; as x,y,z or as x,z) and the heights of its hips, knees and hem; the rest is found.
    Whatever touches the body only through a hand, such as a spear, moves with that hand. `sole` keeps the lower foot on the ground."""
    R=L=None; hip,knee,hem,neck,ankle=-.02,-.28,-.2,.27,-.43; feet=(.08,.08); grip=.05; fat=.09; held={}; string=None; hold=dict(R=(0,0,1),L=(0,0,1)); hy=.02; skirt=.05; headx=.2; fists=(); waist=None
    def prepare(self,V,E):
        from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components,dijkstra; from scipy.spatial import cKDTree
        first,inv=(q.ravel() for q in np.unique(np.round(V/3e-6).astype(np.int64),axis=0,return_index=True,return_inverse=True)[1:])
        U=V[first]; e=inv[E]; e=e[e[:,0]!=e[:,1]]; m=len(U); g=lambda e:coo_matrix((np.r_[l_:=np.linalg.norm(U[e[:,0]]-U[e[:,1]],axis=1)+1e-7,l_],(np.r_[e[:,0],e[:,1]],np.r_[e[:,1],e[:,0]])),shape=(m,m)).tocsr()
        k,lab=connected_components(g(e)); add=[]      # loose pieces hang on whatever is nearest to them, the smallest first
        while k>1:
            n_=np.bincount(lab,minlength=k).astype(float); n_[n_==0]=np.inf; c=int(n_.argmin()); q=np.where(lab==c)[0]; o_=np.where(lab!=c)[0]
            if not len(o_): break
            d,i=cKDTree(U[o_]).query(U[q]); j=int(d.argmin()); add.append((q[j],o_[i[j]])); lab[q]=lab[o_[i[j]]]
        if add: e=np.r_[e,np.array(add)]
        G=g(e); x,y,z=U.T; core=int(np.linalg.norm(U-np.array([0,-.05,(self.hip+self.neck)/2]),axis=1).argmin()); self.dirs={}; w0=self.waist if self.waist is not None else self.hip+.04; bones=[('chest','body',(0,self.hy,w0),lambda x,y,z:ramp(w0,w0+.12,z))]; taken=np.zeros(m)
        for n,k in (('R',-1),('L',1)):
            J=getattr(self,n)
            if J is None: continue
            sh,el,ha=(np.array(q) if len(q)==3 else np.array([q[0],(lambda c:(c.min()+c.max())/2)(y[np.hypot(x-q[0],z-q[1])<.02]),q[1]]) for q in J); r=self.grip if np.isscalar(self.grip) else self.grip[n]      # joints given as (x,z) find their own depth
            ball=np.linalg.norm(U-ha,axis=1)<r; keep=~ball[e].any(1); _,lb=connected_components(g(e[keep])); up=np.linalg.norm(U-(sh+el)/2,axis=1).argmin(); hang=(lb!=lb[core])&(lb!=lb[up])&~ball if n not in self.fists else np.zeros(m,bool)
            if n in self.held: q=self.held[n](x,y,z); hang=np.where(q,True,hang&False)
            src=int(np.where(ball)[0][np.linalg.norm(U[ball]-ha,axis=1).argmin()]); d=dijkstra(G,indices=src); a,b=np.linalg.norm(el-ha),np.linalg.norm(sh-el)
            t1=((U-sh)@(el-sh))/b**2; u=(el-ha)/a; t2=((U-ha)@u)      # along the upper arm, 0 at the shoulder; along the forearm from the hand
            A=ramp(a+b+.05,a+b-.055,d)*ramp(-.05,.35,t1+np.maximum(0,(a-t2)*0)); A=np.where(d<a+.3*b,1.,A); near=lambda p,q:np.linalg.norm(U-p-np.clip(((U-p)@(q-p))/((q-p)@(q-p)),0,1)[:,None]*(q-p),axis=1); A=A*ramp(self.fat+.05,self.fat,np.minimum(near(sh,el),near(el,ha))-9*((d<a*.8)|((d<.24)&(np.linalg.norm(U-ha,axis=1)<.13)))); A=np.where(hang|ball,1.,A); F=np.where(hang|ball,1.,ramp(a+.035,a-.035,d)); H=np.where(hang|ball,1.,ramp(.062,.030,d))
            f=lambda q:(lambda x,y,z,q=q[inv]:q); print(WHO,n,'joints',sh.round(3),el.round(3),ha.round(3),'held',hang.sum(),*((U[hang].min(0).round(2),U[hang].max(0).round(2)) if hang.any() else ())); bones+=[('arm'+n,'chest',tuple(sh),f(A)),('fore'+n,'arm'+n,tuple(el),f(F)),('hand'+n,'fore'+n,tuple(ha),f(H))]
            self.dirs.update({'arm'+n:el-sh,'fore'+n:ha-el,'hand'+n:np.array(self.hold[n],float)}); taken=np.maximum(taken,A)
        nk=self.neck; bones.append(('head','chest',(0,self.hy,nk),lambda x,y,z:ramp(nk-.02,nk+.035,z)*ramp(self.headx,self.headx-.03,np.abs(x))))
        h,kn,hm,an=self.hip,self.knee,self.hem,self.ankle
        for n,k in (('R',-1),('L',1)):
            fx=self.feet[0 if n=='R' else 1]; bones+=[('leg'+n,'body',(k*fx*.75,self.hy,h),lambda x,y,z,k=k:ramp(h,h-.2,z)*ramp(-1,1,k*x/(.004+self.skirt*ramp(hm-.03,hm+.03,z)))),('shin'+n,'leg'+n,(k*fx,self.hy-.01,kn),lambda x,y,z:ramp(kn+.03,kn-.03,z)*ramp(hm+.02,hm-.03,z)),('foot'+n,'shin'+n,(k*fx,self.hy+.01,an),lambda x,y,z:ramp(an+.02,an-.02,z))]
        self.bones=bones+self.more(U); self.ground=float(z[taken<.5].min()); self.sole=np.where((V[:,2]<self.ground+.05)&(taken[inv]<.5))[0]
    def more(self,U): return []
    def cords(self,P,M): return []      # thin things drawn anew in every frame: (from, to, thickness, colour)
    def bow(self,M,tips,hand,rest,drawn,colour=(.42,.38,.30)):
        """string and arrow of a bow in the right hand; drawn: None, or how far the left hand has the string"""
        at=lambda n,p:(M[n]@np.array([*p,1.]))[:3]; a,b=(at('handR',t) for t in tips); o=at('handR',hand); q=at('handR',rest)
        if drawn is None: return [(a,b,.0022,colour)]
        q=at('handL',self.nock); d=(o-q)/np.linalg.norm(o-q); return [(a,q,.0022,colour),(q,b,.0022,colour),(q-d*.02,q+d*.36,.0036,(.30,.16,.07)),(q+d*.36,q+d*.40,.009,(.30,.32,.35)),(q-d*.02,q+d*.035,.009,(.55,.50,.44))]
    def step(self,t,swing=24,bend=34,bob=.008):
        """legs of a walk at the angle t"""
        P={'body':[('move',(0,0,bob*C(2*t)))]}
        for n,ph in (('L',0),('R',PI)): a=t+ph; P['leg'+n]=[('X',-swing*S(a)-3)]; P['shin'+n]=[('X',4+bend*max(0,C(a+.35)))]; P['foot'+n]=[('X',-8*S(a))]
        return P
    def stance(self,front=26,back=22,which='L',bend=20):
        """a wide stand, one leg ahead"""
        o='R' if which=='L' else 'L'; return {'leg'+which:[('X',-front)],'shin'+which:[('X',bend)],'foot'+which:[('X',front-bend)],'leg'+o:[('X',back)],'shin'+o:[('X',8)],'foot'+o:[('X',-back*.3)]}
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
class Guard(Biped):
    file='lanka/rakshasa_guard.glb'; turn=-58; size=85.5; canvas=(760,640,340,500); R=((-.15,.035,.20),(-.190,.05,.035),(-.215,-.12,.065)); L=((.15,.035,.20),(.185,.05,.04),(.205,-.0,-.075)); grip=.042
    hip,knee,hem,neck,ankle=-.05,-.30,-.205,.27,-.44; feet=(.10,.10)
    def after(self,c,i,col): return np.clip(col*1.25+.01,0,1)
    def pose(self,c,i):
        t=i/8*2*PI
        if c=='walk': return {**self.step(t),'chest':[('X',3),('Z',4*S(t))],'armR':[('to',(.2,.35+.06*S(t),-1))],'foreR':[('to',(-.15,1,.1))],'handR':[('to',(0,.16+.04*S(t),1))],'armL':[('to',(.45,-.42*S(t),-1))],'foreL':[('to',(.15,.35-.42*S(t),-1))],'head':[('X',2*S(2*t))]}
        up=[(.55,-.75,-.5),(.5,-.1,-.8),(.25,1,-.12),(.35,.6,-.6)][i]; fo=[(-.1,1,.15),(-.05,1,.1),(-.12,1,.02),(-.05,1,.1)][i]; sp=[(0,1,.06),(0,1,.03),(-.03,1,.0),(0,1,.35)][i]; b=[-9,2,16,7][i]; z=[-20,-6,24,10][i]
        return {**self.stance(*[(20,14),(30,20),(38,30),(28,18)][i]),'chest':[('X',b),('Z',z)],'armR':[('to',up)],'foreR':[('to',fo)],'handR':[('to',sp)],'armL':[('to',[(.5,.8,-.6),(.6,.5,-.7),(.8,-.5,-.6),(.6,.1,-.9)][i])],'foreL':[('to',[(.0,1,.1),(.1,1,.0),(.4,-.2,-1),(.2,.6,-.8)][i])],'head':[('X',-b*.7),('Z',-z*.8)]}
class Kinkara(Biped):
    file='lanka/kinkara.glb'; turn=-56; size=92; canvas=(820,760,400,620); R=((-.15,.08,.235),(-.175,.11,.06),(-.265,-.10,.085)); L=((.15,.08,.235),(.31,.065),(.35,-.115)); grip=dict(R=.082,L=.05); fat=.058; hold=dict(R=(-.06,-.14,1),L=(0,0,1))
    hip,knee,hem,neck,ankle=-.05,-.33,-.26,.28,-.42; feet=(.15,.15); skirt=.08
    def after(self,c,i,col): return np.clip(col*np.array([1.06,1.12,1.15])+.01,0,1)
    def pose(self,c,i):
        t=i/8*2*PI
        if c=='walk': return {**self.step(t,18,26,.006),'body':[('Y',2.5*S(t)),('move',(0,0,.006*C(2*t)))],'chest':[('X',4),('Z',5*S(t))],'armR':[('to',(.35,.35+.08*S(t),-1))],'foreR':[('to',(.0,.8,.75))],'handR':[('to',(.25,-1,.50+.05*S(2*t)))],'armL':[('to',(.6,-.35*S(t),-1))],'foreL':[('to',(.25,.4-.35*S(t),-1))],'head':[('X',2*S(2*t))]}
        up=[(.55,-.1,1),(.45,.45,1),(.3,1,-.25),(.4,.7,-.8)][i]; fo=[(.0,-.35,1),(-.1,.5,1),(-.12,1,-.4),(-.1,1,-.3)][i]; ma=[(0,-1,.55),(0,-.2,1),(0,1,-.35),(0,1,.15)][i]; b=[-12,-2,20,12][i]; z=[-14,-4,14,8][i]
        return {**self.stance(*[(16,14),(24,18),(32,24),(24,18)][i]),'chest':[('X',b),('Z',z)],'armR':[('to',up)],'foreR':[('to',fo)],'handR':[('to',ma)],'armL':[('to',[(.7,.7,-.2),(.7,.4,-.7),(.8,-.5,-.6),(.7,-.1,-.9)][i])],'foreL':[('to',[(.2,1,.3),(.3,1,-.1),(.5,.0,-1),(.3,.5,-.8)][i])],'head':[('X',-b*.7),('Z',-z*.8)]}
class Archer(Biped):
    file='lanka/rakshasa_archer.glb'; turn=-60; size=89; canvas=(720,680,330,540); R=((-.095,.17),(-.165,.125),(-.255,.11)); L=((.105,.17),(.20,.07),(.245,-.085)); grip=dict(R=.05,L=.045); fat=.05
    hip,knee,hem,neck,ankle=-.02,-.27,-.21,.245,-.42; feet=(.10,.10); hy=.03; nock=(.245,-.03,-.10)
    held=dict(R=lambda x,y,z:(z>-.35)&((x<-.225)|(x<-.122)&(np.abs(z-.115)>.078)))
    string=staticmethod(lambda x,y,z:(x+.140)**2+(y+.010)**2<.0045**2 and -.32<z<.48 and not .10<z<.172)
    def after(self,c,i,col): return np.clip(col*np.array([1.35,1.3,1.35])+.015,0,1)
    def cords(self,p,M): return self.bow(M,((-.142,self.by,.47),(-.142,self.by,-.315)),(-.262,-.10,.13),(-.142,self.by,.11),None if p[0]=='walk' or p[1]==3 else 1)
    by=-.012
    def pose(self,c,i):
        t=i/8*2*PI
        if c=='walk': return {**self.step(t),'chest':[('X',3),('Z',4*S(t))],'armR':[('to',(.3,.2+.12*S(t),-1))],'foreR':[('to',(.0,1,-.35))],'handR':[('world',[('Z',58),('X',22+4*S(t))])],'armL':[('to',(.45,-.4*S(t),-1))],'foreL':[('to',(.15,.35-.4*S(t),-1))],'head':[('X',2*S(2*t))]}
        up,fo=[((.15,1,-.25),(-.75,1,.25)),((.8,.55,-.05),(-1,.75,.12)),((1,-.25,.05),(-1,.42,.12)),((1,-.55,.0),(-.55,.35,.5))][i]
        return {**self.stance(22,18),'chest':[('X',[2,0,-3,-1][i]),('Z',30)],'armR':[('to',(.12,1,.04))],'foreR':[('to',(-.02,1,.06))],'handR':[('world',[('Z',58),('X',[4,1,-2,-7][i])])],'armL':[('to',up)],'foreL':[('to',fo)],'head':[('Z',-26),('X',2)]}
class Ravana(Biped):
    file='lanka/ravana.glb'; turn=-44; size=150; canvas=(1120,920,540,780); hip,knee,hem,neck,ankle=-.05,-.32,-.2,.215,-.43; feet=(.105,.105); hy=.0; headx=.24; skirt=.07
    def more(self,U):
        m=lambda k:(lambda x,y,z:ramp(.135,.225,k*x)*(z>-.16)*(1-ramp(.205,.235,z)*ramp(.245 if k<0 else .275,.225 if k<0 else .262,k*x)))
        return [('armsR','chest',(-.15,.02,.13),m(-1)),('armsL','chest',(.15,.02,.13),m(1))]
    def after(self,c,i,col): return np.clip(col*(np.array([1.35,1.0,1.0]) if c=='hurt' else np.array([1.08,1.1,1.15]))+.01,0,1)
    def pose(self,c,i):
        w=S(i/4*2*PI)
        if c=='idle': return {'body':[('move',(0,0,.0))],'chest':[('X',1.5*w)],'head':[('X',-1.5*w),('Z',2*C(i/4*2*PI))],'armsR':[('X',4*w),('Y',-3*w)],'armsL':[('X',-5*w),('Y',3*w)],**self.stance(8,8,'L',6)}
        if c=='hurt': return {**self.stance(16,14,'L',14),'chest':[('X',-17),('Z',-8)],'head':[('X',-10)],'armsR':[('X',-24),('Y',10)],'armsL':[('X',-20),('Y',-10)]}
        return {**self.stance(*[(14,16),(22,18),(32,26),(24,18)][i]),'chest':[('X',[-10,2,17,9][i]),('Z',[-14,-2,20,10][i])],'head':[('X',[6,-2,-12,-6][i]),('Z',[10,2,-14,-7][i])],'armsR':[('X',[-22,-8,10,4][i])],'armsL':[('X',[-24,4,50,26][i]),('Y',[-4,0,6,3][i])]}
class LankaSpirit(Biped):
    file='lanka/lanka_spirit.glb'; turn=-56; size=130; canvas=(860,820,400,700); R=((-.08,.15),(-.147,.027),(-.216,-.085)); L=((.08,.15),(.147,.027),(.216,-.085)); grip=.04; fat=.05
    hip,knee,hem,neck,ankle=-.04,-.30,-.47,.235,-.475; feet=(.07,.07); hy=.0; headx=.12; skirt=.07
    def after(self,c,i,col): return np.clip(col*1.06+.012,0,1)
    def pose(self,c,i):
        t=i/8*2*PI
        if c=='walk': return {'body':[('move',(0,0,.006*C(2*t))),('Y',1.5*S(t))],'legL':[('X',-13*S(t))],'legR':[('X',13*S(t))],'chest':[('X',3),('Z',5*S(t))],'armR':[('to',(.45,.45*S(t),-1))],'foreR':[('to',(.25,.45+.45*S(t),-1))],'armL':[('to',(.45,-.45*S(t),-1))],'foreL':[('to',(.25,.45-.45*S(t),-1))],'head':[('X',1.5*S(2*t)),('Z',-3*S(t))]}
        return {'legL':[('X',[-8,-12,-16,-12][i])],'legR':[('X',[8,12,16,10][i])],'chest':[('X',[-8,2,14,8][i]),('Z',[-24,-4,30,20][i])],'armR':[('to',[(.7,-.75,.45),(1,.45,.0),(.2,1,.05),(-.25,.9,-.3)][i])],'foreR':[('to',[(.3,-.35,1),(.5,1,.15),(.0,1,.05),(-.75,.7,-.15)][i])],'handR':[('roll',[0,-40,-80,-80][i])],
            'armL':[('to',[(.6,.7,-.6),(.6,.3,-.8),(.7,-.5,-.7),(.6,-.3,-.9)][i])],'foreL':[('to',[(.1,1,.2),(.2,.8,-.4),(.4,.1,-1),(.3,.4,-1)][i])],'head':[('Z',[20,4,-24,-15][i]),('X',[5,-1,-9,-5][i])]}
# Indrajit rides in a chariot drawn by two tigers. Each part is drawn alone with the same camera; join.py lays them over each other by their depth.
class Team(Creature): team='indrajit'; size=100; turn=-64; canvas=(1080,760,520,660); ground=0.
class IndrajitChariot(Team):
    file='lanka/chariot_dark.glb'; spin=-90; scale=1.25; place=(0,0,.544); tint=[((0,.45,-.095),(.30,.085,.12),(.035,.03,.05),'fill')]
    bones=[('wheel'+n,'body',(k*.23,.216,-.267),(lambda k:lambda x,y,z:(k*x>.195)*(np.hypot(y-.216,z+.267)<.172))(k)) for n,k in (('L',1),('R',-1))]
    def pose(self,c,i):
        if c=='fallen': return {'body':[('X',-7),('Y',-19),('move',(0,.10,-.13))],'wheelR':[('world',[('Y',82),('Z',20)]),('move',(-.16,.16,.055))]}      # broken: the near wheel is off and lies in front
        return {'body':[('move',(0,0,.004*(i%2)))],'wheelL':[('X',7.5*i)],'wheelR':[('X',7.5*i)]}
    def cords(self,p,M): return [] if p[0]=='fallen' else [((k*.03,-.02,-.02),(k*.124,-.555,-.13),.003,(.10,.05,.02)) for k in (1,-1)]
class IndrajitTiger(Team):
    file='lanka/tiger.glb'; scale=.75; side=-1; phase=0
    place=(-.155,-.50,.209)
    leg=lambda k,y0,h:(lambda x,y,z:ramp(-.05,-.15,z)*ramp(-.01,.02,k*x)*ramp(h+.05,h,np.abs(y-y0))); shin=lambda x,y,z:ramp(-.165,-.215,z)
    bones=[('head','body',(0,-.27,.12),lambda x,y,z:ramp(-.25,-.36,y)*ramp(-.08,.02,z)),('tail','body',(0,.36,.10),lambda x,y,z:ramp(.37,.42,y)*ramp(-.22,-.17,z)*ramp(-.10,-.0,z+(y-.36)*1.2))]
    for n,k,y0,h in (('fr',-1,-.21,.11),('fl',1,-.19,.11),('br',-1,.25,.12),('bl',1,.25,.12)): bones+=[(n,'body',(k*.08,y0,-.02),leg(k,y0,h)),(n+'2',n,(k*.08,y0+(.0 if y0<0 else .02),-.19),shin)]
    def pose(self,c,i):
        t=(i/4+self.phase)*2*PI; P={}
        for n,ph in (('fl',.0),('fr',.12),('bl',.5),('br',.62)): a=t+ph*2*PI; P[n]=[('X',-36*S(a)+(-4 if n[0]=='f' else 6))]; P[n+'2']=[('X',44*max(0,C(a)))]
        P['body']=[('X',5*S(t+.8)),('move',(0,0,.02+.045*max(0,S(t+2.2))))]; P['head']=[('X',8-5*S(t+.8))]; P['tail']=[('X',22+7*S(t))]; return P
class IndrajitTigerFar(IndrajitTiger): place=(.155,-.53,.209); phase=.2
class IndrajitPrince(Team,Biped):
    file='lanka/indrajit.glb'; scale=.876; place=(0,.25,.758); R=((-.115,.168),(-.212,.157),(-.316,.153)); L=((.115,.168),(.212,.157),(.32,.155)); grip=.055; fat=.05; hip,knee,hem,neck,ankle=-.02,-.30,-.27,.215,-.43; feet=(.115,.115); hy=.0; headx=.13; nock=(.33,-.02,.15)
    string=staticmethod(lambda x,y,z:x<-.347 and abs(z-.155)<.03)
    def cords(self,p,M): return self.bow(M,((-.193,0,.485),(-.190,0,-.205)),(-.318,0,.165),(-.19,0,.15),1 if p[0]=='shoot' else None)
    def after(self,c,i,col): return np.clip(col*1.15+.012,0,1)
    def pose(self,c,i):
        w=S(i/4*2*PI)
        if c=='fallen': K.stands=False; K.place=(-.42,-.30,.115); return {'body':[('X',-90),('Z',7)],'legL':[('X',-8)],'shinL':[('X',14)],'armR':[('to',(.75,.05,-1))],'foreR':[('to',(.45,.05,-1))],'handR':[('world',[('X',-90),('Z',-30)])],'armL':[('to',(.6,.1,-1))],'foreL':[('to',(-.1,.5,-1))],'head':[('Z',-12)]}      # lies still on his back
        if c=='shoot': return {**self.stance(14,12),'chest':[('X',-3),('Z',30)],'armR':[('to',(.10,1,.06))],'foreR':[('to',(-.02,1,.08))],'handR':[('world',[('Z',90),('X',-4)])],'armL':[('to',(1,-.3,.05))],'foreL':[('to',(-1,.40,.10))],'head':[('Z',-26),('X',-2)]}
        return {**self.stance(12,10),'body':[('move',(0,0,.008*w))],'chest':[('X',5+1.5*w)],'armR':[('to',(.35,.45,-1))],'foreR':[('to',(.1,1,.25))],'handR':[('world',[('Z',90),('X',16+2*w)])],'armL':[('to',(.35,.6,-1))],'foreL':[('to',(-.25,1,.0))],'head':[('X',-5)]}
class Surasa(Creature):      # she looks to the left, towards Hanuman who flies to the right, like Rahu
    file='sea/surasa.glb'; turn=56; size=253; canvas=(1000,1100,620,560); ground=.125; piv=(0,-.235,.20)
    string=staticmethod(lambda x,y,z:z<-.25 or (y>.075 and z>.19))      # her coils stay under water; the tail behind the hood is a fault of the model
    def jaw(x,y,z): a=np.degrees(np.arctan2(-(z-.20),-(y+.235))); return ramp(13,21,a)*ramp(82,56,a)*ramp(-.238,-.275,y)*ramp(.13,.10,np.abs(x))
    bones=[('head','body',(0,-.10,.10),lambda x,y,z:ramp(-.05,.16,z)),('jaw','head',piv,jaw)]
    def after(self,c,i,col): return col*.82      # the light over the sea is strong
    def pose(self,c,i): q=i/3; return {'head':[('X',5-7*q)],'jaw':[('X',-43+47*q)]}
class Simhika(Creature):      # she rises from the sea to the waist and leans towards Hanuman, who comes from the left
    file='sea/simhika.glb'; turn=54; size=280; canvas=(1240,1060,720,430); ground=.12
    string=staticmethod(lambda x,y,z:z<-.25)
    def jaw(x,y,z): a=np.degrees(np.arctan2(-(z-.362),-(y+.045))); return ramp(4,14,a)*ramp(86,60,a)*ramp(-.045,-.07,y)*ramp(.075,.055,np.abs(x))*ramp(.255,.285,z)
    bones=[('chest','body',(0,.02,-.06),lambda x,y,z:ramp(-.12,.06,z)),('head','chest',(0,-.0,.25),lambda x,y,z:ramp(.21,.30,z)*ramp(.16,.12,np.abs(x))),('jaw','head',(0,-.045,.362),jaw),
        ('armR','chest',(-.11,.02,.19),lambda x,y,z:ramp(-.10,-.17,x)*ramp(.27,.23,z)),('armL','chest',(.11,.02,.19),lambda x,y,z:ramp(.10,.17,x)*ramp(.27,.23,z))]
    def pose(self,c,i): q=i/3; return {'body':[('X',14)],'chest':[('X',50+6*q)],'head':[('X',-42-16*q)],'jaw':[('X',-35*(1-q)),('move',(0,.016*(1-q),.004*(1-q)))],'armR':[('Z',24+12*q),('X',-62-10*q)],'armL':[('Z',-24-12*q),('X',-62-10*q)]}
    def after(self,c,i,col): return np.clip(col*1.25+.02,0,1)
class Still(Creature):      # figures and things that only stand there
    def pose(self,c,i): return {}
class Mainaka(Still):      # its back is the most golden side
    file='scenery/mainaka.glb'; turn=176; size=204; canvas=(920,760,460,700); ground=-.4
    def after(self,c,i,col): return np.clip(col*np.array([.80,.76,.68]),0,1)
class LankaHouse(Still): file='scenery/lanka_house.glb'; turn=0; size=152; canvas=(760,620,380,560); ground=-.43
class HerbMountain(Still): file='scenery/herb_mountain.glb'; turn=164; size=154; canvas=(720,540,360,500); ground=-.375      # its back shows the most herbs
class Rama(Still):
    file='people/rama.glb'; turn=-44; size=90.7; canvas=(620,560,310,460); ground=-.5
    def after(self,c,i,col): return np.clip(col*1.06+.01,0,1)
class Jambavan(Still): file='people/jambavan.glb'; turn=-48; size=90; canvas=(600,520,300,420); ground=-.5
class Sita(Still):
    file='people/sita.glb'; turn=-40; size=54; canvas=(480,360,240,270); ground=-.472
    def after(self,c,i,col): return np.clip(col*np.array([.93,.87,1.05]),0,1)      # a worn robe
class Brahma(Still): file='heaven/brahma.glb'; turn=-34; size=100; canvas=(640,560,320,450); ground=-.5
class Surya(Still):
    file='heaven/surya.glb'; turn=-64; size=139; canvas=(900,720,450,560); ground=-.428
    def after(self,c,i,col): return col*.74      # he stands in front of the burning sun
class Vanara(Biped):
    file='people/vanara.glb'; turn=-56; size=73; canvas=(560,460,300,380); R=((-.115,.20),(-.212,.05),(-.25,-.15)); L=((.115,.20),(.212,.05),(.25,-.15)); grip=.04; fat=.06
    hip,knee,hem,neck,ankle=-.03,-.29,-.12,.25,-.455; feet=(.09,.09); hy=-.13; place=(0,.14,0); skirt=.04; headx=.14
    def more(self,U): return [('tail','body',(0,-.05,-.10),lambda x,y,z:np.maximum(ramp(-.075,-.035,y)*ramp(.05,.035,np.abs(x)),ramp(-.01,.02,y)*ramp(.16,.13,np.abs(x)))*ramp(-.04,-.08,z)*ramp(-.45,-.43,z)),('tip','tail',(0,.14,-.29),lambda x,y,z:ramp(.05,.17,y))]
    def pose(self,c,i):
        t=i/8*2*PI; A=lambda k,a:{'arm'+k:[('to',(.42,.05+.45*a,-1))],'fore'+k:[('to',(.12,.45+.45*a,-1))]}
        if c=='stand': return {**A('R',.1),**A('L',-.1),'tail':[('X',14)],'tip':[('X',30)]}
        return {**self.step(t,24,36,.010),**A('R',S(t)),**A('L',-S(t)),'chest':[('X',5),('Z',5*S(t))],'head':[('X',-3+2*S(2*t))],'tail':[('X',14+7*S(t)),('Z',8*C(t))],'tip':[('X',26+14*S(t-.8))]}
class Lakshmana(Still): file='people/lakshmana.glb'; turn=-44; size=87.5; canvas=(620,560,310,460); ground=-.5
class Sage(Biped):
    file='people/sage.glb'; turn=-54; size=79; canvas=(560,520,270,430); R=((-.115,.18),(-.165,.045),(-.243,.06)); L=((.12,.17),(.205,.0),(.256,-.11)); grip=.045; fat=.055
    hip,knee,hem,neck,ankle=-.05,-.3,-.40,.235,-.465; feet=(.10,.10); hy=.03; skirt=.06; headx=.13
    def after(self,c,i,col): return np.clip(col*1.06+.01,0,1)
    def pose(self,c,i):
        t=i/8*2*PI
        if c=='stand': return {'armR':[('to',(.2,.75,-1))],'foreR':[('to',(-.1,1,.12))],'handR':[('to',(0,.14,1))]}
        return {'body':[('move',(0,0,.005*C(2*t)))],'legL':[('X',-15*S(t))],'legR':[('X',15*S(t))],'chest':[('X',5),('Z',3*S(t))],'armR':[('to',(.2,.78+.10*S(t),-1))],'foreR':[('to',(-.1,1,.1))],'handR':[('to',(0,.20+.08*S(t),1))],'armL':[('to',(.45,-.22*S(t),-1))],'foreL':[('to',(.25,.3-.22*S(t),-1))],'head':[('X',2*S(2*t))]}
CREATURE=dict(vanara=Vanara,lakshmana=Lakshmana,simhika=Simhika,mainaka=Mainaka,lanka_house=LankaHouse,herb_mountain=HerbMountain,surasa=Surasa,sita=Sita,brahma=Brahma,jambavan=Jambavan,rama=Rama,surya=Surya,sage=Sage,ravana=Ravana,lanka_spirit=LankaSpirit,indrajit_chariot=IndrajitChariot,indrajit_tiger=IndrajitTiger,indrajit_tiger_far=IndrajitTigerFar,indrajit_prince=IndrajitPrince,rakshasa_archer=Archer,kinkara=Kinkara,rakshasa_guard=Guard,leopard=Leopard,cobra=Cobra,boar=Boar,vulture=Vulture,rahu=Rahu,indra=Indra,anjana=Anjana)
K=CREATURE[WHO](); K.sole=getattr(K,'sole',None)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=os.path.join(HERE,'..','..','ArtSource',K.file)); s=bpy.context.scene
o=[o for o in bpy.data.objects if o.type=='MESH'][0]; w=o.matrix_world.copy(); o.parent=None; o.matrix_world=w; bpy.context.view_layer.objects.active=o; o.select_set(True); o.matrix_world=Matrix.Rotation(math.radians(K.spin),4,'Z')@o.matrix_world; bpy.ops.object.transform_apply(); me=o.data
if getattr(K,'string',None):      # parts of the model that are cut out, such as a bowstring, which cords() draws anew
    import bmesh; bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.delete(bm,geom=[v for v in bm.verts if K.string(*v.co)],context='VERTS'); bm.to_mesh(me); bm.free()
V=np.array([v.co[:] for v in me.vertices]); L=np.empty(len(me.loops),int); me.loops.foreach_get('vertex_index',L); N0=np.empty(len(L)*3,np.float32); me.corner_normals.foreach_get('vector',N0); N0=N0.reshape(-1,3); X,Y,Z=V.T; ED=np.empty(len(me.edges)*2,int); me.edges.foreach_get('vertices',ED); K.prepare(V,ED.reshape(-1,2))
W={'body':np.ones(len(V))}; UP={'body':None}; PV={'body':(0,0,0)}
for n,p,pv,f in K.bones:
    q=np.clip(f(X,Y,Z),0,1)*np.ones(len(V)); UP[n]=p; PV[n]=pv
    if p=='chest' and n[:3]=='arm': W[n]=(W['chest']+W['body'])*q; W['chest']*=1-q; W['body']*=1-q      # a hand may hang below the waist
    elif n=='tail' and hasattr(K,'hip'): W[n]=sum(W.values())*q; W.update({k:w*(1-q) for k,w in W.items() if k!=n})      # the legs do not pull at a tail
    else: W[n]=W[p]*q; W[p]=W[p]*(1-q)
def matrices(P):
    M={}
    for n in UP:
        m=Matrix.Identity(4)
        for a,v in P.get(n,[]):
            if a=='to':      # turns the part so that it points to v = (outwards, forwards, up), whatever the part it hangs on does
                k=-1 if n[-1]=='R' else 1; q=Vector(K.dirs[n]).normalized().rotation_difference(Vector((k*v[0],-v[1],v[2])).normalized()).to_matrix().to_4x4(); m=M[UP[n]].to_3x3().to_4x4().inverted()@q@m
            elif a=='world':      # turns the part by these turns, whatever the part it hangs on does
                q=Matrix.Identity(4)
                for x_,g_ in v: q=Matrix.Rotation(math.radians(g_),4,x_)@q
                m=M[UP[n]].to_3x3().to_4x4().inverted()@q@m
            elif a=='roll': r_=Matrix.Rotation(math.radians(v),4,Vector(K.dirs[n]).normalized()); m=m@r_      # around its own length
            else: m=(Matrix.Translation(v) if a=='move' else Matrix.Rotation(math.radians(v),4,a))@m
        m=Matrix.Translation(PV[n])@m@Matrix.Translation(-Vector(PV[n])); M[n]=(M[UP[n]]@m) if UP[n] else m
    return {n:np.array(m) for n,m in M.items()}
def shape(P):
    M=matrices(P); K.M=M; K.up=0.; A=np.zeros_like(V); R=np.zeros((len(V),3,3))
    for n,m in M.items(): A+=W[n][:,None]*(V@m[:3,:3].T+m[:3,3]); R+=W[n][:,None,None]*m[:3,:3]
    if K.sole is not None and K.stands: K.up=K.ground-A[K.sole,2].min()+K.lift; A[:,2]+=K.up
    A=A*K.scale+np.array(K.place)
    me.vertices.foreach_set('co',A.astype(np.float32).ravel()); n_=np.einsum('nij,nj->ni',R[L],N0); n_/=np.linalg.norm(n_,axis=1,keepdims=True)+1e-9; me.update(); me.normals_split_custom_set(n_.tolist()); return A
m=me.materials[0]; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); ou=next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL'); src=lambda k:b.inputs[k].links[0].from_socket if b.inputs[k].links else None
em=nt.nodes.new('ShaderNodeEmission'); nt.links.new(em.outputs[0],ou.inputs[0]); T=dict(paint=src('Base Color'),nor=src('Normal') or nt.nodes.new('ShaderNodeNewGeometry').outputs['Normal'],met=src('Metallic'))
if K.team: DE=nt.nodes.new('ShaderNodeCameraData'); T['dep']=DE.outputs['View Z Depth']
if K.tint:      # small repairs of the paint, by place on the model
    white=nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(T['paint'],white.inputs[0]); lo=nt.nodes.new('ShaderNodeMath'); lo.operation='MINIMUM'; nt.links.new(white.outputs[0],lo.inputs[0]); nt.links.new(white.outputs[2],lo.inputs[1]); mr=nt.nodes.new('ShaderNodeMapRange'); mr.inputs[1].default_value=.32; mr.inputs[2].default_value=.5; nt.links.new(lo.outputs[0],mr.inputs[0])
    for j,(c0,r0,col,kind) in enumerate(K.tint):
        a=me.attributes.new(f't{j}','FLOAT','POINT'); a.data.foreach_set('value',ramp(1.,.5 if kind=='fill' else .75,np.sqrt((((V-np.array(c0))/np.array(r0))**2).sum(1))).astype(np.float32)); at=nt.nodes.new('ShaderNodeAttribute'); at.attribute_name=f't{j}'
        f=at.outputs['Fac']
        if kind=='white': mu=nt.nodes.new('ShaderNodeMath'); mu.operation='MULTIPLY'; nt.links.new(f,mu.inputs[0]); nt.links.new(mr.outputs[0],mu.inputs[1]); f=mu.outputs[0]
        mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY' if kind=='white' else 'MIX'; k_=[i for i in mx.inputs if i.enabled]; nt.links.new(f,k_[0]); nt.links.new(T['paint'],k_[1]); k_[2].default_value=(*col,1); T['paint']=[q for q in mx.outputs if q.enabled][0]
cm=bpy.data.materials.new('cords'); cm.use_nodes=True; cn=cm.node_tree; cn.nodes.clear(); ce=cn.nodes.new('ShaderNodeEmission'); cz=cn.nodes.new('ShaderNodeCameraData'); cu=cn.nodes.new('ShaderNodeOutputMaterial'); cn.links.new(ce.outputs[0],cu.inputs[0]); ca=cn.nodes.new('ShaderNodeAttribute'); ca.attribute_name='col'; cg=cn.nodes.new('ShaderNodeNewGeometry'); CO=[None]
def draw_cords(segs):
    if CO[0]: bpy.data.objects.remove(CO[0]); CO[0]=None
    if not segs: return
    vs,fs,cs=[],[],[]
    for a,b_,th,col in segs:
        a,b_=((np.array(q)+[0,0,K.up])*K.scale+np.array(K.place) for q in (a,b_)); d=(b_-a)/np.linalg.norm(b_-a); u=np.cross(d,[.3,.2,1.]); u/=np.linalg.norm(u); v=np.cross(d,u); n_=len(vs)
        for q in (a,b_):
            for g in range(8): vs.append(q+th*(u*C(g*PI/4)+v*S(g*PI/4))); cs.append((*col,1))
        fs+=[(n_+g,n_+(g+1)%8,n_+8+(g+1)%8,n_+8+g) for g in range(8)]+[tuple(range(n_,n_+8)),tuple(range(n_+8,n_+16))]
    me_=bpy.data.meshes.new('cords'); me_.from_pydata([tuple(q) for q in vs],[],fs); at_=me_.attributes.new('col','FLOAT_COLOR','POINT'); at_.data.foreach_set('color',np.array(cs,np.float32).ravel()); me_.materials.append(cm); me_.update(); CO[0]=bpy.data.objects.new('cords',me_); s.collection.objects.link(CO[0])
r=s.render; r.engine='CYCLES'; s.cycles.samples=16; s.cycles.use_denoising=False; s.cycles.max_bounces=0; r.film_transparent=True; s.view_settings.view_transform='Raw'; r.image_settings.file_format,r.image_settings.color_depth='OPEN_EXR','32'; r.use_persistent_data=True; r.threads_mode='FIXED'; r.threads=1
cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; co=bpy.data.objects.new('c',cam); s.collection.objects.link(co); s.camera=co
t=math.radians(K.turn); d=Vector((S(t),-C(t),0)); co.rotation_euler=d.to_track_quat('Z','Y').to_euler(); R=np.array(co.rotation_euler.to_matrix()); RX=Vector(R[:,0]); w_,h_,fx,fy=K.canvas; px=K.size*SC
r.resolution_x,r.resolution_y=w_,h_; cam.ortho_scale=max(w_,h_)/px; at=Vector((0,0,0 if K.team else K.ground or 0)); co.location=at+RX*((w_/2-fx)/px)+Vector((0,0,1))*((fy-h_/2)/px)+d*5
enc=lambda c: np.where(c<.0031,c*12.92,1.055*np.clip(c,1e-6,1)**(1/2.4)-.055); q8=lambda a:(np.clip(a,0,1)*255+.5).astype(np.uint8); un=lambda a:a[...,:3]/np.maximum(a[...,3:],1e-3)
for n in FRAMES:
    c,i=(n.rsplit('_',1)+['0'])[:2] if n.rsplit('_',1)[-1].isdigit() else (n,'0'); P_=K.pose(c,int(i)); A=shape(P_); draw_cords(K.cords((c,int(i)),K.M) if hasattr(K,'cords') else []); D={}
    for k,so in T.items():
        for l in list(em.inputs[0].links): nt.links.remove(l)
        if so: nt.links.new(so,em.inputs[0])
        else: em.inputs[0].default_value=(0,0,0,1)
        for l in list(ce.inputs[0].links): cn.links.remove(l)
        if k=='met': ce.inputs[0].default_value=(.05,.05,.05,1)
        else: cn.links.new(ca.outputs['Color'] if k=='paint' else cz.outputs['View Z Depth'] if k=='dep' else cg.outputs['Normal'],ce.inputs[0])
        f=f'{OUT}/{WHO}_{n}_{k}.exr'; r.filepath=f; bpy.ops.render.render(write_still=True); im=bpy.data.images.load(f); a=np.empty(w_*h_*4,np.float32); im.pixels.foreach_get(a); D[k]=a.reshape(h_,w_,4)[::-1]; bpy.data.images.remove(im); os.remove(f)
    al=np.clip(D['paint'][...,3],0,1); al[al<.02]=0; nn=un(D['nor'])@R; nn/=np.linalg.norm(nn,axis=2,keepdims=True)+1e-6; col=K.after(c,int(i),enc(np.clip(un(D['paint']),0,1)))
    np.savez(f'{OUT}/{WHO}_{n}.npz',c=q8(np.dstack([col,al])),s=q8(np.dstack([nn[...,0]*.494+.502,-nn[...,1]*.494+.502,(.08+.8*np.clip(un(D['met'])[...,0],0,1))*.88,(al>0)*1.])),at=(fx,fy),**({'d':un(D['dep'])[...,0]} if K.team else {}))
