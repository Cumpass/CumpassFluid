using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using KKAPI.Utilities;
using Studio;
using UnityEngine;

namespace CumpassFluid
{
    // Keys in the Timeline plugin: everything the window offers for one liquid or rope, and clearing. Only touched when Timeline is installed.
    internal static class Keys
    {
        private const string Owner = "Cumpass Fluid", ClearId = "clear";
        private static float _was;
        private static int _frame = -9;
        private static bool _broken;
        private static IEnumerable _rows;   // no type of Timeline out here, or this class could not be loaded without Timeline

        private static Func<ObjectCtrlInfo, string> _nameOf;

        // find gives null for an object no liquid comes from, or no rope if the second value is true.
        internal static void Add(Func<ObjectCtrlInfo, bool, Liquid.Tap> find, Func<ObjectCtrlInfo, string> nameOf, Func<bool> any, Action clear)
        {
            _nameOf = nameOf;
            Func<ObjectCtrlInfo, Liquid.Tap> fluid = o => find(o, false), rope = o => find(o, true), both = o => find(o, false) ?? find(o, true);
            // On/Off, Speed, Length and the widths are in m/s and m. All others are 0..100, as in the window. The ids are in scenes, so they stay.
            Switch("on", "On/Off", fluid, t => t.Open, (t, v) => t.Open = v);
            Number("speed", "Speed", fluid, 0.1f, Liquid.MaxSpeed, t => t.Speed, (t, v) => t.Speed = v);
            Number("width", "Width", fluid, 0.002f, Liquid.MaxRadius, t => t.Radius, (t, v) => t.Radius = v);
            Part("continuity", "Continuity", fluid, t => t.Hold, (t, v) => t.Hold = v);
            Part("breakup", "Turbulence", fluid, t => t.Breakup, (t, v) => t.Breakup = v);
            Part("splash", "Splash", fluid, t => t.Splash, (t, v) => t.Splash = v);
            Number("viscosity", "Viscosity", fluid, 0, 100, t => t.Viscosity, (t, v) => t.Viscosity = v);
            Number("bounciness", "Bounciness", fluid, 0, 100, t => t.Bounciness, (t, v) => t.Bounciness = v);
            Part("stickiness", "Stickiness", fluid, t => t.Stick, (t, v) => t.Stick = v);

            Switch("ropeOn", "On/Off", rope, t => t.Open, (t, v) => t.Open = v);
            Number("ropeLength", "Length", rope, 0.1f, 3, t => t.Length, (t, v) => t.Length = v);
            Number("ropeWidth", "Width", rope, 0.002f, 0.05f, t => t.Girth, (t, v) => t.Girth = v);
            Part("ropeStretch", "Stretch", rope, t => t.Stretch, (t, v) => t.Stretch = v);
            Part("ropeStiffness", "Stiffness", rope, t => t.Bend, (t, v) => t.Bend = v);
            Part("ropeSwing", "Swing Duration", rope, t => t.Swing, (t, v) => t.Swing = v);
            Part("ropeFriction", "Friction", rope, t => t.Grip, (t, v) => t.Grip = v);

            Switch("translucent", "Translucent", both, t => t.ClearJelly, (t, v) => t.ClearJelly = v);
            Colour("color", "Color", both, t => t.Tint, (t, v) => t.Tint = v);
            Colour("thinColor", "Thin Parts", both, t => t.Thin, (t, v) => t.Thin = v);
            Colour("thickColor", "Thick Parts", both, t => t.Deep, (t, v) => t.Deep = v);
            Number("opacity", "Opacity / Color Strength", both, 0, 100, t => t.Opacity, (t, v) => t.Opacity = v);
            Part("gloss", "Gloss", both, t => t.Gloss, (t, v) => t.Gloss = v, 2);
            Part("glossSize", "Gloss Size", both, t => t.GlossSize, (t, v) => t.GlossSize = v);
            Part("reflection", "Reflection", both, t => t.Reflection, (t, v) => t.Reflection = v, 3);
            Part("refraction", "Refraction", both, t => t.Refraction, (t, v) => t.Refraction = v, 2);
            Part("glow", "Glow", both, t => t.Glow, (t, v) => t.Glow = v);
            Part("shadow", "Shadow", fluid, t => t.Shadow, (t, v) => t.Shadow = v);
            Switch("ropeShadow", "Shadow", rope, t => t.Shadow > 0, (t, v) => t.Shadow = v ? t.Shadow > 0 ? t.Shadow : 1 : 0);
            TimelineCompatibility.AddInterpolableModelDynamic<bool, object>(Owner, ClearId, "Clear All", (o, p, left, right, f) => ClearIfPassed(clear), null, o => any(), (o, p) => true, useOciInHash: false);
        }

