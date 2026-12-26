using System.Collections.Generic;
using Hanuman.Core;
using UnityEngine;

namespace Hanuman.Game
{
    /// <summary>
    /// Turns a Frame into pixels. Pictures are packed into one mesh per run of equal sheets, drawn into a texture of 640 x 360 times the look's fineness, and that texture is shown on the screen.
    /// All graphics code lives here and in the four Hanuman shaders. To swap it, write another IFrameView.
    /// </summary>
    public sealed class FrameRenderer : MonoBehaviour, IFrameView
    {
        const int WorldLayer = 1, ScreenLayer = 5; // Unity's built-in "TransparentFX" and "UI" layers, so the project needs no layer setup.
        [Tooltip("Scale by whole numbers only, so every pixel has the same size. Leaves a border on odd screen sizes.")] public bool wholePixels = true;

        sealed class Run { public GameObject Go; public Mesh Mesh; public MeshRenderer Renderer; }
        readonly List<Run> runs = new List<Run>(); readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        readonly List<Vector3> verts = new List<Vector3>(); readonly List<Vector2> uvs = new List<Vector2>(), modes = new List<Vector2>(); readonly List<Color> colours = new List<Color>(); readonly List<int> tris = new List<int>();
        readonly Vector4[] lamps = new Vector4[Frame.MaxLights], lampColours = new Vector4[Frame.MaxLights];
        ContentLoader content; Texture2D flatNormal; RenderTexture picture, glowA, glowB; Material glow, present; Camera world, screenCamera; Transform screen; LookData look;

