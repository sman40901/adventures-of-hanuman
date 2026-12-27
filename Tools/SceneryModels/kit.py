"""Helpers shared by forest.py and shrine.py: they cut, tint, repeat and lay out drawings made by draw.py. A drawing is a pair: colour, and surface (direction and shine)."""
import json,sys; from pathlib import Path; import numpy as np; from PIL import Image
G,RES=Path(sys.argv[1]),Path(sys.argv[2]); rng=np.random.default_rng(7); C=128
def load(n): z=np.load(G/f'{n}.npz'); return z['c'].astype(np.float32),z['s'].astype(np.float32)
def trim(p): ys,xs=np.where(p[0][...,3]>8); a,b,c,d=ys.min(),ys.max()+1,xs.min(),xs.max()+1; return tuple(q[a:b,c:d] for q in p)
def flip(p): c,s=(q[:,::-1].copy() for q in p); s[...,0]=255-s[...,0]; return c,s
def tint(p,k,to=None,mix=0): c,s=p[0].copy(),p[1].copy(); c[...,:3]=np.clip(c[...,:3]*k,0,255); c[...,:3]=c[...,:3]*(1-mix)+np.array(to or (0,0,0))*mix; s[...,:2]=s[...,:2]*(1-mix)+128*mix; s[...,2]*=1-mix; return c,s
def half(p):
    r=[]; a=p[0][...,3:]
    for i,q in enumerate(p): q=q[:q.shape[0]//2*2,:q.shape[1]//2*2]; w=a[:q.shape[0],:q.shape[1]]+1e-3; f=lambda v:v[::2,::2]+v[1::2,::2]+v[::2,1::2]+v[1::2,1::2]; r.append(np.dstack([f(q[...,:3]*w)/f(w),f(q[...,3:])/4]))
    return tuple(r)
def seam(q,n,axis):
    """Makes a picture repeat after n pixels by fading its overhang into its start."""
    q=np.moveaxis(q,axis,0); m=len(q)-n; t=np.linspace(0,1,m).reshape(-1,*[1]*(q.ndim-1)); o=q[:n].copy(); o[:m]=q[:m]*t+q[n:n+m]*(1-t); return np.moveaxis(o,0,axis)
def size(p,k):
    w=p[0][...,3:]/255; hw=(int(p[0].shape[1]*k),int(p[0].shape[0]*k)); f=lambda q:np.dstack([np.asarray(Image.fromarray(q[...,i]).resize(hw,Image.LANCZOS)) for i in range(q.shape[2])]); a=f(w.astype(np.float32)); return tuple(np.dstack([f((q[...,:3]*w).astype(np.float32))/np.maximum(a,1e-2),np.clip(a[...,0],0,1)*255]) for q in p)
def flat(a,rgb): h,w=a.shape; c=np.zeros((h,w,4),np.float32); c[...,:3]=rgb; c[...,3]=a*255; s=np.zeros_like(c); s[...]=(128,128,20,0); s[...,3]=c[...,3]; return c,s
def sheet(name,scale,F,width,to=None):
    to=to or RES/'Sheets'
    x=y=row=0; place=[]
    for n,(p,ox,oy) in sorted(F.items(),key=lambda k:-k[1][0][0].shape[0]):
        h,w=p[0].shape[:2]
        if x+w>width: x,y,row=0,y+row+4,0
        place.append((p,dict(name=n,x=x,y=y,w=w,h=h,ox=int(ox),oy=int(oy)))); x,row=x+w+4,max(row,h)
    H=y+row
    for k,e in ((0,''),(1,'_n')):
        im=np.zeros((H,width,4),np.uint8)
        for p,f in place: im[f['y']:f['y']+f['h'],f['x']:f['x']+f['w']]=np.clip(p[k]+.5,0,255)
        Image.fromarray(im).save(to/f'{name}{e}.png')
    (to/f'{name}.json').write_text(json.dumps(dict(name=name,lit=True,scale=scale,width=width,height=H,frames=[f for _,f in place],clips=[])).replace('{"name"','\n  {"name"')+'\n'); print(name,width,H)
def corner(T,n,p,ox=0,oy=0): T[n]=(p,ox,oy)
def stand(T,n,p): p=trim(p); h,w=p[0].shape[:2]; T[n]=(p,w//2,h-2)      # stands on the point where it is placed
def edges(T):
    """Worn edges, soft shadows and the darkness of deep stone, the same for every tileset."""
    yy,xx=np.mgrid[0:C,0:C]/C; rough=lambda a:np.repeat(np.repeat(rng.random((C//4,C//4)),4,0),4,1)*.35+a
    corner(T,'edge_left',flat(np.clip(1-rough(xx)*4.5,0,1)*.75,(24,14,12))); corner(T,'edge_right',flat(np.clip(1-rough(1-xx)*4.5,0,1)*.75,(24,14,12))); corner(T,'edge_bottom',flat(np.clip(1-rough(1-yy)*4,0,1)*.8,(20,12,12)))
    corner(T,'shade_up',flat(np.clip(1-yy*1.3,0,1)*.6,(6,5,12))); corner(T,'shade_left',flat(np.clip(1-xx*1.8,0,1)*.5,(6,5,12))); corner(T,'shade_right',flat(np.clip(1-(1-xx)*1.8,0,1)*.5,(6,5,12))); corner(T,'dark_fade',flat(yy*.5,(14,10,16))); corner(T,'dark',flat(np.ones((C,C))*.5,(14,10,16)))
def back(name,things,haze,mix,dim,W=1920,H=700,bush=.75,rise=(150,110,120,60),to=None):
    """A backdrop that repeats sideways: things are (drawing, middle, foot), painted in order, sinking into haze at the bottom."""
    to=to or RES/'Backdrops'
    c=np.zeros((H,W,4),np.float32); s=np.zeros_like(c); s[...,:3]=(128,128,10)
    def put(p,cx,base):
        p=tint(p,dim,haze,mix); n=p[0].shape[0]-max(0,base-H); p,base=tuple(q[:n] for q in p),min(base,H); h,w=p[0].shape[:2]; y0=max(0,h-base); ys=np.arange(base-h+y0,base); xs=(np.arange(w)+cx-w//2)%W; a=p[0][y0:,:,3:]/255; ix=np.ix_(ys,xs)
        for t,q in ((c,p[0]),(s,p[1])): v=t[ix]; al=v[...,3:]/255; o=a+al*(1-a); t[ix]=np.dstack([(q[y0:,:,:3]*a+v[...,:3]*al*(1-a))/np.maximum(o,1e-3),o*255])
    for p,x,b in things: put(p,x,b)
    ground=np.clip((np.arange(H)-(H-rise[0]))/rise[1],0,1)[:,None]; low=np.array(haze)*bush
    c[...,:3]=c[...,:3]*(1-ground[...,None])+low*ground[...,None]; c[...,3]=np.maximum(c[...,3],np.clip((np.arange(H)-(H-rise[2]))/rise[3],0,1)[:,None]*255); s[...,3]=c[...,3]
    for q,e in ((c,''),(s,'_n')): Image.fromarray(np.clip(q+.5,0,255).astype(np.uint8)).save(to/f'{name}{e}.png')
    (to/f'{name}.json').write_text('{ "scale": 2 }\n')
