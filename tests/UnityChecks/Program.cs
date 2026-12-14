using RapidFreeze;
using System.Text.Json;

int checks = 0;
void Check(bool ok, string what)
{
    if (!ok) throw new Exception("Mismatch at " + what);
    checks++;
}
void Near(double value, double expected, string field)
{
    Check(Math.Abs(value - expected) < .000001, $"{field} {value} vs {expected}");
}

using var doc = JsonDocument.Parse(Console.OpenStandardInput());
foreach (var scenario in doc.RootElement.EnumerateArray())
{
    var r = new SkatingRun(scenario.GetProperty("seconds").GetInt32(), scenario.GetProperty("seed").GetUInt32());
    var course = scenario.GetProperty("course");
    Check(r.Course.Count == course.GetArrayLength(), "course length");
    int i = 0;
    foreach (var expected in course.EnumerateArray())
    {
        var item = r.Course[i++];
        Check((int)item.Kind == expected[0].GetInt32() && item.Seed == expected[3].GetInt32(), "obstacle");
        Near(item.Distance, expected[1].GetDouble(), "distance");
        Near(item.Offset, expected[2].GetDouble(), "offset");
    }
    foreach (var frame in scenario.GetProperty("frames").EnumerateArray())
    {
        r.Advance(frame[0].GetDouble(), frame[1].GetInt32());
        Near(r.Remaining, frame[2].GetDouble(), "timer");
        Near(r.Distance, frame[3].GetDouble(), "progress");
        Near(r.Offset, frame[4].GetDouble(), "steering");
        Near(r.Velocity, frame[5].GetDouble(), "velocity");
        Near(River.Center(r.Distance), frame[6].GetDouble(), "bend");
        Near(River.HalfWidth(r.Distance), frame[7].GetDouble(), "bank");
        Near(River.Clearing(r.Distance), frame[8].GetDouble(), "meadow");
        Check(r.Points == frame[9].GetInt32() && r.Points + r.Losses.Sum() == 100, "score");
        for (int j = 0; j < 3; j++)
        {
            Check(r.Hits[j] == frame[10+j].GetInt32(), "collision count");
            Check(r.Losses[j] == frame[13+j].GetInt32(), "losses");
        }
    }
    Check(r.Remaining == 0, "run finishes");
}
Check(checks > 0, "no scenarios");
Console.WriteLine($"{checks:N0} checks passed against the browser simulation.");
