using System;
using System.Collections.Generic;

namespace RapidFreeze
{
    internal enum Scheme { Drag, Tilt, Classic }

    // Distances are fractions of the shorter screen dimension, independent of DPI.
    internal sealed class MobileControls
    {
        public Scheme Mode;
        public int Sensitivity = 1;
        public bool Haptics = true;
        const float TapSlop = .022f;
        readonly Dictionary<int,(float x,float y,double start)> taps = new Dictionary<int,(float,float,double)>();
        int? owner;
        float origin, neutral, filtered;
        public float DragValue { get; private set; }
        public bool Tracking => owner.HasValue || taps.Count != 0;
        float Gain => Sensitivity == 0 ? .7f : Sensitivity == 2 ? 1.45f : 1f;

        public void Reset(float gravityX)
        {
            taps.Clear();
            owner = null;
            DragValue = filtered = 0;
            neutral = gravityX;
        }

        static float Axis(float value, float deadZone, float range)
        {
            float amount = (Math.Abs(value) - deadZone) / (range - deadZone);
            return Math.Sign(value) * Math.Max(0f, Math.Min(1f, amount));
        }

        // Decide on release so a drag can start anywhere. Once a finger travels
        // beyond the tolerance it cannot become a tap by returning to its start.
        static bool WithinTap(float dx,float dy) => dx*dx + dy*dy <= TapSlop*TapSlop;

        public bool Touch(int id,bool began,float x,float y,double now)
        {
            if (Mode == Scheme.Tilt) return began;
            if (Mode != Scheme.Drag) return false;
            if (began) taps[id] = (x,y,now);
            if (taps.TryGetValue(id,out var start) && !WithinTap(x-start.x,y-start.y))
            {
                taps.Remove(id);
                if (!owner.HasValue)
                {
                    owner = id;
                    origin = start.x;
                }
            }
            if (owner == id)
            {
                float range = .14f / Gain;
                origin = Math.Max(x-range, Math.Min(x+range,origin));
                DragValue = Axis(x-origin,.008f,range);
            }
            return false;
        }

        public bool End(int id,float x,float y,double now,bool canceled = false)
        {
            if (owner == id)
            {
                owner = null;
                DragValue = 0;
            }
            if (!taps.TryGetValue(id,out var start)) return false;
            taps.Remove(id);
            return !canceled && Mode == Scheme.Drag && now-start.start <= .30 &&
                   WithinTap(x-start.x,y-start.y);
        }

        public float Tilt(float gravityX, float dt)
        {
            filtered += (gravityX-neutral-filtered) * (1f-(float)Math.Exp(-18*dt));
            return Axis(filtered,.035f,.32f/Gain);
        }
    }
}
