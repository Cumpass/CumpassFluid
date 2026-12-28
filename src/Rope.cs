using System;
using System.Collections.Generic;
using UnityEngine;

namespace CumpassFluid
{
    // A rope of jelly that hangs from a place: a chain of points moved on the graphics card, with a round skin drawn around it.
    // It has a fixed length, stretches and springs back, and cannot come apart. Colours and light are those of a liquid.
    public class Rope : IDisposable
    {
        private const int Most = 256, Sides = 24, Lists = 49408;   // Lists = room for the triangles near all points together
        private readonly ComputeShader _cs;
        private readonly Material _mat;
        private readonly GameObject _shown;
        private readonly MeshRenderer _skin;
        private readonly ComputeBuffer _pt = new ComputeBuffer(Most, 32), _box = new ComputeBuffer(6, 4), _near = new ComputeBuffer(Lists, 4), _ring = new ComputeBuffer(Most, 32);
        private readonly int _reset, _fit, _boxOf, _nearOf, _move, _turn;
        private Mesh _mesh;
        private int _made, _points;
        private float _out;   // how much has come out, m
        private Vector3 _at, _dir;
        private bool _new = true;

        // The compute shader is shared by all ropes, so everything is set again for each step.
        public Rope(ComputeShader cs, Shader shader)
        {
            _cs = cs;
            _reset = cs.FindKernel("Reset"); _fit = cs.FindKernel("Fit"); _boxOf = cs.FindKernel("Box"); _nearOf = cs.FindKernel("Near"); _move = cs.FindKernel("Move"); _turn = cs.FindKernel("Turn");
            _mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            _shown = new GameObject("CumpassFluid rope") { hideFlags = HideFlags.HideAndDontSave, layer = 10 };   // where the studio has its items
            _shown.AddComponent<MeshFilter>();
            _skin = _shown.AddComponent<MeshRenderer>();
            _skin.sharedMaterial = _mat;
            _skin.enabled = false;
        }

        public void Dispose()
        {
            foreach (ComputeBuffer b in new[] { _pt, _box, _near, _ring }) b.Release();
            foreach (UnityEngine.Object o in new UnityEngine.Object[] { _shown, _mat, _mesh }) if (o != null) UnityEngine.Object.Destroy(o);
        }

        // Next time it comes out of its source again.
        public void Restart() { _new = true; _skin.enabled = false; }

        private static int Points(Liquid.Tap t) { return Mathf.Clamp(Mathf.CeilToInt(t.Length / Mathf.Max(0.004f, t.Girth * 0.5f)), 16, Most); }

        // All places it can be in.
        public static Bounds Reach(Liquid.Tap t) { return new Bounds(t.At, Vector3.one * (t.Length * 4 + t.Girth * 2)); }

