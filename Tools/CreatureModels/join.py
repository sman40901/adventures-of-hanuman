"""python join.py drawings team frame part:frame [part:frame...]: lays the parts of a team over each other by their depth, for example
    python join.py drawings indrajit ride_0 indrajit_chariot:ride_0 indrajit_tiger:ride_0 indrajit_tiger_far:ride_0 indrajit_prince:ride_0"""
import sys; from pathlib import Path; import numpy as np
G=Path(sys.argv[1]); team,frame=sys.argv[2:4]; Z=[np.load(G/f'{q.split(":")[0]}_{q.split(":")[1]}.npz') for q in sys.argv[4:]]
c=np.stack([z['c'] for z in Z]).astype(float); s=np.stack([z['s'] for z in Z]).astype(float); a=c[...,3]/255; d=np.where(a>0,np.stack([z['d'] for z in Z]),1e9); order=np.argsort(-d,0)
C=np.zeros(c.shape[1:3]+(3,)); N=np.zeros_like(C); A=np.zeros(c.shape[1:3])
for k in range(len(Z)):      # from the back to the front
    o=order[k][None,...]; p=np.take_along_axis(a,o,0)[0][...,None]; C=C*(1-p)+np.take_along_axis(c[...,:3],o[...,None],0)[0]*p; N=N*(1-p)+np.take_along_axis(s[...,:3],o[...,None],0)[0]*p; A=A+(1-A)*p[...,0]
u=np.maximum(A,1e-3)[...,None]; q=lambda v:(np.clip(v,0,255)+.5).astype(np.uint8)
np.savez(G/f'{team}_{frame}.npz',c=q(np.dstack([C/u,A*255])),s=q(np.dstack([N/u,(A>0)*255.])),at=Z[0]['at'])
