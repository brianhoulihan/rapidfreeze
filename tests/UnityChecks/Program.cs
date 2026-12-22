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

foreach (var (w,h) in new[] { (385,736), (390,844), (780,555), (1200,555) })
{
    var layout = new PadLayout();
    layout.Fit(w,h);
    var a = layout.steer;
    Check(a.x < w/2, "default steering side");
    layout.Swap();
    Check(a.x > w/2, "mirrored steering");
    layout.Move(a,w/2,220);
    Check(a.Contains(w/2,220), "moved steering");
    var random = new Random(48);
    for (int i=0; i<300; i++)
    {
        var target = a;
        target.size = (float)random.NextDouble()*2;
        target.opacity = (float)random.NextDouble();
        layout.Move(target,random.Next(-100,w+100),random.Next(-100,h+100));
        layout.Fit(w,h);
        Check(target.size >= .8f && target.size <= 1.25f && target.opacity >= .25f, "slider limits");
        Check(target.x >= target.halfWidth && target.x+target.halfWidth <= w &&
            target.y-target.halfHeight >= 167 && target.y+target.halfHeight <= h, "safe area");
    }
    layout.Reset();
    Check(layout.steer.x < w/2 && layout.steer.size == 1 && layout.steer.opacity == 1, "reset");
}

var pad = new MobileControls();
Check(pad.Mode == Scheme.Drag, "default drag");
foreach (float x in new[] { .02f,.5f,.97f,1.7f })
{
    Check(!pad.Touch(3,true,x,.1f,0),"wait for release");
    Check(pad.End(3,x+.005f,.1f,.1),"tap anywhere");
    Check(!pad.End(3,x,.1f,.12),"no repeat");
}
pad.Touch(3,true,.48f,.4f,0);
pad.Touch(3,false,.55f,.4f,.05);
float gentle = pad.DragValue;
Check(gentle > 0 && gentle < 1, "proportional movement across midpoint");
pad.Touch(5,true,.12f,.9f,.06);
Check(pad.End(5,.12f,.9f,.15),"second thumb jumps");
Near(pad.DragValue,gentle,"independent thumbs");
pad.Touch(3,false,.2f,.4f,.18);
Near(pad.DragValue,-1,"left clamp");
Check(!pad.End(3,.48f,.4f,.2),"drag returning to start never jumps");
Near(pad.DragValue,0,"release");
pad.Touch(4,true,.85f,.3f,0);
Check(!pad.End(4,.85f,.3f,.6),"hold");
pad.Touch(4,true,.85f,.3f,0);
Check(!pad.End(4,.85f,.4f,.1),"motion on release");
pad.Touch(4,true,.85f,.3f,0);
Check(!pad.End(4,.85f,.3f,.1,true),"canceled touch");
pad.Sensitivity = 2;
pad.Touch(6,true,.8f,.6f,0);
pad.Touch(6,false,.87f,.6f,.05);
Check(pad.DragValue > gentle,"drag sensitivity on right");
pad.Touch(7,true,.3f,.4f,.06);
pad.Reset(.12f);
Check(!pad.Tracking && pad.DragValue == 0 && !pad.End(7,.3f,.4f,.1), "pause clears steering and taps");
pad.Mode = Scheme.Tilt;
Near(pad.Tilt(.13f,1),0,"tilt dead zone");
Check(pad.Touch(0,true,.1f,.2f,0) && pad.Touch(1,true,.9f,.2f,0),"tilt jump on either side");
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

// Exercise real completed runs and round-trip the exact PlayerPrefs payload.
var stamp = new DateTime(2026,12,21,15,24,5);
SkatingRun CompleteTimed(int holes, int duration=60)
{
    var round = new SkatingRun(duration);
    round.Course.Clear();
    for (int i=0;i<holes;i++) round.Course.Add(new Obstacle(Hazard.Hole,6+22*i,0));
    round.Advance(duration,0);
    return round;
}
var perfect = CompleteTimed(0);
var lower = CompleteTimed(1);
Check(lower.Points == 85, "timed score fixture");
Check(HighScores.Key(perfect) != HighScores.Key(CompleteTimed(0,61)), "custom timed boards");
var firstScore = new HighScores(lower,stamp,"broken;110,3;1,9999999999999999999");
Check(firstScore.Rank == 1 && firstScore.Entries.Count == 1, "first valid score");
var best = new HighScores(perfect,stamp.AddSeconds(1),firstScore.Serialize());
Check(best.Entries[1].When == stamp && best.Entries[1].Value == 85, "score and local time survive reload");
var middle = new HighScores(lower,stamp.AddSeconds(2),best.Serialize());
Check(middle.Rank == 2 && middle.Entries[1] == middle.Latest, "highlight latest tied score");
for (int i=0; i<12; i++)
    best = new HighScores(perfect,stamp.AddMinutes(i+1),best.Serialize());
Check(best.Entries.Count == 10 && best.Entries[9].When == stamp.AddMinutes(3), "newest ten equal scores");
var outside = new HighScores(lower,stamp.AddHours(1),best.Serialize());
Check(outside.Rank == 0 && outside.Latest.Value == 85 && outside.Serialize() == best.Serialize(), "outside top ten");
var endlessA = new SkatingRun(30,12,true);
var endlessB = new SkatingRun(61,12,true);
Check(HighScores.Key(endlessA) == HighScores.Key(endlessB) &&
    HighScores.Key(endlessA) != HighScores.Key(perfect), "one separate endless board");
endlessA.Advance(120,1);
endlessB.Advance(8,0);
endlessB.Advance(120,1);
var shortRun = new HighScores(endlessA,stamp,"");
var longBoard = new HighScores(endlessB,stamp.AddDays(1),shortRun.Serialize());
Check(endlessB.Elapsed > endlessA.Elapsed && longBoard.Rank == 1 &&
    longBoard.Entries[1].Value == (int)Math.Floor(endlessA.Elapsed*100), "longer survival wins");
bool rejected = false;
try { new HighScores(new SkatingRun(),stamp,""); }
catch (InvalidOperationException) { rejected = true; }
Check(rejected, "unfinished run excluded");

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
    var starts = new List<Obstacle[]>();
    for (uint seed=0; seed<64; seed++)
    {
        var opening = new SkatingRun(60,seed,endless);
        opening.Advance(4,0);
        Check(opening.Course[0].Distance > opening.Distance+1.5, "four seconds of clear ice");
        Check(opening.Points == 100 && opening.Impacts == 0, "hands-free start");
        starts.Add(opening.Course.Take(3).ToArray());
        opening.Advance(.5,0);
        Check(opening.Course[0].Hit || opening.Course[0].Distance < opening.Distance, "first obstacle by 4.5 seconds");
    }
    for (int i=0; i<3; i++)
    {
        var slot = starts.Select(start => start[i]);
        Check(slot.Select(o => o.Kind).ToHashSet().SetEquals(new[] { Hazard.Hole, Hazard.Branch }), "opening types " + i);
        Check(slot.Select(o => Math.Sign(o.Offset)).Distinct().Count() == 3, "opening lanes " + i);
        Check(slot.Select(o => o.Distance).Distinct().Count() > 1, "opening spacing " + i);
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
