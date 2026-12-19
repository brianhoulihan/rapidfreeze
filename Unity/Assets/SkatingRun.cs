using System;
using System.Collections.Generic;

namespace RapidFreeze
{
    public enum Hazard { Hole, Branch, Bank, Crack, Log, Water, Rock }

    public sealed class Obstacle
    {
        public readonly Hazard Kind;
        public readonly double Distance, Offset;
        public readonly int Seed;
        public bool Hit;
        public bool RequiresJump => Kind == Hazard.Crack || Kind == Hazard.Log;

        public bool Contact(double dx, double dz, double height)
        {
            switch (Kind)
            {
                case Hazard.Branch: return height < .29 && Math.Abs(dx) < 1.42 && Math.Abs(dz) < .55;
                case Hazard.Crack: return height < .06 && Math.Abs(dz) < .35;
                case Hazard.Log: return height < .51 && Math.Abs(dz) < .47;
                case Hazard.Rock: return dx*dx/1.21 + dz*dz < 1;
                case Hazard.Water: return dx*dx/4 + dz*dz/2.25 < 1;
                default: return height < .05 && dx*dx/1.5625 + dz*dz/1.0816 < 1;
            }
        }

        public Obstacle(Hazard kind, double distance, double offset, int seed = 0)
        {
            Kind = kind;
            Distance = distance;
            Offset = offset;
            Seed = seed;
        }
    }

    // The course uses distance downstream and offset from the centreline.
    // This keeps collision checks independent of camera yaw and render meshes.
    public static class River
    {
        public static double Center(double s) =>
            7 * Math.Sin(s / 23) - 2.9 * Math.Sin(s / 9) + 10 * Math.Sin(s / 43);

        public static double HalfWidth(double s) =>
            5.18 + .48 * Math.Sin(s / 13) - .32 * Math.Sin(s / 6.4);

        public static double Heading(double s) => (Center(s + .25) - Center(s - .25)) * 2;

        public static double Clearing(double s)
        {
            double d = Math.Abs(((s + 1) % 212 + 212) % 212 - 106);
            return Math.Max(0, Math.Min(1, (39 - d) / 14));
        }

        public static List<Obstacle> Generate(uint seed, double length) =>
            new Generator(seed).Extend(length);

        // Keep the random stream and lane history when adding more river.
        internal sealed class Generator
        {
            readonly List<Obstacle> items = new List<Obstacle>();
            uint seed;
            int previous, crossing, detour;
            // Approximate 20, 40 and 60 seconds at cruising speed.
            double nextCrossing = 181, nextDetour = 390;
            // At five seconds the faster of the two starts has covered 42.82 m.
            const double LeadIn = 42;
            double s = LeadIn + 36;

            public Generator(uint seed)
            {
                this.seed = seed;
                Add(Hazard.Hole, LeadIn + 3.8, -2.75);
                Add(Hazard.Branch, LeadIn + 6.5, 2.67);
                Add(Hazard.Hole, LeadIn + 21, 0);
            }

            // Match the unsigned 32-bit stream used in the browser game.
            double Next()
            {
                seed = unchecked(seed * 1664525u + 1013904223u);
                return seed / 4294967296.0;
            }
            void Add(Hazard kind, double at, double offset) =>
                items.Add(new Obstacle(kind, at, offset, (int)(Next() * 100000)));

            public List<Obstacle> Extend(double length)
            {
                for (; s < length; s += 13 + Next() * 6)
                {
                    if (s >= nextCrossing)
                    {
                        Add(crossing++ % 2 == 0 ? Hazard.Crack : Hazard.Log, s, 0);
                        nextCrossing = s + 65 + Next()*22;
                        continue;
                    }
                    if (s >= nextDetour)
                    {
                        int side = Next() < .5 ? -1 : 1;
                        Add(detour++ % 2 == 0 ? Hazard.Rock : Hazard.Water, s, side*1.45);
                        // A branch in the open lane asks for both a turn and a jump.
                        if (s >= 630 && Next() < .65) Add(Hazard.Branch,s+.6,-side*2.37);
                        nextDetour = s + 48 + Next()*14;
                        continue;
                    }
                    int lane = (int)(Next() * 3) - 1;
                    if (lane == previous) lane = (lane + 2) % 3 - 1;
                    var kind = Next() < .52 ? Hazard.Hole : Hazard.Branch;
                    Add(kind, s, lane * (2.55 + Next() * .6));
                    if (s > 65 && Next() < .44)
                    {
                        int side = lane == 0 ? (Next() < .5 ? 1 : -1) : 0;
                        Add(kind == Hazard.Hole ? Hazard.Branch : Hazard.Hole, s + .9, side * 2.9);
                    }
                    previous = lane;
                }
                return items;
            }
        }
    }

