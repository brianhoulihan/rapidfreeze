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

var pad = new MobileControls();
Check(pad.Mode == Scheme.Drag, "default drag");
Check(!pad.Touch(3,true,false,.48f), "anchor");
Near(pad.DragValue,0,"centered");
pad.Touch(3,false,true,.55f);
float gentle = pad.DragValue;
Check(gentle > 0 && gentle < 1, "proportional movement across midpoint");
Check(pad.Touch(5,true,true,.92f), "second thumb jumps");
Check(!pad.Touch(5,false,false,.24f), "held jump never repeats");
pad.End(5);
Near(pad.DragValue,gentle,"independent thumbs");
pad.Touch(3,false,false,.2f);
Near(pad.DragValue,-1,"left clamp");
pad.End(3);
Near(pad.DragValue,0,"release");
pad.Sensitivity = 2;
pad.Touch(6,true,false,.2f);
pad.Touch(6,false,false,.27f);
Check(pad.DragValue > gentle,"drag sensitivity");
pad.Reset(.12f);
Check(!pad.Dragging && pad.DragValue == 0, "pause clears steering");
pad.Mode = Scheme.Tilt;
Near(pad.Tilt(.13f,1),0,"tilt dead zone");
Check(pad.Touch(0,true,false,.1f) && pad.Touch(1,true,true,.9f),"tilt jump on either side");
Near(pad.Tilt(-.2f,1),-1,"tilt left");
Near(pad.Tilt(.5f,1),1,"tilt right");
pad.Reset(.18f);
Near(pad.Tilt(.18f,1),0,"recenter");
var analog = new SkatingRun();
var digital = new SkatingRun();
analog.Advance(.3,.5);
digital.Advance(.3,1);
Near(analog.Offset,digital.Offset*.5,"half steering");
Check(analog.Jump(),"jump while turning");
analog.Advance(.3,-.5);
Check(analog.Height > 0 && analog.Velocity < 0,"turn in midair");

using var doc = JsonDocument.Parse(Console.OpenStandardInput());
foreach (var scenario in doc.RootElement.EnumerateArray())
{
    bool endless = scenario.GetProperty("endless").GetBoolean();
    var r = new SkatingRun(scenario.GetProperty("seconds").GetInt32(), scenario.GetProperty("seed").GetUInt32(), endless);
    var course = scenario.GetProperty("course");
    // Compare movement on the same fixture. Unity's own clear opening and
    // progressively harder course are exercised separately below.
    r.Course.Clear();
    foreach (var expected in course.EnumerateArray())
    {
        r.Course.Add(new Obstacle((Hazard)expected[0].GetInt32(), expected[1].GetDouble(),
                                  expected[2].GetDouble(), expected[3].GetInt32()));
    }
    foreach (var frame in scenario.GetProperty("frames").EnumerateArray())
    {
        r.Advance(frame[0].GetDouble(), frame[1].GetInt32());
        Check(r.Points + r.Losses.Sum() == 100, "score accounting");
        Check(r.Course.Count == 0 || r.First <= r.Course.Count, "course window");
        if (!endless) Near(r.Remaining, frame[2].GetDouble(), "timer");
        if (endless && (r.Distance >= 355 || frame[3].GetDouble() >= 355)) continue;
        if (endless) Near(r.Elapsed, frame[2].GetDouble(), "elapsed");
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
        Near(r.Speed, frame[16].GetDouble(), "speed");
        Check(r.Finished == frame[17].GetBoolean(), "finish condition");
        Check(r.First == frame[18].GetInt32(), "first obstacle");
    }
    if (endless && !r.Finished) r.Advance(120,1);
    Check(r.Finished && (endless ? r.Points == 0 : r.Remaining == 0), "run finishes");
}
Check(checks > 0, "no scenarios");
foreach (bool endless in new[] { false, true })
{
    for (uint seed=0; seed<16; seed++)
    {
        var opening = new SkatingRun(60,seed,endless);
        opening.Advance(5,0);
        Check(opening.Course.All(o => o.Distance > opening.Distance+1.5), "five seconds of clear ice");
        Check(opening.Points == 100 && opening.Impacts == 0, "hands-free start");
        opening.Advance(2,0);
        if (seed % 2 == 0) opening.Jump();
        opening.Advance(1,0);
        Check(opening.Points == (seed % 2 == 0 ? 100 : 85), "opening jump timing");
    }
    foreach (var kind in new[] { Hazard.Hole, Hazard.Branch, Hazard.Crack, Hazard.Log, Hazard.Water, Hazard.Rock })
    {
        foreach (bool jump in new[] { false, true })
        {
            var run = new SkatingRun(60,12,endless);
            run.Course.Clear();
            run.Course.Add(new Obstacle(kind,3.8,0));
            if (jump)
            {
                Check(run.Jump(), "takeoff");
                run.Advance(.45,0);
                if (kind != Hazard.Water && kind != Hazard.Rock)
                    Check(run.Height > .75 && !run.Jump(), "apex and no double jump");
            }
            run.Advance(1,0);
            bool hit = !jump || kind == Hazard.Rock || kind == Hazard.Water;
            Check(run.Points == 100 - (hit ? SkatingRun.Penalty(kind) : 0), "clearance " + kind);
            Check(run.Height == 0, "landing");
        }
    }
    var early = new SkatingRun(60,12,endless);
    early.Course.Clear();
    early.Course.Add(new Obstacle(Hazard.Hole,7,0));
    early.Jump();
    early.Advance(.92,0);
    Check(early.Points == 85 && !early.Jump(), "landing in water blocks immediate takeoff");
    var longRun = new SkatingRun(120,12,endless);
    var seen = new HashSet<Hazard>();
    for (int t=0;t<100;t++)
    {
        foreach(var item in longRun.Course)
        {
            item.Hit = true;
            if (item.Distance <= longRun.Distance) seen.Add(item.Kind);
        }
        longRun.Advance(1,0);
        if (endless) Check(longRun.Course.Count < 64, "bounded obstacle window");
    }
    Check(seen.IsSupersetOf(new[]{Hazard.Crack,Hazard.Log,Hazard.Water,Hazard.Rock}), "all obstacle types");
}
Console.WriteLine($"{checks:N0} shared gameplay and Unity checks passed.");
