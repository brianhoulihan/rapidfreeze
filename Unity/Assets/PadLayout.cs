using System;

namespace RapidFreeze
{
    // The same safe-area coordinates drive editing, rendering and in-game hit tests.
    internal sealed class PadLayout
    {
        internal sealed class Pad
        {
            public float u, v, size = 1, opacity = 1;
            public float x, y, halfWidth, halfHeight;
            public bool Contains(float px, float py, float extra = 0) =>
                Math.Abs(px-x) <= halfWidth+extra && Math.Abs(py-y) <= halfHeight+extra;

            public void Place(float w, float h, float width)
            {
                size = Clamp(size,.8f,1.25f);
                opacity = Clamp(opacity,.25f,1);
                halfWidth = width*size*.5f;
                halfHeight = 29*size;
                x = Clamp(u*w,halfWidth+6,w-halfWidth-6);
                y = Clamp(v*h,168+halfHeight,h-halfHeight-10);
            }
        }

        public Pad steer = new Pad();
        public bool initialized;
        float width, height;

        static float Clamp(float n,float min,float max) => Math.Max(min,Math.Min(n,max));

        public void Fit(float w,float h)
        {
            width = w;
            height = h;
            if (!initialized) Reset();
            else steer.Place(width,height,154);
        }

        public void Reset()
        {
            float inset = Math.Min(102/width,.25f);
            steer = new Pad { u=inset, v=1-62/height };
            initialized = true;
            steer.Place(width,height,154);
        }

        public void Swap()
        {
            steer.u = 1-steer.x/width;
            steer.Place(width,height,154);
        }

        public void Move(Pad pad,float x,float y)
        {
            pad.u = x/width;
            pad.v = y/height;
            pad.Place(width,height,154);
            pad.u = pad.x/width;
            pad.v = pad.y/height;
        }
    }
}
