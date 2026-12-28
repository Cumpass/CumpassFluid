namespace CumpassFluid
{
    // How many steps the liquid may make for one picture. Below 60 pictures a second it needs two now and then to keep its speed, but where the liquid itself is what takes long,
    // a second step makes the next picture later still, and one step more work turns 50 pictures a second into 25. Then one step is better: the liquid runs a little slower, the studio does not.
    public class Pace
    {
        private float _sum;     // half a second is looked at as a whole, so that a single late picture decides nothing
        private int _count;
        private float _with;    // the time of a picture with two steps, while one step is being tried, otherwise 0
        private float _known;   // the time at which the answer was found. Asked again only when it has changed much, or a studio held at 30 pictures would see the liquid slow down again and again
        private int _most = 2;

        public int Most(float seconds)
        {
            if (seconds > 0.25f) return _most;   // loading, not drawing
            if (_count++ == 0) return _most;     // still the picture from before the change
            _sum += seconds;
            if (_sum < 0.5f) return _most;
            float frame = _sum / (_count - 1);
            _sum = _count = 0;
            if (_with > 0)   // did one step help?
            {
                if (frame > _with * 0.75f) { _most = 2; _known = _with; }
                else _known = frame;
                _with = 0;
            }
            else if (_most == 2)
            {
                if (frame < 1 / 40f) _known = 0;
                else if (frame > _known * 1.25f) { _with = frame; _most = 1; }
            }
            else if (frame < _known * 0.8f || frame > _known * 1.25f) { _most = 2; _known = 0; }   // the liquid has become lighter, or something else heavier
            return _most;
        }
    }
}