        // meshes may be an empty stand-in. shapes = see Ropes.
        internal void Step(float seconds, Liquid.Tap t, float floor, MeshCatch meshes, ComputeBuffer shapes, int shapeCount, int holes)
        {
            int n = Points(t), sub = Mathf.Clamp(Mathf.CeilToInt(seconds * 1440), 4, 150), room = Lists / n - 1;
            if (_new) { _at = t.At; _dir = t.Dir; _out = 0; }
            _out = Mathf.MoveTowards(_out, t.Length, seconds * 2);
            float ds = Mathf.Max(0.03f, _out) / (n - 1), h = seconds / sub, strain = 0.01f * Mathf.Pow(100, t.Stretch), r = t.Girth;
            Vector3 jump = t.At - _at;
            if (jump.magnitude < 0.5f) jump = Vector3.zero;   // more in one picture is a cut in the film, then the rope comes along as it is
            _at += jump;

            _cs.SetInt("_N", n); _cs.SetInt("_Sub", sub); _cs.SetInt("_Iter", 6); _cs.SetInt("_List", room);
            _cs.SetFloat("_Ds", ds); _cs.SetFloat("_Radius", r); _cs.SetFloat("_Frame", seconds); _cs.SetFloat("_Floor", floor);
            // strain = how much longer the top gets under the weight of the whole rope. Sent as the softness of one link for the mass of one point, s2.
            _cs.SetFloat("_Give", strain * ds * ds / (9.81f * t.Length));
            _cs.SetFloat("_Max", Mathf.Max(2, 1 + 3 * strain));
            _cs.SetFloat("_Snap", Mathf.Max(1.7f, 1 + 2.5f * strain));   // pulled harder than this it lets go of what it is caught on
            // Stiffness against bending, m4/s2. The limits keep a step from overshooting, more trembles. What is too stiff for one step between neighbours is done between points further apart.
            float stiff = 0.0004f * Mathf.Pow(1000, t.Bend) * (r / 0.025f) * (r / 0.025f) * h * h;
            int far = Mathf.Clamp(Mathf.CeilToInt(Mathf.Pow(stiff / 0.07f, 0.25f) / ds), 2, Mathf.Min(12, n / 3));
            float one = stiff / (ds * ds * ds * ds);
            _cs.SetFloat("_Bend", Mathf.Min(0.04f, one));
            _cs.SetInt("_Far", far);
            _cs.SetFloat("_BendFar", one > 0.04f ? Mathf.Min(0.07f, one / (far * far * far * far)) : 0);
            // Below 0.1 a rope that stands on something in a bow shakes by itself without end.
            _cs.SetFloat("_Inner", Mathf.Clamp((1 - t.Swing) * 0.05f * h / (ds * ds), 0.1f, 0.15f));
            _cs.SetFloat("_Slow", 0.03f);
            _cs.SetFloat("_Air", 3 * Mathf.Pow(1 / 30f, t.Swing));
            _cs.SetFloat("_Rub", 2 * t.Grip * t.Grip);
            _cs.SetVector("_At0", _at); _cs.SetVector("_At1", t.At); _cs.SetVector("_Dir0", _dir); _cs.SetVector("_Dir1", t.Dir);
            foreach (int k in new[] { _reset, _fit, _boxOf, _nearOf, _move, _turn }) _cs.SetBuffer(k, "_Pt", _pt);
            foreach (int k in new[] { _boxOf, _nearOf }) _cs.SetBuffer(k, "_Box", _box);
            foreach (int k in new[] { _boxOf, _nearOf, _move }) _cs.SetBuffer(k, "_Cand", _near);
            _cs.SetBuffer(_turn, "_Ring", _ring);
            _cs.SetBuffer(_move, "_Shapes", shapes);
            _cs.SetInt("_ShapeCount", shapeCount);
            _cs.SetInt("_Holes", holes);
            meshes.SetPictures(_cs, _nearOf);
            meshes.SetPictures(_cs, _move);
            _cs.SetInt("_Tris", meshes.Triangles); _cs.SetInt("_TriW", 1024); _cs.SetInt("_MeshOn", meshes.Triangles > 0 ? 1 : 0);

            if (_new) _cs.Dispatch(_reset, Most / 64, 1, 1);
            else if (n != _points || jump != Vector3.zero)
            {
                _cs.SetInt("_Old", _points);
                _cs.SetVector("_Shift", jump);
                _cs.Dispatch(_fit, 1, 1, 1);
            }
            _cs.Dispatch(_boxOf, 1, 1, 1);
            if (meshes.Triangles > 0) _cs.Dispatch(_nearOf, (meshes.Triangles + 63) / 64, 1, 1);
            _cs.Dispatch(_move, 1, 1, 1);
            _cs.Dispatch(_turn, 1, 1, 1);
            _new = false;
            _points = n;
            _at = t.At;
            _dir = t.Dir;

            Build(n);
            _mesh.bounds = Reach(t);
            _mat.SetBuffer("_Ring", _ring);
            _mat.SetFloat("_N", n);
            _mat.SetFloat("_Radius", r);
        }

