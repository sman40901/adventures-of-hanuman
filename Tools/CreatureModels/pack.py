"""python pack.py drawings outfolder [creature...]: trims the drawings and lays them out in the sheets of the look."""
import json,sys; from pathlib import Path; import numpy as np; from PIL import Image
FIGHTER=dict(walk=(9,True,8),attack=(10,False,4))
CLIPS=dict(ravana=dict(idle=(4,True,4),attack=(8,False,4)),lanka_spirit=dict(walk=(8,True,8),attack=(8,False,4)),indrajit=dict(ride=(9,True,4)),sage=dict(walk=(7,True,8)),vanara=dict(walk=(10,True,8)),surasa=dict(jaw=(6,False,4)),simhika=dict(jaw=(6,False,4)),**{q:{} for q in 'rama lakshmana sita jambavan brahma surya mainaka herb_mountain lanka_house'.split()},rakshasa_guard=FIGHTER,kinkara=dict(walk=(8,True,8),attack=(8,False,4)),rakshasa_archer=dict(walk=(9,True,8),attack=(7,False,4)),boar=dict(walk=(8,True,8),charge=(20,True,8)),vulture=dict(fly=(12,True,8)),rahu=dict(jaw=(6,False,4)),indra={},anjana=dict(walk=(9,True,8)),leopard=dict(walk=(10,True,8),run=(18,True,8)),cobra=dict(walk=(7,True,8),strike=(16,False,4)))
SINGLE=dict(ravana=['hurt'],indrajit=['shoot','fallen'],sita=['sit'],mainaka=['mainaka'],herb_mountain=['herb_mountain'],lanka_house=['lanka_house'],**{q:['stand'] for q in 'sage vanara rama lakshmana jambavan brahma surya'.split()},rahu=['hurt'],indra=['indra'])
SEA=dict(surasa=0,simhika=930)
def box(c): ys,xs=np.where(c[...,3]>0); return int(xs.min()),int(ys.min()),int(xs.max())+1,int(ys.max())+1
def anchors(who,F):
    """Where the point that the game places sits in each drawing."""
    if who=='rahu': x0,y0,x1,y1=box(F['jaw_3'][0]); return {n:(x0+.50*(x1-x0),y0+.525*(y1-y0)) for n in F}      # puts his open mouth where the game lets the shadows out
    if who=='indra': x0,y0,x1,y1=box(F['indra'][0]); top=np.where(F['indra'][0][y0:y0+20,:,3]>0)[1].mean(); return dict(indra=(top+29*4,y1-62*4))      # the lightning starts 29 left of it
    if who=='simhika': return {n:(510,432) for n in F}      # her open mouth is 40 left of it and 6 below, where the game wants it
    if who=='surasa': x0,y0,x1,y1=box(F['jaw_3'][0]); return {n:((x0+x1)/2,(y0+y1)/2) for n in F}      # the middle of the picture, the same point for all four
    return {n:F[n][2] for n in F}
def pack(who,G,OUT,width=2048,gap=4):
    names=[f'{c}_{i}' for c,(_,_,k) in CLIPS[who].items() for i in range(k)]+SINGLE.get(who,[]); F={}
    for n in names: z=np.load(G/f'{who}_{n}.npz'); F[n]=(z['c'],z['s'],z['at'])
    if who in SEA:      # the sea hides the rest: fade out downwards
        end=SEA[who] or box(F['jaw_3'][0])[3]
        for c,_,_ in F.values(): c[...,3]=(c[...,3]*np.clip((end-np.arange(len(c)))/130,0,1)[:,None]).astype(np.uint8)
    A=anchors(who,F); x=y=row=0; place=[]
    for n,(c,s,_) in F.items():
        x0,y0,x1,y1=box(c); x0,y0=x0&~3,y0&~3; w,h=min((x1-x0+3)&~3,c.shape[1]-x0),min((y1-y0+3)&~3,c.shape[0]-y0)
        if x+w>width: x,y,row=0,y+row+gap,0
        place.append((c[y0:y0+h,x0:x0+w],s[y0:y0+h,x0:x0+w],dict(name=n,x=x,y=y,w=w,h=h,ox=round(float(A[n][0]))-x0,oy=round(float(A[n][1]))-y0))); x,row=x+w+gap,max(row,h)
    H=y+row; width=min(width,max(q[2]['x']+q[2]['w'] for q in place)+3&~3)
    for k,suffix in ((0,''),(1,'_n')):
        im=np.zeros((H,width,4),np.uint8)
        for q in place: f=q[2]; im[f['y']:f['y']+f['h'],f['x']:f['x']+f['w']]=q[k]
        Image.fromarray(im).save(OUT/f'{who}{suffix}.png',optimize=True)
    rows=lambda a:',\n'.join('  '+json.dumps(q) for q in a); clips=[dict(name=c,fps=f,loop=l,frames=[f'{c}_{i}' for i in range(k)]) for c,(f,l,k) in CLIPS[who].items()]
    (OUT/f'{who}.json').write_text(f'{{\n "name": "{who}",\n "lit": true,\n "scale": 4,\n "width": {width},\n "height": {H},\n "frames": [\n{rows(q[2] for q in place)}\n ],\n "clips": [\n{rows(clips)}\n ]\n}}\n',newline='\n'); print(who,width,H,len(place))
if __name__=='__main__':
    OUT=Path(sys.argv[2]); OUT.mkdir(parents=True,exist_ok=True)
    for who in sys.argv[3:] or CLIPS: pack(who,Path(sys.argv[1]),OUT)
