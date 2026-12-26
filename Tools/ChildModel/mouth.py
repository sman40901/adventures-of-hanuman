# Opens his mouth: mouth(t) for t from 0 to 1. The skin splits along his smile and the opening is painted on the stretched part.
def mouth(t):
    global o,sole,rest
    import bmesh; from scipy.spatial import cKDTree
    if t<=0: return
    me=o.data; L=np.empty(len(me.loops),int); me.loops.foreach_get('vertex_index',L); V0=np.array([v.co[:] for v in me.vertices]); N0=np.empty(len(L)*3,np.float32); me.corner_normals.foreach_get('vector',N0); N0=N0.reshape(-1,3)
    zm=lambda x:.184+4.6*np.minimum(np.abs(x),.05)**2; hu,hd,a=.004+.009*t,.044*t**.85,.043-.011*t
    prof=lambda x:np.sqrt(np.clip(1-(x/a)**2,0,1)); sm=lambda e0,e1,x:(lambda q:q*q*(3-2*q))(np.clip((x-e0)/(e1-e0),0,1))
    bm=bmesh.new(); bm.from_mesh(me); reg=lambda c:abs(c.x)<.062 and c.y<-.12 and .13<c.z<.222
    bmesh.ops.subdivide_edges(bm,edges=[e for e in bm.edges if reg(e.verts[0].co) and reg(e.verts[1].co)],cuts=3,use_grid_fill=True); bm.to_mesh(me); bm.free(); me.update()
    V=np.array([v.co[:] for v in me.vertices]); x,y,z=V.T; v=z-zm(x); fr=sm(-.07,-.14,y)*(z<.24)
    gp=np.sqrt(np.clip(1-(x/(a*.9))**2,0,1)); k=sm(.0,.034,np.abs(v)); wide=np.exp(-(x/.055)**2); low=v<0; near=np.abs(v)
    dz=np.where(low,-hd*(gp*(1-k)+wide*.86*k)*1.0, hu*gp*(1-sm(0,.022,near)))*fr*np.where(low,sm(.112,.140,z),1)
    pout=np.exp(-(near/.0045)**2)*sm(1.35,.8,np.abs(x)/a)*.0032*fr; back=np.where(low,.010*t*wide*sm(0,.03,near)*fr,0)
    # even the pull out over the skin, but not across the lips, so that it does not crease
    import scipy.sparse as sp
    ids=np.unique(np.round(V/3e-6).astype(np.int64),axis=0,return_inverse=True)[1].ravel(); E=np.array([e.vertices[:] for e in me.edges]); keep=~((v[E[:,0]]*v[E[:,1]]<=0)&(np.abs(x[E]).min(1)<a)); E=ids[E[keep]]; m_=ids.max()+1
    Q=sp.coo_matrix((np.ones(len(E)*2),(np.r_[E[:,0],E[:,1]],np.r_[E[:,1],E[:,0]])),shape=(m_,m_)).tocsr(); Q=sp.diags(1/np.maximum(1,np.asarray(Q.sum(1)).ravel()))@Q; first=np.unique(ids,return_index=True)[1]; hold=((near<.0025)&(np.abs(x)<a))[first]|(np.asarray(Q.sum(1)).ravel()<.5)
    D_z=dz[first].copy()
    for _ in range(90): D_z=np.where(hold,dz[first],Q@D_z)
    dz=D_z[ids]
    F=V.copy(); F[:,2]+=dz; F[:,1]+=back-pout; 
    zl,zu=(lambda X:zm(X)-hd*prof(X)),(lambda X:zm(X)+hu*prof(X))
    # normals: smooth ones around the mouth without the stretched faces, the old ones elsewhere
    me.vertices.foreach_set('co',F.ravel().astype(np.float32)); me.update(); near_=(np.abs(x)<.075)&(y<-.1)&(z>.12)&(z<.212)&(fr>.0); NN=np.zeros_like(F); st=np.zeros(len(me.polygons),bool)
    for p in me.polygons:
        q=list(p.vertices)
        if not near_[q].any(): continue
        s1=v[q]; 
        if s1.min()<0<s1.max() and np.abs(x[q]).min()<a: st[p.index]=True; continue
        for j in q: NN[j]+=np.array(p.normal[:])*p.area
    L=np.empty(len(me.loops),int); me.loops.foreach_get('vertex_index',L); _,i=cKDTree(V0[np.unique(np.r_[0:len(V0)])]).query(V); 
    old=np.zeros((len(V0),3)); L0=np.empty(0,int)
    np.add.at(old,LOOPS0,N0); d,i=cKDTree(V0).query(V,3); w_=1/(d+1e-5); old=(old[i]*w_[...,None]).sum(1); old/=np.linalg.norm(old,axis=1,keepdims=True)+1e-9
    K=np.zeros((m_,3)); np.add.at(K,ids,NN); K/=np.linalg.norm(K,axis=1,keepdims=True)+1e-12
    for _ in range(14): K2=Q@K; K=np.where((np.linalg.norm(K2,axis=1)>.2)[:,None],.5*K+.5*K2,K); K/=np.linalg.norm(K,axis=1,keepdims=True)+1e-12
    NN=K[ids]*near_[:,None]
    ln=np.linalg.norm(NN,axis=1,keepdims=True); mix=((near_&(ln[:,0]>1e-12))*1.*sm(.074,.058,np.abs(x))*sm(.211,.200,z)*sm(-.1,-.115,y)*sm(.12,.13,z))[:,None]; N=old*(1-mix)+NN/np.maximum(ln,1e-12)*mix; N/=np.linalg.norm(N,axis=1,keepdims=True)+1e-9
    me.normals_split_custom_set(N[L].tolist())
    uvm=me.attributes.new('mouthuv','FLOAT2','POINT') if 'mouthuv' not in me.attributes else me.attributes['mouthuv']; X0,X1,Z0,Z1=-.06,.06,.095,.215
    uvm.data.foreach_set('vector',np.c_[(F[:,0]-X0)/(X1-X0),(F[:,2]-Z0)/(Z1-Z0)+np.where(y>-.08,np.where(z>.215,5,-5),0)].ravel().astype(np.float32))
    n_=1024; X,Z=np.meshgrid(X0+(np.arange(n_)+.5)/n_*(X1-X0),Z0+(np.arange(n_)+.5)/n_*(Z1-Z0)); up,lo_=zu(X),zl(X); s_=lambda q,w=.0005:np.clip(.5+q/w,0,1)
    ins=np.minimum(np.minimum(up-Z,Z-lo_),(a-np.abs(X))*2); inside=s_(ins); h_=np.maximum(up-lo_,1e-4); dep=np.clip((Z-lo_)/h_,0,1)
    lin=lambda s:np.array([(int(s[i:i+2],16)/255)**2.2 for i in(0,2,4)]); col=np.ones((n_,n_,1))*lin('3a0c10')*(1-.6*sm(.2,.75,dep)[...,None])
    ty,tr=zm(0)-hd*.86,(a*.72,hd*.42); q=np.hypot(X/tr[0],(Z-ty)/max(tr[1],1e-4)); tg=s_((1-q)*tr[1],.0016)*(t>.2); tc=lin('b8434a')*(.75+.35*(1-np.clip(np.abs(X)/.0035,0,1)*0)[...,None])*(1-.35*np.exp(-(X/.0016)**2))[...,None]; col=col*(1-tg[...,None])+tc*tg[...,None]
    th=np.minimum(.0082,h_*.3)*np.clip(1-(X/a)**4,0,1); gap=np.abs((X/.0088+.5)%1-.5)*.0088; tb=s_(Z-(up-th)-.0012*np.clip(1-gap/.0014,0,1)**2,.0005); col=col*(1-tb[...,None])+lin('f3ead8')*(1-.35*np.exp(-(gap/.00045)**2))[...,None]*tb[...,None]
    col*=(.55+.45*sm(0,.004,ins))[...,None]
    lip=np.exp(-(np.clip(-ins,0,1)/.0028)**2)*sm(1.3,1.0,np.abs(X)/a)*.55; al=np.maximum(inside,lip*(1-inside)); C=col*inside[...,None]+lin('9c4a40')*(1-inside)[...,None]
    im=bpy.data.images.new('mouth',n_,n_,alpha=True,float_buffer=True); im.colorspace_settings.name='Non-Color'; im.pixels.foreach_set(np.dstack([C,al]).ravel().astype(np.float32)); im.update()
    # direction inside: a hollow, with the tongue and the teeth standing out of it
    nx=-X/a*.55; nz=-(dep-.5)*1.1; nx=nx*(1-tg)+X/tr[0]*.7*tg; nz=nz*(1-tg)+(Z-ty)/max(tr[1],1e-4)*.75*tg; nx=nx*(1-tb)+X/a*.6*tb; nz=nz*(1-tb)-.05*tb; ny=-np.sqrt(np.clip(1-nx**2-nz**2,.05,1)); head=ao.pose.bones['head']; Rm=np.array(((ao.matrix_world@head.matrix)@ao.data.bones['head'].matrix_local.inverted()).to_3x3())
    nv=np.dstack([nx,ny,nz]); nv/=np.linalg.norm(nv,axis=2,keepdims=True); nv=nv@Rm.T; i2=bpy.data.images.new('mouthn',n_,n_,alpha=True,float_buffer=True); i2.colorspace_settings.name='Non-Color'; i2.pixels.foreach_set(np.dstack([nv,inside]).ravel().astype(np.float32)); i2.update()
    wet=np.maximum(tb*.55,tg*.5); i3=bpy.data.images.new('mouthm',n_,n_,alpha=True,float_buffer=True); i3.colorspace_settings.name='Non-Color'; i3.pixels.foreach_set(np.dstack([wet]*3+[inside]).ravel().astype(np.float32)); i3.update()
    # the fine relief picture does not survive the pull, so the skin there uses its own smooth shape
    fl=me.attributes.new('plain','FLOAT','POINT'); fl.data.foreach_set('value',np.clip(mix[:,0],0,1).astype(np.float32)); fa=nt.nodes.new('ShaderNodeAttribute'); fa.attribute_name='plain'; ge=nt.nodes.new('ShaderNodeNewGeometry'); mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='VECTOR'
    k_=[i for i in mx.inputs if i.enabled]; nt.links.new(fa.outputs['Fac'],k_[0]); nt.links.new(P['nor'],k_[1]); nt.links.new(ge.outputs['Normal'],k_[2]); P['nor']=[i for i in mx.outputs if i.enabled][0]
    at_=nt.nodes.new('ShaderNodeAttribute'); at_.attribute_name='mouthuv'
    for key,img in (('paint',im),('nor',i2),('met',i3)):
        g=nt.nodes.new('ShaderNodeTexImage'); g.image=img; g.extension='CLIP'; nt.links.new(at_.outputs['Vector'],g.inputs[0]); mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA' if key=='paint' else 'VECTOR'; mx.clamp_factor=False
        k_=[i for i in mx.inputs if i.enabled]; ou_=[i for i in mx.outputs if i.enabled][0]; nt.links.new(g.outputs['Alpha'],k_[0]); nt.links.new(P[key],k_[1]); nt.links.new(g.outputs['Color'],k_[2]); P[key]=ou_
    rest=np.array([v.co[:] for v in me.vertices])
LOOPS0=np.empty(len(o.data.loops),int); o.data.loops.foreach_get('vertex_index',LOOPS0)
