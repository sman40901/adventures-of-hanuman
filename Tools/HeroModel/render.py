"""Turns a pose into pictures: colour, surface direction and shine, at the size the game needs."""
import tempfile

import bpy
import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt, gaussian_filter

SHINE = {"skin": .1, "matte": .1, "eye": .6, "glow": .6, "hair": .3, "cloth": .12, "gold": 1., "stone": .12}
LOOK = {"skin": (.5, 0, .22), "matte": (.7, 0, 0), "eye": (.12, 0, 0), "hair": (.55, 0, 0), "cloth": (.62, 0, 0), "gold": (.27, 1, 0), "stone": (.8, 0, 0)}


def flat(nt, shine):
    """Adds a second look to a material: which way the surface faces (red, green) and how much it shines (blue)."""
    g, d, c, e = (nt.nodes.new("ShaderNode" + n) for n in ("NewGeometry", "SeparateXYZ", "CombineXYZ", "Emission"))
    e.name = "flat"
    nt.links.new(g.outputs["Normal"], d.inputs[0])
    for a, b, k in (("X", "X", .494), ("Z", "Y", -.494)):
        m = nt.nodes.new("ShaderNodeMath")
        m.operation, m.inputs[1].default_value, m.inputs[2].default_value = "MULTIPLY_ADD", k, .502
        nt.links.new(d.outputs[a], m.inputs[0])
        nt.links.new(m.outputs[0], c.inputs[b])
    c.inputs["Z"].default_value = shine * .88
    nt.links.new(c.outputs[0], e.inputs["Color"])
    # For the comic style: plain paint, part number with depth, and white clay that only shows the shadows.
    a = nt.nodes.new("ShaderNodeVertexColor")
    a.layer_name = "col"
    p = nt.nodes.new("ShaderNodeEmission")
    p.name = "paint"
    nt.links.new(a.outputs["Color"], p.inputs["Color"])
    d2, c2, q = nt.nodes.new("ShaderNodeSeparateXYZ"), nt.nodes.new("ShaderNodeCombineXYZ"), nt.nodes.new("ShaderNodeEmission")
    q.name = "code"
    nt.links.new(g.outputs["Position"], d2.inputs[0])
    nt.links.new(a.outputs["Alpha"], c2.inputs["X"])
    nt.links.new(d2.outputs["Y"], c2.inputs["Y"])
    nt.links.new(c2.outputs[0], q.inputs["Color"])
    nt.nodes.new("ShaderNodeBsdfDiffuse").name = "clay"


def show(flat_look):
    """False is the finished look; True is flat; a name picks one of the extra looks."""
    for m in bpy.data.materials:
        n = m.node_tree.nodes
        src = n["flat" if flat_look is True else flat_look] if flat_look else next(q for q in n if q.type == "BSDF_PRINCIPLED")
        m.node_tree.links.new(src.outputs[0], next(q for q in n if q.type == "OUTPUT_MATERIAL").inputs["Surface"])
    bpy.context.scene.view_settings.view_transform = "Raw" if flat_look else "Standard"


def setup(samples=24):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.samples, s.cycles.use_denoising, s.cycles.max_bounces = samples, True, 4
    s.cycles.filter_width = 1.1
    s.render.film_transparent = True
    s.view_settings.view_transform = "Standard"
    s.render.image_settings.file_format = "PNG"
    s.render.image_settings.color_mode = "RGBA"
    for k, (rough, metal, sss) in LOOK.items():
        m = bpy.data.materials.new(k)
        m.use_nodes = True
        nt = m.node_tree
        b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
        flat(nt, SHINE[k])
        a = nt.nodes.new("ShaderNodeVertexColor")
        a.layer_name = "col"
        nt.links.new(a.outputs["Color"], b.inputs["Base Color"])
        b.inputs["Roughness"].default_value, b.inputs["Metallic"].default_value = rough, metal
        if sss:
            b.inputs["Subsurface Weight"].default_value, b.inputs["Subsurface Scale"].default_value = sss, 1.6
            b.inputs["Subsurface Radius"].default_value = (1, .35, .2)
    m = bpy.data.materials.new("glow")
    m.use_nodes = True
    flat(m.node_tree, SHINE["glow"])
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Emission Color"].default_value, b.inputs["Emission Strength"].default_value = (1, 1, 1, 1), 1
    w = bpy.data.worlds.new("w")
    s.world = w
    w.use_nodes = True
    nt = w.node_tree  # a soft sky: brighter above, so gold has something to mirror
    bg = next(n for n in nt.nodes if n.type == "BACKGROUND")
    tc, sep, rp = nt.nodes.new("ShaderNodeTexCoord"), nt.nodes.new("ShaderNodeSeparateXYZ"), nt.nodes.new("ShaderNodeValToRGB")
    nt.links.new(tc.outputs["Generated"], sep.inputs[0])
    nt.links.new(sep.outputs["Z"], rp.inputs[0])
    nt.links.new(rp.outputs[0], bg.inputs["Color"])
    e = rp.color_ramp.elements
    e[0].position, e[0].color = 0., (.16, .1, .1, 1)
    e[1].position, e[1].color = .85, (1, .97, .92, 1)
    bg.inputs["Strength"].default_value = .55
    for name, d, power, col, size in (("key", (-.55, -1, .85), 2.5, (1, .93, .82), .25), ("fill", (1, -.8, .1), .5, (1, .8, .65), .8), ("rim", (.9, 1, .7), 2.2, (.7, .85, 1), .3)):
        l = bpy.data.lights.new(name, "SUN")
        l.energy, l.color, l.angle = power, col, size
        o = bpy.data.objects.new(name, l)
        from mathutils import Vector
        o.rotation_euler = Vector(d).to_track_quat("Z", "Y").to_euler()
        s.collection.objects.link(o)
    c = bpy.data.cameras.new("cam")
    c.type, c.clip_end = "ORTHO", 2000
    o = bpy.data.objects.new("cam", c)
    o.location, o.rotation_euler = (0, -500, 0), (np.pi / 2, 0, 0)
    s.collection.objects.link(o)
    s.camera = o


