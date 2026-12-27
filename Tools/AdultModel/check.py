"""check.py: loads the finished GLB again and compares every picture with the pose it came from"""
from poses import *; from animate_times import *
want={n:place(n).copy()*0+verts() for n in ALL}
bpy.ops.wm.read_factory_settings(use_empty=True); s=bpy.context.scene; s.render.fps=30; bpy.ops.import_scene.gltf(filepath=os.path.join(TOP,'adult_hanuman_v5_moves.glb'))
rg=[q for q in bpy.data.objects if q.type=='ARMATURE'][0]; me=[q for q in bpy.data.objects if q.type=='MESH' and q.parent==rg or q.type=='MESH' and any(m.type=='ARMATURE' for m in q.modifiers)][0]
print('animations',[(a.name,[round(v) for v in a.frame_range]) for a in bpy.data.actions]); print('triangles',sum(len(p.vertices)-2 for p in me.data.polygons),'bones',len(rg.data.bones),'pictures',[i.size[:] for i in bpy.data.images])
from scipy.spatial import cKDTree
for t in rg.animation_data.nla_tracks: t.mute=True
bad=[]; worst=0; lo={}
for a in bpy.data.actions:
    rg.animation_data.action=a; rg.animation_data.action_slot=a.slots[0]; c=a.name.split('_')[0]; f0=a.frame_range[0]
    for i in range(CLIPS[c]):
        s.frame_set(round(f0+i*STEP.get(c,10))); bpy.context.view_layer.update(); e=me.evaluated_get(bpy.context.evaluated_depsgraph_get()); V=np.empty(len(e.data.vertices)*3,'f4'); e.data.vertices.foreach_get('co',V); V=V.reshape(-1,3); M=np.array(e.matrix_world); V=V@M[:3,:3].T+M[:3,3]
        d=cKDTree(V).query(want[f'{c}_{i}'][::7])[0].max(); worst=max(worst,d); lo[f'{c}_{i}']=round(float(V[:,2].min()),3)
        if d>.004: bad.append((c,i,round(float(d),4)))
print('largest difference',worst,'bad',bad); print('lowest point',lo)