        public void Setup(ContentLoader c)
        {
            content = c; foreach (var m in materials.Values) Destroy(m); materials.Clear(); look = c.Db.Look; if (screen == null) Build(); Fineness();
        }
        void Build()
        {
            flatNormal = new Texture2D(1, 1, TextureFormat.RGBA32, false, true); flatNormal.SetPixel(0, 0, new Color32(128, 128, 30, 255)); flatNormal.Apply();
            glowA = Target(160, 90, FilterMode.Bilinear); glowB = Target(160, 90, FilterMode.Bilinear);
            glow = New("HanumanGlow"); present = New("HanumanPresent"); present.SetTexture("_GlowTex", glowB);

            world = MakeCamera("World camera", WorldLayer, -10, Frame.Height / 2f); world.transform.localPosition = new Vector3(Frame.Width / 2f, -Frame.Height / 2f, -10);
            screenCamera = MakeCamera("Screen camera", ScreenLayer, 0, .5f); screenCamera.transform.localPosition = new Vector3(0, 0, -10); screenCamera.tag = "MainCamera";
            var go = new GameObject("Screen") { layer = ScreenLayer }; go.transform.SetParent(transform, false); screen = go.transform; var q = new Mesh { name = "Screen" };
            q.SetVertices(new List<Vector3> { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }); q.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }); q.SetTriangles(new List<int> { 0, 2, 1, 0, 3, 2 }, 0);
            go.AddComponent<MeshFilter>().sharedMesh = q; go.AddComponent<MeshRenderer>().sharedMaterial = present;
        }
        // The picture is as fine as the look asks. Smooth reading keeps pixels even when the window is no whole multiple of it.
        void Fineness()
        {
            int k = Mathf.Clamp(look.pixels, 1, 4), w = Frame.Width * k, h = Frame.Height * k; if (picture == null || picture.width != w) { if (picture != null) { world.targetTexture = null; picture.Release(); Destroy(picture); } picture = Target(w, h, FilterMode.Bilinear); world.targetTexture = picture; present.mainTexture = picture; }
            Shader.SetGlobalFloat("_HRim", look.rim);
        }
        static Material New(string shader) { var s = Resources.Load<Shader>("Shaders/" + shader); if (s == null) throw new ContentException("Missing shader " + shader); return new Material(s) { hideFlags = HideFlags.DontSave }; }
        static RenderTexture Target(int w, int h, FilterMode f) => new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { filterMode = f, wrapMode = TextureWrapMode.Clamp, useMipMap = false, antiAliasing = 1 };
        Camera MakeCamera(string label, int layer, int depth, float size)
        {
            var go = new GameObject(label); go.transform.SetParent(transform, false); var c = go.AddComponent<Camera>(); c.orthographic = true; c.orthographicSize = size; c.cullingMask = 1 << layer; c.depth = depth;
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.nearClipPlane = .1f; c.farClipPlane = 20; c.allowMSAA = false; c.allowHDR = false; return c;
        }
        void OnDestroy() { foreach (var t in new[] { picture, glowA, glowB }) if (t != null) t.Release(); }

        Material MaterialFor(SpriteCmd s)
        {
            string key = s.Paint == Paint.Sky ? "sky:" + s.Sheet.name : s.Sheet.name; if (materials.TryGetValue(key, out var m)) return m;
            m = New(s.Paint == Paint.Sky ? "HanumanSky" : "HanumanLit"); var tex = content.Picture(s.Sheet.name); if (tex == null) throw new ContentException($"Sheet {s.Sheet.name} has no picture file");
            m.mainTexture = tex; if (s.Paint != Paint.Sky) { var n = content.Normal(s.Sheet.name); m.SetTexture("_NormalTex", n != null ? n : flatNormal); } return materials[key] = m;
        }

        public void Show(Frame f)
        {
            // Glow is made from the picture of the frame before. One frame late is invisible and keeps this free of pipeline hooks.
            glow.SetVector("_HBlur", new Vector4(1 / 160f, 0, .58f, 1.7f)); Graphics.Blit(picture, glowA, glow); glow.SetVector("_HBlur", new Vector4(0, 1 / 90f, 0, 1)); Graphics.Blit(glowA, glowB, glow);
            for (int i = 0; i < f.Lights.Count; i++) { var l = f.Lights[i]; lamps[i] = new Vector4(l.X, l.Y, l.Radius, l.Z); lampColours[i] = new Vector4(l.R, l.G, l.B, 0); }
            Shader.SetGlobalVectorArray("_HLamp", lamps); Shader.SetGlobalVectorArray("_HLampColor", lampColours); Shader.SetGlobalFloat("_HLampCount", f.Lights.Count);
            Shader.SetGlobalVector("_HAmbient", V(f.Ambient)); Shader.SetGlobalVector("_HKey", V(f.Key)); Shader.SetGlobalVector("_HKeyDir", ((Vector3)V(f.KeyDir)).normalized); Shader.SetGlobalVector("_HSun", new Vector4(f.SunX, f.SunY, f.SunR, f.SunPower)); Shader.SetGlobalFloat("_HTime", f.Time);
            present.SetVector("_HTint", V(f.Tint)); present.SetVector("_HFade", new Vector4(f.Fade, f.Flash, f.ShakeX / Frame.Width, -f.ShakeY / Frame.Height));

            int used = 0, at = 0, count = f.Sprites.Count;
            while (at < count)
            {
                var first = f.Sprites[at]; int end = at; while (end < count && ReferenceEquals(f.Sprites[end].Sheet, first.Sheet) && (f.Sprites[end].Paint == Paint.Sky) == (first.Paint == Paint.Sky)) end++;
                if (used == runs.Count) runs.Add(NewRun(used)); var run = runs[used++]; Fill(f, at, end, run.Mesh); run.Renderer.sharedMaterial = MaterialFor(first); if (!run.Go.activeSelf) run.Go.SetActive(true); at = end;
            }
            for (int i = used; i < runs.Count && runs[i].Go.activeSelf; i++) runs[i].Go.SetActive(false); Fit();
        }
        static Vector4 V(Vec3 v) => new Vector4(v.X, v.Y, v.Z, 0);

        Run NewRun(int order)
        {
            var go = new GameObject("Run " + order) { layer = WorldLayer }; go.transform.SetParent(transform, false); var mesh = new Mesh { name = "Run " + order }; mesh.MarkDynamic(); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>();
            r.sortingOrder = order; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; return new Run { Go = go, Mesh = mesh, Renderer = r };
        }

        void Fill(Frame f, int from, int to, Mesh mesh)
        {
            verts.Clear(); uvs.Clear(); modes.Clear(); colours.Clear(); tris.Clear();
            for (int i = from; i < to; i++)
            {
                var s = f.Sprites[i]; var im = s.Image; float w = s.Sheet.width, h = s.Sheet.height, u0 = im.x / w, u1 = (im.x + im.w) / w, v0 = 1 - (im.y + s.CropTop) / h, v1 = 1 - (im.y + im.h) / h; if (s.Flip) { float t = u0; u0 = u1; u1 = t; }
                int b = verts.Count; float y0 = -s.Y, y1 = -s.Y - s.H; verts.Add(new Vector3(s.X, y0)); verts.Add(new Vector3(s.X + s.W, y0)); verts.Add(new Vector3(s.X + s.W, y1)); verts.Add(new Vector3(s.X, y1));
                uvs.Add(new Vector2(u0, v0)); uvs.Add(new Vector2(u1, v0)); uvs.Add(new Vector2(u1, v1)); uvs.Add(new Vector2(u0, v1)); var c = new Color(s.R, s.G, s.B, s.A); var m = new Vector2(s.Paint == Paint.Unlit ? 1 : s.Paint == Paint.Glow ? 2 : 0, s.Flip ? -1 : 1);
                for (int k = 0; k < 4; k++) { colours.Add(c); modes.Add(m); } tris.Add(b); tris.Add(b + 1); tris.Add(b + 2); tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
            }
            mesh.Clear(); mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetUVs(1, modes); mesh.SetColors(colours); mesh.SetTriangles(tris, 0, false); mesh.bounds = new Bounds(new Vector3(Frame.Width / 2f, -Frame.Height / 2f), new Vector3(4000, 4000, 10));
        }

        void Fit()
        {
            float sw = Mathf.Max(1, Screen.width), sh = Mathf.Max(1, Screen.height), scale = Mathf.Min(sw / Frame.Width, sh / Frame.Height); if (wholePixels && scale >= 1) scale = Mathf.Floor(scale);
            present.SetVector("_HSize", new Vector4(picture.width, picture.height, Mathf.Max(1, scale * Frame.Width / picture.width), look.colours));
            screen.localScale = new Vector3(Frame.Width * scale / sh, Frame.Height * scale / sh, 1); screenCamera.orthographicSize = .5f;
        }
    }
}
