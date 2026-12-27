"""python shrine.py drawings pack: lays the drawings of the shrine out as the sheets shrine_tiles and shrine_props and the backdrops mountains_far and mountains_near of an art pack.

Drawings it needs, made by draw.py (name and model, height, turn): wall_block 150, floor_block 180, column 160, window 90, ledge 24, door 128, torch 40 90, ladder 100,
plank 16 90, spikes 34, makara 44 50, lever 40, sun_key 28 180, mountain_a 260 90, mountain_b 260 180, mountain_c 260; and fern_s, fern_m from the forest.
"""
from kit import *
T={}; cool=(.40,.46,.66)
def fit(p,w,h): return tuple(np.dstack([np.asarray(Image.fromarray(q[...,i]).resize((w,h),Image.LANCZOS)) for i in range(4)]) for q in p)
def grey(p,k):
    """Takes colour out, so that lichen and moss do not catch the eye."""
    c=p[0].copy(); m=c[...,:3].mean(2,keepdims=True); c[...,:3]=c[...,:3]*(1-k)+m*k; return c,p[1]
def cells(p,names):
    for j in range(4):
        for i in range(4):
            for n in names: corner(T,f'{n}_{i}{j}',tuple(q[j*C:j*C+C,i*C:i*C+C] for q in p))
