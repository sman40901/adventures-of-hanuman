"""python pack.py drawings outfolder: trims the drawings of the adult Hanuman and writes his sheet. Clips as in the sheet of the child."""
import json,sys; from pathlib import Path; import numpy as np; from PIL import Image
G,OUT=Path(sys.argv[1]),Path(sys.argv[2]); NAME,WIDTH='hanuman_adult',4096
CLIPS=dict(idle=(4,True,4),run=(14,True,10),jump=(1,True,1),fall=(1,True,1),throw=(12,False,4),climb=(7,True,4),hurt=(1,True,1),fly=(9,True,4),spin=(19,True,8))
x=y=row=0; place=[]
for n in [f'{c}_{i}' for c,(_,_,k) in CLIPS.items() for i in range(k)]+['kneel']:
    z=np.load(G/f'{NAME}_{n}.npz'); c,s,(ox,oy)=z['c'],z['s'],z['at']; ys,xs=np.where(c[...,3]>0); x0,y0,x1,y1=(int(q) for q in (xs.min()&~3,ys.min()&~3,(xs.max()+4)&~3,(ys.max()+4)&~3)); w,h=min(x1,c.shape[1])-x0,min(y1,c.shape[0])-y0
    if x+w>WIDTH: x,y,row=0,y+row+4,0
    place.append((c[y0:y1,x0:x1],s[y0:y1,x0:x1],dict(name=n,x=x,y=y,w=w,h=h,ox=int(ox)-x0,oy=int(oy)-y0))); x,row=x+w+4,max(row,h)
H=y+row
for k,suffix in ((0,''),(1,'_n')):
    im=np.zeros((H,WIDTH,4),np.uint8)
    for q in place: f=q[2]; im[f['y']:f['y']+f['h'],f['x']:f['x']+f['w']]=q[k]
    Image.fromarray(im).save(OUT/f'{NAME}{suffix}.png',optimize=True)
rows=lambda a:',\n'.join('  '+json.dumps(q) for q in a); clips=[dict(name=c,fps=f,loop=l,frames=[f'{c}_{i}' for i in range(k)]) for c,(f,l,k) in CLIPS.items()]
(OUT/f'{NAME}.json').write_text(f'{{\n "name": "{NAME}",\n "lit": true,\n "scale": 4,\n "width": {WIDTH},\n "height": {H},\n "frames": [\n{rows(q[2] for q in place)}\n ],\n "clips": [\n{rows(clips)}\n ]\n}}\n',newline='\n'); print(NAME,WIDTH,H,len(place))
