using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace CumpassFluid
{
    // Lets the liquid collide with what the game draws. The graphics card draws every object once into three pictures, one triangle per pixel,
    // so the skin is exactly where it is seen, and meshes the processor may not read work as well.
    public class MeshCatch : IDisposable
    {
        private class Thing
        {
            public Renderer Shown;
            public SkinnedMeshRenderer Skin;
            public MeshFilter Filter;
            public Transform At;
            public bool Item;        // from the studio, not part of a character or the map
            public Transform[] Bones;
            public Mesh Mesh;
            public int Start, Count;
            public int[] Parts;      // triangles of each part, null = not counted yet
            public Matrix4x4 Pose;
            public int Fresh;        // pictures it still has to be drawn into
            public bool Near;
            public Mesh Baked;
        }

        private const int W = 1024, MaxTriangles = 1 << 20, FineBricks = 4096, MaxPairs = 262144, MaxBig = 16384;
        private readonly Dictionary<Renderer, Thing> _things = new Dictionary<Renderer, Thing>();
        private readonly List<Thing> _list = new List<Thing>();
        private readonly Material _mat;
        private readonly CommandBuffer _cmd = new CommandBuffer { name = "CumpassFluid mesh" };
        private RenderTexture[] _now, _old;
        private readonly RenderTexture _dump;
        private readonly ComputeBuffer _coarse, _fine, _brick, _pairs, _big, _cnt, _args;
        private bool _changed = true;
        private int _none, _pairsOf, _bigOf, _limit, _empty, _fill = -1;

        public int Triangles { get; private set; }
        public bool Full { get; private set; }   // more triangles near the liquid than fit
        public int Drawn { get; private set; }

        // shader null = an empty stand-in. cells false = without the lists for the cells of the liquid, for ropes, which look at the triangles themselves.
        public MeshCatch(Shader shader, int pool = Liquid.Pool, bool cells = true)
        {
            bool real = shader != null;
            if (real) _mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            _dump = new RenderTexture(1, 1, 0) { hideFlags = HideFlags.HideAndDontSave };
            Pictures(1);
            _coarse = new ComputeBuffer(pool * 64, 4);
            _brick = new ComputeBuffer(pool, 4);
            _fine = new ComputeBuffer(real && cells ? FineBricks * 4096 : 1, 4);
            _pairs = new ComputeBuffer(real && cells ? MaxPairs : 1, 8);
            _big = new ComputeBuffer(real && cells ? MaxBig : 1, 4);
            _cnt = new ComputeBuffer(9, 4);
            _args = new ComputeBuffer(8, 4, ComputeBufferType.IndirectArguments);
            _args.SetData(new uint[] { 0, 1, 1, 0, 0, 1, 1, 0 });
        }

        public void Dispose()
        {
            Use(new Renderer[0]);
            foreach (ComputeBuffer b in new[] { _coarse, _fine, _brick, _pairs, _big, _cnt, _args }) b.Release();
            Pictures(0);
            _dump.Release();
            UnityEngine.Object.Destroy(_dump);
            if (_mat != null) UnityEngine.Object.Destroy(_mat);
            _cmd.Release();
        }

        private void Pictures(int high)
        {
            foreach (RenderTexture[] set in new[] { _now, _old })
                if (set != null) foreach (RenderTexture t in set) { t.Release(); UnityEngine.Object.Destroy(t); }
            _now = _old = null;
            if (high == 0) return;
            _now = new RenderTexture[3];
            _old = new RenderTexture[3];
            for (int i = 0; i < 6; i++)
            {
                var t = new RenderTexture(W, high, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
                t.Create();
                (i < 3 ? _now : _old)[i % 3] = t;
            }
        }

        // The objects that count from now on, the most important first. Hidden ones are left out later, so they may be in here.
        public void Use(IEnumerable<Renderer> all, ICollection<Renderer> items = null)
        {
            Thing[] before = _list.ToArray();
            _list.Clear();
            var gone = new Dictionary<Renderer, Thing>(_things);
            foreach (Renderer r in all)
            {
                if (r == null) continue;
                Thing t;
                if (_things.TryGetValue(r, out t)) { if (gone.Remove(r)) _list.Add(t); continue; }
                t = new Thing { Shown = r, Skin = r as SkinnedMeshRenderer, Filter = r.GetComponent<MeshFilter>(), At = r.transform, Item = items != null && items.Contains(r) };
                if (t.Skin == null && t.Filter == null) continue;
                if (t.Skin != null) t.Bones = t.Skin.bones;
                _things[r] = t;
                _list.Add(t);
            }
            foreach (KeyValuePair<Renderer, Thing> g in gone)
            {
                if (g.Value.Baked != null) UnityEngine.Object.Destroy(g.Value.Baked);
                _things.Remove(g.Key);
            }
            _changed |= !_list.SequenceEqual(before);   // asked for every second, and a change takes the speed from all that moves
        }

        // Which of them are shown and reach into the space the liquid can be in.
        public void Look(Bounds space)
        {
            foreach (Thing t in _list)
            {
                bool near = false;
                if (t.Shown != null && t.Shown.enabled && t.Shown.shadowCastingMode != ShadowCastingMode.ShadowsOnly && t.Shown.gameObject.activeInHierarchy && t.Shown.bounds.Intersects(space))
                {
                    Mesh m = t.Skin != null ? t.Skin.sharedMesh : t.Filter != null ? t.Filter.sharedMesh : null;
                    near = m != null;
                    if (m != t.Mesh) { t.Parts = null; _changed = true; }
                    t.Mesh = m;
                }
                _changed |= near != t.Near;
                t.Near = near;
            }
        }

        // Something that is different as soon as anything has moved.
        public int Pose()
        {
            int h = Triangles;
            foreach (Thing t in _list)
            {
                if (!t.Near) continue;
                h = h * 31 + t.At.localToWorldMatrix.GetHashCode();
                if (t.Skin == null) continue;
                foreach (Transform b in t.Bones) if (b != null) h = h * 31 + (b.position.GetHashCode() ^ b.rotation.GetHashCode() * 7);
            }
            return h;
        }

        // An accessory of a character: the game and MoreAccessories call it ca_slot and a number.
        private static bool Worn(Transform t)
        {
            for (; t != null; t = t.parent) if (t.name.StartsWith("ca_slot")) return true;
            return false;
        }

        private static int Top(int[] up, int i)
        {
            while (up[i] != i) i = up[i] = up[up[i]];
            return i;
        }

        // Joins the corners of each triangle and counts what is not joined.
        private static int Pieces(int[] up, int[] c)
        {
            for (int i = 0; i < c.Length; i += 3) { int a = Top(up, c[i]); up[Top(up, c[i + 1])] = a; up[Top(up, c[i + 2])] = a; }
            int n = 0;
            var seen = new bool[up.Length];
            foreach (int i in c) { int a = Top(up, i); if (!seen[a]) { seen[a] = true; n++; } }
            return n;
        }

        // Fur and body hair made of very many strands, each about a millimetre wide or less, more when it was made larger. That is no surface: a rope is dragged in between the strands,
        // and they fill the lists so that the skin below is missing. Hair on the head, clothes and jewellery are wider or have fewer pieces.
        private static bool Strands(Thing t)
        {
            const int least = 100;       // pieces
            const float thin = 0.003f;   // m
            Mesh m = t.Mesh;
            if (t.Skin != null || !m.isReadable || m.vertexCount < least * 3) return false;   // no such hair with bones is known
            Vector3[] v = m.vertices;
            var tris = new List<int>();
            for (int i = 0; i < m.subMeshCount; i++) if (m.GetTopology(i) == MeshTopology.Triangles) tris.AddRange(m.GetTriangles(i));
            int[] c = tris.ToArray();
            var up = new int[v.Length];
            for (int i = 0; i < up.Length; i++) up[i] = i;
            if (Pieces(up, c) < least) return false;
            // Corners at the same place are one, or every seam would cut a piece in two. Slower, so only for what is in many pieces anyway.
            var first = new Dictionary<Vector3, int>();
            for (int i = 0; i < v.Length; i++)
            {
                int same;
                if (first.TryGetValue(v[i], out same)) up[Top(up, i)] = Top(up, same);
                else first[v[i]] = i;
            }
            if (Pieces(up, c) < least) return false;
            Vector3 size = t.At.lossyScale;
            for (int i = 0; i < v.Length; i++) v[i] = Vector3.Scale(v[i], size);
            var area = new float[v.Length];
            var low = new Vector3[v.Length];
            var high = new Vector3[v.Length];
            float all = 0, narrow = 0;
            for (int i = 0; i < c.Length; i += 3)
            {
                Vector3 p = v[c[i]], q = v[c[i + 1]], r = v[c[i + 2]];
                int k = Top(up, c[i]);
                float now = Vector3.Cross(q - p, r - p).magnitude / 2;
                if (low[k] == high[k] && area[k] == 0) low[k] = high[k] = p;
                low[k] = Vector3.Min(low[k], Vector3.Min(p, Vector3.Min(q, r)));
                high[k] = Vector3.Max(high[k], Vector3.Max(p, Vector3.Max(q, r)));
                area[k] += now;
                all += now;
            }
            for (int k = 0; k < area.Length; k++) if (area[k] < thin * (high[k] - low[k]).magnitude) narrow += area[k];
            return all == 0 || narrow > all / 2;   // 0 = the maker hid it by a size of 0, but its triangles still take room
        }

        private void CountParts()
        {
            var ask = new List<Thing>();
            int n = 0;
            foreach (Thing t in _list)
            {
                if (!t.Near || t.Parts != null) continue;
                bool joined = t.Shown.isPartOfStaticBatch;
                t.Parts = new int[joined ? Mathf.Max(1, t.Shown.sharedMaterials.Length) : t.Mesh.subMeshCount];
                if (joined) { ask.Add(t); n += t.Parts.Length; }
                else if (!(t.Item || Worn(t.At)) || !Strands(t)) for (int i = 0; i < t.Parts.Length; i++) t.Parts[i] = t.Mesh.GetTopology(i) == MeshTopology.Triangles ? (int)t.Mesh.GetIndexCount(i) / 3 : 0;
            }
            // Parts of a map that were joined into one mesh: only drawing them tells how many triangles each has. Asked once.
            const int most = 4096;
            for (int from = 0; from < n; from += most)
            {
                int wide = Mathf.Min(most, n - from), at = 0;
                RenderTexture rt = RenderTexture.GetTemporary(wide, 1, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear), active = RenderTexture.active;
                _cmd.Clear();
                _cmd.SetRenderTarget(rt);
                _cmd.ClearRenderTarget(false, true, Color.clear);
                _cmd.SetGlobalVector("_CatchSize", new Vector2(wide, 1));
                foreach (Thing t in ask)
                    for (int i = 0; i < t.Parts.Length; i++, at++)
                        if (at >= from && at < from + wide) { _cmd.SetGlobalFloat("_TriStart", at - from); _cmd.DrawRenderer(t.Shown, _mat, i, 1); }
                Graphics.ExecuteCommandBuffer(_cmd);
                var read = new Texture2D(wide, 1, TextureFormat.RGBAFloat, false, true);
                RenderTexture.active = rt;
                read.ReadPixels(new Rect(0, 0, wide, 1), 0, 0);
                RenderTexture.active = active;
                Color[] c = read.GetPixels();
                at = 0;
                foreach (Thing t in ask)
                    for (int i = 0; i < t.Parts.Length; i++, at++)
                        if (at >= from && at < from + wide) t.Parts[i] = Mathf.RoundToInt(c[at - from].r);
                UnityEngine.Object.Destroy(read);
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        // Gives every object its place in the pictures.
        private void Arrange()
        {
            CountParts();
            int at = 0;
            Full = false;
            foreach (Thing t in _list)
            {
                t.Count = 0;
                if (!t.Near) continue;
                int n = 0;
                foreach (int part in t.Parts) n += part;
                if (at + n > MaxTriangles) { Full = true; continue; }
                t.Start = at;
                t.Count = n;
                at += n;
            }
            Triangles = at;
            int high = Mathf.Max(1, (at + W - 1) / W);
            if (high > _now[0].height || high < _now[0].height / 4) Pictures(Mathf.Min(MaxTriangles / W, high + high / 4));
        }

        // Has to run just before a camera draws: earlier, the skins are still those of the picture before.
        // Once per picture of the studio: where the triangles are now, and where they were before. What stands still is not drawn again.
        public void Catch()
        {
            bool all = _changed || !_now[0].IsCreated() || !_old[0].IsCreated();
            if (all) Arrange();
            _changed = false;
            RenderTexture[] swap = _now;
            _now = _old;
            _old = swap;
            Drawn = 0;
            _cmd.Clear();
            _cmd.SetRenderTarget(new RenderTargetIdentifier[] { _now[0], _now[1], _now[2] }, _now[0]);
            _cmd.SetGlobalVector("_CatchSize", new Vector2(W, _now[0].height));
            foreach (Thing t in _list)
            {
                if (t.Count == 0) continue;
                Matrix4x4 pose = t.At.localToWorldMatrix;
                if (all) t.Fresh = 1;
                else if (t.Skin != null || pose != t.Pose) t.Fresh = 2;
                t.Pose = pose;
                if (t.Fresh == 0) continue;
                t.Fresh--;
                int at = t.Start;
                // The game stops working out the skin of a body no camera sees.
                bool bake = t.Skin != null && !t.Shown.isVisible && t.Mesh.isReadable;
                if (bake)
                {
                    if (t.Baked == null) t.Baked = new Mesh { hideFlags = HideFlags.HideAndDontSave };
                    t.Skin.BakeMesh(t.Baked);
                }
                for (int i = 0; i < t.Parts.Length; i++)
                {
                    if (t.Parts[i] == 0) continue;
                    _cmd.SetGlobalFloat("_TriStart", at);
                    if (bake) _cmd.DrawMesh(t.Baked, Matrix4x4.TRS(t.At.position, t.At.rotation, Vector3.one), _mat, i, 0);
                    else _cmd.DrawRenderer(t.Shown, _mat, i, 0);
                    at += t.Parts[i];
                }
                Drawn += t.Count;
            }
            // A picture still being drawn to reads as empty, and only a clear makes the change of target real.
            _cmd.SetRenderTarget(_dump);
            _cmd.ClearRenderTarget(false, true, Color.clear);
            RenderTexture active = RenderTexture.active;
            Graphics.ExecuteCommandBuffer(_cmd);
            RenderTexture.active = active;
            if (all) for (int i = 0; i < 3; i++) Graphics.CopyTexture(_now[i], _old[i]);   // places have changed, so nothing has a past
        }

        internal void Bind(ComputeShader cs, ComputeBuffer map, ComputeBuffer live, int grid, int take, int move)
        {
            foreach (int k in new[] { grid, take, move })
            {
                SetPictures(cs, k);
                cs.SetBuffer(k, "_CoarseR", _coarse); cs.SetBuffer(k, "_FineR", _fine); cs.SetBuffer(k, "_BrickR", _brick);
            }
            if (_mat == null) return;
            if (_fill < 0)
            {
                _none = cs.FindKernel("MeshNone"); _pairsOf = cs.FindKernel("MeshPairs"); _bigOf = cs.FindKernel("MeshBig");
                _limit = cs.FindKernel("MeshLimit"); _empty = cs.FindKernel("MeshEmpty"); _fill = cs.FindKernel("MeshFill");
            }
            cs.SetInt("_Tris", Triangles); cs.SetInt("_TriW", W); cs.SetInt("_Bricks", FineBricks);
            foreach (int k in new[] { _none, _pairsOf, _bigOf, _limit }) cs.SetBuffer(k, "_Cnt", _cnt);
            foreach (int k in new[] { _none, _pairsOf, _bigOf }) cs.SetBuffer(k, "_BrickW", _brick);
            foreach (int k in new[] { _none, _bigOf, _fill }) cs.SetBuffer(k, "_Live", live);
            foreach (int k in new[] { _none, _fill }) cs.SetBuffer(k, "_CoarseW", _coarse);
            foreach (int k in new[] { _pairsOf, _bigOf, _fill }) SetPictures(cs, k);
            foreach (int k in new[] { _pairsOf, _bigOf }) cs.SetBuffer(k, "_PairsW", _pairs);
            foreach (int k in new[] { _empty, _fill }) cs.SetBuffer(k, "_FineW", _fine);
            cs.SetBuffer(_pairsOf, "_Map", map); cs.SetBuffer(_pairsOf, "_BigW", _big); cs.SetBuffer(_bigOf, "_BigR", _big);
            cs.SetBuffer(_limit, "_MeshArgs", _args);
            cs.SetBuffer(_fill, "_PairsR", _pairs); cs.SetBuffer(_fill, "_BrickR", _brick); cs.SetBuffer(_fill, "_CntR", _cnt);
        }

        internal void SetPictures(ComputeShader cs, int k)
        {
            cs.SetTexture(k, "_TA", _now[0]); cs.SetTexture(k, "_TB", _now[1]); cs.SetTexture(k, "_TC", _now[2]);
            cs.SetTexture(k, "_TA0", _old[0]); cs.SetTexture(k, "_TB0", _old[1]); cs.SetTexture(k, "_TC0", _old[2]);
        }

        private static readonly uint[] Start = { 0, 0, 0xffffffff, 0xffffffff, 0xffffffff, 0, 0, 0, 0 };

        // Writes the triangles near liquid into the cells. blocks = indirect arguments with the number of blocks that hold liquid.
        internal void Build(ComputeShader cs, ComputeBuffer blocks)
        {
            _cnt.SetData(Start);
            cs.DispatchIndirect(_none, blocks, 0);
            if (Triangles == 0) return;
            cs.Dispatch(_pairsOf, (Triangles + 63) / 64, 1, 1);
            cs.DispatchIndirect(_bigOf, blocks, 0);
            cs.Dispatch(_limit, 1, 1, 1);
            cs.DispatchIndirect(_empty, _args, 16);
            cs.DispatchIndirect(_fill, _args, 0);
        }

        // ---- only for tests ----

        internal uint[] Counts() { var n = new uint[9]; _cnt.GetData(n); return n; }

        internal Vector3[][] Read()
        {
            var o = new Vector3[3][];
            for (int i = 0; i < 3; i++)
            {
                var t = new Texture2D(W, _now[i].height, TextureFormat.RGBAFloat, false, true);
                RenderTexture.active = _now[i];
                t.ReadPixels(new Rect(0, 0, W, t.height), 0, 0);
                RenderTexture.active = null;
                Color[] c = t.GetPixels();
                o[i] = new Vector3[Triangles];
                for (int k = 0; k < Triangles; k++) o[i][k] = new Vector3(c[k].r, c[k].g, c[k].b);
                UnityEngine.Object.DestroyImmediate(t);
            }
            return o;
        }
    }
}