        private static void Switch(string id, string name, Func<ObjectCtrlInfo, Liquid.Tap> tapOf, Func<Liquid.Tap, bool> get, Action<Liquid.Tap, bool> set)
        {
            Key(id, name, tapOf, get, set, (left, right, f) => left);
        }

        // A curve may overshoot, so what comes out is limited.
        private static void Number(string id, string name, Func<ObjectCtrlInfo, Liquid.Tap> tapOf, float min, float max, Func<Liquid.Tap, float> get, Action<Liquid.Tap, float> set)
        {
            Key(id, name, tapOf, get, set, (left, right, f) => Mathf.Clamp(Mathf.LerpUnclamped(left, right, f), min, max));
        }

        // A setting from 0 to most, as 0..100.
        private static void Part(string id, string name, Func<ObjectCtrlInfo, Liquid.Tap> tapOf, Func<Liquid.Tap, float> get, Action<Liquid.Tap, float> set, float most = 1)
        {
            Number(id, name, tapOf, 0, 100, t => get(t) / most * 100, (t, v) => set(t, v / 100 * most));
        }

        private static void Colour(string id, string name, Func<ObjectCtrlInfo, Liquid.Tap> tapOf, Func<Liquid.Tap, Color> get, Action<Liquid.Tap, Color> set)
        {
            Key(id, name, tapOf, get, set, (left, right, f) => Color.Lerp(left, right, f));
        }

        // Every object has keys of its own. Its name stands in front, so that rows of several objects can be told apart.
        private static void Key<V>(string id, string name, Func<ObjectCtrlInfo, Liquid.Tap> tapOf, Func<Liquid.Tap, V> get, Action<Liquid.Tap, V> set, Func<V, V, float, V> between)
        {
            TimelineCompatibility.AddInterpolableModelDynamic<V, object>(Owner, id, name, (o, p, left, right, f) => { Liquid.Tap t = tapOf(o); if (t != null) set(t, between(left, right, f)); }, null, o => tapOf(o) != null, (o, p) => { Liquid.Tap t = tapOf(o); return t == null ? default(V) : get(t); }, getFinalName: (n, o, p) => o == null ? n : _nameOf(o) + " " + n);
        }

        // An error in here would also keep Timeline from stopping, so after one only this key rests.
        private static void ClearIfPassed(Action clear)
        {
            if (_broken) return;
            try { if (Passed()) clear(); }
            catch (Exception e)
            {
                _broken = true;
                BepInEx.Logging.Logger.CreateLogSource(Owner).LogError("Clear All does not work with this version of Timeline. " + e);
            }
        }

        // The list Timeline keeps its rows in. It is private, but the same in every version from 1.1.2 to 1.6. The public GetAllInterpolables came only with 1.2.0.
        private static IEnumerable Rows()
        {
            const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;
            Type timeline = typeof(Timeline.Timeline);
            object self = timeline.GetField("_self", hidden).GetValue(null);
            return ((Dictionary<int, Timeline.Interpolable>)timeline.GetField("_interpolables", hidden).GetValue(self)).Values;
        }

        // Has playing gone past a clearing key since the last picture? The values handed over are the same before and after a single key, so its time has to be looked up.
        private static bool Passed()
        {
            float now = TimelineCompatibility.GetPlaybackTime(), was = _was;
            bool fresh = now < was || Time.frameCount > _frame + 1;   // gone back, or started again: a key right here counts too
            if (now < was) was = 0;
            _was = now;
            _frame = Time.frameCount;
            if (_rows == null) _rows = Rows();
            foreach (Timeline.Interpolable i in _rows)
                if (i.enabled && i.owner == Owner && i.id == ClearId)
                    foreach (float key in i.keyframes.Keys)
                        if (key <= now && (key > was || fresh && key == was)) return true;
            return false;
        }
    }
}
