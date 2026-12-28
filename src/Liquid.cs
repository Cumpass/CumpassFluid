using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace CumpassFluid
{
    // The liquid itself: moves the drops on the graphics card and draws them into one camera.
    // Knows nothing about the studio, so it can be tested in a plain Unity project.
    public class Liquid : IDisposable
    {
        public enum Kind { Cube, Sphere, Cylinder, Hoop, Bowl, Hole, HoleCube, HoleSphere }   // same order as in the shader; sizes as in the CUMPASS items. A hole is where the others are not solid

        // A thing the liquid cannot enter. Key tells the same object apart from others between frames.
        public struct Solid
        {
            public int Key;
            public Kind Kind;
            public Matrix4x4 Pose;
        }

        private struct ShapeData
        {
            public Vector4 A0, A1, A2, B0, B1, B2, M0, M1, M2;
            public int Kind;
            private int _p0, _p1, _p2;   // fills up to the 160 bytes the shader expects
        }

        public const int MaxSolids = 32;
        public const float MaxSpeed = 20;   // m/s
        public const float MaxRadius = 0.1f; // of a stream, m
        public const int MaxDrops = 1048576;
        internal const float Firmest = 6;    // twice this bursts on low quality
        private const int FewDrops = 262144;   // room at the start; the rest is only taken when asked for
        private const int Stride = 23 * 4;
        private float Dx { get { return 0.008f * _scale; } }
        private float Gap { get { return Dx / 2; } }
        internal float ThinRadius { get { return Dx * 0.4f; } }    // drops one behind the other
        internal float FullRadius { get { return Dx * 0.75f; } }   // the narrowest stream of more than that

        // In between, a stream would look no thinner. The limit is close to ThinRadius, so that a width saved with other drops does not suddenly become a thread.
        internal float RealRadius(float asked) { return asked < Dx * 0.42f ? ThinRadius : Mathf.Max(FullRadius, asked); }
        private float DropRadius { get { return Dx * 0.775f; } }
        private float ShadowBox { get { return 2.1f * _size * N[0] / 512; } }   // not with the bigger drops of the lowest quality: a wider blur shows stripes
        private float _size = 1, _scale = 1;   // as chosen, and as used: the lowest quality works with bigger drops
        private const float Coarse = 1.5f;
        // Working space around the tap: 4.1 x 3.1 x 4.1 m at drop size 1, growing and shrinking with the drops. Small drops get more cells, or a stream from 1.2 m would never reach the floor.
        // Only blocks of 4x4x4 cells near liquid are stored, Pool of them at most (water with drops of 60 %, the smallest, over a person needs up to 25000, twice that flow about 35000, and one dispatch cannot go over 65535).
        private static readonly int[] Usual = { 512, 384, 512 }, Many = { 768, 768, 768 };
        private int[] N;
        internal const int Pool = 49152;

        public const int MaxTaps = 8;

        // One place where liquid comes out, with its own flow, material and look. Every drop remembers its tap.
        public class Tap
        {
            public float Speed = 0.55f;          // m/s when fully open
            public float Radius = 0.013f;        // hole, m
            public float Stiffness = 1.2f;       // m2/s2
            public float Memory = 0.035f;        // seconds until the liquid forgets its shape
            public float Stick = 0.8f;
            public float Texture = 2;            // the texture button pressed last, only so that the window knows what to go back to
            public float Hold = 1f;              // 0..1 keeps the falling stream in one piece
            public Color Tint = new Color(0.30f, 0.90f, 0.82f);
            public bool ClearJelly;
            public Color Thin = new Color(1f, 0.56f, 0.82f), Deep = new Color(0.62f, 0.20f, 0.95f);   // colours of the clear jelly
            public float Thickness = 0.9f;       // how quickly the colour gets dense
            public float Gloss = 1f, GlossSize = 0.35f, Reflection = 1f, Refraction = 1f, Glow = 0f;
            public float Shadow = 1f;
            public float Breakup = 0f;           // 0..1 how much the stream is shaken where it comes out
            public float Splash = 0f;            // 0..1 fine drops thrown up where it hits something, only for the eye
            // Only for ropes
            public float Length = 0.8f;          // m
            public float Girth = 0.015f;         // half the width, m
            public float Stretch = 0.55f, Bend = 0.3f, Swing = 0.6f, Grip = 0.5f;   // 0..1, see Rope

            // Properties, so that they are not taken for settings.
            // Three settings the way the window and Timeline show them, 0..100.
            public float Viscosity { get { return ToViscosity(Stiffness); } set { Stiffness = Mathf.Lerp(0.04f, Firmest, value / 100); } }
            public float Bounciness { get { return ToBounciness(Memory); } set { Memory = 0.01f * Mathf.Pow(200, value / 100); } }
            public float Opacity { get { return ToOpacity(Thickness); } set { Thickness = 3 * Mathf.Pow(value / 100, 3); } }
            internal static float ToViscosity(float stiffness) { return Mathf.InverseLerp(0.04f, Firmest, stiffness) * 100; }
            // Equal distance = equal ratio, because this goes from 0.01 to 2 seconds.
            internal static float ToBounciness(float memory) { return Mathf.Log(memory / 0.01f, 200) * 100; }
            // The third power makes the number about the share of the view behind that is hidden (experiment_sliders). Clear jelly stays clear, there it is only how strong the colours are.
            internal static float ToOpacity(float thickness) { return Mathf.Pow(thickness / 3, 1 / 3f) * 100; }
            public bool Placed { get; set; }
            public bool Open { get; set; }
            public bool Shown { get; set; }      // false while the object it belongs to is hidden
            public bool Runs { get { return Open && Shown; } }
            public Tap() { Shown = true; }
            public Vector3 At { get; set; }
            public Vector3 Dir { get; set; }
            public bool TooFar { get; internal set; }   // outside the working space

            internal Vector3 Old, From;
            internal bool Known;
            internal float Phase, DiscRadius;
            internal int PerLayer;
        }

        private struct TapData
        {
            public Vector3 At; public float Speed;
            public Vector3 Dir; public float Radius;
            public Vector3 Vel; public float G;
            public float Tau, Stick, Drag;
            public float Breakup;
        }

        public readonly Tap[] Taps = new Tap[MaxTaps];
        public float FloorY = 0f;
        public int Substeps = 40;
        public int Cap = 40000;

        private readonly ComputeShader _cs;
        private readonly Material _mat;
        private readonly int _emit, _clear, _give, _take, _move, _count, _order, _place, _mark, _list, _grid, _inside, _splat, _field, _limit, _noShares, _shares, _restless, _edges, _noEdges;
        private readonly int _cells;
        private ComputeBuffer _drops, _sorted, _orderOf;   // see RoomForDrops
        private readonly ComputeBuffer _sums, _speeds, _live, _args, _disc, _shapes, _tapInfo, _bin, _cursor, _busy, _busyArgs, _edge;
        private ComputeBuffer _sticks, _whose;            // only big once two taps have flowed
        private RenderTexture _shareA, _shareB;
        private readonly Vector2[] _discData = new Vector2[MaxTaps * DiscSize];
        private const int DiscSize = 12288;   // enough for the widest hole and the smallest drops
        private readonly TapData[] _tapData = new TapData[MaxTaps];
        private int _flowed;   // one bit for every tap that has liquid out
        private ComputeBuffer _map;
        private RenderTexture _light;
        private readonly RenderTexture _fullness;
        private readonly CommandBuffer _depthPass = new CommandBuffer { name = "CumpassFluid depth" };
        private readonly CommandBuffer _copyPass = new CommandBuffer { name = "CumpassFluid scene depth" };
        private readonly CommandBuffer _colorPass = new CommandBuffer { name = "CumpassFluid" };
        private bool _half;
        private RenderTexture _near, _far, _depth, _normal, _thick, _thickSoft, _behind;
        private Camera _camera;
        private DepthTextureMode _oldDepthMode;
        private bool _oldForce;
        private int _head, _seed;
        private float _time, _pace = 60;
        private Vector3 _middle;
        private readonly ShapeData[] _shapeData = new ShapeData[MaxSolids];
        private Dictionary<int, Matrix4x4> _poses = new Dictionary<int, Matrix4x4>(), _posesNext = new Dictionary<int, Matrix4x4>();

        // Size of the smallest piece. Drops of different sizes cannot be mixed, so a change starts over.
        public float DropSize
        {
            get { return _size; }
            set { if (Mathf.Abs(value - _size) > 0.001f) { _size = value; Rescale(); } }
        }

        private void Rescale()
        {
            _scale = Quality < 0 ? _size * Coarse : _size;
            foreach (Tap t in Taps) t.DiscRadius = 0;
            Room();
            Clear();
        }

        // Which block of the working space is stored where, and the picture from the light, both as large as the space needs.
        private void Room()
        {
            int[] n = _scale < 0.69f ? Many : Usual;
            if (N == n) return;
            N = n;
            if (_map != null) { _map.Release(); _light.Release(); UnityEngine.Object.Destroy(_light); }
            int blocks = N[0] * N[1] * N[2] / 64;
            _map = new ComputeBuffer(blocks, 4);
            _map.SetData(new uint[blocks]);
            foreach (int k in new[] { _mark, _list, _field, _give, _take, _move, _count, _place, _splat, _shares }) _cs.SetBuffer(k, "_Map", _map);
            _cs.SetInts("_N", N);
            _mat.SetBuffer("_Map", _map);
            _mat.SetVector("_FieldN", new Vector3(N[0], N[1], N[2]));
            _light = Target(N[0], N[0], RenderTextureFormat.RFloat, FilterMode.Point);
            _mat.SetTexture("_LightD", _light);
            _mat.SetFloat("_Dots", N[0]);
        }

        // Bigger drops hold more liquid each, so fewer of them make the same puddle.
        private int Most { get { return Quality < 0 ? Mathf.CeilToInt(Cap / (Coarse * Coarse * Coarse)) : Cap; } }

        // Pressure crosses a small cell sooner, so small drops need shorter steps to stay calm.
        private int Steps { get { return Mathf.Max(Quality < 0 ? LowSteps : 12, Mathf.CeilToInt(Substeps * StepShare[Mathf.Max(0, Quality)] / _scale)); } }

        // Seconds until a drop has to make room for a new one, with all open taps flowing.
        public float Lasts
        {
            get
            {
                float each = 0;
                foreach (Tap t in Taps) if (t.Placed && t.Runs) each += t.PerLayer * t.Speed / Gap;
                return each > 0 ? Most / each : 1e6f;
            }
        }

        public int Used { get; private set; }
        // 2 = best looks. 1 = half the steps, which makes the rim of a puddle a little more uneven, and one ray instead of two through clear jelly. 0 = fewer steps still and half the surface detail.
        // -1 = as 0, but with drops half as big again, which leaves less than a third of them. Going there or back starts the liquid over.
        public int Quality
        {
            get { return _quality; }
            set { bool other = value < 0 != _quality < 0; _quality = value; if (other) Rescale(); }
        }
        private int _quality = 2;
        internal int LowSteps = 10;
        // What it collides with besides the shapes and the floor, null = nothing. Belongs to whoever set it.
        public MeshCatch Meshes;
        private static readonly float[] StepShare = { 0.35f, 0.5f, 1 }, Sounds = { 2.2f, 3, 4 };   // tuned together: fewer steps need softer liquid
        internal float Sound;   // for trying out other values, 0 = the usual ones
        public bool Visible { get { return Used > 0; } }

        public Liquid(ComputeShader cs, Shader shader)
        {
            _cs = cs;
            for (int i = 0; i < MaxTaps; i++) Taps[i] = new Tap();
            _mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            _emit = cs.FindKernel("Emit"); _clear = cs.FindKernel("Clear"); _give = cs.FindKernel("Give"); _take = cs.FindKernel("Take"); _move = cs.FindKernel("Move");
            _count = cs.FindKernel("Count"); _order = cs.FindKernel("Order"); _place = cs.FindKernel("Place");
            _mark = cs.FindKernel("Mark"); _list = cs.FindKernel("List"); _grid = cs.FindKernel("GridLive"); _inside = cs.FindKernel("Inside");
            _splat = cs.FindKernel("Splat"); _field = cs.FindKernel("Field"); _limit = cs.FindKernel("Limit"); _noShares = cs.FindKernel("NoShares"); _shares = cs.FindKernel("Shares"); _restless = cs.FindKernel("Restless"); _edges = cs.FindKernel("Edges"); _noEdges = cs.FindKernel("NoEdges");
            _cells = Pool * 64;
            _sums = new ComputeBuffer(_cells * 4, 4);
            _speeds = new ComputeBuffer(_cells, 16);
            _live = new ComputeBuffer(Pool, 4, ComputeBufferType.Counter);
            _args = new ComputeBuffer(4, 4, ComputeBufferType.IndirectArguments);
            _disc = new ComputeBuffer(MaxTaps * DiscSize, 8);
            _shapes = new ComputeBuffer(MaxSolids, 160);
            _tapInfo = new ComputeBuffer(MaxTaps, 64);
            _args.SetData(new uint[] { 0, 1, 1, 0 });
            _bin = new ComputeBuffer(Pool * 4, 4);
            _cursor = new ComputeBuffer(2, 4);
            _busy = new ComputeBuffer(Pool, 4, ComputeBufferType.Counter);
            _busyArgs = new ComputeBuffer(4, 4, ComputeBufferType.IndirectArguments);
            _busyArgs.SetData(new uint[] { 0, 1, 1, 0 });
            _sums.SetData(new int[_cells * 4]);
            _edge = new ComputeBuffer(8, 4);
            _speeds.SetData(new Vector4[_cells]);
            RoomForDrops(FewDrops);
            foreach (int k in new[] { _clear, _give, _take, _move, _grid, _splat, _field }) cs.SetBuffer(k, "_M", _sums);
            foreach (int k in new[] { _give, _take, _move, _grid }) cs.SetBuffer(k, "_V", _speeds);
            cs.SetBuffer(_limit, "_Args", _args);
            cs.SetInt("_Pool", Pool);
            cs.SetBuffer(_list, "_LiveOut", _live);
            foreach (int k in new[] { _grid, _field, _shares, _edges, _give, _take, _move }) cs.SetBuffer(k, "_Live", _live);
            cs.SetBuffer(_emit, "_Disc", _disc);
            foreach (int k in new[] { _grid, _take, _move }) cs.SetBuffer(k, "_Shapes", _shapes);
            foreach (int k in new[] { _give, _take, _move, _splat, _inside }) cs.SetBuffer(k, "_Taps", _tapInfo);
            foreach (int k in new[] { _list, _count, _order, _place, _give, _take, _move }) cs.SetBuffer(k, "_Bin", _bin);
            foreach (int k in new[] { _give, _take, _move }) cs.SetBuffer(k, "_Busy", _busy);
            foreach (int k in new[] { _order, _restless }) cs.SetBuffer(k, "_Cursor", _cursor);
            foreach (int k in new[] { _edges, _noEdges }) cs.SetBuffer(k, "_EdgeOut", _edge);
            cs.SetBuffer(_order, "_BusyOut", _busy);
            RoomForMixing(1);
            cs.SetFloat("_Cohesion", 0.12f);
            cs.SetFloat("_Frame", 1f / 60);
            _mat.SetBuffer("_Taps", _tapInfo);
            _fullness = Atlas(RenderTextureFormat.RGHalf);
            cs.SetTexture(_field, "_FieldOut", _fullness);
            _mat.SetTexture("_Field", _fullness);
            Room();
            Camera.onPreRender += BeforeCamera;
        }

        public void Dispose()
        {
            Camera.onPreRender -= BeforeCamera;
            Attach(null);
            foreach (ComputeBuffer b in new[] { _drops, _sorted, _sums, _speeds, _map, _live, _args, _disc, _shapes, _tapInfo, _sticks, _whose, _bin, _orderOf, _cursor, _busy, _busyArgs, _edge }) b.Release();
            if (_flecks != null) { _flecks.Release(); _fleckAt.Release(); }
            foreach (RenderTexture t in new[] { _shareA, _shareB }) if (t != null) { t.Release(); UnityEngine.Object.Destroy(t); }
            if (_noMeshes != null) _noMeshes.Dispose();
            ReleaseTargets();
            _light.Release();
            UnityEngine.Object.Destroy(_light);
            _fullness.Release();
            UnityEngine.Object.Destroy(_fullness);
            UnityEngine.Object.Destroy(_mat);
            _copyPass.Release();
            _depthPass.Release();
            _colorPass.Release();
        }

        public void Clear()
        {
            if (_drops.count > FewDrops && Most <= FewDrops) { Used = 0; RoomForDrops(FewDrops); }
            Used = _head = 0;
            _time = 0;
            _splashLeft = 0;
            if (_flecks != null) _flecks.SetData(new float[MaxFlecks * 8]);
            _flowed = 0;
            foreach (Tap t in Taps) t.Phase = 0;
        }

        // Keeps the liquid that is already there.
        private void RoomForDrops(int room)
        {
            float[] keep = null;
            if (_drops != null)
            {
                if (Used > 0) { keep = new float[_drops.count * Stride / 4]; _drops.GetData(keep); }
                _drops.Release(); _sorted.Release(); _orderOf.Release();
            }
            _drops = new ComputeBuffer(room, Stride);
            _sorted = new ComputeBuffer(room, Stride);
            _orderOf = new ComputeBuffer(room, 4);
            if (keep != null) _drops.SetData(keep);
            foreach (int k in new[] { _emit, _take, _count, _place, _mark, _inside, _splat, _restless }) _cs.SetBuffer(k, "_P", _drops);
            foreach (int k in new[] { _give, _take, _move, _place }) _cs.SetBuffer(k, "_Q", _sorted);
            foreach (int k in new[] { _place, _take }) _cs.SetBuffer(k, "_Order", _orderOf);
            if (_flecks != null) _cs.SetBuffer(_throw, "_P", _drops);
            _mat.SetBuffer("_P", _drops);
        }

        // Has liquid of this tap come out since the last Clear?
        private const int MaxFlecks = 32768;
        private ComputeBuffer _flecks, _fleckAt;
        private readonly float[] _splash = new float[MaxTaps];
        private int _splashLeft, _clock;   // steps until the last fleck is gone

        // Costs nothing until a tap wants it.
        private void ThrowSplash()
        {
            bool any = false;
            for (int i = 0; i < MaxTaps; i++) { _splash[i] = Taps[i].Splash; any |= Taps[i].Splash > 0 && Flowed(i); }
            if (any) _splashLeft = 60;
            if (_splashLeft <= 0) return;
            _splashLeft--;
            if (_flecks == null)
            {
                _throw = _cs.FindKernel("Throw"); _fly = _cs.FindKernel("Fly");
                _flecks = new ComputeBuffer(MaxFlecks, 32);
                _flecks.SetData(new float[MaxFlecks * 8]);
                _fleckAt = new ComputeBuffer(1, 4);
                _fleckAt.SetData(new uint[1]);
                foreach (int k in new[] { _throw, _fly }) _cs.SetBuffer(k, "_Flecks", _flecks);
                _cs.SetBuffer(_throw, "_FleckAt", _fleckAt); _cs.SetBuffer(_throw, "_P", _drops); _cs.SetBuffer(_throw, "_Taps", _tapInfo);
                _cs.SetBuffer(_fly, "_Shapes", _shapes);
                _cs.SetInt("_MaxFlecks", MaxFlecks);
                _mat.SetBuffer("_Flecks", _flecks);
            }
            (Meshes ?? _noMeshes).Bind(_cs, _map, _live, _fly, _fly, _fly);
            _cs.SetBuffer(_fly, "_Map", _map);
            _cs.Dispatch(_fly, MaxFlecks / 64, 1, 1);
            _cs.SetInt("_Seed", _seed);
            _cs.SetFloats("_Splash", _splash);
            if (any) _cs.Dispatch(_throw, Groups(Used), 1, 1);
        }

        private int _throw, _fly;

        public bool Flowed(int tap) { return (_flowed >> tap & 1) != 0; }

        private bool Mixed { get { return (_flowed & (_flowed - 1)) != 0; } }

        // Buffers for telling the liquids apart. A single tap never needs them, so they start with room for almost nothing.
        private void RoomForMixing(int cells)
        {
            if (_sticks != null) { _sticks.Release(); _whose.Release(); }
            _sticks = new ComputeBuffer(cells * 2, 4);
            _sticks.SetData(new int[cells * 2]);   // every step clears only what the one before has used
            _whose = new ComputeBuffer(cells * 8, 4);
            foreach (int k in new[] { _clear, _give, _take, _move, _grid }) _cs.SetBuffer(k, "_S", _sticks);
            foreach (int k in new[] { _splat, _noShares, _shares }) _cs.SetBuffer(k, "_W", _whose);
            if (cells == 1) return;
            _shareA = Atlas(RenderTextureFormat.ARGB32);
            _shareB = Atlas(RenderTextureFormat.ARGB32);
            _cs.SetTexture(_shares, "_ShareOutA", _shareA);
            _cs.SetTexture(_shares, "_ShareOutB", _shareB);
            _mat.SetTexture("_ShareA", _shareA);
            _mat.SetTexture("_ShareB", _shareB);
        }

        private static RenderTexture Atlas(RenderTextureFormat format)
        {
            var t = new RenderTexture(320, 320, 0, format, RenderTextureReadWrite.Linear) { dimension = TextureDimension.Tex3D, volumeDepth = 60, enableRandomWrite = true, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.Create();
            return t;
        }

        // ---- motion ----

        // Moves the liquid by real time in steps of 1/60 s. When the PC cannot keep up, the liquid slows down instead of stalling the studio.
        public void Advance(float seconds, IList<Solid> solids, int maxSteps)
        {
            _time += seconds;
            int steps = Mathf.FloorToInt(_time * 60 + 0.001f);
            if (steps <= 0) { if (!_asleep) Fill(); return; }
            _time = Mathf.Max(0, _time - steps / 60f);
            // With fewer steps than the time asks for, things still make their whole move, but must not hit the liquid harder than they really do.
            _pace = 60f * Mathf.Min(steps, maxSteps) / steps;
            steps = Mathf.Min(steps, maxSteps);
            if (Meshes != null) Meshes.Look(new Bounds(BoxCorner(1) + new Vector3(N[0], N[1], N[2]) * Dx / 2, new Vector3(N[0], N[1], N[2]) * Dx));
            if (Asleep(solids, steps)) return;
            if (Meshes != null && (Used > 0 || Taps.Any(t => t.Placed && t.Runs))) Meshes.Catch();
            foreach (Tap t in Taps)
            {
                if (!t.Known || (t.At - t.Old).magnitude > 0.3f) t.Old = t.At;
                t.Known = t.Placed && t.Runs;
                t.From = t.Old;
            }
            int count = Mathf.Min(solids.Count, MaxSolids);
            _posesNext.Clear();
            for (int i = 1; i <= steps; i++)
            {
                for (int j = 0; j < count; j++) _shapeData[j] = Describe(solids[j], (i - 1f) / steps, (float)i / steps);
                _shapes.SetData(_shapeData);
                _cs.SetInt("_ShapeCount", count);
                _cs.SetInt("_Holes", Holes(solids, count));
                if (Meshes != null) { _cs.SetFloat("_From", (i - 1f) / steps); _cs.SetFloat("_To", (float)i / steps); _cs.SetFloat("_PerFrame", _pace / 60 / steps); }
                Step((float)i / steps);
            }
            Fill();
            for (int j = 0; j < count; j++) _posesNext[solids[j].Key] = solids[j].Pose;
            Dictionary<int, Matrix4x4> swap = _poses;
            _poses = _posesNext;
            _posesNext = swap;
        }

        private static readonly Matrix4x4[] _holes = new Matrix4x4[MaxSolids];

        // For the shader of the shapes, which leaves the openings out of the orange shells.
        internal static void ShowHoles(IList<Solid> solids)
        {
            int n = 0;
            for (int i = 0; i < Mathf.Min(solids.Count, MaxSolids); i++) if (solids[i].Kind >= Kind.Hole) { _holes[n] = solids[i].Pose.inverse; _holes[n++].m30 = solids[i].Kind - Kind.Hole; }   // the last row is free: which form it has
            Shader.SetGlobalFloat("_CumpassHoleCount", n);
            if (n > 0) Shader.SetGlobalMatrixArray("_CumpassHoles", _holes);
        }

        internal static int Holes(IList<Solid> solids, int count)
        {
            int holes = 0;
            for (int j = 0; j < count; j++) if (solids[j].Kind >= Kind.Hole) holes |= 1 << j;
            return holes;
        }

        // What the picture is drawn from: how full each cell is. Between two steps the drops are taken where they have got to since the last one.
        private void Fill()
        {
            if (Used == 0) return;
            _ahead = _time;
            _cs.SetFloat("_Ahead", _ahead);
            if (Mixed) _cs.DispatchIndirect(_noShares, _args, 0);
            _cs.Dispatch(_splat, Groups(Used), 1, 1);
            _cs.DispatchIndirect(_field, _args, 0);
            if (Mixed) _cs.DispatchIndirect(_shares, _args, 0);
            _cs.DispatchIndirect(_clear, _args, 0);
        }

        private float _ahead;
        private MeshCatch _noMeshes;   // the shader wants something in every place
        private int _scene;
        private float _still, _look;
        private bool _asleep;

        // Liquid that has come to rest is not worked out any more, until a tap opens, a shape moves or a setting changes. Asked once a second, because the answer has to come back from the graphics card.
        private bool Asleep(IList<Solid> solids, int steps)
        {
            int scene = FloorY.GetHashCode() ^ Cap * 7 ^ Used * 31;
            bool open = false;
            foreach (Tap t in Taps)
            {
                open |= t.Placed && t.Runs;
                scene = scene * 31 + (t.Stiffness.GetHashCode() ^ t.Memory.GetHashCode() * 3 ^ t.Stick.GetHashCode() * 5 ^ t.Hold.GetHashCode() * 7 ^ t.Speed.GetHashCode() * 11 ^ (t.Placed ? t.At.GetHashCode() ^ t.Dir.GetHashCode() * 13 : 1));
            }
            if (!open && Meshes != null) scene = scene * 31 + Meshes.Pose();
            foreach (Solid s in solids) scene = scene * 31 + (s.Key ^ s.Pose.GetHashCode());
            if (open || scene != _scene || Used == 0) { _scene = scene; _still = _look = 0; _asleep = false; return false; }
            _still += steps / 60f;
            if (_asleep || _still < 4 || _still < _look) return _asleep;
            _look = _still + 1;
            var n = new uint[2];
            _cursor.SetData(n);
            _cs.Dispatch(_restless, Groups(Used), 1, 1);
            _cursor.GetData(n);
            return _asleep = n[1] <= n[0] / 10;
        }

        // Where the shape stands between two moments of its move from the last known pose. A jump over 30 cm counts as placed, not moved.
        private ShapeData Describe(Solid s, float from, float to)
        {
            Matrix4x4 old, a = s.Pose, b = s.Pose;
            // So does half a turn: halfway through, the shape would be flat and reach everywhere.
            if (_poses.TryGetValue(s.Key, out old) && ((Vector3)(old.GetColumn(3) - s.Pose.GetColumn(3))).magnitude < 0.3f && Mix(old, s.Pose, 0.5f).determinant / s.Pose.determinant > 0.1f)
            {
                b = Mix(old, s.Pose, from);
                a = Mix(old, s.Pose, to);
            }
            Matrix4x4 ia = a.inverse, ib = b.inverse;
            var d = new ShapeData { Kind = (int)s.Kind, A0 = ia.GetRow(0), A1 = ia.GetRow(1), A2 = ia.GetRow(2), B0 = ib.GetRow(0), B1 = ib.GetRow(1), B2 = ib.GetRow(2) };
            d.M0 = (a.GetRow(0) - b.GetRow(0)) * _pace;
            d.M1 = (a.GetRow(1) - b.GetRow(1)) * _pace;
            d.M2 = (a.GetRow(2) - b.GetRow(2)) * _pace;
            return d;
        }

        internal static Matrix4x4 Mix(Matrix4x4 a, Matrix4x4 b, float t)
        {
            var m = new Matrix4x4();
            for (int i = 0; i < 16; i++) m[i] = Mathf.Lerp(a[i], b[i], t);
            return m;
        }

        // part = how much of the way to the new tap places has passed
        private void Step(float part)
        {
            if (Most > _drops.count) RoomForDrops(MaxDrops);
            bool any = false;
            foreach (Tap t in Taps) any |= t.Placed && t.Runs && t.Speed > 0;
            Vector3 corner = BoxCorner(part), size = new Vector3(N[0], N[1], N[2]) * Dx;
            _cs.SetFloat("_Loose", Quality < 0 ? 1 : 0.5f);   // how unevenly the layers start: even ones look calmer, but big drops then tear sooner
            _cs.SetFloat("_Dx", Dx); _cs.SetFloat("_Gap", Gap); _cs.SetFloat("_Floor", FloorY); _cs.SetInt("_Cap", Most);
            if (_head >= Most) _head = 0;   // also while nothing flows, or a maximum raised again would bring back old drops
            Used = Mathf.Min(Used, Most);
            for (int i = 0; i < MaxTaps; i++)
            {
                Tap t = Taps[i];
                // Shut or taken away: what still waits inside the tap goes, or it would be left lying above it. Below 0 = shut just now, at the place of the last step.
                if (_tapData[i].Speed > 0 && !(t.Placed && t.Runs)) { _tapData[i].Speed *= -1; continue; }
                if (!t.Placed) { _tapData[i] = new TapData { At = Vector3.one * 1e6f, Dir = Vector3.down, G = t.Stiffness, Tau = t.Memory, Stick = Sticks(t), Drag = Drag(t) }; continue; }
                float speed = t.Runs ? t.Speed : 0, radius = RealRadius(t.Radius);
                Vector3 at = Vector3.Lerp(t.From, t.At, part), dir = t.Dir.normalized, inBox = at - corner;
                t.TooFar = Mathf.Min(inBox.x, inBox.y, inBox.z) < 3 * Dx || Mathf.Min(size.x - inBox.x, size.y - inBox.y, size.z - inBox.z) < 4 * Dx;
                // A held stream stays in the air longer, so a full sideways push from the tap would fling it out of the working space.
                Vector3 vel = Vector3.ClampMagnitude((at - t.Old) * _pace, 3) * (1 - 0.8f * t.Hold), old = t.Old;
                t.Old = at;
                _tapData[i] = new TapData { At = at, Speed = speed, Dir = dir, Radius = radius, Vel = vel, G = t.Stiffness, Tau = t.Memory, Stick = Sticks(t), Drag = Drag(t), Breakup = t.Breakup };
                if (speed <= 0 || t.TooFar) continue;
                if (t.DiscRadius != radius) MakeDisc(i, radius);
                t.Phase += speed / 60;
                int layers = Mathf.FloorToInt(t.Phase / Gap);
                t.Phase -= layers * Gap;
                // Drops wait in the mouth for up to two steps. More than a third of all at once would take the place of those before any is seen. The layers nearest to the mouth stay.
                int fit = Mathf.Min(layers, Mathf.Max(1, Most / 3 / t.PerLayer)), add = Mathf.Min(fit * t.PerLayer, Most / 3);
                if (add == 0) continue;
                if (_head >= Most) _head = 0;
                _cs.SetInt("_Tap", i); _cs.SetInt("_DiscAt", i * DiscSize); _cs.SetInt("_PerLayer", t.PerLayer);
                _cs.SetVector("_NozzleOld", old); _cs.SetVector("_Nozzle", at); _cs.SetVector("_Dir", dir); _cs.SetVector("_TapVel", vel); _cs.SetFloat("_Speed", speed);
                _cs.SetInt("_Start", _head); _cs.SetInt("_New", add); _cs.SetInt("_Seed", _seed); _cs.SetFloat("_Phase", t.Phase + (layers - fit) * Gap);
                _cs.Dispatch(_emit, Groups(add), 1, 1);
                _seed = (_seed + add) & 0xFFFFFF;
                Used = Mathf.Max(Used, Mathf.Min(_head + add, Most));
                _head = (_head + add) % Most;
                _flowed |= 1 << i;
            }
            if (Used == 0 && !any) return;
            if (Mixed && _shareA == null) RoomForMixing(_cells);

            _cs.SetVector("_Origin", corner);
            _mat.SetVector("_FieldAt", corner);
            _tapInfo.SetData(_tapData);
            _cs.SetInt("_Mixed", Mixed ? 1 : 0);
            _cs.SetFloat("_Stick", _tapData[Only].Stick); _cs.SetFloat("_StepShare", 40 / _scale / Steps); _cs.SetFloat("_Drag", _tapData[Only].Drag);
            int substeps = Steps;
            _cs.SetFloat("_Sound", Sound > 0 ? Sound : Sounds[Mathf.Max(0, Quality)]);
            _cs.SetFloat("_Calm", Quality > 1 ? 1 : 0.5f);   // long steps need drops to lose their spin at a wall
            _cs.SetFloat("_Dt", 1f / 60 / substeps);
            _clock = (_clock + 1) % 216000;
            _cs.SetInt("_Count", Used);
            if (Used == 0) return;

            int drops = Groups(Used);
            _cs.Dispatch(_inside, drops, 1, 1);
            _cs.Dispatch(_mark, drops, 1, 1);
            _live.SetCounterValue(0);
            _cs.Dispatch(_list, N[0] / 4 * N[1] / 4 / 64, N[2] / 4, 1);
            ComputeBuffer.CopyCount(_live, _args, 0);
            _cs.Dispatch(_limit, 1, 1, 1);
            _cs.SetInt("_MeshOn", Meshes != null ? 1 : 0);
            (Meshes ?? (_noMeshes ?? (_noMeshes = new MeshCatch(null, 1)))).Bind(_cs, _map, _live, _grid, _take, _move);
            if (Meshes != null) Meshes.Build(_cs, _args);
            _cursor.SetData(new uint[2]);
            _busy.SetCounterValue(0);
            _cs.Dispatch(_count, drops, 1, 1);
            _cs.DispatchIndirect(_order, _args, 0);
            _cs.Dispatch(_place, drops, 1, 1);
            ComputeBuffer.CopyCount(_busy, _busyArgs, 0);
            _cs.DispatchIndirect(_give, _busyArgs, 0);
            for (int i = 0; i < substeps; i++)
            {
                _cs.SetFloat("_Part", (i + 1f) / substeps);
                _cs.SetFloat("_Clock", (_clock + (i + 1f) / substeps) / 60);
                _cs.DispatchIndirect(_grid, _args, 0);
                _cs.DispatchIndirect(i < substeps - 1 ? _move : _take, _busyArgs, 0);
            }
            ThrowSplash();
        }

        private static int Groups(int drops) { return (drops + 63) / 64; }

        // The first tap that has flowed. As long as nothing is mixed, it is the only one.
        private int Only { get { for (int i = 0; i < MaxTaps; i++) if (Flowed(i)) return i; return 0; } }

        // Applied in every step, so with fewer steps each has to hold harder. Tuned at 40.
        private float Sticks(Tap t) { return 1 - Mathf.Pow(1 - t.Stick, 40 / _scale / Steps); }

        // A stream snaps when it falls much faster than it comes out, so the fall is limited to a multiple of the outflow speed. 0 = no limit.
        private static float Drag(Tap t) { return t.Hold > 0 ? 1 / (t.Speed * Mathf.Lerp(4, 1.15f, t.Hold)) : 0; }

        // Centred under the taps, or ahead of them when they point sideways. It stands on the floor when the taps are low enough, otherwise it hangs from the highest.
        private Vector3 BoxCorner(float part)
        {
            Vector3 low = Vector3.zero, high = low;
            float up = 0, width = (N[0] - 8) * Dx - _scale;
            bool any = false;
            foreach (Tap t in Taps)
            {
                if (!t.Placed) continue;
                Vector3 at = Vector3.Lerp(t.From, t.At, part), dir = t.Dir.normalized, ahead = at + new Vector3(dir.x, 0, dir.z) * _scale;
                Vector3 l = any ? Vector3.Min(low, ahead) : ahead, h = any ? Vector3.Max(high, ahead) : ahead;
                float u = any ? Mathf.Max(up, dir.y) : dir.y;
                // The first tap decides. One that is too far from it must not pull the box away from the liquid of the others.
                if (any && (h.x - l.x > width || h.z - l.z > width || Hangs(l.y, h.y, u) && (!Hangs(low.y, high.y, up) || l.y < Bottom(l.y, h.y, u) + 4 * Dx))) continue;
                low = l; high = h; up = u;
                any = true;
            }
            if (any) { _middle = (low + high) / 2; _low = low.y; _high = high.y; _up = up; }
            return new Vector3(Snap(_middle.x - N[0] * Dx / 2), Bottom(_low, _high, _up), Snap(_middle.z - N[2] * Dx / 2));
        }

        private bool Hangs(float low, float high, float up) { return high > FloorY + (N[1] - 4) * Dx - Above(up) || low < FloorY; }

        private float Bottom(float low, float high, float up) { return Hangs(low, high, up) ? high + Above(up) - N[1] * Dx : FloorY - 4 * Dx; }

        private float Above(float up) { return 0.15f + Mathf.Max(0, up) * _scale; }

        private float _low, _high, _up;

        private float Snap(float x) { return Mathf.Round(x / Dx) * Dx; }

        private void MakeDisc(int tap, float radius)
        {
            Tap t = Taps[tap];
            t.DiscRadius = radius;
            t.PerLayer = 0;
            if (radius == ThinRadius) _discData[tap * DiscSize + t.PerLayer++] = Vector2.zero;
            else for (float x = -radius; x <= radius; x += Gap)
                for (float y = -radius; y <= radius; y += Gap)
                    if (x * x + y * y <= radius * radius && t.PerLayer < DiscSize) _discData[tap * DiscSize + t.PerLayer++] = new Vector2(x, y);
            _disc.SetData(_discData);
        }

        // ---- picture ----

        public void Attach(Camera camera)
        {
            if (_camera == camera) return;
            if (_camera != null)
            {
                _camera.RemoveCommandBuffer(CameraEvent.AfterDepthTexture, _copyPass);
                _camera.RemoveCommandBuffer(CameraEvent.AfterDepthTexture, _depthPass);
                _camera.RemoveCommandBuffer(CameraEvent.AfterForwardAlpha, _colorPass);
                _camera.depthTextureMode = _oldDepthMode;
                _camera.forceIntoRenderTexture = _oldForce;
            }
            _camera = camera;
            if (camera == null) return;
            _oldDepthMode = camera.depthTextureMode;
            _oldForce = camera.forceIntoRenderTexture;
            camera.forceIntoRenderTexture = true;   // the screen itself is upside down compared with a picture
            camera.AddCommandBuffer(CameraEvent.AfterDepthTexture, _copyPass);
            camera.AddCommandBuffer(CameraEvent.AfterDepthTexture, _depthPass);
            // Last of all: many solid studio items, the basic shapes too, are drawn among the see-through ones and would be missing behind the liquid.
            camera.AddCommandBuffer(CameraEvent.AfterForwardAlpha, _colorPass);
        }

        public Light Sun;

        private readonly Vector4[] _kTint = new Vector4[MaxTaps], _kDeep = new Vector4[MaxTaps], _kSurf = new Vector4[MaxTaps], _kMore = new Vector4[MaxTaps];

        private void BeforeCamera(Camera camera)
        {
            if (camera != _camera) return;
            _copyPass.Clear();
            _depthPass.Clear();
            _colorPass.Clear();
            if (!Visible) return;
            camera.depthTextureMode |= DepthTextureMode.Depth;
            int w = camera.pixelWidth, h = camera.pixelHeight;
            if (_near == null || _behind.width != w || _behind.height != h || _half != (Quality < 1)) MakeTargets(w, h);

            Matrix4x4 view = camera.worldToCameraMatrix, raw = camera.projectionMatrix, proj = GL.GetGPUProjectionMatrix(raw, true);
            bool on = Sun != null && Sun.isActiveAndEnabled;
            Quaternion facing = on ? Sun.transform.rotation : Quaternion.Euler(50, 30, 0);
            Vector3 sun = facing * Vector3.forward, middle = new Vector3(_middle.x, Mathf.Max(FloorY, _high - 0.7f), _middle.z);
            float far = _scale * N[0] / 512;
            Matrix4x4 lightView = Matrix4x4.TRS(middle - sun * 4 * far, facing, new Vector3(1, 1, -1)).inverse;
            _mat.SetFloat("_Ortho", camera.orthographic ? 1 : 0);
            _mat.SetFloat("_Linear", QualitySettings.activeColorSpace == ColorSpace.Linear ? 1 : 0);
            _mat.SetVector("_Tan", new Vector4(1 / raw.m00, 1 / raw.m11, 1f / w, 1f / h));
            _mat.SetMatrix("_InvView", view.inverse);
            _mat.SetMatrix("_LV", lightView);
            _mat.SetVector("_LB", new Vector4(ShadowBox, 0, 0, 0));
            _mat.SetVector("_Sun", -sun);
            _mat.SetVector("_SunCol", on ? Color.Lerp(Color.white, Sun.color, 0.6f) * Mathf.Clamp(Sun.intensity, 0.3f, 1.3f) : Color.white);
            float shadow = 0;
            for (int i = 0; i < MaxTaps; i++)
            {
                Tap t = Taps[i];
                Color tint = t.ClearJelly ? t.Thin : t.Tint;
                _kTint[i] = new Vector4(tint.r, tint.g, tint.b, t.Thickness);
                _kDeep[i] = new Vector4(t.Deep.r, t.Deep.g, t.Deep.b, t.ClearJelly ? 1 : 0);
                // Size 0..1 runs from a pin-sharp dot to a broad sheen.
                _kSurf[i] = new Vector4(t.Gloss, Mathf.Exp(Mathf.Lerp(Mathf.Log(900), Mathf.Log(9), t.GlossSize)), t.Reflection, t.Refraction);
                _kMore[i] = new Vector4(t.Glow, t.Shadow, 0, 0);
                if (Flowed(i)) shadow = Mathf.Max(shadow, t.Shadow);
            }
            _mat.SetVectorArray("_KTint", _kTint); _mat.SetVectorArray("_KDeep", _kDeep); _mat.SetVectorArray("_KSurf", _kSurf); _mat.SetVectorArray("_KMore", _kMore);
            _mat.SetFloat("_Mixed", Mixed ? 1 : 0);
            _mat.SetFloat("_Only", Only);
            _mat.SetFloat("_Rays", Quality > 1 ? 2 : 1);
            _mat.SetFloat("_Half", _half ? 1 : 0);
            _mat.SetFloat("_Wide", Dx * 1.5f);
            _mat.SetFloat("_Cell", Dx);
            _mat.SetFloat("_Ahead", _ahead);

            _cs.SetFloats("_SeeView", Columns(view));
            _cs.SetFloats("_LightView", Columns(lightView));
            _cs.SetVector("_See", new Vector4(1 / raw.m00, 1 / raw.m11, camera.orthographic ? 1 : 0, 0));
            _cs.SetFloat("_LightBox", ShadowBox);
            _cs.Dispatch(_noEdges, 1, 1, 1);
            _cs.DispatchIndirect(_edges, _args, 0);
            _mat.SetBuffer("_Edge", _edge);
            RenderTexture before = RenderTexture.active;
            if (shadow > 0) Balls(_light, 0, lightView, GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(-ShadowBox, ShadowBox, -ShadowBox, ShadowBox, 0.01f, 8 * far), true), Color.white * 100);
            Balls(_thick, 1, view, proj, Color.clear);
            // Big enough to hold the whole surface: the search runs from the nearest ball to the end of the farthest.
            _mat.SetFloat("_Pad", 4 / raw.m11 / _near.height);
            Balls(_near, 0, view, proj, Color.white * 100, Dx * 1.5f);
            Balls(_far, 2, view, proj, Color.clear, Dx * 1.5f);
            _mat.SetFloat("_Pad", 0);
            _mat.SetTexture("_MainTex", _near);
            _mat.SetTexture("_Far", _far);
            Graphics.SetRenderTarget(new[] { _depth.colorBuffer, _normal.colorBuffer }, _depth.depthBuffer);
            GL.Clear(false, true, Color.clear);
            _mat.SetVector("_Around", Vector2.zero);
            _mat.SetPass(7);
            Graphics.DrawProcedural(MeshTopology.Triangles, 6);
            _mat.SetFloat("_R", DropRadius);
            _mat.SetTexture("_Fluid", _depth);
            _mat.SetTexture("_Normal", _normal);
            _mat.SetVector("_Step", new Vector2(1, 0));
            Soften(_thick, _thickSoft, 0.12f);
            _mat.SetVector("_Step", new Vector2(0.4f, 0.6f));
            Soften(_thickSoft, _thick, 0.01f);
            _mat.SetVector("_Around", Vector2.zero);
            RenderTexture.active = before;
            _mat.SetTexture("_Thick", _thick);

            // Blur effects read the depth picture, so the liquid has to be in it.
            // A buffer of its own: Unity goes back to the depth texture between buffers, which a buffer cannot do by itself.
            _copyPass.SetRenderTarget(_behind);
            _copyPass.DrawProcedural(Matrix4x4.identity, _mat, 8, MeshTopology.Triangles, 6);
            _mat.SetTexture("_Behind", _behind);
            _depthPass.DrawProcedural(Matrix4x4.identity, _mat, 4, MeshTopology.Triangles, 6);
            int copy = Shader.PropertyToID("_Scene");
            _colorPass.GetTemporaryRT(copy, w, h, 0, FilterMode.Bilinear, camera.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default);
            if (shadow > 0) _colorPass.DrawProcedural(Matrix4x4.identity, _mat, 5, MeshTopology.Triangles, 6);
            _colorPass.Blit(BuiltinRenderTextureType.CameraTarget, copy);
            _colorPass.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
            _colorPass.DrawProcedural(Matrix4x4.identity, _mat, 6, MeshTopology.Triangles, 6);
            if (_splashLeft > 0) _colorPass.DrawProcedural(Matrix4x4.identity, _mat, 9, MeshTopology.Triangles, 6, MaxFlecks);
            _colorPass.ReleaseTemporaryRT(copy);
        }

        private static float[] Columns(Matrix4x4 m)
        {
            var f = new float[16];
            for (int i = 0; i < 16; i++) f[i] = m[i];
            return f;
        }

        private void Soften(RenderTexture from, RenderTexture to, float around)
        {
            Graphics.SetRenderTarget(to);
            GL.Clear(false, true, Color.clear);
            _mat.SetTexture("_MainTex", from);
            _mat.SetVector("_Around", new Vector2(around, around));
            _mat.SetPass(3);
            Graphics.DrawProcedural(MeshTopology.Triangles, 6);
        }

        private void Balls(RenderTexture target, int pass, Matrix4x4 view, Matrix4x4 proj, Color clear, float radius = 0)
        {
            Graphics.SetRenderTarget(target);
            GL.Clear(false, true, clear);
            _mat.SetMatrix("_View", view);
            _mat.SetMatrix("_Proj", proj);
            _mat.SetFloat("_R", radius > 0 ? radius : DropRadius);
            _mat.SetPass(pass);
            Graphics.DrawProcedural(MeshTopology.Triangles, 6, Used);
        }

        private void MakeTargets(int w, int h)
        {
            ReleaseTargets();
            // Only the final surface needs every dot. The balls overlap thousands of times, so they are drawn at a quarter of the size.
            int sw = (w + 3) / 4, sh = (h + 3) / 4;
            _half = Quality < 1;
            int fw = _half ? (w + 1) / 2 : w, fh = _half ? (h + 1) / 2 : h;
            _near = Target(sw, sh, RenderTextureFormat.RFloat, FilterMode.Point);
            _far = Target(sw, sh, RenderTextureFormat.RFloat, FilterMode.Point);
            _depth = Target(fw, fh, RenderTextureFormat.RFloat, FilterMode.Point);
            _behind = Target(w, h, RenderTextureFormat.RFloat, FilterMode.Point);
            _thick = Target(sw, sh, RenderTextureFormat.RHalf, FilterMode.Bilinear);
            _thickSoft = Target(sw, sh, RenderTextureFormat.RHalf, FilterMode.Bilinear);
            _normal = Target(fw, fh, RenderTextureFormat.ARGBHalf, FilterMode.Bilinear);
        }

        private void ReleaseTargets()
        {
            foreach (RenderTexture t in new[] { _near, _far, _depth, _normal, _thick, _thickSoft, _behind })
                if (t != null) { t.Release(); UnityEngine.Object.Destroy(t); }
            _near = null;
        }

        private static RenderTexture Target(int w, int h, RenderTextureFormat format, FilterMode filter)
        {
            var t = new RenderTexture(w, h, 0, format, RenderTextureReadWrite.Linear) { filterMode = filter, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.Create();
            return t;
        }

        // Tests only: x, y, z, alive flag and speed of every drop.
        public float[] Read()
        {
            var raw = new float[_drops.count * 23];
            _drops.GetData(raw);
            return raw;
        }
    }
}
