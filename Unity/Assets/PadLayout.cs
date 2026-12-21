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

            public float DistanceSquared(float px, float py) => (px-x)*(px-x)+(py-y)*(py-y);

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

        public Pad steer = new Pad(), jump = new Pad();
        public bool initialized;
        float width, height;

        static float Clamp(float n,float min,float max) => Math.Max(min,Math.Min(n,max));

        public void Fit(float w,float h)
        {
            width = w;
            height = h;
            if (!initialized) Reset();
            else Resolve(steer);
        }

        public void Reset()
        {
            float inset = Math.Min(102/width,.25f);
            steer = new Pad { u=inset, v=1-62/height };
            jump = new Pad { u=1-inset, v=steer.v };
            initialized = true;
            Resolve(steer);
        }

        public void Swap()
        {
            steer.u = 1-steer.x/width;
            jump.u = 1-jump.x/width;
            Resolve(steer);
        }

        public void Move(Pad pad,float x,float y)
        {
            pad.u = x/width;
            pad.v = y/height;
            Resolve(pad);
            pad.u = pad.x/width;
            pad.v = pad.y/height;
        }

        // Project a colliding pad to the closest free edge, keeping the other pad still.
        public void Resolve(Pad pad)
        {
            steer.Place(width,height,154);
            jump.Place(width,height,130);
            var other = pad == steer ? jump : steer;
            float dx = pad.halfWidth+other.halfWidth+9;
            float dy = pad.halfHeight+other.halfHeight+10;
            if (Math.Abs(pad.x-other.x) >= dx || Math.Abs(pad.y-other.y) >= dy) return;
            float best = float.MaxValue, bestX = pad.x, bestY = pad.y;
            void Try(float x,float y)
            {
                if (x < pad.halfWidth+6 || x > width-pad.halfWidth-6 ||
                    y < 168+pad.halfHeight || y > height-pad.halfHeight-10) return;
                float d = pad.DistanceSquared(x,y);
                if (d < best) { best=d; bestX=x; bestY=y; }
            }
            Try(other.x-dx,pad.y);
            Try(other.x+dx,pad.y);
            Try(pad.x,other.y-dy);
            Try(pad.x,other.y+dy);
            pad.x = bestX;
            pad.y = bestY;
        }

        public bool IsJump(float x,float y)
        {
            if (jump.Contains(x,y,4)) return true;
            if (steer.Contains(x,y,4)) return false;
            return jump.DistanceSquared(x,y) < steer.DistanceSquared(x,y);
        }
    }
}
