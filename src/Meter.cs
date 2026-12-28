using UnityEngine;

namespace CumpassFluid
{
    // Pictures per second, and how much of a picture's time the liquid takes: one second with it, one second without.
    public class Meter
    {
        public float Ms;                // of one picture, 0 = not known yet
        public bool Limited;            // held back by a limit, not by the work
        public float With, Without;     // the last measurement in ms, 0 = none
        public string Note = "";
        public bool Busy { get { return _phase > 0; } }
        public bool Hide { get { return _phase == 2; } }   // the liquid must stand still and stay out of the picture

        private const float Settle = 0.4f, Long = 1;   // pictures already on their way to the graphics card are not counted
        private int _phase, _frames, _shownFrames, _lastFrame;
        private float _from, _shownFrom, _took;
        private int _vSync, _target;

        // Once per picture while the numbers are on screen. ready = the liquid moves and is drawn at the usual speed.
        public void Tick(bool ready)
        {
            float t = Time.realtimeSinceStartup;
            if (Time.frameCount != _lastFrame + 1) { _shownFrom = t; _shownFrames = -1; }
            _lastFrame = Time.frameCount;
            _shownFrames++;
            if (_shownFrames > 0 && t - _shownFrom >= 0.5f)
            {
                Ms = (t - _shownFrom) * 1000 / _shownFrames;
                Limited = Capped(Ms);
                _shownFrom = t;
                _shownFrames = 0;
            }

            if (!Busy) return;
            if (!ready) { Stop(); Note = "Measuring was interrupted. Press again."; return; }
            if (t < _from) return;
            if (_frames++ == 0) { _from = t; return; }
            if (t - _from < Long) return;
            float took = (t - _from) * 1000 / (_frames - 1);
            if (_phase == 1) { _took = took; Begin(2); return; }
            Stop();
            With = _took;
            Without = Mathf.Min(took, _took);
            Note = Near(took, Screen.currentResolution.refreshRate) ? "Limited by the monitor, so the real share may be larger." : With - Without < With * 0.1f ? "The fluid is light. Lower quality would hardly help." : "";
        }

        // A limit would make both seconds look the same, so it is lifted while measuring.
        public void Start()
        {
            _vSync = QualitySettings.vSyncCount;
            _target = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Note = "";
            With = Without = 0;
            Begin(1);
        }

        public void Stop()
        {
            if (!Busy) return;
            _phase = 0;
            QualitySettings.vSyncCount = _vSync;
            Application.targetFrameRate = _target;
        }

        private void Begin(int phase)
        {
            _phase = phase;
            _frames = 0;
            _from = Time.realtimeSinceStartup + Settle;
        }

        private static bool Capped(float ms)
        {
            int sync = QualitySettings.vSyncCount, limit = sync > 0 ? Screen.currentResolution.refreshRate / sync : Application.targetFrameRate;
            return limit > 0 && 1000 / ms > limit * 0.97f;
        }

        // Windows or the driver can hold the pictures to the screen's own rate even with the limit lifted.
        private static bool Near(float ms, int rate) { return rate > 0 && Mathf.Abs(1000 / ms / rate - 1) < 0.03f; }
    }
}
