using System;

namespace RapidFreeze
{
    internal enum Scheme { Drag, Tilt, Classic }

    // Distances are fractions of the shorter screen dimension, independent of DPI.
    internal sealed class MobileControls
    {
        public Scheme Mode;
        public int Sensitivity = 1;
        public bool Haptics = true;
        int? owner;
        float origin, neutral, filtered;
        public float DragValue { get; private set; }
        public bool Dragging => owner.HasValue;
        float Gain => Sensitivity == 0 ? .7f : Sensitivity == 2 ? 1.45f : 1f;

        public void Reset(float gravityX)
        {
            owner = null;
            DragValue = filtered = 0;
            neutral = gravityX;
        }

        static float Axis(float value, float deadZone, float range)
        {
            float amount = (Math.Abs(value) - deadZone) / (range - deadZone);
            return Math.Sign(value) * Math.Max(0f, Math.Min(1f, amount));
        }

        // Only the finger that started in the steering area owns steering until lifted.
        // A jump finger never becomes a steering finger when it crosses the middle.
        public bool Touch(int id, bool began, bool jumpZone, float x)
        {
            if (began && (Mode == Scheme.Tilt || (Mode == Scheme.Drag && jumpZone))) return true;
            if (Mode != Scheme.Drag) return false;
            if (began && !owner.HasValue)
            {
                owner = id;
                origin = x;
            }
            if (owner == id)
            {
                float range = .14f / Gain;
                origin = Math.Max(x-range, Math.Min(x+range,origin));
                DragValue = Axis(x-origin,.008f,range);
            }
            return false;
        }

        public void End(int id)
        {
            if (owner != id) return;
            owner = null;
            DragValue = 0;
        }

        public float Tilt(float gravityX, float dt)
        {
            filtered += (gravityX-neutral-filtered) * (1f-(float)Math.Exp(-18*dt));
            return Axis(filtered,.035f,.32f/Gain);
        }
    }
}
