using System;
using System.Collections.Generic;

namespace RapidFreeze
{
    public enum Hazard { Hole, Branch, Bank }

    public sealed class Obstacle
    {
        public readonly Hazard Kind;
        public readonly double Distance, Offset;
        public readonly int Seed;
        public bool Hit;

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

        public static List<Obstacle> Generate(uint seed, double length)
        {
            // Match the unsigned 32-bit stream used in the browser game.
            double Next()
            {
                seed = unchecked(seed * 1664525u + 1013904223u);
                return seed / 4294967296.0;
            }
            var items = new List<Obstacle>();
            void Add(Hazard kind, double at, double offset) =>
                items.Add(new Obstacle(kind, at, offset, (int)(Next() * 100000)));

            Add(Hazard.Hole, 3.8, -2.75);
            Add(Hazard.Branch, 6.5, 2.67);
            Add(Hazard.Hole, 21, 0);
            int previous = 0;
            for (double s = 36; s < length; s += 13 + Next() * 6)
            {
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

    public sealed class SkatingRun
    {
        public const int MaxSeconds = 3600;
        public readonly int Duration;
        public readonly List<Obstacle> Course;
        public readonly int[] Hits = new int[3], Losses = new int[3];
        public double Elapsed { get; private set; }
        public double Remaining => Duration - Elapsed;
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

        public SkatingRun(int seconds = 60, uint seed = 12)
        {
            if (seconds < 1 || seconds > MaxSeconds)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            Duration = seconds;
            Course = River.Generate(seed, seconds * 12 + 90);
        }

        public static int Penalty(Hazard kind) =>
            kind == Hazard.Hole ? 15 : kind == Hazard.Branch ? 10 : 5;

        void Collide(Hazard kind)
        {
            if (ImpactAge < 1.05) return;
            LastHit = kind;
            LastLoss = Math.Min(Points, Penalty(kind));
            Points -= LastLoss;
            Hits[(int)kind]++;
            Losses[(int)kind] += LastLoss;
            hitTime = Elapsed;
            ImpactSide = Offset < 0 ? -1 : 1;
            Impacts++;
        }

        public void Advance(double seconds, int direction)
        {
            // Limit to 10 ms steps so even a slow frame catches thin branches.
            double until = Math.Min(Duration, Elapsed + seconds);
            while (Elapsed < until)
            {
                double dt = Math.Min(.01, until - Elapsed);
                Elapsed = Math.Min(until, Elapsed + dt);
                bool recovering = LastHit == Hazard.Hole && ImpactAge < .72;
                double speed = 8.4 + Math.Min(Elapsed * .065, 3.2);
                Distance += dt * speed * (recovering ? .32 : 1);
                int input = bankSide == 0 ? direction : -bankSide;
                Velocity += (input * 7.6 - Velocity) * (1 - Math.Exp(-9.5 * dt));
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
                for (int i = First; i < Course.Count; i++)
                {
                    var item = Course[i];
                    double dz = Distance - item.Distance;
                    if (dz < -1.5) break;
                    if (item.Hit) continue;
                    double dx = Offset - item.Offset;
                    bool overlap = item.Kind == Hazard.Branch
                        ? Math.Abs(dx) < 1.42 && Math.Abs(dz) < .55
                        : dx * dx / (1.25 * 1.25) + dz * dz / (1.04 * 1.04) < 1;
                    if (!overlap) continue;
                    item.Hit = true;
                    Collide(item.Kind);
                }
            }
        }
    }
}