        internal void Show(Liquid.Tap t, Light sun, bool visible)
        {
            _skin.enabled = visible && !_new;
            if (!_skin.enabled) return;
            Color tint = t.ClearJelly ? t.Thin : t.Tint;
            _mat.SetVector("_Tint", new Vector4(tint.r, tint.g, tint.b, t.Thickness));
            _mat.SetVector("_Deep", t.Deep);
            _mat.SetFloat("_Clear", t.ClearJelly ? 1 : 0);
            _mat.SetVector("_Surf", new Vector4(t.Gloss, Mathf.Exp(Mathf.Lerp(Mathf.Log(900), Mathf.Log(9), t.GlossSize)), t.Reflection, t.Refraction));   // as in Liquid
            _mat.SetFloat("_Glow", t.Glow);
            _mat.SetFloat("_Linear", QualitySettings.activeColorSpace == ColorSpace.Linear ? 1 : 0);
            bool on = sun != null && sun.isActiveAndEnabled;
            _mat.SetVector("_Sun", (on ? sun.transform.rotation : Quaternion.Euler(50, 30, 0)) * Vector3.back);
            _mat.SetVector("_SunCol", on ? Color.Lerp(Color.white, sun.color, 0.6f) * Mathf.Clamp(sun.intensity, 0.3f, 1.3f) : Color.white);
            _skin.shadowCastingMode = t.Shadow > 0 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // A tube with round ends. The places in it are: along the rope in points, angle, and how far around the end (-1 to 1). The shader puts them where they belong.
        private void Build(int n)
        {
            if (_made == n) return;
            _made = n;
            const int cap = 6;
            var v = new List<Vector3>();
            for (int k = 0; k <= cap; k++) Circle(v, 0, -1 + (float)k / cap);
            for (int k = 1; k <= (n - 1) * 2; k++) Circle(v, k * 0.5f, 0);
            for (int k = 1; k <= cap; k++) Circle(v, n - 1, (float)k / cap);
            var t = new List<int>();
            for (int a = 0; a < v.Count - Sides; a++)
            {
                int b = a % Sides == Sides - 1 ? a + 1 - Sides : a + 1;
                t.AddRange(new[] { a, b, a + Sides, b, b + Sides, a + Sides });
            }
            if (_mesh == null) _shown.GetComponent<MeshFilter>().sharedMesh = _mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            _mesh.Clear();
            _mesh.SetVertices(v);
            _mesh.SetTriangles(t, 0);
        }

        private static void Circle(List<Vector3> v, float at, float end)
        {
            for (int s = 0; s < Sides; s++) v.Add(new Vector3(at, s * 2 * Mathf.PI / Sides, end));
        }

        // ---- only for tests ----

        internal Vector3[] Read()
        {
            var o = new float[Most * 8];
            _pt.GetData(o);
            var r = new Vector3[_points];
            for (int i = 0; i < r.Length; i++) r[i] = new Vector3(o[i * 8], o[i * 8 + 1], o[i * 8 + 2]);
            return r;
        }

        internal float[] Raw() { var o = new float[Most * 8]; _pt.GetData(o); return o; }

        internal int Nearest() { var c = new uint[Lists]; _near.GetData(c); uint m = 0; for (int i = 0; i < _points; i++) m = Math.Max(m, c[i * (Lists / _points)]); return (int)m; }

        internal int Room { get { return Lists / _points - 1; } }
    }

    // All ropes together, and what they can run into.
    public class Ropes : IDisposable
    {
        private struct ShapeData
        {
            public Vector4 A0, A1, A2, B0, B1, B2, C0, C1, C2, D0, D1, D2;
            public int Kind;
            private int _p0, _p1, _p2;
        }

