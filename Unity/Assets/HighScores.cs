using System;
using System.Collections.Generic;
using System.Globalization;

namespace RapidFreeze
{
    // A single local board for Endless, one per duration for Timed.
    internal sealed class HighScores
    {
        public const int Limit = 10;
        static readonly CultureInfo Format = CultureInfo.InvariantCulture;

        internal sealed class Entry
        {
            public readonly int Value;
            public readonly DateTime When;
            public readonly string Score, Date, Time;

            public Entry(int value, DateTime when, bool endless)
            {
                Value = value;
                When = when;
                Score = endless ? string.Format(Format,"{0}:{1:00}.{2:00}",value/6000,value/100%60,value%100)
                                : value.ToString(Format);
                Date = when.ToString("MMM d, yyyy",Format);
                Time = when.ToString("h:mm:ss tt",Format);
            }
        }

        readonly List<Entry> entries = new List<Entry>(Limit+1);
        public IReadOnlyList<Entry> Entries => entries;
        public readonly Entry Latest;
        public readonly int Rank; // zero when outside the top ten

        public static string Key(SkatingRun run) => run.Endless ? "scores.v1.endless" :
            "scores.v1.timed." + run.Duration.ToString(Format);

        public HighScores(SkatingRun run, DateTime now, string saved)
        {
            if (!run.Finished) throw new InvalidOperationException("Only finished runs can be ranked.");
            // Stored in descending order, newest first on ties. Ignore invalid records.
            foreach (string row in saved.Split(';'))
            {
                string[] parts = row.Split(',');
                if (parts.Length != 2 ||
                    !int.TryParse(parts[0],NumberStyles.None,Format,out int value) ||
                    (!run.Endless && value > 100) ||
                    !long.TryParse(parts[1],NumberStyles.None,Format,out long ticks) ||
                    ticks > DateTime.MaxValue.Ticks || ticks == 0) continue;
                if (entries.Count > 0 && value > entries[entries.Count-1].Value) continue;
                entries.Add(new Entry(value,new DateTime(ticks),run.Endless));
                if (entries.Count == Limit) break;
            }
            int score = run.Endless ? (int)Math.Floor(run.Elapsed*100) : run.Points;
            Latest = new Entry(score,now,run.Endless);
            int index = entries.FindIndex(e => e.Value <= score);
            if (index < 0) index = entries.Count;
            if (index == Limit) return;
            Rank = index+1;
            entries.Insert(index,Latest);
            if (entries.Count > Limit) entries.RemoveAt(Limit);
        }

        // v1 stores points or survival centiseconds with local finish ticks, preserving the time shown when played.
        public string Serialize() => string.Join(";",entries.ConvertAll(e =>
            e.Value.ToString(Format)+","+e.When.Ticks.ToString(Format)));
    }
}
