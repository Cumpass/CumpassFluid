using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using ExtensibleSaveFormat;
using HarmonyLib;
using KKAPI.Studio.UI;
using KKAPI.Studio;
using KKAPI.Studio.SaveLoad;
using KKAPI.Utilities;
using Studio;
using UnityEngine;

namespace CumpassFluid
{
    // Studio side: which objects are the taps, the settings window, and feeding real time to the liquid.
    [BepInPlugin(GUID, "Cumpass Fluid", Version)]
    [BepInProcess("CharaStudio")]
    [BepInDependency("marco.kkapi")]
    public class CumpassFluidPlugin : BaseUnityPlugin
    {
        public const string GUID = "cumpass.fluid";
        public const string Version = "1.0.2";

        private class Preset
        {
            public string Name;
            public float Stiffness, Memory, Stick, Hold = 1;
        }

        private static readonly Preset[] Presets =
        {
            new Preset { Name = "Water", Stiffness = 0.04f, Memory = 0.01f, Stick = 0.05f, Hold = 0 },
            new Preset { Name = "Syrup", Stiffness = 0.8f, Memory = 0.012f, Stick = 0.3f },
            new Preset { Name = "Honey", Stiffness = 1.2f, Memory = 0.035f, Stick = 0.8f },
            new Preset { Name = "Slime", Stiffness = 1.4f, Memory = 0.22f, Stick = 0.5f },
            new Preset { Name = "Jelly", Stiffness = 2f, Memory = 1.2f, Stick = 0.6f },
            new Preset { Name = "Firm", Stiffness = Liquid.Firmest, Memory = 2, Stick = 0.6f }
        };

        private ConfigEntry<KeyboardShortcut> _openKey;
        private ConfigEntry<float> _size;
        private ConfigEntry<int> _quality;   // of this computer, so not in the scene
        private readonly Meter _meter = new Meter();
        private AssetBundle _bundle;
        private Liquid _liquid;
        private Ropes _ropes;   // a place in the list holds either a liquid or a rope
        private readonly ObjectCtrlInfo[] _taps = new ObjectCtrlInfo[Liquid.MaxTaps];   // same places as in Liquid.Taps
        private readonly bool?[] _checked = new bool?[Liquid.MaxTaps];   // the check mark in the workspace when last looked, null = not yet
        private readonly Transform[] _tapAt = new Transform[Liquid.MaxTaps];
        private int _sel;   // the tap whose settings are shown
        private string _defaults;
        private Dictionary<string, string> _usual;   // the same, by name
        private float _nextLook, _nextShapes, _sureUntil;
        private string _sureOf;
        private readonly string[] _names = new string[Liquid.MaxTaps];   // of taps that are not folders
        private int _tab;
        private bool _all;   // the page with what belongs to all taps
        private string _colour;   // the open colour row
        private float _dragSize;   // drop size while its slider is held, 0 = not held
        private string _presetName = "";
        private string[] _presetNames;   // null = read the folder again
        private Vector2 _scroll;
        private bool _scrolls;
        private float _tabHigh;
        private static CumpassFluidPlugin _me;
        private int _against = 1;   // what stops the liquid besides the floor: 0 nothing, 1 the Fluid shapes, 2 also characters, 3 everything
        private readonly HashSet<ObjectCtrlInfo> _off = new HashSet<ObjectCtrlInfo>();   // things the liquid goes through all the same
        private bool _mapOff;
        private MeshCatch _meshes;
        private float _nextThings;
        private int _people, _things;   // how many the liquid can run into, besides the shapes
        private bool _onMap;
        private bool _due;   // the liquid still has to be moved in this picture
        private readonly List<KeyValuePair<Transform, Liquid.Kind>> _shapes = new List<KeyValuePair<Transform, Liquid.Kind>>();
        private readonly List<Liquid.Solid> _solids = new List<Liquid.Solid>();
        private bool _frozen, _open;
        private ToolbarToggle _button;   // in the toolbar on the left of the studio. KKAPI calls this way of adding it outdated, but it works with older versions too
        private const float Wide = 300;
        private float _high;   // of the screen, in the units of the window
        private Rect _window = new Rect(-999, 60, Wide, 100);   // -999: not placed yet
        private string _status = "";

        private Liquid.Tap T { get { return _liquid.Taps[_sel]; } }

        private bool AnyTap { get { return _taps.Any(o => o != null); } }

        private bool IsRope(int i) { return _ropes.Has(i); }

        private bool Fluids { get { return _liquid.Visible || Enumerable.Range(0, Liquid.MaxTaps).Any(i => _taps[i] != null && !IsRope(i)); } }

        private void Awake()
        {
            _me = this;
            Harmony.CreateAndPatchAll(typeof(TypingPatch), GUID);
            StudioSaveLoadApi.RegisterExtraBehaviour<SceneData>(GUID);
            _size = Config.Bind("General", "Window size", 1f);
            _quality = Config.Bind("General", "Quality", 2, new ConfigDescription("-1 = lowest, 0 = low, 1 = medium, 2 = high", new AcceptableValueRange<int>(-1, 2)));
            Camera.onPreCull += BeforeCamera;
            _openKey = Config.Bind("General", "Open window", new KeyboardShortcut(KeyCode.J, KeyCode.LeftControl));
            var icon = new Texture2D(32, 32);
            icon.LoadImage(Packed("icon"));
            _button = CustomToolbarButtons.AddLeftToolbarToggle(icon, false, Open);
        }

        private bool _keys;   // Timeline is there

        // Not in Awake: only now are all plugins loaded.
        private void Start()
        {
            _keys = TimelineCompatibility.IsTimelineAvailable();
            if (_keys) Keys.Add(TapOf, NameIn, () => AnyTap, Clear);
            LeadOldItems();
        }

        private void LeadOldItems()
        {
            try { OldItems.Add(GUID); }
            catch (Exception e) { Logger.LogError(e); }   // a Sideloader that works differently must not stop the plugin
        }

        private Liquid.Tap TapOf(ObjectCtrlInfo o, bool rope)
        {
            int i = o == null ? -1 : Array.IndexOf(_taps, o);
            return i < 0 || IsRope(i) != rope ? null : _liquid.Taps[i];
        }

        private void OnDestroy()
        {
            _meter.Stop();
            Camera.onPreCull -= BeforeCamera;
            if (_ropes != null) NoMeshes();
            if (_ropes != null) _ropes.Dispose();
            if (_liquid != null) _liquid.Dispose();
            if (_bundle != null) _bundle.Unload(true);
        }