        private readonly ComputeShader _cs;
        private readonly Shader _shader;
        private readonly Rope[] _ropes = new Rope[Liquid.MaxTaps];
        private readonly ComputeBuffer _shapes = new ComputeBuffer(Liquid.MaxSolids, 208);
        private readonly ShapeData[] _data = new ShapeData[Liquid.MaxSolids];
        private Dictionary<int, Matrix4x4> _poses = new Dictionary<int, Matrix4x4>(), _posesNext = new Dictionary<int, Matrix4x4>();
        private readonly MeshCatch _none = new MeshCatch(null, 1);
        public MeshCatch Meshes;

        public Ropes(ComputeShader cs, Shader shader) { _cs = cs; _shader = shader; }

        public void Dispose()
        {
            for (int i = 0; i < _ropes.Length; i++) Remove(i);
            _shapes.Release();
            _none.Dispose();
        }

        public void Add(int i) { if (_ropes[i] == null) _ropes[i] = new Rope(_cs, _shader); }

        public void Remove(int i)
        {
            if (_ropes[i] == null) return;
            _ropes[i].Dispose();
            _ropes[i] = null;
        }

        public bool Has(int i) { return _ropes[i] != null; }

        public bool Any { get { foreach (Rope r in _ropes) if (r != null) return true; return false; } }

        public void Restart() { foreach (Rope r in _ropes) if (r != null) r.Restart(); }

        // Once per picture, after everything else has moved.
        public void Advance(float seconds, Liquid.Tap[] taps, float floor, IList<Liquid.Solid> solids)
        {
            if (seconds <= 0) return;
            bool any = false;
            var all = new Bounds();
            for (int i = 0; i < _ropes.Length; i++)
            {
                if (_ropes[i] == null || !taps[i].Runs) continue;
                if (any) all.Encapsulate(Rope.Reach(taps[i]));
                else all = Rope.Reach(taps[i]);
                any = true;
            }
            if (!any) return;
            if (Meshes != null) { Meshes.Look(all); Meshes.Catch(); }
            int count = Mathf.Min(solids.Count, Liquid.MaxSolids);
            int holes = Liquid.Holes(solids, count);
            _posesNext.Clear();
            for (int j = 0; j < count; j++)
            {
                Matrix4x4 now = solids[j].Pose, old;
                if (!_poses.TryGetValue(solids[j].Key, out old) || ((Vector3)(old.GetColumn(3) - now.GetColumn(3))).magnitude > 0.3f || Liquid.Mix(old, now, 0.5f).determinant / now.determinant < 0.1f) old = now;   // as in Liquid
                Matrix4x4 a = now.inverse, b = old.inverse;
                _data[j] = new ShapeData { Kind = (int)solids[j].Kind, A0 = a.GetRow(0), A1 = a.GetRow(1), A2 = a.GetRow(2), B0 = b.GetRow(0), B1 = b.GetRow(1), B2 = b.GetRow(2), C0 = now.GetRow(0), C1 = now.GetRow(1), C2 = now.GetRow(2), D0 = old.GetRow(0), D1 = old.GetRow(1), D2 = old.GetRow(2) };
                _posesNext[solids[j].Key] = now;
            }
            Dictionary<int, Matrix4x4> swap = _poses;
            _poses = _posesNext;
            _posesNext = swap;
            _shapes.SetData(_data);
            for (int i = 0; i < _ropes.Length; i++)
                if (_ropes[i] != null && taps[i].Runs) _ropes[i].Step(seconds, taps[i], floor, Meshes ?? _none, _shapes, count, holes);
        }

        // A rope that is switched off comes out anew when it is switched on.
        public void Show(Liquid.Tap[] taps, Light sun, bool visible)
        {
            for (int i = 0; i < _ropes.Length; i++)
            {
                if (_ropes[i] == null) continue;
                if (!taps[i].Runs) _ropes[i].Restart();
                _ropes[i].Show(taps[i], sun, visible);
            }
        }

        internal Rope this[int i] { get { return _ropes[i]; } }
    }
}