def load(parts):
    for o in [o for o in bpy.data.objects if o.type == "MESH"]:
        me = o.data
        bpy.data.objects.remove(o)
        bpy.data.meshes.remove(me)
    number = {id(p): i + 1 for i, p in enumerate(parts)}
    for k in {p[3] for p in parts}:
        q = [p for p in parts if p[3] == k]
        off = np.cumsum([0] + [len(p[0]) for p in q])
        v, f, c = np.vstack([p[0] for p in q]), np.vstack([p[1] + o for p, o in zip(q, off)]), np.vstack([p[2] for p in q])
        ids = np.repeat([number[id(p)] for p in q], [len(p[0]) for p in q])
        me = bpy.data.meshes.new(k)
        me.vertices.add(len(v))
        me.vertices.foreach_set("co", v.astype(np.float32).ravel())
        me.loops.add(f.size)
        me.loops.foreach_set("vertex_index", f.astype(np.int32).ravel())
        me.polygons.add(len(f))
        me.polygons.foreach_set("loop_start", np.arange(0, f.size, 3, dtype=np.int32))
        me.update(calc_edges=True)
        me.shade_smooth()
        a = me.color_attributes.new("col", "FLOAT_COLOR", "POINT")
        a.data.foreach_set("color", np.hstack([c, ids[:, None]]).astype(np.float32).ravel())
        me.materials.append(bpy.data.materials[k])
        o = bpy.data.objects.new(k, me)
        bpy.context.scene.collection.objects.link(o)


def picture(w, h, ox, oy, scale):
    """The loaded child as a w x h sprite with his feet at ox, oy; scale is pixels per unit.

    Gives colour and surface pictures with hard edges and a dark outline, like the rest of the game's art.
    """
    s, c = bpy.context.scene, bpy.context.scene.camera
    out, n = [], s.cycles.samples
    for look, k in ((False, n), (True, 12)):
        show(look)
        s.cycles.samples, s.cycles.use_denoising = k, not look
        with tempfile.TemporaryDirectory() as t:
            shot(((w / 2 - ox) / scale, (oy - h / 2) / scale), scale, w, h, t + "/p.png")
            out.append(np.array(Image.open(t + "/p.png").convert("RGBA")))
    s.cycles.samples = n
    col, nor = out
    on = col[..., 3] > 110
    p = np.pad(on, 1)
    near = np.zeros_like(on)
    for a in (-1, 0, 1):
        for b in (-1, 0, 1):
            near |= p[1 + a:1 + a + h, 1 + b:1 + b + w]
    line = near & ~on
    for im, c0 in ((col, (12, 5, 14, 255)), (nor, (128, 128, 0, 255))):
        im[..., 3] = 255
        im[~near] = 0
        im[line] = c0
    return col, nor


def shot(centre, scale, w, h, path):
    """Colour picture of w x h pixels; scale is pixels per unit and centre the unit position (x, z) in the middle."""
    s, c = bpy.context.scene, bpy.context.scene.camera
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = w, h, 100
    c.data.ortho_scale = max(w, h) / scale
    c.location = (centre[0], -500, centre[1])
    s.render.filepath = path
    bpy.ops.render.render(write_still=True)


def raw(look, samples, w, h, centre, scale):
    """One look as plain numbers, h x w x 4, top row first."""
    s = bpy.context.scene
    show(look)
    s.cycles.samples, s.cycles.use_denoising, s.cycles.filter_width = samples, False, .01
    s.render.image_settings.file_format, s.render.image_settings.color_depth = "OPEN_EXR", "32"
    with tempfile.TemporaryDirectory() as t:
        shot(centre, scale, w, h, t + "/p.exr")
        im = bpy.data.images.load(t + "/p.exr")
        a = np.empty(w * h * 4, np.float32)
        im.pixels.foreach_get(a)
        bpy.data.images.remove(im)
    return a.reshape(h, w, 4)[::-1]


