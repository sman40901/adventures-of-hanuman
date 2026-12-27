"""python forest.py drawings resources: lays the drawings of the forest out as sheets (forest_tiles, forest_trees) and backdrops (forest_far, forest_near).

Drawings it needs, made by draw.py (name, model, height): earth earth_block 176, vine_ladder 160, log 40, branch log 20, bramble 34, fern_s fern 15,
fern_m fern 22, fern 34, banana 100, boulder 60, root_arch 150, stump 52, termite_mound 100, banyan 330, sal_tree 420.
"""
from kit import *
T={}
# earth: the block's face, made to repeat every four cells
c,s=load('earth'); H,W=c.shape[:2]; x0,y0=(W-592)//2,int(H*.125); face=tuple(seam(seam(q[y0:y0+592,x0:x0+592],512,0),512,1) for q in (c,s)); face[0][...,3]=face[1][...,3]=255; face=tint(face,(.80,.78,.80)); deep=tint(flip(face),(.50,.52,.62))
for j in range(4):
    for i in range(4):
        q=lambda p:tuple(v[j*C:j*C+C,i*C:i*C+C] for v in p); corner(T,f'floor_{i}{j}',q(face))
        for n in ('cave','cavetop','wall'): corner(T,f'{n}_{i}{j}',q(deep))
# grass along the top of the block
top=int(H*.105); lip=tuple(seam(q[:top+36,x0:x0+592],512,1) for q in (c,s)); fade=np.clip((top+36-np.arange(top+36))/40,0,1)[:,None]
for q in lip: q[...,3]*=fade
low=int(H*.055)
for i in range(4):
    p=tuple(q[:,i*C:i*C+C] for q in lip); corner(T,f'top_moss_{i}',tint(p,(.72,.86,.72)),0,low); corner(T,f'top_stone_{i}',tint(tuple(q[low-4:] for q in p),(.55,.56,.6)),0,4)
edges(T)
for n,i,f in (('fern_s',0,0),('fern_m',3,0),('fern_s',5,1),('fern_m',6,1)): p=trim(load(n)); p=tint(flip(p) if f else p,(.8,.9,.8)); h,w=p[0].shape[:2]; corner(T,f'grass_{i}',p,w//2-60,h-6)
c,s=load('vine_ladder'); y0=205; lad=tuple(seam(q[y0:y0+C+14],C,0) for q in (c,s)); corner(T,'ladder',lad,(lad[0].shape[1]-C)//2)
b=trim(load('branch')); h,w=b[0].shape[:2]; mid=(w-C-24)//2; up=int(h*.32); corner(T,'plank',tuple(seam(q[:,mid:mid+C+24],C,1) for q in b),0,up); corner(T,'plank_left',tuple(q[:,:C] for q in b),0,up); corner(T,'plank_right',tuple(q[:,-C:] for q in b),0,up)
p=tint(trim(load('bramble')),(2.4,2.1,2.0)); h,w=p[0].shape[:2]; corner(T,'spikes',p,(w-C)//2,h-C)
for n,k in (('banana',.9),('boulder',.8),('root_arch',.85),('stump',.9),('termite_mound',.75),('log',.9),('fern',.8)): stand(T,n,tint(load(n),(k,k,k)))
stand(T,'banana_far',tint(flip(load('banana')),(.5,.55,.62)))
sheet('forest_tiles',4,T,2048)
B={}; ban,sal=load('banyan'),load('sal_tree'); stand(B,'great_tree',tint(sal,(.92,.92,.92))); stand(B,'banyan',tint(half(ban),(.66,.70,.74))); stand(B,'sal',tint(half(sal),(.62,.66,.72))); stand(B,'sal_far',tint(half(flip(sal)),(.42,.48,.58))); sheet('forest_trees',2,B,2048)
hs,hb=trim(half(sal)),trim(half(ban)); qs=trim(half(half(sal))); ban2,sal2=trim(half(half(ban))),flip(hs); fe=trim(load('fern')); 
back('forest_far',[(qs,x,560+d) for x,d in ((60,0),(250,22),(420,-14),(640,10),(860,-6),(1050,24),(1230,-10),(1450,12),(1640,-16),(1820,16))]+[(ban2,x,590) for x in (160,560,980,1340,1730)]+[(flip(qs),x,610) for x in (340,760,1130,1560)],(116,96,132),.52,(.55,.6,.7))
back('forest_near',[(size(hb,.93),300,646),(size(flip(hb),.84),1330,650)]+[(size(p,k),x,660) for p,x,k in ((hs,40,.70),(sal2,620,.76),(hs,900,.66),(sal2,1090,.74),(hs,1640,.77),(sal2,1810,.62),(hs,460,.6))]+[(fe,x,672) for x in range(20,1920,150)],(44,58,72),.42,(.5,.55,.6))
