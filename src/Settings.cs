using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace CumpassFluid
{
    // All sliders of one tap as text, one "Name=value" line each, for scenes and preset files.
    // Unknown names are skipped and missing ones left alone, so old and new versions can read each other.
    public static class Settings
    {
        private static readonly FieldInfo[] Fields = typeof(Liquid.Tap).GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => f.FieldType.IsValueType).ToArray();

        // tapOnly = without floor, drop size and maximum, which belong to the scene and not to one tap.
        public static string Write(Liquid q, Liquid.Tap tap, bool tapOnly)
        {
            var text = new StringBuilder();
            foreach (FieldInfo f in Fields)
            {
                object v = f.GetValue(tap);
                text.Append(f.Name).Append('=').Append(v is Color ? "#" + ColorUtility.ToHtmlStringRGB((Color)v) : Convert.ToString(v, CultureInfo.InvariantCulture)).Append('\n');
            }
            if (!tapOnly) text.Append(string.Format(CultureInfo.InvariantCulture, "FloorY={0}\nCap={1}\nDropSize={2}\n", q.FloorY, q.Cap, q.DropSize));
            return text.ToString();
        }

        public static void Read(Liquid q, Liquid.Tap tap, string text, bool tapOnly)
        {
            float amount = 1;
            foreach (string line in text.Split('\n'))
            {
                int at = line.IndexOf('=');
                if (at < 1) continue;
                string name = line.Substring(0, at).Trim(), value = line.Substring(at + 1).Trim();
                float number;
                bool isNumber = float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number) && !float.IsNaN(number) && !float.IsInfinity(number);
                if (name == "Amount" && isNumber) amount = Mathf.Clamp01(number);
                if (!tapOnly && isNumber)
                {
                    if (name == "FloorY") q.FloorY = Mathf.Clamp(number, -100, 100);
                    // A damaged file must not be able to freeze the graphics card.
                    if (name == "Cap") q.Cap = (int)Mathf.Clamp(number, 5000, 1000000);
                    if (name == "DropSize") q.DropSize = Mathf.Clamp(number, 0.6f, 3);
                }
                FieldInfo f = Fields.FirstOrDefault(x => x.Name == name);
                if (f == null) continue;
                bool flag;
                Color color;
                if (f.FieldType == typeof(float) && isNumber) f.SetValue(tap, number);
                else if (f.FieldType == typeof(bool) && bool.TryParse(value, out flag)) f.SetValue(tap, flag);
                else if (f.FieldType == typeof(Color) && ColorUtility.TryParseHtmlString(value, out color)) f.SetValue(tap, color);
            }
            // Before 0.5.1 a second slider, Amount, also set the width of the stream.
            tap.Radius *= Mathf.Sqrt(amount);
            tap.Memory = Mathf.Clamp(tap.Memory, 0.01f, 2);
            tap.Radius = Mathf.Clamp(tap.Radius, 0.002f, Liquid.MaxRadius);
            tap.Speed = Mathf.Clamp(tap.Speed, 0.1f, Liquid.MaxSpeed);
            tap.Stiffness = Mathf.Clamp(tap.Stiffness, 0.04f, Liquid.Firmest);
            tap.Texture = Mathf.Clamp(Mathf.Round(tap.Texture), 0, 5);
            tap.Thickness = Mathf.Clamp(tap.Thickness, 0, 3);
            tap.Length = Mathf.Clamp(tap.Length, 0.1f, 3);
            tap.Girth = Mathf.Clamp(tap.Girth, 0.002f, 0.05f);
            tap.Stretch = Mathf.Clamp01(tap.Stretch);
            tap.Bend = Mathf.Clamp01(tap.Bend);
            tap.Swing = Mathf.Clamp01(tap.Swing);
            tap.Grip = Mathf.Clamp01(tap.Grip);
            tap.Hold = Mathf.Clamp01(tap.Hold);
            tap.Breakup = Mathf.Clamp01(tap.Breakup);
            tap.Splash = Mathf.Clamp01(tap.Splash);
            tap.Gloss = Mathf.Clamp(tap.Gloss, 0, 2);
            tap.GlossSize = Mathf.Clamp01(tap.GlossSize);
            tap.Reflection = Mathf.Clamp(tap.Reflection, 0, 3);
            tap.Refraction = Mathf.Clamp(tap.Refraction, 0, 2);
            tap.Glow = Mathf.Clamp01(tap.Glow);
            tap.Shadow = Mathf.Clamp01(tap.Shadow);
            tap.Stick = Mathf.Clamp01(tap.Stick);   // more would leave no number at all
        }
    }
}