def grow(m, r):
    """Widens a mask by r pixels."""
    return distance_transform_edt(~m) <= r if m.any() else m


# Shadow and light tints for each material, multiplied with its paint.
TONES = {"skin": ((.80, .50, .42), (1.12, 1.1, 1.02)), "hair": ((.45, .32, .42), (2.6, 2., 2.2)), "cloth": ((.56, .34, .48), (1.25, 1.35, 1.1)), "gold": ((.70, .40, .22), (1.35, 1.6, 2.6)), "stone": ((.5, .45, .6), (1.3, 1.3, 1.3))}


def comic(parts, w, h, ox, oy, scale, line=1.5, inner=.9, over=4):
    """Like picture, but drawn as a comic: flat paint, one hard shadow, a small light, and ink lines."""
    s = bpy.context.scene
    W, H, S = w * over, h * over, scale * over
    centre = ((w / 2 - ox) / scale, (oy - h / 2) / scale)
    code, col, nor = (raw(k, 1, W, H, centre, S) for k in ("code", "paint", True))
    sky, extra = s.world, [o for o in bpy.data.objects if o.type == "LIGHT" and o.name != "key"]
    s.world = None
    for o in extra:
        o.hide_render = True
    key = bpy.data.lights["key"]
    angle, key.angle, bounces, s.cycles.max_bounces = key.angle, 0, s.cycles.max_bounces, 0
    lit = raw("clay", 1, W, H, centre, S)[..., 0]
    s.world, key.angle, s.cycles.max_bounces = sky, angle, bounces
    for o in extra:
        o.hide_render = False
    on = code[..., 3] > .5
    num, depth = np.rint(code[..., 0]).astype(int) * on, np.where(on, code[..., 1], 1e4)
    names = [""] + [p[3] for p in parts]
    kinds = sorted(set(names))
    kind = np.array([kinds.index(k) for k in names])[num]
    nx, ny = nor[..., 0] / .494 - 1.016, 1.016 - nor[..., 1] / .494
    ny = -ny
    lit = gaussian_filter(lit, max(1.2, over * .45))
    paint = col[..., :3].copy()
    shade = lit < .30
    shine = (nx * -.5 + ny * .62 + np.sqrt(np.clip(1 - nx * nx - ny * ny, 0, 1)) * .6)
    for k, (dark, light) in TONES.items():
        if k in kinds:
            m = kind == kinds.index(k)
            paint[m & shade] *= dark
            paint[m & ~shade & (shine > {"skin": .985, "hair": .93, "cloth": .97, "gold": .9, "stone": .95}[k])] *= light
    # ink where depth jumps or one material meets another
    ink = np.zeros_like(on)
    for ax in (0, 1):
        for step in (1,):
            a, b = [slice(None)] * 2, [slice(None)] * 2
            a[ax], b[ax] = slice(None, -step), slice(step, None)
            a, b = tuple(a), tuple(b)
            both = on[a] & on[b]
            jump = np.abs(depth[a] - depth[b])
            hairy = (kind[a] == kind[b]) & (kind[a] == (kinds.index("hair") if "hair" in kinds else -1))
            face = np.isin(kind[a], [kinds.index(k) for k in ("matte", "eye", "glow") if k in kinds]) | np.isin(kind[b], [kinds.index(k) for k in ("matte", "eye", "glow") if k in kinds])
            e = both & ~face & ((kind[a] != kind[b]) | (jump > np.where(hairy, 1.1, 1.3)))
            ink[a] |= e
    rim = grow(on, line * over) & ~on
    inside = grow(ink, inner * over / 2) & on
    paint[inside] = paint[inside] * .18 + np.array([.012, .002, .008])
    out = np.zeros((H, W, 4), np.float32)
    out[on, :3], out[rim, :3] = np.clip(paint[on], 0, 1), (.012, .003, .010)
    out[on | rim, 3] = 1
    small = out.reshape(h, over, w, over, 4).mean((1, 3))
    cover = small[..., 3] > .45
    rgb = np.clip(small[..., :3] / np.maximum(small[..., 3:], 1e-3), 0, 1)
    rgb = np.where(rgb < .0031308, rgb * 12.92, 1.055 * rgb ** (1 / 2.4) - .055)
    c = np.zeros((h, w, 4), np.uint8)
    c[cover, :3], c[cover, 3] = np.rint(rgb[cover] * 255), 255
    # The game still lights him, but gently, so the flat paint stays flat.
    q = np.zeros((h, w, 4), np.uint8)
    q[cover] = (128, 128, 0, 255)
    for i, v in ((0, nx), (1, -ny)):
        v = np.where(on, v, 0).reshape(h, over, w, over).mean((1, 3))
        q[..., i] = np.where(cover, 128 + np.clip(v, -1, 1) * 45, 0)
    return c, q