        // A file packed inside the dll.
        private static byte[] Packed(string name)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                var bytes = new byte[s.Length];
                int at = 0, n;
                while ((n = s.Read(bytes, at, bytes.Length - at)) > 0) at += n;
                return bytes;
            }
        }

        private void Open(bool open)
        {
            _open = open;
            if (open) Load();
            else Ui.MenuOpen = false;
        }

        // All liquid goes, and the ropes come out again.
        private void Clear()
        {
            if (_liquid == null) return;
            _liquid.Clear();
            _ropes.Restart();
        }

        // Nothing is loaded and no graphics memory is taken until the window is opened for the first time.
        private bool Load()
        {
            if (_liquid != null) return true;
            if (!SystemInfo.supportsComputeShaders) { _status = "This graphics card is not supported."; return false; }
            try
            {
                if (_bundle == null)
                    _bundle = AssetBundle.LoadFromMemory(Packed("cumpass_fluid"));
                _liquid = new Liquid(_bundle.LoadAsset<ComputeShader>("CumpassFluid"), _bundle.LoadAsset<Shader>("CumpassFluid"));
                _ropes = new Ropes(_bundle.LoadAsset<ComputeShader>("Rope"), _bundle.LoadAsset<Shader>("Rope"));
                Use(Presets[2]);   // honey
                _defaults = Settings.Write(_liquid, T, false);
                foreach (Liquid.Tap t in _liquid.Taps) Settings.Read(_liquid, t, _defaults, true);
                _usual = _defaults.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries).ToDictionary(l => l.Split('=')[0], l => l.Split('=')[1]);
                return true;
            }
            catch (Exception e)
            {
                Logger.LogError(e);
                if (_ropes != null) _ropes.Dispose();
                if (_liquid != null) _liquid.Dispose();
                _ropes = null;
                _liquid = null;   // or every picture would go on with half of it
                _status = "Could not load the fluid. Check the log.";
                return false;
            }
        }

        // ---- saving ----

        // What the open scene brought along while the fluid could not be loaded. It is saved again as it was, or the scene would lose it.
        private PluginData _kept;

        // The taps, whether they flow and all settings go into the scene file. The liquid itself starts over.
        private class SceneData : SceneCustomFunctionController
        {
            protected override void OnSceneSave()
            {
                CumpassFluidPlugin p = _me;
                if (p._liquid == null || !p.AnyTap) { SetExtendedData(p._kept); return; }
                var d = new PluginData { version = 2 };
                int n = 0;
                for (int i = 0; i < Liquid.MaxTaps; i++)
                {
                    if (p._tapAt[i] == null) continue;
                    d.data["tap" + n] = p._taps[i].GetSceneId();
                    d.data["flow" + n] = p._liquid.Taps[i].Open;
                    d.data["settings" + n] = Settings.Write(p._liquid, p._liquid.Taps[i], false);
                    if (p.IsRope(i)) d.data["rope" + n] = true;
                    if (p._names[i] != null) d.data["name" + n] = p._names[i];
                    n++;
                }
                d.data["collide"] = p._against > 0;   // read by versions before 0.12.0
                d.data["against"] = p._against;
                d.data["off"] = string.Join(",", Studio.Studio.Instance.dicObjectCtrl.Values.Where(p._off.Contains).Select(o => o.GetSceneId().ToString()).ToArray());
                d.data["mapOff"] = p._mapOff;
                SetExtendedData(d);
            }

            protected override void OnSceneLoad(SceneOperationKind operation, KKAPI.Utilities.ReadOnlyDictionary<int, ObjectCtrlInfo> loaded)
            {
                CumpassFluidPlugin p = _me;
                // A scene added to the open one brings its taps along, but leaves floor, drop size and maximum alone when taps are already there.
                bool add = operation == SceneOperationKind.Import && p.AnyTap;
                if (operation != SceneOperationKind.Import) { p.Fresh(); p._kept = null; }
                p._nextList = 0;
                PluginData d = operation == SceneOperationKind.Clear ? null : GetExtendedData();
                if (d == null) return;
                if (d.version == 1)   // one tap, before 0.7.0
                    foreach (string n in new[] { "tap", "flow", "settings" })
                    {
                        object old;
                        if (d.data.TryGetValue(n, out old)) d.data[n + 0] = old;
                    }
                for (int i = 0; i < Liquid.MaxTaps; i++)
                {
                    object tap, flow, settings, name, rope;
                    ObjectCtrlInfo o;
                    if (!d.data.TryGetValue("tap" + i, out tap) || !loaded.TryGetValue(Whole(tap, -1), out o) || o == null) continue;
                    if (!p.Load()) { if (operation == SceneOperationKind.Load) p._kept = d; break; }
                    if (!p.AddTap(o, d.data.TryGetValue("rope" + i, out rope) && rope is bool && (bool)rope)) break;
                    Settings.Read(p._liquid, p.T, p._defaults, add);
                    if (d.data.TryGetValue("settings" + i, out settings) && settings is string) Settings.Read(p._liquid, p.T, (string)settings, add);
                    if (d.data.TryGetValue("name" + i, out name)) { p._names[p._sel] = name as string; p.Number(p._sel); }
                    p.T.Open = !d.data.TryGetValue("flow" + i, out flow) || !(flow is bool) || (bool)flow;
                }
                object collide, against, off;
                if (d.data.TryGetValue("off", out off) && off is string)
                    foreach (string id in ((string)off).Split(','))
                    {
                        int n;
                        ObjectCtrlInfo o;
                        if (int.TryParse(id, out n) && loaded.TryGetValue(n, out o) && o != null) p._off.Add(o);
                    }
                p._nextLook = p._nextShapes = p._nextThings = 0;
                if (add || !p.AnyTap) return;
                p._mapOff = d.data.TryGetValue("mapOff", out off) && off is bool && (bool)off;
                p._against = d.data.TryGetValue("against", out against) && Whole(against, -1) >= 0 ? Mathf.Min(Whole(against, -1), 3) : d.data.TryGetValue("collide", out collide) && collide is bool && !(bool)collide ? 0 : 1;
                p._frozen = false;
                p._sel = Array.FindIndex(p._taps, t => t != null);
            }
        }

        // Numbers come back from a scene file in the smallest type that holds them, and from a damaged one as anything.
        private static int Whole(object saved, int otherwise)
        {
            try { return saved is IConvertible ? Convert.ToInt32(saved) : otherwise; }
            catch (Exception) { return otherwise; }
        }

        private static string PresetFolder { get { return Path.Combine(Paths.ConfigPath, "CumpassFluid"); } }

        private static string PresetFile(string name) { return Path.Combine(PresetFolder, name + ".txt"); }

        private void ListPresets()
        {
            _presetNames = Directory.Exists(PresetFolder) ? Directory.GetFiles(PresetFolder, "*.txt").Select(f => Path.GetFileNameWithoutExtension(f)).OrderBy(n => n).ToArray() : new string[0];
        }

        private void MyPresets()
        {
            if (_presetNames == null) ListPresets();
            foreach (string n in _presetNames)
            {
                bool sure = Asked("delete " + n);
                int pressed = Ui.Item(n, sure ? "Sure?" : "Delete", sure);
                if (pressed == 1) Files(() => { Settings.Read(_liquid, T, File.ReadAllText(PresetFile(n)), true); _presetName = n; _status = "'" + n + "' applied."; });
                if (pressed == 2 && Sure("delete " + n)) Files(() => { File.Delete(PresetFile(n)); _status = "'" + n + "' deleted."; });
            }
            string name = new string(_presetName.Where(c => !Path.GetInvalidFileNameChars().Contains(c)).ToArray()).Trim(' ', '.');
            bool exists = _presetNames.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)), again = exists && Asked("save " + name);
            if (Ui.Entry("preset", ref _presetName, "New preset name", again ? "Replace?" : "Save", again) && name != "" && (!exists || Sure("save " + name)))
                Files(() => { Directory.CreateDirectory(PresetFolder); File.WriteAllText(PresetFile(name), Settings.Write(_liquid, T, true)); _status = "'" + name + "' saved."; });
        }

        private void Files(Action work)
        {
            try { work(); }
            catch (Exception e) { Logger.LogError(e); _status = "Could not access the preset file. Check the log."; }
            GUIUtility.keyboardControl = 0;
            ListPresets();
            _window.height = 0;
        }

        // For what cannot be taken back: true only for the second press within 3 seconds.
        private bool Sure(string what)
        {
            bool sure = Asked(what);
            _sureOf = sure ? null : what;
            _sureUntil = Time.unscaledTime + 3;
            return sure;
        }

        private bool Asked(string what) { return _sureOf == what && Time.unscaledTime < _sureUntil; }

        // Flow, material and colour of the chosen tap back to the first values.
        private void ResetSettings()
        {
            Settings.Read(_liquid, T, _defaults, true);
            GUIUtility.keyboardControl = 0;
        }

        private void Use(Preset p)
        {
            T.Stiffness = p.Stiffness;
            T.Memory = p.Memory;
            T.Stick = p.Stick;
            T.Hold = p.Hold;
            T.Texture = Array.IndexOf(Presets, p);
        }

        private void Update()
        {
            if (!StudioAPI.StudioLoaded) return;
            if (!_typing && _openKey.Value.IsDown()) Open(!_open);
            if (_button.Value != _open) _button.Value = _open;
            if (_liquid == null) return;
            if (_open) FollowStudio();
            if (_open && _all) _meter.Tick(CanMeasure);
            else _meter.Stop();
        }

        private bool CanMeasure { get { return (_liquid.Visible || _ropes.Any) && !_frozen && Time.timeScale > 0 && Time.captureFramerate == 0; } }

        // Late, so animation and Timeline have already moved the tap this frame.
        private void LateUpdate()
        {
            _due = false;
            // Also before the window was ever opened, for the openings to be seen while the shapes are placed.
            if (!StudioAPI.StudioLoaded) return;
            if (Time.unscaledTime > _nextShapes) { _nextShapes = Time.unscaledTime + 0.5f; FindShapes(); }
            _solids.Clear();
            foreach (KeyValuePair<Transform, Liquid.Kind> p in _shapes)
                if (p.Key != null && Mathf.Abs(p.Key.localToWorldMatrix.determinant) > 1e-9f) _solids.Add(new Liquid.Solid { Key = p.Key.GetInstanceID(), Kind = p.Value, Pose = p.Key.localToWorldMatrix });
            Liquid.ShowHoles(_solids);
            if (_liquid == null) return;
            // The object was deleted or another scene was loaded.
            bool had = AnyTap;
            for (int i = 0; i < Liquid.MaxTaps; i++) if (_taps[i] != null && _tapAt[i] == null) RemoveTap(i);
            if (had && !AnyTap) _liquid.Clear();
            FollowChecks();
            if (!AnyTap && !_liquid.Visible) { _liquid.Attach(null); NoMeshes(); return; }

            if (Time.unscaledTime > _nextLook)
            {
                _nextLook = Time.unscaledTime + 0.5f;
                _liquid.Sun = FindObjectsOfType<Light>().Where(l => l.type == LightType.Directional && l.isActiveAndEnabled).OrderByDescending(l => l.intensity).FirstOrDefault();
            }
            _liquid.Attach(_meter.Hide || !Fluids ? null : Camera.main);
            _ropes.Show(_liquid.Taps, _liquid.Sun, !_meter.Hide);
            if (_frozen || _meter.Hide) return;
            if (_against == 0) _solids.Clear();
            if (_against > 1) { if (_meshes == null && Fluids || _ropes.Meshes == null && _ropes.Any || Time.unscaledTime > _nextThings) FindThings(); }
            else NoMeshes();
            _liquid.Quality = _quality.Value;
            for (int i = 0; i < Liquid.MaxTaps; i++)
            {
                Liquid.Tap t = _liquid.Taps[i];
                t.Placed = _tapAt[i] != null && !IsRope(i);
                if (_tapAt[i] == null) continue;
                Vector3 at = _tapAt[i].position, dir = -_tapAt[i].up;
                float sum = at.x + at.y + at.z + dir.x + dir.y + dir.z;
                if (float.IsNaN(sum) || float.IsInfinity(sum)) continue;   // one such place would stay in the liquid for good
                t.At = at;
                t.Dir = dir;
            }
            _due = true;
            if (_meshes == null && _ropes.Meshes == null) Move();
        }

        // A folder's check mark in the workspace and the switch in the window are one and the same. Anything else, a character for example, only stops the flow
        // when it is hidden: switching the liquid off must not hide it. A hidden parent stops the flow too, and leaves the switch as it is.
        private void FollowChecks()
        {
            for (int i = 0; i < Liquid.MaxTaps; i++)
            {
                if (_taps[i] == null) continue;
                Liquid.Tap t = _liquid.Taps[i];
                TreeNodeObject node = _taps[i].treeNodeObject, hidden = null;
                for (TreeNodeObject n = node.parent; n != null; n = n.parent) if (!n.visible) hidden = n;
                t.Shown = hidden == null;
                if (!(_taps[i] is OCIFolder)) { t.Shown &= node.visible; continue; }
                if (_checked[i] == null) t.Open &= node.visible;
                else if (_checked[i] != node.visible) t.Open = node.visible;
                if (node.visible != t.Open)
                {
                    node.SetVisible(t.Open);
                    if (hidden != null) hidden.ResetVisible();   // the line above also shows what lies in the folder
                }
                _checked[i] = t.Open;
            }
        }

        // The skins of this picture are ready only now. In LateUpdate they would be those of the picture before.
        private void BeforeCamera(Camera c)
        {
            if (_due && c == Camera.main) Move();
        }

        private readonly Pace _pace = new Pace();

        private void Move()
        {
            _due = false;
            // A recorder sets a fixed frame rate and waits for every frame, so then all steps are made.
            int most = Time.captureFramerate > 0 ? 8 : _quality.Value > 0 ? _pace.Most(Time.deltaTime) : 1;   // on low, a slow computer gets slower liquid instead of fewer pictures
            _liquid.Advance(Time.deltaTime, _solids, most);
            _ropes.Advance(Mathf.Min(Time.deltaTime, Time.captureFramerate > 0 ? 0.1f : 0.05f), _liquid.Taps, _liquid.FloorY, _solids);
        }

        // The four CUMPASS "Fluid" items carry a part with this name. Hiding an item with the studio eye icon keeps it solid.
        private void FindShapes()
        {
            _shapes.Clear();
            if (_off.Count > 0) _off.IntersectWith(Studio.Studio.Instance.dicObjectCtrl.Values);   // deleted ones
            foreach (OCIItem item in Studio.Studio.Instance.dicObjectCtrl.Values.OfType<OCIItem>())
            {
                if (item.objectItem == null || _off.Contains(item)) continue;
                foreach (Transform t in item.objectItem.transform)
                    foreach (Liquid.Kind k in Kinds)
                        if (t.name == "FluidShape_" + k.ToString().ToLowerInvariant()) _shapes.Add(new KeyValuePair<Transform, Liquid.Kind>(t, k));
            }
        }

        private static bool IsShape(OCIItem item)
        {
            foreach (Transform t in item.objectItem.transform) if (t.name.StartsWith("FluidShape_")) return true;
            return false;
        }

        // For the list in the window: everything the present choice under Collision takes in, switched off or not. null = the map.
        private readonly List<ObjectCtrlInfo> _listed = new List<ObjectCtrlInfo>();
        private readonly List<string> _rows = new List<string>();
        private readonly List<bool> _rowOn = new List<bool>(), _rowMarked = new List<bool>();
        private bool _listOpen;
        private float _nextList;

        private void ListThings()
        {
            int before = _rows.Count;
            if (Time.unscaledTime > _nextList)
            {
                _nextList = Time.unscaledTime + 1;
                var found = new List<KeyValuePair<int, ObjectCtrlInfo>>();   // characters, shapes, the rest
                foreach (ObjectCtrlInfo o in Studio.Studio.Instance.dicObjectCtrl.Values)
                {
                    var item = o as OCIItem;
                    if (o is OCIChar) { if (_against > 1) found.Add(new KeyValuePair<int, ObjectCtrlInfo>(0, o)); }
                    else if (item == null || item.objectItem == null) continue;
                    else if (IsShape(item)) found.Add(new KeyValuePair<int, ObjectCtrlInfo>(1, o));
                    else if (_against > 2 && !_taps.Contains(o) && item.objectItem.GetComponentsInChildren<Renderer>(true).Any(r => r is SkinnedMeshRenderer || r is MeshRenderer)) found.Add(new KeyValuePair<int, ObjectCtrlInfo>(2, o));
                }
                _listed.Clear();
                _listed.AddRange(found.OrderBy(f => f.Key).ThenBy(f => f.Value.treeNodeObject.textName).Select(f => f.Value));
                if (_against > 2 && Studio.Map.Instance != null && Studio.Map.Instance.mapRoot != null) _listed.Add(null);
            }
            _listed.RemoveAll(o => o != null && o.treeNodeObject == null);   // deleted since
            _rows.Clear(); _rowOn.Clear(); _rowMarked.Clear();
            if (_listed.Count > 1) { _rows.Add("All"); _rowOn.Add(!_listed.Any(IsOff)); _rowMarked.Add(false); }
            ObjectCtrlInfo[] selected = Studio.Studio.Instance.treeNodeCtrl.selectObjectCtrl;
            foreach (ObjectCtrlInfo o in _listed)
            {
                _rows.Add(o == null ? "Map" : o.treeNodeObject.textName);
                _rowOn.Add(!IsOff(o));
                _rowMarked.Add(o != null && selected.Contains(o));
            }
            if (_rows.Count != before) _window.height = 0;
        }

        private bool IsOff(ObjectCtrlInfo o) { return o == null ? _mapOff : _off.Contains(o); }

        private void SwitchThing(int row)
        {
            bool on = !_rowOn[row];
            foreach (ObjectCtrlInfo o in _rows.Count == _listed.Count ? _listed.Skip(row).Take(1) : row == 0 ? _listed : _listed.Skip(row - 1).Take(1))
                if (o == null) _mapOff = !on;
                else if (on) _off.Remove(o);
                else _off.Add(o);
            _nextLook = _nextShapes = _nextThings = 0;
        }

        private void NoMeshes()
        {
            if (_ropes.Meshes != null) { _ropes.Meshes.Dispose(); _ropes.Meshes = null; }
            if (_meshes == null) return;
            _liquid.Meshes = null;
            _meshes.Dispose();
            _meshes = null;
        }

        // Everything the liquid could run into, characters first. Objects used as a tap are left out, or they would block their own liquid.
        private void FindThings()
        {
            _nextThings = Time.unscaledTime + 1;
            var shader = _bundle.LoadAsset<Shader>("MeshCatch");
            if (_meshes == null && Fluids) _liquid.Meshes = _meshes = new MeshCatch(shader);
            if (_ropes.Meshes == null && _ropes.Any) _ropes.Meshes = new MeshCatch(shader, 1, false);
            var roots = new Dictionary<Transform, bool>();   // false = left out
            var order = new List<Transform>();
            foreach (ObjectCtrlInfo o in Studio.Studio.Instance.dicObjectCtrl.Values.OrderBy(o => o is OCIChar ? 0 : 1))
            {
                var person = o as OCIChar;
                var item = o as OCIItem;
                Transform root = person != null ? person.charInfo != null ? person.charInfo.transform : null : item != null && item.objectItem != null ? item.objectItem.transform : null;
                if (root == null || roots.ContainsKey(root)) continue;
                roots[root] = !_off.Contains(o) && (person != null || _against > 2 && !_taps.Contains(o) && !IsShape(item));
                order.Add(root);
            }
            GameObject map = _against > 2 && Studio.Map.Instance != null ? Studio.Map.Instance.mapRoot : null;
            if (map != null && !roots.ContainsKey(map.transform)) { roots[map.transform] = !_mapOff; order.Add(map.transform); }
            var all = new List<Renderer>();
            var items = new HashSet<Renderer>();
            foreach (Transform root in order)
            {
                if (!roots[root]) continue;
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (!(r is SkinnedMeshRenderer || r is MeshRenderer) || r.name.Contains("shadowcaster")) continue;
                    // An object that hangs on another one is found with both, but belongs to the nearer.
                    Transform t = r.transform;
                    while (t != null && !roots.ContainsKey(t)) t = t.parent;
                    if (t != root) continue;
                    all.Add(r);
                    if ((map == null || root != map.transform) && root.GetComponent<ChaControl>() == null) items.Add(r);
                }
            }
            foreach (MeshCatch m in new[] { _meshes, _ropes.Meshes }) if (m != null) m.Use(all, items);
            // What the window says about it.
            var met = new HashSet<Transform>();
            foreach (Renderer r in all)
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                Transform t = r.transform;
                while (!roots.ContainsKey(t)) t = t.parent;
                met.Add(t);
            }
            _onMap = map != null && met.Remove(map.transform);
            _people = met.Count(t => t.GetComponent<ChaControl>() != null);
            _things = met.Count - _people;
        }

        private static readonly Liquid.Kind[] Kinds = { Liquid.Kind.Cube, Liquid.Kind.Sphere, Liquid.Kind.Cylinder, Liquid.Kind.Hoop, Liquid.Kind.Bowl, Liquid.Kind.Hole, Liquid.Kind.HoleCube, Liquid.Kind.HoleSphere };

        private static ObjectCtrlInfo Selected()
        {
            return Studio.Studio.Instance.treeNodeCtrl.selectObjectCtrl.FirstOrDefault();
        }

        private ObjectCtrlInfo _picked;   // what was selected in the studio when last looked

        // Choosing in the window also chooses in the studio, so the object can be moved at once.
        private void SelectInStudio(ObjectCtrlInfo o)
        {
            if (Selected() != o || Studio.Studio.Instance.treeNodeCtrl.selectObjectCtrl.Length > 1) Studio.Studio.Instance.treeNodeCtrl.SelectSingle(o.treeNodeObject, false);
            _picked = o;
        }

        // And the other way round. Not while a name is typed, or it would go to another liquid.
        private void FollowStudio()
        {
            if (_typing) return;
            ObjectCtrlInfo o = Selected();
            if (o == _picked) return;
            _picked = o;
            int i = o == null ? -1 : Array.IndexOf(_taps, o);
            if (i < 0 || i == _sel) return;
            _sel = i;
            _status = "";
            _window.height = 0;
        }

        private void MakeTap(bool rope = false)
        {
            OCIFolder folder = AddObjectFolder.Add();
            folder.name = rope ? RopeName : FolderName;
            folder.guideObject.changeAmount.pos = new Vector3(0, 1.2f, 0);
            if (AddTap(folder, rope)) SelectInStudio(folder);
        }

        // Takes the first free place, if possible one whose colour no liquid is using any more. A new tap starts as a copy of the chosen one.
        private bool AddTap(ObjectCtrlInfo o, bool rope)
        {
            _status = "";
            int at = Array.IndexOf(_taps, o);
            if (at < 0)
            {
                at = Enumerable.Range(0, Liquid.MaxTaps).Where(i => _taps[i] == null).OrderBy(i => _liquid.Flowed(i) ? 1 : 0).DefaultIfEmpty(-1).First();
                if (at < 0) { _status = "You can use up to " + Liquid.MaxTaps + " fluids and ropes."; return false; }
                if (AnyTap && at != _sel) Settings.Read(_liquid, _liquid.Taps[at], Settings.Write(_liquid, T, true), true);
                _taps[at] = o;
                _names[at] = null;
                _checked[at] = null;
                _tapAt[at] = o.guideObject.transformTarget;
                _liquid.Taps[at].Open = true;
                if (rope) _ropes.Add(at);
                Number(at);
                if (_keys) TimelineCompatibility.RefreshInterpolablesList();
            }
            else if (IsRope(at) != rope) _status = "This object already has a " + (rope ? "fluid." : "rope.");
            _sel = at;
            _window.height = 0;
            return true;
        }

        // The object itself stays in the scene, and so does the liquid that has come out.
        private void RemoveTap(int i)
        {
            _taps[i] = null;
            _tapAt[i] = null;
            _names[i] = null;
            _liquid.Taps[i].Placed = false;
            _ropes.Remove(i);
            if (_keys) TimelineCompatibility.RefreshInterpolablesList();
            if (_sel == i) _sel = Mathf.Max(0, Array.FindIndex(_taps, o => o != null));
            _window.height = 0;
        }

        // Another scene must not take over what was set in the one before.
        private void Fresh()
        {
            RemoveAll();
            _off.Clear();
            _mapOff = false;
            _against = 1;
            _dragSize = 0;
            if (_liquid != null) foreach (Liquid.Tap t in _liquid.Taps) Settings.Read(_liquid, t, _defaults, false);
        }

        private void RemoveAll()
        {
            if (_liquid == null) return;
            for (int i = 0; i < Liquid.MaxTaps; i++) RemoveTap(i);
            _liquid.Clear();
            _frozen = false;
        }

        // ---- window ----

        // HideAllUI (Space) switches off the studio's own canvases by name and knows no other windows, so this one goes by the main menu.
        private GameObject _mainMenu;
        private bool StudioHidden
        {
            get
            {
                if (_mainMenu == null) _mainMenu = GameObject.Find("Canvas Main Menu");   // finds only what is active, so it is null or was seen
                return _mainMenu != null && !_mainMenu.activeInHierarchy;
            }
        }

        private void OnGUI()
        {
            if (!_open || StudioHidden) { _typing = false; return; }
            // Everything is laid out for a small screen and then enlarged as a whole, so it looks the same at every resolution.
            Ui.Prepare();
            GUISkin skin = GUI.skin;
            GUI.skin = Ui.Skin;
            float scale = Screen.height / 830f * Mathf.Clamp(_size.Value, 0.6f, 2);
            Matrix4x4 before = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            _high = Screen.height / scale;
            if (_window.x == -999) _window.x = Screen.width * 0.8f / scale - Wide;   // beside the Workspace: free of the lists of the add menu and of the middle, where a new fluid appears
            _window.x = Mathf.Clamp(_window.x, 60 - _window.width, Screen.width / scale - 60);
            _window.y = Mathf.Clamp(_window.y, 0, _high - 40);
            _window = GUILayout.Window(740118232, _window, Draw, "", GUILayout.Width(Wide));
            Event e = Event.current;
            if (_typing && (e.type == EventType.MouseDown && !_window.Contains(e.mousePosition) || e.type == EventType.KeyDown && e.keyCode == KeyCode.Return)) GUIUtility.keyboardControl = 0;
            GUI.matrix = before;
            GUI.skin = skin;
            IMGUIUtils.EatInputInRect(new Rect(_window.x * scale, _window.y * scale, _window.width * scale, _window.height * scale));
        }

        private void Draw(int id)
        {
            var all = new Rect(0, 0, _window.width, _window.height);
            _typing = GUIUtility.keyboardControl != 0 && GUI.GetNameOfFocusedControl().StartsWith(Ui.TextField);
            bool menu = Ui.MenuOpen;
            if (menu && Event.current.type != EventType.Repaint) Menu(all);
            Ui.Window(all);
            Rect top = GUILayoutUtility.GetRect(10, 28, GUILayout.ExpandWidth(true));
            if (Ui.Sign(new Rect(top.xMax - 22, top.y + 3, 22, 22), Ui.Icon.Close, "Close")) Open(false);
            if (_liquid == null) Ui.Say(_status, Ui.Ink);
            else
            {
                if (Ui.Sign(new Rect(top.xMax - 45, top.y + 3, 22, 22), Ui.Icon.More, "More")) { Ui.MenuOpen = true; _adding = false; }
                if (Ui.Sign(new Rect(top.xMax - 68, top.y + 3, 22, 22), Ui.Icon.Gear, _all ? "Back to fluid settings" : "Global settings: quality, collision, particles", _all)) { _all = !_all; Turned(); }
                Controls(top);
            }
            if (menu && Ui.MenuOpen && Event.current.type == EventType.Repaint) Menu(all);
            Ui.ShowTip(all);
            if (!Ui.MenuOpen) GUI.DragWindow(new Rect(0, 0, _window.width, 88));
        }

        private void Resize(float by) { _size.Value = Mathf.Clamp(Mathf.Round((_size.Value + by) * 10) / 10, 0.6f, 2); }

        private bool _adding;   // the open menu is the one of the plus sign
        private static readonly string[] Kindly = { "New fluid", "New rope" };

        private void Menu(Rect window)
        {
            if (_adding)
            {
                int kind = Ui.Menu(window, Kindly, -1, 12);
                if (!Ui.MenuOpen) _adding = false;
                if (kind < 0) return;
                Ui.MenuOpen = _adding = false;
                MakeTap(kind == 1);
                return;
            }
            string size = "Window size|" + (_size.Value * 100).ToString("0") + "%", again = "Press again to confirm";
            bool tap = !_all && _taps[_sel] != null;
            string[] lines = tap ? new[] { Asked("reset") ? again : IsRope(_sel) ? "Reset this rope" : "Reset this fluid", size, "Delete" } : _all ? new[] { Asked("reset global") ? again : "Reset global settings", size } : new[] { size };
            int n = Ui.Menu(window, lines, tap ? 2 : -1);
            if (n < -1) Resize(n % 2 == 0 ? -0.1f : 0.1f);
            if (n < 0) return;
            string what = lines[n];
            bool stay = false;
            if (what == "Delete") RemoveTap(_sel);
            else if (_all) { if (Sure("reset global")) ResetGlobal(); else stay = true; }
            else if (Sure("reset")) ResetSettings();
            else stay = true;
            Ui.MenuOpen = stay;
        }

        private const string FolderName = "Fluid Tap", RopeName = "Rope";

        // A folder carries its name itself, so the studio shows and saves it. Other objects get theirs from this window.
        private string NameOf(int i)
        {
            var folder = _taps[i] as OCIFolder;
            return folder != null ? folder.name : _names[i];
        }

        private string NameIn(ObjectCtrlInfo o)
        {
            int i = Array.IndexOf(_taps, o);
            return i < 0 ? o.treeNodeObject.textName : NameOf(i);
        }

        // A name nobody has chosen becomes "Fluid 1", "Rope 1" and so on, for a folder in the workspace too. A scene added to the open one can bring a number that is already taken.
        private void Number(int i)
        {
            string own = NameOf(i), word = IsRope(i) ? "Rope " : "Fluid ";
            bool ours = !string.IsNullOrEmpty(own) && System.Text.RegularExpressions.Regex.IsMatch(own, "^(Fluid|Rope) [0-9]+$");
            if (!string.IsNullOrEmpty(own) && own != FolderName && own != RopeName && !(ours && (!own.StartsWith(word) || Enumerable.Range(0, Liquid.MaxTaps).Any(j => j != i && _taps[j] != null && NameOf(j) == own)))) return;
            var taken = new HashSet<string>(Studio.Studio.Instance.dicObjectCtrl.Values.OfType<OCIFolder>().Where(f => f != _taps[i]).Select(f => f.name).Concat(_names.Where((n, j) => j != i && n != null)));
            int k = 1;
            while (taken.Contains(word + k)) k++;
            SetName(i, word + k);
        }

        private void SetName(int i, string name)
        {
            var folder = _taps[i] as OCIFolder;
            if (folder != null) folder.name = name;
            else _names[i] = name;
        }

        private void Rename(int i, string name)
        {
            name = name.Trim();
            if (name == NameOf(i)) return;
            SetName(i, name);
            if (name == "") Number(i);
            if (_keys) TimelineCompatibility.RefreshInterpolablesList();
        }

        private readonly Color[] _dots = new Color[Liquid.MaxTaps];
        private readonly bool[] _running = new bool[Liquid.MaxTaps];
        private readonly string[] _tips = new string[Liquid.MaxTaps];

        private void Controls(Rect top)
        {
            Liquid q = _liquid;
            bool any = _taps[_sel] != null;
            if (_all)
            {
                if (Ui.Sign(new Rect(top.x, top.y + 2, 24, 24), Ui.Icon.Back, "Back to fluid settings")) { _all = false; Turned(); }
                Ui.Heading(new Rect(top.x + 30, top.y, 150, 28), "Global Settings");
            }
            else
            {
                for (int i = 0; i < Liquid.MaxTaps; i++)
                {
                    Liquid.Tap t = q.Taps[i];
                    _dots[i] = t.ClearJelly ? t.Thin : t.Tint;
                    _running[i] = t.Runs;
                    _tips[i] = _taps[i] == null ? null : NameOf(i) + (t.Runs ? "" : t.Open ? " (hidden)" : " (off)");
                }
                int pressed = Ui.Dots(top, Enumerable.Range(0, Liquid.MaxTaps).Where(i => _taps[i] != null).ToList(), _sel, _dots, _running, _tips, _taps.Any(o => o == null));
                if (pressed == -2) _adding = Ui.MenuOpen = true;
                else if (pressed >= 0)
                {
                    if (pressed != _sel) { _sel = pressed; _status = ""; _window.height = 0; }
                    SelectInStudio(_taps[pressed]);
                }
                if (!any)
                {
                    GUILayout.Space(8);
                    Ui.Say("No fluids or ropes yet.", Ui.Dim);
                    int kind = Ui.Pair(Kindly);
                    if (kind >= 0) MakeTap(kind == 1);
                }
                else
                {
                    GUILayout.Space(6);
                    bool on = T.Open, rope = IsRope(_sel), far = T.Runs && !rope && !_frozen && T.TooFar;
                    string typed;
                    if (Ui.Name(NameOf(_sel), _frozen ? "Paused" : !on ? "Off" : !T.Shown ? "Hidden" : far ? "" : "On", ref on, out typed)) Rename(_sel, typed);
                    T.Open = on;
                    if (far) Ui.Say("Too far from the other fluids to flow", Ui.Warn);
                    int tab = Ui.Tabs(_tab, rope ? RopeTabs : Tabs);
                    if (tab != _tab) { _tab = tab; Turned(); }
                }
            }

            if (any || _all)
            {
                // A page that is too long for the screen scrolls. Decided once per frame, before anything is placed.
                float room = _high - 210;
                if (Event.current.type == EventType.Layout && _scrolls != _tabHigh > room)
                {
                    _scrolls = !_scrolls;
                    _window.height = 0;
                }
                if (_scrolls) _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(room));
                GUILayout.BeginVertical();
                if (_all) Surroundings();
                else if (_tab == 0 && IsRope(_sel)) Shape();
                else if (_tab == 1 && IsRope(_sel)) Motion();
                else if (_tab == 0) Flow();
                else if (_tab == 1) Material();
                else if (_tab == 2) Colours();
                else if (_tab == 3) Shine();
                else MyPresets();
                GUILayout.EndVertical();
                if (Event.current.type == EventType.Repaint) _tabHigh = GUILayoutUtility.GetLastRect().height;
                if (_scrolls) GUILayout.EndScrollView();
            }
            if (_status != "") { GUILayout.Space(8); Ui.Say(_status, Ui.Soft); }

            string stop = _frozen ? "Resume" : "Pause";
            Ui.Mark mark = _frozen ? Ui.Mark.Play : Ui.Mark.Pause;
            int word = Ui.Foot(new[] { stop, "Clear" }, new[] { mark, Ui.Mark.Brush }, new[] { _frozen ? "Resume everything" : "Freeze all fluids and ropes in place", "Remove all poured fluid and let ropes come out again" }, _frozen);
            if (word == 0) _frozen = !_frozen;
            if (word == 1) Clear();
        }

        // To another page.
        private void Turned()
        {
            _status = "";
            _presetNames = null;
            _tabHigh = 0;
            _window.height = 0;
        }

        private static readonly string[] Tabs = { "Flow", "Texture", "Color", "Light", "Presets" }, RopeTabs = { "Shape", "Motion", "Color", "Light", "Presets" };

        private void ResetGlobal()
        {
            Settings.Read(_liquid, T, string.Join("\n", new[] { "FloorY", "Cap", "DropSize" }.Select(n => n + "=" + _usual[n]).ToArray()), false);
            _off.Clear();
            _mapOff = false;
            _nextLook = _nextShapes = _nextList = 0;
            _against = 1;
            _dragSize = 0;
            _quality.Value = 2;
            GUIUtility.keyboardControl = 0;
            _window.height = 0;
        }

        // Like has the same three values as a texture button.
        private static bool Like(Liquid.Tap q, Preset p) { return Mathf.Abs(q.Stiffness - p.Stiffness) < 0.01f && Mathf.Abs(q.Memory / p.Memory - 1) < 0.02f && Mathf.Abs(q.Stick - p.Stick) < 0.01f; }

        // What a setting goes back to. Those a texture button sets go back to that button.
        private float Usual(string field)
        {
            if (field == "Stiffness" || field == "Memory" || field == "Stick" || field == "Hold")
            {
                int like = Array.FindIndex(Presets, o => Like(T, o));   // scenes and presets from before 0.24.0 do not say which it was
                if (like >= 0) T.Texture = like;
                Preset p = Presets[(int)T.Texture];
                return field == "Stiffness" ? p.Stiffness : field == "Memory" ? p.Memory : field == "Stick" ? p.Stick : p.Hold;
            }
            float usual = float.Parse(_usual[field], System.Globalization.CultureInfo.InvariantCulture);
            return field == "Radius" ? Mathf.Min(_liquid.RealRadius(usual), Liquid.MaxRadius) : usual;   // as far as the particles can make it
        }

        // A slider for a setting that is shown scale times as large.
        private float Slide(string name, string field, float value, float min, float max, string format, string unit = "", float scale = 1, string tip = null, float bend = 1)
        {
            float shown = value * scale;
            return Ui.Slider(name, ref shown, min, max, format, unit, Usual(field) * scale, tip, bend) ? shown / scale : value;
        }

        private void Flow()
        {
            Liquid.Tap q = T;
            q.Speed = Slide("Speed", "Speed", q.Speed, 0.1f, Liquid.MaxSpeed, "0.00", "m/s", bend: 2);
            // Large particles cannot make a thin stream. The width that was set is kept for when they are smaller again.
            float least = _liquid.ThinRadius, full = _liquid.FullRadius, real = Mathf.Min(_liquid.RealRadius(q.Radius), Liquid.MaxRadius), width = Slide("Width", "Radius", real, least * 200, Liquid.MaxRadius * 200, "0.0", "cm", 200, bend: 2);
            if (width != real) q.Radius = Mathf.Abs(width - Usual("Radius")) < 1e-6f ? float.Parse(_usual["Radius"], System.Globalization.CultureInfo.InvariantCulture) : width >= full ? width : width < (least + full) / 2 ? least : Mathf.Min(full, Liquid.MaxRadius);
            q.Hold = Slide("Continuity", "Hold", q.Hold, 0, 100, "0", "%", 100, "Slows the fall to keep the stream together");
            q.Breakup = Slide("Turbulence", "Breakup", q.Breakup, 0, 100, "0", "%", 100, "Makes the stream uneven, so it breaks up on the way. Best for water");
            q.Splash = Slide("Splash", "Splash", q.Splash, 0, 100, "0", "%", 100, "Fine spray on hard impacts. Try fast water");
        }

        private void Shape()
        {
            T.Length = Slide("Length", "Length", T.Length, 0.1f, 3, "0.00", "m");
            T.Girth = Slide("Width", "Girth", T.Girth, 0.4f, 10, "0.0", "cm", 200);
        }

        private void Motion()
        {
            Liquid.Tap q = T;
            q.Stretch = Slide("Stretch", "Stretch", q.Stretch, 0, 100, "0", "%", 100, "How far it gets longer when pulled");
            q.Bend = Slide("Stiffness", "Bend", q.Bend, 0, 100, "0", "%", 100, "How much it resists bending");
            q.Swing = Slide("Swing Duration", "Swing", q.Swing, 0, 100, "0", "%", 100, "How long it keeps swinging");
            q.Grip = Slide("Friction", "Grip", q.Grip, 0, 100, "0", "%", 100, "How well it holds on to what it lies on");
        }

        private static readonly string[] PresetTitles = Presets.Select(p => p.Name).ToArray();

        private void Material()
        {
            Liquid.Tap q = T;
            int now = Array.FindIndex(Presets, p => Like(q, p) && Mathf.Abs(q.Hold - p.Hold) < 0.01f);
            int pick = Ui.Choice(null, now, PresetTitles, "Also sets Continuity: 0% for Water, 100% for the others");
            if (pick != now) Use(Presets[pick]);
            float part = q.Viscosity;
            if (Ui.Slider("Viscosity", ref part, 0, 100, "0", "%", Liquid.Tap.ToViscosity(Usual("Stiffness")), "Higher values slow the flow")) q.Viscosity = part;
            part = q.Bounciness;
            if (Ui.Slider("Bounciness", ref part, 0, 100, "0", "%", Liquid.Tap.ToBounciness(Usual("Memory")), "Keeps its shape longer and slows the flow")) q.Bounciness = part;
            q.Stick = Slide("Stickiness", "Stick", q.Stick, 0, 100, "0", "%", 100, "Helps fluid cling to surfaces");
        }

        private void Colours()
        {
            Liquid.Tap q = T;
            q.ClearJelly = Ui.Switch("Translucent", null, q.ClearJelly, "Thin and thick parts get different colors");
            if (q.ClearJelly)
            {
                Colour("Thin Parts", ref q.Thin, "Thin");
                Colour("Thick Parts", ref q.Deep, "Deep");
            }
            else Colour("Color", ref q.Tint, "Tint");
        }

        private void Colour(string name, ref Color c, string field)
        {
            Color first;
            ColorUtility.TryParseHtmlString(_usual[field], out first);
            string open = _colour;
            Ui.Colour(name, ref c, first, ref _colour);
            if (open != _colour) _window.height = 0;
        }

        private void Shine()
        {
            Liquid.Tap q = T;
            float part = q.Opacity;
            if (Ui.Slider(q.ClearJelly ? "Color Strength" : "Opacity", ref part, 0, 100, "0", "%", Liquid.Tap.ToOpacity(Usual("Thickness")), null)) q.Opacity = part;
            q.Gloss = Slide("Gloss", "Gloss", q.Gloss, 0, 100, "0", "%", 50, "Brightens highlights. Increase Gloss Size for a wider shine");
            q.GlossSize = Slide("Gloss Size", "GlossSize", q.GlossSize, 0, 100, "0", "%", 100);
            q.Reflection = Slide("Reflection", "Reflection", q.Reflection, 0, 100, "0", "%", 100 / 3f, "Reflects a fixed sky, not the scene");
            q.Refraction = Slide("Refraction", "Refraction", q.Refraction, 0, 100, "0", "%", 50, "Bends the background. Most visible in clear jelly");
            q.Glow = Slide("Glow", "Glow", q.Glow, 0, 100, "0", "%", 100, q.ClearJelly ? "Needs some Color Strength" : "Needs some Opacity");
            if (IsRope(_sel)) q.Shadow = Ui.Switch("Shadow", null, q.Shadow > 0) ? (q.Shadow > 0 ? q.Shadow : 1) : 0;
            else q.Shadow = Slide("Shadow", "Shadow", q.Shadow, 0, 100, "0", "%", 100);
        }

        private static readonly string[] Qualities = { "High", "Medium", "Low", "Lowest" };

        private void Surroundings()
        {
            Liquid q = _liquid;
            Meter m = _meter;
            // Lines that come and go are decided before anything is placed, never in the middle of a press.
            if (Event.current.type == EventType.Layout)
            {
                _met = Met();
                if (_against > 0) ListThings();
                _brief = q.Lasts < 3 ? "Fluid disappears after " + q.Lasts.ToString("0.0") + " s. Raise Max Particles or reduce Width" : "";
            }
            GUILayout.Space(4);
            string result = m.Busy ? "Measuring" : m.With > 0 ? "Fluid " + (m.With - m.Without).ToString("0.0") + " ms · without: " + (1000 / m.Without).ToString("0") + " FPS" : "Fluid's share of frame time";
            if (Ui.Speed(m.Ms > 0 ? (1000 / m.Ms).ToString("0") : "-", m.Limited ? " · capped" : "", q.Used.ToString("N0") + " particles", m.With > 0 ? 1 - m.Without / m.With : 0, result, m.Busy ? "" : m.With > 0 ? "Again" : "Measure", CanMeasure && !m.Busy)) m.Start();
            if (m.Note != "") Ui.Say(m.Note, Ui.Dim);
            int quality = 2 - Ui.Choice("Quality", 2 - _quality.Value, Qualities, "Lower it if slow. Lowest uses larger particles, is much lighter and restarts the fluid");
            if (quality != _quality.Value) _quality.Value = quality;
            // Every change starts the liquid over, so it waits until the slider is let go. Steps of 10 %.
            float shown = _dragSize > 0 ? _dragSize : q.DropSize, size = Mathf.Round(Slide("Particle Size", "DropSize", shown, 60, 300, "0", "%", 100, "Smaller is finer but heavier. Lowest quality uses 1.5x this size. The fluid restarts when you release") * 10) / 10;
            if (Mathf.Abs(size - shown) > 0.01f) _dragSize = size;
            if (_dragSize > 0 && GUIUtility.hotControl == 0)
            {
                q.DropSize = _dragSize;
                _dragSize = 0;
            }
            q.Cap = Mathf.RoundToInt(Slide("Max Particles", "Cap", q.Cap, 5, 1000, "0", "k", 0.001f, "Beyond this, the oldest fluid disappears first. More is heavier. Lowest quality uses about 30% of this"));
            if (_brief != "") Ui.Say(_brief, Ui.Warn);
            int against = Ui.Choice("Collision", _against, Against, AgainstTip());
            float floor = Slide("Floor Height", "FloorY", q.FloorY, -1, 2, "0.00", "m", tip: "An invisible floor that fluids and ropes land on. 0 is the ground of the studio");
            if (floor != q.FloorY) q.FloorY = Mathf.Round(floor * 100) / 100;
            if (against != _against) { _against = against; _nextThings = _nextList = 0; _window.height = 0; }
            else if (_against > 0)
            {
                bool open = _listOpen;
                int off = _listed.Count(IsOff), row = Ui.List("Objects", off == 0 ? "All on" : off + " off", ref _listOpen, _rows, _rowOn, _rowMarked, "Choose what the fluid collides with. Objects selected in the studio are bold");
                if (row >= 0) SwitchThing(row);
                if (open != _listOpen) _window.height = 0;
            }
            if (_met != "") Ui.Say(_met, Ui.Dim);
            if (_meshes != null && _meshes.Full || _ropes.Meshes != null && _ropes.Meshes.Full) Ui.Say("Too many objects. Fluid passes through some", Ui.Warn);
        }

        private static string Count(int n, string what) { return n + " " + what + (n == 1 ? "" : "s"); }

        private static readonly string[] Against = { "Floor", "Shapes", "Characters", "All" };

        private string _met = "", _brief = "";

        private string Met()
        {
            if (_against == 0 || _against > 1 && _meshes == null && _ropes.Meshes == null) return "";
            var parts = new List<string>();
            if (_against > 1 && _people > 0) parts.Add(Count(_people, "character"));
            if (_shapes.Count > 0) parts.Add(Count(_shapes.Count, "shape"));
            if (_against > 2 && _things > 0) parts.Add(Count(_things, "object"));
            if (_against > 2 && _onMap) parts.Add("map");
            return parts.Count == 0 ? "Nothing to collide with" : "Collides with " + string.Join(", ", parts.ToArray());
        }

        private string AgainstTip()
        {
            if (_against == 0) return "Fluid collides only with the floor";
            if (_against == 1) return _shapes.Count == 0 ? "Fluid collides with the items in CUMPASS > Fluid" : "Collides with " + Count(_shapes.Count, "shape") + (_shapes.Count > Liquid.MaxSolids ? " (max " + Liquid.MaxSolids + ")" : "");
            return _against == 2 ? "Collides with shapes and characters' bodies, clothes and hair" : "Collides with all visible objects and the map, except items that pour fluid";
        }

        private static bool _typing;

        // Without this, typing a code would also press the studio's shortcut keys.
        [HarmonyPatch(typeof(Studio.Studio), "isInputNow", MethodType.Getter)]
        private static class TypingPatch
        {
            private static void Postfix(ref bool __result) { __result |= _typing; }
        }
    }
}
