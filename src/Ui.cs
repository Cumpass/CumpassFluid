using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace CumpassFluid
{
    // The look of the window: colours, font and the few kinds of controls it uses. The window is grey, so that the only colours in it are those of the liquids.
    // Shapes are drawn from one big circle instead of stretched button pictures, so they stay sharp at every window size.
    internal static class Ui
    {
        public static readonly Color Back = Rgb(0x1C1C1D), Edge = Rgb(0x343436), Row = Rgb(0x272728), Lit = Rgb(0x3F3F42), Off = Rgb(0x4A4A4E),
            Ink = Rgb(0xEDEDED), Soft = Rgb(0xB9B9BD), Dim = Rgb(0x98989C), Warn = Rgb(0xFFB27A), Bad = Rgb(0xFF8C7D);

        public static GUISkin Skin;
        private static GUIStyle _left, _middle, _right, _name, _head, _big, _small, _wrap, _said, _field, _box, _none;
        private static Texture2D _circle, _hole, _rainbow, _square, _pause, _play, _brush, _gear, _cross, _arrow, _undo, _drop, _rope;
        private static float _squareHue = -1;

        // Only possible inside OnGUI.
        public static void Prepare()
        {
            if (Skin != null) return;
            _circle = Picture(64, 64, true, (x, y) => new Color(1, 1, 1, Mathf.Clamp01(32 - new Vector2(x - 31.5f, y - 31.5f).magnitude)));
            _hole = Picture(64, 64, true, (x, y) => new Color(1, 1, 1, 1 - Mathf.Clamp01(32 - new Vector2(x - 31.5f, y - 31.5f).magnitude)));
            _rainbow = Picture(256, 1, false, (x, y) => Color.HSVToRGB(x / 255f, 1, 1));
            _square = Picture(32, 32, false, (x, y) => Color.white);
            // Line drawings on a field of 18 x 18, y down, middle at 0.
            _pause = Drawing(p => Mathf.Min(Ring(p), Mathf.Min(Stroke(p, -2.2f, -2.8f, -2.2f, 2.8f), Stroke(p, 2.2f, -2.8f, 2.2f, 2.8f))));
            _play = Drawing(p => Mathf.Min(Ring(p), Mathf.Max(-1.9f - p.x, Mathf.Abs(p.y) * 0.866f + p.x * 0.5f - 1.9f) - 0.3f));
            // A drop: a ball below, sides that run to a point above. And a rope hanging in an S.
            _drop = Drawing(p => Mathf.Abs(Drop(p)) - 0.75f);
            _rope = Drawing(p => { float far = 99; for (int i = 0; i < 16; i++) far = Mathf.Min(far, Stroke(p, Sway(i), i - 8, Sway(i + 1), i - 7)); return far; });
            _cross = Drawing(p => Mathf.Min(Stroke(p, -4.2f, -4.2f, 4.2f, 4.2f), Stroke(p, -4.2f, 4.2f, 4.2f, -4.2f)));
            _arrow = Drawing(p => Mathf.Min(Stroke(p, 2.5f, -5, -2.5f, 0), Stroke(p, -2.5f, 0, 2.5f, 5)));
            // An open ring with a head at its end, turning to the left.
            _undo = Drawing(p => Mathf.Min(p.x < 0 && p.y < 0 ? 9 : Mathf.Abs(p.magnitude - 5.2f) - 1.1f, Mathf.Max(p.x - 0.5f, (Mathf.Abs(p.y + 5.2f) - (p.x + 4.4f) * 0.72f) * 0.81f)));
            _gear = Drawing(p => Mathf.Min(Mathf.Abs(p.magnitude - 6.6f - Mathf.Clamp(Mathf.Cos(Mathf.Atan2(p.y, p.x) * 8) * 2, -1, 1)) - 0.7f, Mathf.Abs(p.magnitude - 2.6f) - 0.7f));
            _brush = Drawing(p =>
            {
                // u runs along the edge of the brush, v from the handle to the hairs.
                var q = new Vector2(p.x - p.y, p.x + p.y) * 0.7071f;
                float d = Mathf.Min(Stroke(q, 0, -7.6f, 0, -1.6f) - 0.5f, Stroke(q, -5.4f, -1.2f, 5.4f, -1.2f));
                d = Mathf.Min(d, Mathf.Min(Stroke(q, -4.6f, -1.2f, -4.6f, 6), Stroke(q, 4.6f, -1.2f, 4.6f, 6)));
                d = Mathf.Min(d, Mathf.Min(Stroke(q, -4.6f, 6, 4.6f, 6), Mathf.Min(Stroke(q, -1.5f, 3, -1.5f, 6), Stroke(q, 1.5f, 1.8f, 1.5f, 6))));
                return d;
            });
            Texture2D bar = Picture(4, 4, false, (x, y) => Off);

            Skin = Object.Instantiate(GUI.skin);
            Skin.hideFlags = HideFlags.HideAndDontSave;
            Skin.font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Segoe UI", "Arial" }, 13);
            Skin.font.hideFlags = HideFlags.HideAndDontSave;
            Skin.window = new GUIStyle { padding = new RectOffset(12, 12, 12, 12) };
            Skin.settings.cursorColor = Ink;
            Skin.settings.selectionColor = new Color(1, 1, 1, 0.25f);
            Skin.verticalScrollbar = new GUIStyle { fixedWidth = 4, margin = new RectOffset(5, 0, 0, 0) };
            Skin.verticalScrollbarThumb = new GUIStyle { fixedWidth = 4, normal = { background = bar } };
            Skin.scrollView = new GUIStyle();

            _left = Text(13, TextAnchor.MiddleLeft);
            _left.clipping = TextClipping.Clip;
            _middle = Text(13, TextAnchor.MiddleCenter);
            _right = Text(13, TextAnchor.MiddleRight);
            _name = new GUIStyle(_left) { fontSize = 17, fontStyle = FontStyle.Bold };
            _head = new GUIStyle(_left) { fontStyle = FontStyle.Bold };
            _big = new GUIStyle(_left) { fontSize = 30, fontStyle = FontStyle.Bold };
            _small = Text(12, TextAnchor.MiddleLeft);
            _wrap = Text(12, TextAnchor.UpperLeft);
            _wrap.wordWrap = true;
            _said = new GUIStyle(_wrap) { padding = new RectOffset(4, 4, 2, 6) };
            _field = new GUIStyle(_left);
            _box = new GUIStyle();
            _none = new GUIStyle();
        }

        private static GUIStyle Text(int size, TextAnchor where) { return new GUIStyle { font = Skin.font, fontSize = size, alignment = where, contentOffset = new Vector2(0, -1), normal = { textColor = Color.white } }; }

        private static Color Rgb(int c) { return new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255); }

        private delegate Color Dot(int x, int y);

        private static Texture2D Picture(int w, int h, bool small, Dot dot)
        {
            var t = new Texture2D(w, h, TextureFormat.ARGB32, small, true) { wrapMode = TextureWrapMode.Clamp, filterMode = small ? FilterMode.Trilinear : FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            Fill(t, dot);
            return t;
        }

        private delegate float Distance(Vector2 p);

        private static Texture2D Drawing(Distance far)
        {
            return Picture(128, 128, true, (x, y) => new Color(1, 1, 1, Mathf.Clamp01(0.5f - far(new Vector2(x - 63.5f, 63.5f - y) * 18 / 128) * 128 / 18)));
        }

        private static float Ring(Vector2 p) { return Mathf.Abs(p.magnitude - 7.6f) - 0.75f; }

        private static float Stroke(Vector2 p, float ax, float ay, float bx, float by)
        {
            Vector2 a = new Vector2(ax, ay), b = new Vector2(bx, by) - a;
            return (p - a - b * Mathf.Clamp01(Vector2.Dot(p - a, b) / b.sqrMagnitude)).magnitude - 0.75f;
        }

        private static float Sway(float i) { return Mathf.Sin(i / 16 * Mathf.PI * 2) * 4; }

        private static float Drop(Vector2 p)
        {
            const float r = 5.2f, high = 10.4f;   // the point is twice the radius above the middle, so the sides touch the ball at 60 degrees
            var q = new Vector2(Mathf.Abs(p.x), 2.4f - p.y);
            return q.y > q.x * 0.577f && q.y > 0 ? q.x * 0.866f + q.y * 0.5f - high * 0.5f : q.magnitude - r;
        }

        private static void Fill(Texture2D t, Dot dot)
        {
            for (int x = 0; x < t.width; x++) for (int y = 0; y < t.height; y++) t.SetPixel(x, y, dot(x, y));
            t.Apply();
        }

        // ---- shapes and text ----

        public static void Round(Rect r, float radius, Color c) { Slices(r, radius, c, _circle, false); }

        // Covers the corners of something square.
        private static void Corners(Rect r, float radius, Color c) { Slices(r, radius, c, _hole, true); }

        private static void Slices(Rect r, float radius, Color c, Texture2D t, bool cornersOnly)
        {
            if (Event.current.type != EventType.Repaint) return;
            float s = Mathf.Min(radius, r.width / 2, r.height / 2);
            float[] x = { r.x, r.x + s, r.xMax - s, r.xMax }, y = { r.y, r.y + s, r.yMax - s, r.yMax }, u = { 0, 0.5f, 0.5f, 1 };
            Color old = GUI.color;
            GUI.color = Faded(c);
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    if (x[i + 1] > x[i] && y[j + 1] > y[j] && !(cornersOnly && (i == 1 || j == 1)))
                        GUI.DrawTextureWithTexCoords(Rect.MinMaxRect(x[i], y[j], x[i + 1], y[j + 1]), t, new Rect(u[i], 1 - u[j + 1], u[i + 1] - u[i], u[j + 1] - u[j]));
            GUI.color = old;
        }

        private static void Paint(Rect r, Texture t, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color old = GUI.color;
            GUI.color = Faded(c);
            GUI.DrawTexture(r, t);
            GUI.color = old;
        }

        private static Color Faded(Color c) { return GUI.enabled ? c : new Color(c.r, c.g, c.b, c.a * 0.45f); }

        private static void Write(Rect r, string text, GUIStyle style, Color c)
        {
            style.normal.textColor = c;
            GUI.Label(r, text, style);
        }

        private static float Wide(string text, GUIStyle style) { return style.CalcSize(new GUIContent(text)).x; }

        private static string Short(string text, GUIStyle style, float room)
        {
            if (Wide(text, style) <= room) return text;
            while (text.Length > 1 && Wide(text + "…", style) > room) text = text.Substring(0, text.Length - 1);
            return text.TrimEnd() + "…";
        }

        public static void Window(Rect r)
        {
            Round(r, 16, Edge);
            Round(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), 15, Back);
        }

        // ---- where the mouse is ----

        public static bool MenuOpen;   // nothing under an open menu reacts
        private static bool _inMenu;
        private static string _tip, _tipOf, _tipNow;
        private static float _tipSince;
        private static Vector2 _tipAt;

        private static Rect Place(float high) { return GUILayoutUtility.GetRect(10, high, _box, GUILayout.ExpandWidth(true)); }

        private static bool Over(Rect r) { return GUI.enabled && (!MenuOpen || _inMenu) && r.Contains(Event.current.mousePosition); }

        // Explains a control after the mouse has rested on it, or at once while it is dragged.
        private static void Tip(Rect r, string text)
        {
            if (text == null || Event.current.type != EventType.Repaint || MenuOpen || _edit != null || !r.Contains(Event.current.mousePosition)) return;
            _tipNow = text;
            _tipAt = GUIUtility.GUIToScreenPoint(new Vector2(r.x, r.yMax));
        }

        // Last of all, so that it lies on top.
        public static void ShowTip(Rect window)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_tipNow != _tipOf) { _tipOf = _tipNow; _tipSince = Time.unscaledTime; }
            _tip = _tipNow != null && Time.unscaledTime - _tipSince > (GUIUtility.hotControl != 0 ? 0 : 0.6f) ? _tipNow : null;
            _tipNow = null;
            if (_tip == null) return;
            Vector2 at = GUIUtility.ScreenToGUIPoint(_tipAt);
            float w = Mathf.Min(Wide(_tip, _wrap) + 1, window.width - 44), h = _wrap.CalcHeight(new GUIContent(_tip), w);
            var r = new Rect(Mathf.Clamp(at.x, 10, window.width - 30 - w), at.y + 4, w + 20, h + 12);
            if (r.yMax > window.height - 6) r.y = at.y - 40 - r.height;
            Round(r, 8, Ink);
            Write(new Rect(r.x + 10, r.y + 6, w, h), _tip, _wrap, Back);
        }

        public static bool RightClick(Rect r)
        {
            Event e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 1 || !Over(r)) return false;
            e.Use();
            return true;
        }

        // A square button at the right that puts one setting back. Always there, only fainter while there is nothing to put back. The row gets shorter to make room.
        private static bool Undo(ref Rect r, bool changed, string to)
        {
            var hit = new Rect(r.xMax - 36, r.y, 36, 36);
            r.width -= 42;
            Round(hit, 9, Over(hit) ? Lit : Row);
            Color ink = Over(hit) ? Ink : Soft;
            if (!changed) ink.a = 0.35f;
            Paint(new Rect(hit.center.x - 9, hit.center.y - 9, 18, 18), _undo, ink);
            Tip(hit, "Reset to " + to);
            return Press(hit);
        }

        private static bool Press(Rect r) { return GUI.Button(r, GUIContent.none, _none) && Event.current.button == 0; }

        // ---- typing into a row ----

        public const string TextField = "CumpassFluidText ";
        private static string _edit, _text;   // which row is being typed in, and what
        private static bool _began;

        public static void Edit(string what, string text) { _edit = what; _text = text; _began = false; }

        public static bool Editing(string what) { return _edit == what; }

        // True once the text is finished: with Enter or by going somewhere else. Escape leaves things as they were.
        private static bool Typed(Rect r, GUIStyle look, TextAnchor where, out string text)
        {
            Event e = Event.current;
            text = _text;
            bool enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { Stop(); e.Use(); return false; }
            if (enter || _began && e.rawType == EventType.MouseDown && !r.Contains(e.mousePosition)) { Stop(); if (enter) e.Use(); return true; }
            _field.fontSize = look.fontSize;
            _field.fontStyle = look.fontStyle;
            _field.alignment = where;
            string control = TextField + _edit;
            GUI.SetNextControlName(control);
            _text = GUI.TextField(r, _text, 40, _field);
            bool here = GUI.GetNameOfFocusedControl() == control;
            if (e.type != EventType.Repaint) return false;
            if (!_began)
            {
                if (!here) { GUI.FocusControl(control); return false; }
                _began = true;
                ((TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl)).SelectAll();
            }
            else if (!here) { Stop(); return true; }
            return false;
        }

        private static void Stop() { _edit = null; GUIUtility.keyboardControl = 0; }

        // ---- controls ----

        // The taps: full circle = liquid comes out, ring = shut. Gives the pressed one, or -2 for a new one.
        public static int Dots(Rect r, IList<int> which, int chosen, Color[] colours, bool[] open, string[] tips, bool more)
        {
            int pressed = -1;
            float x = r.x + 4, step = which.Count > 6 ? 25 : 27;   // closer together when they would reach the signs at the right
            foreach (int i in which)
            {
                var d = new Rect(x, r.y + 4, 20, 20);
                var hit = new Rect(x - 3, r.y, step - 1, 28);
                if (i == chosen)
                {
                    Round(new Rect(d.x - 4, d.y - 4, 28, 28), 14, Ink);
                    Round(new Rect(d.x - 2, d.y - 2, 24, 24), 12, Back);
                }
                else if (Over(hit)) { Round(new Rect(d.x - 3, d.y - 3, 26, 26), 13, Lit); }
                Round(d, 10, colours[i]);
                if (!open[i]) Round(new Rect(d.x + 3, d.y + 3, 14, 14), 7, Back);
                Tip(hit, tips[i]);
                if (Press(hit)) pressed = i;
                x += step;
            }
            if (more && Sign(new Rect(x - 2, r.y + 2, 24, 24), Icon.Plus, "New fluid or rope")) pressed = -2;
            return pressed;
        }

        public enum Icon { Plus, Close, More, Back, Gear }

        public static bool Sign(Rect r, Icon what, string tip, bool on = false)
        {
            bool over = Over(r);
            if (over || on) Round(r, 7, on ? Lit : Row);
            Color c = over || on ? Ink : Dim;
            Vector2 m = r.center;
            if (what == Icon.More) for (int i = -1; i <= 1; i++) Round(new Rect(m.x - 1.5f + i * 5, m.y - 1.5f, 3, 3), 1.5f, c);
            if (what == Icon.Gear) Paint(new Rect(m.x - 8, m.y - 8, 16, 16), _gear, c);
            if (what == Icon.Plus) { Round(new Rect(m.x - 5, m.y - 0.75f, 10, 1.5f), 0.7f, c); Round(new Rect(m.x - 0.75f, m.y - 5, 1.5f, 10), 0.7f, c); }
            if (what == Icon.Close || what == Icon.Back) Paint(new Rect(m.x - 9, m.y - 9, 18, 18), what == Icon.Close ? _cross : _arrow, c);
            Tip(r, tip);
            return Press(r);
        }

        public static void Heading(Rect r, string text) { Write(r, text, _head, Ink); }

        // Name of the tap, its state and its switch. True when a new name was typed.
        public static bool Name(string name, string state, ref bool on, out string typed)
        {
            Rect r = Place(48);
            typed = null;
            bool done = false;
            var place = new Rect(r.x + 4, r.y + 8, r.width - 60, 32);
            if (Editing("name"))
            {
                Round(new Rect(place.x - 4, place.y, place.width + 4, place.height), 9, Row);
                done = Typed(new Rect(place.x + 4, place.y, place.width - 8, place.height), _name, TextAnchor.MiddleLeft, out typed);
            }
            else
            {
                float side = Wide(state, _small), w = Mathf.Min(Wide(name, _name) + 2, place.width - side - 12);
                var title = new Rect(place.x, place.y, w, place.height);
                if (Over(title)) Round(new Rect(title.x - 6, title.y + 2, w + 12, 28), 8, Row);
                Write(title, Short(name, _name, w), _name, Ink);
                Write(new Rect(title.xMax + 9, place.y + 1, side + 4, place.height), state, _small, Dim);
                Tip(title, Wide(name, _name) + 2 > w ? name : "Click to rename");
                if (Press(title)) Edit("name", name);
            }
            on = Toggle(new Rect(r.xMax - 46, r.y + 12, 42, 24), on, on ? "Turn off" : "Turn on");
            return done;
        }

        private static bool Toggle(Rect r, bool on, string tip)
        {
            float gap = r.height / 8, knob = r.height - gap * 2;
            Round(r, r.height / 2, on ? Ink : Off);
            Round(new Rect(on ? r.xMax - gap - knob : r.x + gap, r.y + gap, knob, knob), knob / 2, on ? Back : Soft);
            Tip(r, tip);
            return Press(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8)) ? !on : on;
        }

        public static void Say(string text, Color c)
        {
            Rect r = GUILayoutUtility.GetRect(new GUIContent(text), _said, GUILayout.ExpandWidth(true));
            Write(r, text, _said, c);
        }

        public static int Tabs(int chosen, string[] names)
        {
            Rect r = Place(35);
            float free = r.width - 12;
            foreach (string n in names) free -= Wide(n, _left);
            float x = r.x + 6, gap = free / (names.Length - 1);
            for (int i = 0; i < names.Length; i++)
            {
                float w = Wide(names[i], _left);
                var hit = new Rect(x - gap / 2, r.y, w + gap, r.height);
                Write(new Rect(x - 4, r.y, w + 8, r.height - 2), names[i], _middleOf(i == chosen), i == chosen || Over(hit) ? Ink : Dim);
                if (Press(hit)) chosen = i;
                x += w + gap;
            }
            return chosen;
        }

        private static GUIStyle _middleOf(bool bold) { _middle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal; return _middle; }

        private static Rect Line(bool light = false)
        {
            GUILayout.Space(6);
            Rect r = Place(36);
            Round(r, 9, light ? Lit : Row);
            return r;
        }

        private static void Label(Rect r, string text) { Write(new Rect(r.x + 12, r.y, r.width - 24, r.height), text, _left, Ink); }

        // One of several, over the whole row or behind a name. chosen may be none of them.
        public static int Choice(string name, int chosen, string[] names, string tip = null)
        {
            Rect r = Line();
            if (name != null) Label(r, name);
            float room = r.width - 10, words = names.Sum(n => Wide(n, _left));
            float pad = name == null ? 18 : Mathf.Min(18, (room - 13 - Wide(name, _left) - words) / names.Length), all = words + pad * names.Length;   // less next to a scroll bar
            float extra = name == null ? (room - all) / names.Length : 0, x = name == null ? r.x + 5 : r.xMax - 5 - all;
            for (int i = 0; i < names.Length; i++)
            {
                var one = new Rect(x, r.y + 5, Wide(names[i], _left) + pad + extra, 26);
                if (i == chosen) Round(one, 6, Off);
                Write(one, names[i], _middleOf(false), i == chosen || Over(one) ? Ink : Dim);
                if (Press(one)) chosen = i;
                x += one.width;
            }
            Tip(r, tip);
            return chosen;
        }

        public static bool Switch(string name, string more, bool on, string tip = null)
        {
            Rect r = Line();
            Label(r, name);
            if (more != null) Write(new Rect(r.x + 18 + Wide(name, _left), r.y + 1, 80, r.height), more, _small, Dim);
            Tip(r, tip);
            return Toggle(new Rect(r.xMax - 46, r.y + 8, 34, 20), on, null);
        }

        // A row that opens into a list of things to switch on and off. Gives the place of the one that was pressed, or -1.
        public static int List(string name, string more, ref bool open, IList<string> rows, IList<bool> on, IList<bool> marked, string tip)
        {
            const float High = 28;
            GUILayout.Space(6);
            int pressed = -1, n = open ? rows.Count : 0;
            Rect r = Place(36 + (n > 0 ? n * High + 4 : 0)), top = new Rect(r.x, r.y, r.width, 36);
            Round(r, 9, n == 0 && Over(r) ? Lit : Row);
            Label(top, name);
            Write(new Rect(r.x + 12, r.y, r.width - 24, 36), more + (open ? "  ▲" : "  ▼"), _right, Over(top) ? Ink : Dim);
            Tip(top, tip);
            for (int i = 0; i < n; i++)
            {
                var row = new Rect(r.x, top.yMax + i * High, r.width, High);
                Write(new Rect(row.x + 12, row.y, row.width - 70, High), Short(rows[i], _left, row.width - 70), marked[i] ? _head : _left, on[i] || Over(row) ? Ink : Dim);
                bool at = Toggle(new Rect(row.xMax - 46, row.y + 4, 34, 20), on[i], null) != on[i];
                if (Press(row) || at) pressed = i;
            }
            if (Press(top)) open = !open;
            return pressed;
        }

        // A fluid and a rope to make, side by side. 0, 1 or -1.
        public static int Pair(string[] words)
        {
            GUILayout.Space(6);
            Rect r = Place(76);
            int pressed = -1;
            for (int i = 0; i < 2; i++)
            {
                var half = new Rect(r.x + i * (r.width / 2 + 3), r.y, r.width / 2 - 3, r.height);
                Round(half, 9, Over(half) ? Lit : Row);
                Paint(new Rect(half.center.x - 12, half.y + 13, 24, 24), i == 0 ? _drop : _rope, Ink);
                Write(new Rect(half.x, half.y + 43, half.width, 22), words[i], _middleOf(false), Ink);
                if (Press(half)) pressed = i;
            }
            return pressed;
        }

        // A row to press, with a second, quieter thing to press at its end. 1 = the row, 2 = the end.
        public static int Item(string text, string end, bool sure)
        {
            GUILayout.Space(6);
            Rect r = Place(36);
            float w = Wide(end, _left) + 20;
            var tail = new Rect(r.xMax - w - 2, r.y, w, r.height);
            bool over = Over(r);
            Round(r, 9, over && !Over(tail) ? Lit : Row);
            Write(new Rect(r.x + 12, r.y, r.width - w - 16, r.height), Short(text, _left, r.width - w - 16), _left, Ink);
            if (over || sure) Write(tail, end, _middleOf(false), sure ? Bad : Over(tail) ? Ink : Dim);
            if (Press(tail)) return 2;
            return Press(new Rect(r.x, r.y, r.width - w, r.height)) ? 1 : 0;
        }

        // A box for a new name with a button at its end.
        public static bool Entry(string what, ref string text, string empty, string button, bool sure)
        {
            GUILayout.Space(6);
            Rect r = Place(36);
            Round(r, 9, GUI.GetNameOfFocusedControl() == TextField + what ? Dim : Lit);
            Round(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), 8, Back);
            float w = Wide(button, _left) + 20;
            var box = new Rect(r.x + 12, r.y, r.width - w - 16, r.height);
            if (text == "" && GUI.GetNameOfFocusedControl() != TextField + what) Write(box, empty, _left, Dim);
            _field.fontSize = 13;
            _field.fontStyle = FontStyle.Normal;
            _field.alignment = TextAnchor.MiddleLeft;
            GUI.SetNextControlName(TextField + what);
            text = GUI.TextField(box, text, 40, _field);
            GUI.enabled &= text.Trim() != "";
            var tail = new Rect(r.xMax - w - 2, r.y, w, r.height);
            Write(tail, button, _middleOf(false), sure ? Bad : Ink);
            bool pressed = Press(tail);
            GUI.enabled = true;
            return pressed;
        }

        private static readonly int SliderHint = "CumpassFluidSlider".GetHashCode();
        private static Vector2 _pressed;
        private static bool _onNumber;   // pressed on the number: a click types, a drag slides

        // Follows the mouse in a rectangle. True while it is held.
        private static bool Drag(Rect r, out Vector2 share, Rect number = new Rect())
        {
            Event e = Event.current;
            int id = GUIUtility.GetControlID(SliderHint, FocusType.Passive, r);
            share = new Vector2(Mathf.Clamp01((e.mousePosition.x - r.x) / r.width), Mathf.Clamp01((e.mousePosition.y - r.y) / r.height));
            if (e.type == EventType.MouseDown && e.button == 0 && Over(r))
            {
                GUIUtility.hotControl = id;
                _pressed = e.mousePosition;
                _onNumber = number.Contains(e.mousePosition);
                e.Use();
                return !_onNumber;
            }
            if (GUIUtility.hotControl != id) return false;
            if (e.type == EventType.MouseDrag)
            {
                e.Use();
                if (_onNumber && (e.mousePosition - _pressed).magnitude < 4) return false;
                _onNumber = false;
                return true;
            }
            if (e.rawType == EventType.MouseUp) { GUIUtility.hotControl = 0; e.Use(); }
            return false;
        }

        // The whole row is the slider. True when the value was changed by hand. bend = 2 gives the low values more room: the middle is a quarter of the way.
        public static bool Slider(string name, ref float value, float min, float max, string format, string unit, float usual, string tip, float bend = 1)
        {
            GUILayout.Space(6);
            Rect r = Place(36);
            string shown = value.ToString(format, CultureInfo.InvariantCulture), first = usual.ToString(format, CultureInfo.InvariantCulture);
            if (Undo(ref r, first != shown, first + (unit == "" || unit == "%" ? unit : " " + unit))) { value = usual; return true; }
            Round(r, 9, Row);
            float share = Mathf.Pow(Mathf.InverseLerp(min, max, value), 1 / bend), last = unit == "" ? 0 : Wide(unit, _small) + 3;
            if (share > 0 && Event.current.type == EventType.Repaint)
            {
                // Not BeginGroup: that takes a control number, and only in this event, which moves the numbers of the text fields.
                GUI.BeginClip(new Rect(r.x, r.y, r.width * share, r.height));
                Round(new Rect(0, 0, r.width, r.height), 9, Over(r) ? Off : Lit);
                GUI.EndClip();
            }
            Label(r, name);
            if (RightClick(r)) { value = usual; return true; }
            var number = new Rect(r.xMax - 24 - last - Wide(shown, _right), r.y, 24 + last + Wide(shown, _right), r.height);
            if (Editing(name))
            {
                var box = new Rect(r.xMax - 82, r.y + 5, 76, 26);
                Round(box, 6, Back);
                string typed;
                float v;
                if (!Typed(new Rect(box.x + 8, box.y, box.width - 14, box.height), _right, TextAnchor.MiddleRight, out typed)) return false;
                if (!float.TryParse(typed.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v) || float.IsNaN(v)) return false;
                value = Mathf.Clamp(v, min, max);
                return true;
            }
            if (unit != "") Write(new Rect(r.xMax - 12 - last + 3, r.y + 1, last, r.height), unit, _small, Dim);
            Write(new Rect(r.xMax - 112 - last, r.y, 100, r.height), shown, _right, Ink);
            Tip(r, tip ?? "Drag to adjust, click the number to type, right-click to reset");
            Vector2 at;
            bool wasOnNumber = GUIUtility.hotControl != 0 && _onNumber && Event.current.rawType == EventType.MouseUp && number.Contains(Event.current.mousePosition) && number.Contains(_pressed);
            bool held = Drag(r, out at, number);
            if (wasOnNumber && GUIUtility.hotControl == 0) Edit(name, shown);
            if (!held) return false;
            value = Mathf.Lerp(min, max, Mathf.Pow(at.x, bend));
            return true;
        }

        private static readonly Dictionary<string, Vector3> _hsv = new Dictionary<string, Vector3>();

        // A row with the code and a sample. Pressing it opens a square for saturation and brightness and a bar for the hue.
        public static bool Colour(string name, ref Color c, Color usual, ref string open)
        {
            GUILayout.Space(6);
            bool wide = open == name, changed = false;
            Rect r = Place(wide ? 182 : 36);
            string first = ColorUtility.ToHtmlStringRGB(usual);
            if (Undo(ref r, first != ColorUtility.ToHtmlStringRGB(c), first)) { c = usual; return true; }
            var row = new Rect(r.x, r.y, r.width, 36);
            Round(r, 9, !wide && Over(r) ? Lit : Row);
            Label(row, name);
            if (RightClick(row)) { c = usual; changed = true; }
            Round(new Rect(r.xMax - 30, r.y + 9, 18, 18), 5, c);
            var code = new Rect(r.xMax - 104, r.y, 66, 36);
            if (Editing(name))
            {
                var box = new Rect(r.xMax - 114, r.y + 5, 78, 26);
                Round(box, 6, Back);
                string typed;
                Color parsed;
                if (Typed(new Rect(box.x + 7, box.y, box.width - 12, box.height), _right, TextAnchor.MiddleRight, out typed) && typed.Trim().TrimStart('#').Length == 6 && ColorUtility.TryParseHtmlString("#" + typed.Trim().TrimStart('#'), out parsed)) { c = parsed; changed = true; }
            }
            else
            {
                string hex = ColorUtility.ToHtmlStringRGB(c);
                Write(code, hex, _right, Over(code) ? Color.white : Soft);
                Tip(row, "Click to pick, click the code to type, right-click to reset");
                if (Press(code)) Edit(name, hex);
                else if (Press(row)) open = wide ? null : name;
            }
            if (!wide) return changed;

            // Grey has no hue and black has neither, so the places are remembered as long as they still give this colour.
            Vector3 h;
            if (!_hsv.TryGetValue(name, out h) || !Same(Color.HSVToRGB(h.x, h.y, h.z), c)) Color.RGBToHSV(c, out h.x, out h.y, out h.z);
            var square = new Rect(r.x + 10, r.y + 36, r.width - 20, 112);
            var bar = new Rect(r.x + 10, r.y + 158, r.width - 20, 12);
            if (_squareHue != h.x)
            {
                float hue = _squareHue = h.x;
                Fill(_square, (x, y) => Color.HSVToRGB(hue, x / 31f, y / 31f));
            }
            Paint(square, _square, Color.white);
            Corners(square, 7, Row);
            Paint(bar, _rainbow, Color.white);
            Corners(bar, 6, Row);
            Knob(new Vector2(square.x + h.y * square.width, square.yMax - h.z * square.height), square, c);
            Knob(new Vector2(bar.x + h.x * bar.width, bar.center.y), bar, Color.HSVToRGB(h.x, 1, 1));
            Vector2 at;
            bool moved = false;
            if (Drag(square, out at)) { h.y = at.x; h.z = 1 - at.y; moved = true; }
            if (Drag(new Rect(bar.x, bar.y - 5, bar.width, bar.height + 10), out at)) { h.x = at.x; moved = true; }
            _hsv[name] = h;
            if (!moved) return changed;
            c = Color.HSVToRGB(h.x, h.y, h.z);
            return true;
        }

        private static void Knob(Vector2 at, Rect inside, Color c)
        {
            at.x = Mathf.Clamp(at.x, inside.x + 4, inside.xMax - 4);
            Round(new Rect(at.x - 9, at.y - 9, 18, 18), 9, new Color(0, 0, 0, 0.35f));
            Round(new Rect(at.x - 8, at.y - 8, 16, 16), 8, Color.white);
            Round(new Rect(at.x - 5, at.y - 5, 10, 10), 5, c);
        }

        private static bool Same(Color a, Color b) { return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.01f; }

        // Pictures per second, the liquid's share of the time as a bar, and a button to measure it.
        public static bool Speed(string fps, string limit, string drops, float share, string result, string button, bool ready)
        {
            Rect r = Place(74);
            Write(new Rect(r.x + 4, r.y + 4, 120, 38), fps, _big, Ink);
            Write(new Rect(r.x + 10 + Wide(fps, _big), r.y + 14, 140, 24), "FPS" + limit, _small, Dim);
            Write(new Rect(r.xMax - 134, r.y + 14, 130, 24), drops, _smallRight, Dim);
            var bar = new Rect(r.x + 4, r.y + 46, r.width - 8, 6);
            Round(bar, 3, Lit);
            if (share > 0.01f) Round(new Rect(bar.x, bar.y, Mathf.Max(6, bar.width * share), 6), 3, Ink);
            Write(new Rect(r.x + 4, r.y + 54, r.width - 80, 22), result, _small, Dim);
            float w = Wide(button, _small);
            var hit = new Rect(r.xMax - 10 - w, r.y + 54, w + 8, 22);
            GUI.enabled = ready;
            Write(hit, button, _small, Over(hit) ? Color.white : Ink);
            bool pressed = Press(hit);
            GUI.enabled = true;
            Tip(new Rect(r.x, r.y + 44, r.width, 32), ready ? "Briefly hides the fluid to compare with and without it (3 s)" : "Available while the fluid is moving");
            return pressed;
        }

        private static GUIStyle _smallRight { get { return _rightSmall ?? (_rightSmall = new GUIStyle(_small) { alignment = TextAnchor.MiddleRight }); } }
        private static GUIStyle _rightSmall;

        public enum Mark { Pause, Play, Brush }

        // Words at the bottom edge with a drawing in front, each in the middle of its share. Gives the pressed one or -1. lit: the first one is on.
        public static int Foot(string[] words, Mark[] marks, string[] tips, bool lit)
        {
            GUILayout.Space(12);
            Rect r = Place(29);
            Paint(new Rect(r.x, r.y, r.width, 1), Texture2D.whiteTexture, Edge);
            float share = r.width / words.Length;
            int pressed = -1;
            for (int i = 0; i < words.Length; i++)
            {
                var hit = new Rect(r.x + i * share, r.y + 6, share, 28);
                if (Over(hit)) Round(hit, 8, Row);
                Color c = Over(hit) || lit && i == 0 ? Ink : Soft;
                float w = Wide(words[i], _left), x = hit.center.x - (w + 24) / 2;
                Paint(new Rect(x, r.y + 11, 18, 18), marks[i] == Mark.Pause ? _pause : marks[i] == Mark.Play ? _play : _brush, c);
                Write(new Rect(x + 24, r.y + 10, w + 4, 20), words[i], _left, c);
                Tip(hit, tips[i]);
                if (Press(hit)) pressed = i;
            }
            return pressed;
        }

        // ---- menu ----

        // Reacts to the press itself and takes every press away from what lies below, so it has to be asked first for those and drawn last.
        // Gives the pressed line, or -1. A press beside it closes it. A line "name|value" has a minus and a plus: minus gives -2, plus -3, in the next line -4 and -5, and so on.
        public static int Menu(Rect window, string[] lines, int bad, float left = -1)
        {
            Event e = Event.current;
            var r = new Rect(left < 0 ? window.width - 12 - 196 : left, 42, 196, lines.Length * 32 + 10);
            r.y = Mathf.Max(0, Mathf.Min(r.y, window.height - r.height - 4));   // a short window would cut off the last line
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { MenuOpen = false; e.Use(); return -1; }
            if (e.type != EventType.Repaint && e.type != EventType.MouseDown) return -1;
            _inMenu = true;
            Round(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), 12, Off);
            Round(r, 11, Row);
            int pressed = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                var one = new Rect(r.x + 5, r.y + 5 + i * 32, r.width - 10, 32);
                if (lines[i].Contains("|"))
                {
                    Rect less = new Rect(one.xMax - 92, one.y + 4, 26, 24), more = new Rect(one.xMax - 28, one.y + 4, 26, 24);
                    string[] parts = lines[i].Split('|');
                    Write(new Rect(one.x + 10, one.y, 90, one.height), parts[0], _left, Ink);
                    Write(new Rect(less.xMax, one.y, more.x - less.xMax, one.height), parts[1], _middleOf(false), Ink);
                    if (Over(less)) Round(less, 6, Off);
                    if (Over(more)) Round(more, 6, Off);
                    Write(less, "−", _middleOf(false), Ink);
                    Write(more, "+", _middleOf(false), Ink);
                    if (e.type == EventType.MouseDown && less.Contains(e.mousePosition)) pressed = -2 - i * 2;
                    if (e.type == EventType.MouseDown && more.Contains(e.mousePosition)) pressed = -3 - i * 2;
                    continue;
                }
                if (Over(one)) Round(one, 7, Lit);
                Write(new Rect(one.x + 10, one.y, one.width - 20, one.height), lines[i], _left, i == bad ? Bad : Ink);
                if (e.type == EventType.MouseDown && one.Contains(e.mousePosition)) pressed = i;
            }
            _inMenu = false;
            if (e.type == EventType.MouseDown)
            {
                if (!r.Contains(e.mousePosition)) MenuOpen = false;
                e.Use();
            }
            return pressed;
        }
    }
}