def cut(p,x,y,w,h,over=40): p=tuple(seam(seam(q[y:y+h+over,x:x+w+over],h,0),w,1) for q in p); p[0][...,3]=p[1][...,3]=255; return p
# floor: brick with a band of sun wheels; wall: panels of pots, darker and cooler so that the foreground stands out; cave: bare mountain rock
f=trim(load('floor_block')); h,w=f[0].shape[:2]; cells(tint(cut(f,(w-552)//2,int(h*.125),512,512),(.80,.82,.88)),['floor'])
b=trim(load('wall_block')); h,w=b[0].shape[:2]; b=tuple(q[int(h*.02):int(h*.98),int(w*.05):int(w*.95)] for q in b); cells(tint(grey(cut(fit(b,536,536),0,0,512,512,24),.7),cool),['wall'])
def bare(p,n):
    """The corner of the n-wide square with the least snow and no gaps."""
    c=p[0]; bad=((c[...,:3].min(2)>95)|(c[...,3]<250)).astype(np.float64)+(c[...,:3].max(2)>120)*.2; s=np.pad(bad.cumsum(0).cumsum(1),((1,0),(1,0))); q=s[n:,n:]-s[:-n,n:]-s[n:,:-n]+s[:-n,:-n]; y,x=np.unravel_index(q.argmin(),q.shape); return x,y,q.min()/n/n
m=min((trim(load('mountain_'+n)) for n in 'abc'),key=lambda p:bare(p,592)[2]); x,y,_=bare(m,592); rock=tint(grey(cut(m,x,y,512,512,80),.75),(.95,.72,.86)); cells(rock,['cave'])
old=json.loads((RES.parent.parent/'Sheets/shrine_tiles.json').read_text()); pic=Image.open(RES.parent.parent/'Sheets/shrine_tiles.png').convert('RGBA')
for fr in old['frames']:
    if fr['name'].startswith('cavetop_'):      # the ragged top keeps its outline
        i,j=int(fr['name'][-2]),int(fr['name'][-1]); a=np.asarray(pic.crop((fr['x'],fr['y'],fr['x']+64,fr['y']+64)).getchannel('A').resize((C,C),Image.BICUBIC)).astype(np.float32); p=tuple(q[j*C:j*C+C,i*C:i*C+C].copy() for q in rock)
        for q in p: q[...,3]=a
        corner(T,fr['name'],p)
# ledges: a frieze of pots along the top of every floor
l=trim(load('ledge')); h,w=l[0].shape[:2]; k=256/6/(w/9.35); l=size(l,k); h,w=l[0].shape[:2]; l=tuple(seam(q[:,30:30+256+30],256,1) for q in l)
for i in range(4): p=tuple(q[:,i%2*C:i%2*C+C] for q in l); corner(T,f'top_stone_{i}',tint(p,(.82,.80,.84)),0,8); corner(T,f'top_moss_{i}',tint(p,(.86,.98,.78)),0,8)
edges(T)
for n,i,x in (('fern_s',0,0),('fern_m',3,0),('fern_s',5,1),('fern_m',6,1)): p=trim(load(n)); p=tint(flip(p) if x else p,(.8,.9,.8)); h,w=p[0].shape[:2]; corner(T,f'grass_{i}',p,w//2-60,h+2)
q=trim(load('ladder')); h,w=q[0].shape[:2]; q=fit(q,104,int(h*C/3/(h/8.72))); p=tuple(seam(v[60:60+C+12],C,0) for v in q); corner(T,'ladder',p,(104-C)//2)
b=tint(trim(load('plank')),(1.9,1.75,1.6)); h,w=b[0].shape[:2]; m0=(w-C-20)//2; corner(T,'plank',tuple(seam(q[:,m0:m0+C+20],C,1) for q in b)); corner(T,'plank_left',tuple(q[:,:C] for q in b)); corner(T,'plank_right',tuple(q[:,-C:] for q in b))
def over(a,b,x=0,y=0):
    """Lays drawing b on drawing a."""
    c,s=a[0].copy(),a[1].copy(); h,w=b[0].shape[:2]; x0,y0=max(x,0),max(y,0); x1,y1=min(x+w,c.shape[1]),min(y+h,c.shape[0]); k=b[0][y0-y:y1-y,x0-x:x1-x,3:]/255; e=c[y0:y1,x0:x1,3:]/255; o=k+e*(1-k)
    for t,q in ((c,b[0]),(s,b[1])): v=t[y0:y1,x0:x1]; t[y0:y1,x0:x1]=np.dstack([(q[y0-y:y1-y,x0-x:x1-x,:3]*k+v[...,:3]*e*(1-k))/np.maximum(o,1e-3),o*255])
    return c,s
p=trim(load('spikes')); h,w=p[0].shape[:2]; one=tint(grey(p,.75),(2.6,2.7,3.0)); one=fit(one,int(w*1.45),h); x=int(w*1.45*.30); front=tuple(seam(q[:,x:x+C+6],C,1) for q in one); back2=tint(tuple(np.roll(q,30,1) for q in front),(.6,.6,.65)); corner(T,'spikes',over(back2,front),0,h-C)
# background things are a little darker than what he walks on
c5=trim(load('column')); h,w=c5[0].shape[:2]
for n,H in (('column_4',512),('column_5',640)): p=tint(fit(c5,int(w*.78),H),(.62,.64,.74)); corner(T,n,p,(p[0].shape[1]-C)//2)
z=trim(load('window')); h,w=z[0].shape[:2]; sky=Image.open(RES.parent.parent/'Backdrops/sky_dawn.png').convert('RGB'); sw,sh=sky.size; g=np.asarray(sky.crop((sw//3,int(sh*.35),sw//3+int(sh*.5),int(sh*.92))).resize((w,h),Image.LANCZOS)).astype(np.float32)*.62
yy,xx=np.mgrid[0:h,0:w]; col=z[0][...,3]>128; inside=(np.cumsum(col,1)>0)&(np.cumsum(col[:,::-1],1)[:,::-1]>0)&(np.cumsum(col,0)>0); a=np.where(inside,255.,0); light=(np.dstack([g,a]),np.dstack([np.full((h,w),128.),np.full((h,w),128.),np.full((h,w),255.),a]))
corner(T,'window',over(light,tint(z,(.70,.70,.78))),w//2-80,h-416)
t=trim(load('torch')); t=size(t,.85); w=t[0].shape[1]; corner(T,'torch',tint(t,(1.15,1.0,.8)),w//2-64,-14)
sheet('shrine_tiles',4,T,2048,RES/'Sheets')
# things that move: door, lever, water spout, key
P={}; d=trim(load('door')); d=fit(d,116,256); d=tuple(np.concatenate([q,q]) for q in d); corner(P,'door',tint(d,(.95,.92,.92)),(116-104)//2)
v=trim(load('lever')); h,w=v[0].shape[:2]; ball=np.zeros((h,w),bool); ball[:int(h*.19)]=True
for n,rgb,x in (('lever_off',(225,40,45),0),('lever_on',(40,200,235),1)):
    c,s=v[0].copy(),v[1].copy(); g=c[...,:3].mean(2,keepdims=True)/95; c[...,:3]=np.where(ball[...,None],np.clip(np.array(rgb)*np.clip(g,.55,1.25),0,255),np.clip(c[...,:3]*1.25,0,255)); p=(c,s); corner(P,n,flip(p) if x else p,w//2,h-16)
k=trim(load('makara')); h,w=k[0].shape[:2]; yy,xx=np.mgrid[0:h,0:w]
for n,o in (('makara_shut',0),('makara_open',1)):
    c,s=tint(k,(.92,.88,.86)); dark=k[0][...,:3].max(2)<78; e=np.clip(1-np.hypot((xx-w*.24)/(w*.24),(yy-h*.34)/(h*.24)),0,1)[...,None]*1.6*o; e=np.clip(e*(.35+.65*dark[...,None]),0,1); c[...,:3]=c[...,:3]*(1-e)+np.array((255,150,50))*e; s[...,2:3]=s[...,2:3]*(1-e)+255*e; corner(P,n,(c,s),w//2,h//2)
y=trim(load('sun_key')); h,w=y[0].shape[:2]; corner(P,'key',tint(y,(1.5,1.3,.95)),w//2,h//2)
sheet('shrine_props',4,P,512,RES/'Sheets')
A,B,D=(trim(half(load('mountain_'+n))) for n in 'abc'); 
back('mountains_far',[(size(D,.66),1500,560),(size(flip(A),.62),620,560),(size(B,.86),1080,600),(size(A,.92),160,620),(size(flip(D),.8),1640,630),(size(flip(B),.62),660,620)],(112,84,138),.46,(1.25,1.15,1.35),H=600,bush=.8,rise=(230,220,60,40),to=RES/'Backdrops')
back('mountains_near',[(size(flip(D),.52),980,610),(size(B,.60),260,640),(size(flip(A),.50),1500,620),(size(D,.44),640,650),(size(B,.42),1850,640),(size(A,.42),1180,660)],(64,38,52),.30,(1.05,.80,.80),H=600,bush=.7,rise=(200,190,60,40),to=RES/'Backdrops')