    public sealed class SkatingRun
    {
        public const int MaxSeconds = 3600;
        public readonly int Duration;
        public readonly bool Endless;
        readonly River.Generator generator;
        public readonly List<Obstacle> Course;
        public readonly int[] Hits = new int[7], Losses = new int[7];
        public double Elapsed { get; private set; }
        public double Remaining => Endless ? double.PositiveInfinity : Duration - Elapsed;
        public bool Finished => Endless ? Points == 0 : Remaining <= 0;
        public int SpeedStep => (int)(Elapsed / 10);
        public double Speed => Endless ? 8.4 * (1 + SpeedStep / 10.0) : 8.4 + Math.Min(Elapsed * .065, 3.2);
        public double Distance { get; private set; }
        public double Offset { get; private set; }
        public double Velocity { get; private set; }
        public int Points { get; private set; } = 100;
        public int First { get; private set; }
        public int Impacts { get; private set; }
        public Hazard LastHit { get; private set; }
        public int LastLoss { get; private set; }
        public int ImpactSide { get; private set; }
        public double ImpactAge => Elapsed - hitTime;
        double hitTime = double.NegativeInfinity;
        int bankSide;
        public const double Windup = .07, Flight = .76;
        double jumpTime = double.NegativeInfinity;
        public double JumpAge => Elapsed - jumpTime;
        public bool InWater => LastHit == Hazard.Hole || LastHit == Hazard.Water;
        public double Height
        {
            get
            {
                double t = JumpAge - Windup;
                return t > 0 && t < Flight ? 5.6*t*(Flight-t) : 0;
            }
        }

        public bool Jump()
        {
            if (Finished || JumpAge < Windup + Flight + .13 || (InWater && ImpactAge < .86)) return false;
            jumpTime = Elapsed;
            return true;
        }

        public SkatingRun(int seconds = 60, uint seed = 12, bool endless = false)
        {
            if (seconds < 1 || seconds > MaxSeconds)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            Duration = seconds;
            Endless = endless;
            if (endless)
            {
                generator = new River.Generator(seed);
                Course = generator.Extend(360);
            }
            else Course = River.Generate(seed, seconds * 12 + 90);
        }

        public static int Penalty(Hazard kind) => kind switch
        {
            Hazard.Bank => 5,
            Hazard.Hole or Hazard.Log => 15,
            Hazard.Water => 20,
            _ => 10
        };

        void Collide(Hazard kind)
        {
            if (ImpactAge < 1.05) return;
            LastHit = kind;
            if (InWater || kind == Hazard.Rock) jumpTime = double.NegativeInfinity;
            LastLoss = Math.Min(Points, Penalty(kind));
            Points -= LastLoss;
            Hits[(int)kind]++;
            Losses[(int)kind] += LastLoss;
            hitTime = Elapsed;
            ImpactSide = Offset < 0 ? -1 : 1;
            Impacts++;
        }

        public void Advance(double seconds, double direction)
        {
            // Limit to 10 ms steps so even a slow frame catches thin branches.
            double until = Endless ? Elapsed + seconds : Math.Min(Duration, Elapsed + seconds);
            while (Elapsed < until && !Finished)
            {
                double dt = Math.Min(.01, until - Elapsed);
                double speed = Speed;
                // Split at speed changes and keep even very fast steps shorter than a branch.
                if (Endless) dt = Math.Min(dt, Math.Min((SpeedStep + 1) * 10 - Elapsed, .5 / speed));
                Elapsed = Math.Min(until, Elapsed + dt);
                bool recovering = InWater && ImpactAge < .72;
                Distance += dt * (Endless ? speed : Speed) * (recovering ? .32 : 1);
                double input = bankSide == 0 ? direction : -bankSide;
                double response = Height > 0 && bankSide == 0 ? 3.5 : 9.5;
                Velocity += (input * 7.6 - Velocity) * (1 - Math.Exp(-response * dt));
                Offset += Velocity * dt;

                double edge = River.HalfWidth(Distance) - .44;
                if (Math.Abs(Offset) >= edge)
                {
                    int side = Math.Sign(Offset);
                    Offset = side * edge;
                    Velocity = -side * 3.8;
                    if (bankSide != side) Collide(Hazard.Bank);
                    bankSide = side;
                }
                else if (Math.Abs(Offset) < edge - 1.28) bankSide = 0;

                while (First < Course.Count && Course[First].Distance < Distance - 2) First++;
                if (Endless && First >= 10)
                {
                    Course.RemoveRange(0, First - 3);
                    First = 3;
                    generator.Extend(Distance + 360);
                }
                for (int i = First; i < Course.Count; i++)
                {
                    var item = Course[i];
                    double dz = Distance - item.Distance;
                    if (dz < -1.5) break;
                    if (item.Hit) continue;
                    double dx = Offset - item.Offset;
                    if (!item.Contact(dx,dz,Height)) continue;
                    item.Hit = true;
                    Collide(item.Kind);
                }
            }
        }
    }
}
