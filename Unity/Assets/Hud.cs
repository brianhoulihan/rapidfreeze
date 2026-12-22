using UnityEngine;
using static RapidFreeze.Geometry;
using static UnityEngine.Mathf;

namespace RapidFreeze
{
    // Painting and hit testing share a layout measured inside the phone's safe area.
    internal sealed partial class Hud
    {
        const int Ink = 0x102e53, Plum = 0x251e49, Frost = 0xd9f7ff;
        const int Orange = 0xff6426, Peach = 0xffdaa9, White = 0xffffff;
        static readonly string[] Names = { "Ice hole", "Branch", "Riverbank", "Ice crack", "Log", "Open water", "Rock" };
        readonly Font title = Resources.Load<Font>("LilitaOne");
        readonly Font text = Resources.Load<Font>("Nunito");
        readonly Texture2D star = ScoreStar();
        readonly GUIStyle style = new GUIStyle
        {
            alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow,
            richText = false, wordWrap = false
        };

        // Re-enable the indicator and its layout editor together. Saved layouts stay intact.
        static readonly bool ShowDragIndicator = false;
        readonly MobileControls controls;
        readonly bool canTilt;
        public Hud(MobileControls controls, bool canTilt)
        {
            this.controls = controls;
            this.canTilt = canTilt;
        }

        string Hint => controls.Mode == Scheme.Drag ? "Drag to steer  /  Tap anywhere to jump" :
                       controls.Mode == Scheme.Tilt ? "Tilt to steer  /  Tap to jump" :
                       Input.touchSupported ? "Hold either side  /  Tap Jump" : "A / D to steer  /  W or Up to jump";

        float scale, x0, y0, w, h, cx, cy;
        bool paint, portrait;
        Vector2 point;
        Control selected;
        public int Digit { get; private set; }
        public float HeaderHeight => 70*scale;

        static Texture2D ScoreStar()
        {
            const int side = 64;
            var icon = new Texture2D(side,side,TextureFormat.RGBA32,true) { name = "Score star" };
            var pixels = new Color32[side*side];
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    var p = new Vector2(x-31.5f,y-29.5f);
                    float rotation = Abs(Repeat(Atan2(p.x,p.y)+PI/5,PI*.4f)-PI/5);
                    float edge = p.magnitude*(Cos(rotation)+1.72f*Sin(rotation));
                    if (edge > 30) continue;
                    pixels[x+y*side] = Tint(edge > 25 ? 0xffec9c : y < 25 ? 0xff9924 : 0xffce29);
                }
            icon.SetPixels32(pixels);
            icon.Apply(true,true);
            return icon;
        }

        public void Dispose() => Object.Destroy(star);

        Rect Area(float x,float y,float width,float height) =>
            new Rect(x0+(x-width/2)*scale,y0+(y-height/2)*scale,width*scale,height*scale);

        float padOpacity = 1;

        void Fill(float x,float y,float width,float height,int color,float radius = 0,byte opacity = 255)
        {
            if (!paint) return;
            GUI.DrawTexture(Area(x,y,width,height),Texture2D.whiteTexture,ScaleMode.StretchToFill,
                true,0,Tint(color,1,(byte)(opacity*padOpacity)),0,radius*scale);
        }

        void Label(string caption,float x,float y,float size,int color = White,bool display = true)
        {
            if (!paint) return;
            style.font = display ? title : text;
            style.fontSize = RoundToInt(size*scale);
            style.normal.textColor = Tint(color,1,(byte)(255*padOpacity));
            GUI.Label(Area(x,y,w,size*1.36f),caption,style);
        }

        void Button(Control action,string label,float x,float y,float width,float height=44,
                    bool active=false,bool primary=false,float size=19)
        {
            if (!paint)
            {
                if (Area(x,y,width,height).Contains(point)) selected = action;
                return;
            }
            float r = height/2;
            Fill(x,y+4,width+1,height+1,Ink,r,190);
            Fill(x,y,width,height,primary ? White : Frost,r,238);
            Fill(x,y,width-3,height-3,primary ? Orange : active ? Peach : Plum,r-1,248);
            if (primary)
            {
                Fill(x,y+height*.29f,width*.79f,2,0xfc491d,1);
                Label(label,x,y+2,size,0xcd390f);
            }
            Label(label,x,y,size,active ? Plum : White);
        }

        static string Clock(double seconds)
        {
            int t = (int)System.Math.Ceiling(seconds);
            return (t/60)+":"+(t%60).ToString("00");
        }

        void Logo()
        {
            float size = Min(76,(w-42)/6.2f);
            float y = portrait ? 108 : w < 940 ? 92 : 84;
            float d = size*.063f;
            const string name = "SHIVER RIVER";
            for (int j=0;j<2;j++)
            {
                float r = d*(j==0 ? 1.38f : 1);
                for (int k=0;k<12;k++)
                {
                    float a = k*PI/6;
                    Label(name,cx+r*Cos(a),y+r*Sin(a)+d*.6f,size,j==0 ? Frost : Ink);
                }
            }
            Label(name,cx,y+d*.73f,size,0x3c99c7);
            Label(name,cx,y,size,0xedfcff);
        }

        void Header(ScreenMode mode, SkatingRun run, bool muted)
        {
            bool menu = mode == ScreenMode.Menu;
            float y = 35;
            Fill(62,y+3,98,42,Ink,21,163);
            Fill(62,y,98,42,Frost,21);
            Fill(62,y,95,39,Plum,19,250);
            if (paint) GUI.DrawTexture(Area(35,y,29,29),star);
            Label(run.Points.ToString(),73,y,23);
            bool edit = menu && !run.Endless;
            string time = run.Endless ? Clock(System.Math.Floor(run.Elapsed)) : Clock(run.Remaining);
            Button(edit ? Control.Timer : Control.None,time+(edit ? "  v" : ""),167,y,100,42,false,false,22);
            if (run.Endless && !menu)
            {
                bool faster = run.SpeedStep > 0 && run.Elapsed % 10 < 1.5;
                Fill(62,80,96,31,faster ? Peach : Plum,16,242);
                Label($"Speed  {1+run.SpeedStep/10f:F1}x",62,80,15,faster ? Plum : Frost);
            }
            Button(Control.Sound,muted ? "Muted" : "Sound",w-106,y,74,42,!muted,false,16);
            if (menu) Button(Control.Help,"?",w-40,y,47,44,false,false,23);
            else
            {
                Button(Control.Pause,"",w-40,y,44,44);
                Fill(w-45,y,6,20,White,1.5f);
                Fill(w-35,y,6,20,White,1.5f);
            }
            if (!portrait && !Application.isMobilePlatform)
                Button(Control.Fullscreen, Screen.fullScreen ? "Window" : "Full screen",w-204,y,106,42,false,false,16);
        }

        void Intro(bool dusk,bool endless)
        {
            if (paint) Logo();
            float x = portrait ? cx : 105, y = portrait ? 194 : h-44;
            Fill(x,y+3,177,45,Ink,24,154);
            Fill(x,y,177,45,Plum,23,236);
            Button(Control.Day,"Day",x-42,y,79,37,!dusk);
            Button(Control.Dusk,"Dusk",x+42,y,79,37,dusk);
            x = portrait ? cx : w-126;
            y = portrait ? h-149 : h-44;
            Fill(x,y+3,218,50,Ink,25,154);
            Fill(x,y,218,50,Plum,25,236);
            Button(Control.Timed,"Timed",x-53,y,102,42,!endless);
            Button(Control.Endless,"Endless",x+53,y,102,42,endless);
            Button(Control.Start,"Start skating",cx,h-80,226,55,false,true,27);
            Button(Control.Controls,"Controls",portrait ? cx : 105,portrait ? 252 : h-103,172,44);
            string help = Hint;
            if (endless) help = "Faster every 10s  /  Ends at 0 points";
            Fill(cx,h-27,287,31,Ink,16,152);
            Label(help,cx,h-27,15,White,false);
        }

        void Steering(SkatingRun run,float steer)
        {
            if (controls.Mode == Scheme.Classic)
                Button(Control.Jump,"Jump",cx,h-63,128,60,false,run.Height==0,25);
            else if (controls.Mode == Scheme.Drag)
            {
                if (ShowDragIndicator) DrawSteering(steer,false);
                if (run.Elapsed < 3.5)
                {
                    float y = run.Endless && portrait ? 122 : 99;
                    Fill(cx,y,260,46,Ink,23,235);
                    Label("Tap anywhere to jump",cx,y,22);
                }
            }
            else
            {
                float x = cx;
                Fill(x,h-62,154,57,Ink,27,170);
                Label("Tilt to steer",x,h-72,16);
                Fill(x,h-48,110,4,Frost,2,164);
                Fill(x+steer*53,h-48,15,15,Orange,8);
                if (run.Elapsed < 5)
                {
                    Fill(cx,h-117,208,36,Ink,18,180);
                    Label("Tap anywhere to jump",cx,h-117,17);
                }
            }
            bool warned = false;
            for (int i=run.First;i<run.Course.Count;i++)
            {
                var item = run.Course[i];
                double ahead = (item.Distance-run.Distance)/run.Speed;
                if (ahead > 1.35) break;
                if (ahead < .09 || item.Hit || run.Height>0) continue;
                bool avoid = item.Kind == Hazard.Rock || item.Kind == Hazard.Water;
                if (!item.RequiresJump && !avoid) continue;
                float y = run.Endless && portrait ? 122 : 99;
                bool now = ahead <= .66;
                Fill(cx,y,222,41,now ? Orange : Ink,21,245);
                Label(Names[(int)item.Kind]+(avoid ? "  /  Steer" : now ? "  /  Jump!" : " ahead"),cx,y,20);
                warned = true;
                break;
            }
            if (!warned && run.ImpactAge < 1.15)
            {
                float y = (run.Endless && portrait ? 122 : 99)+(float)run.ImpactAge*15;
                Fill(cx,y,188,41,0x862d47,20,231);
                Label(Names[(int)run.LastHit]+(run.LastLoss>0 ? "  -"+run.LastLoss : ""),cx,y,21);
            }
            if (controls.Mode != Scheme.Classic) return;
            for (int s=-1;s<=1;s+=2)
            {
                float x = s<0 ? 56 : w-56;
                Fill(x,h-63,72,65,steer==s ? Orange : Ink,27,steer==s ? (byte)234 : (byte)122);
                Label(s<0 ? "<" : ">",x,h-64,37,White,false);
            }
        }

        void Summary(SkatingRun run,bool results,float start)
        {
            for (int j=0;j<Names.Length;j++)
            {
                float y = start+26*j;
                Fill(cx,y,288,24,0xd6ebf6,9);
                Label(Names[j]+(results ? "  x "+run.Hits[j] : ""),cx-59,y,16,Ink,false);
                int cost = results ? run.Losses[j] : SkatingRun.Penalty((Hazard)j);
                Label(cost==0 ? "0" : "-"+cost,cx+102,y,18,0xb13c32);
            }
        }

        void Timer(int pending)
        {
            Label("Run duration",cx,cy-179,32,Ink);
            Label("Enter 1 to 3,600 seconds",cx,cy-143,16,Ink,false);
            Fill(cx,cy-103,272,47,0xcde7f6,17);
            Label(pending+" s",cx,cy-103,28,Ink);
            for (int i=0;i<4;i++)
            {
                int value = 30*(i+1);
                Button((Control)((int)Control.Thirty+i),value.ToString(),cx+(i-1.5f)*69,cy-54,62,35,pending==value);
            }
            for (int j=0;j<10;j++)
            {
                int num = (j+1)%10;
                Button(Control.Digit,num.ToString(),cx+(j%5-2)*55,cy+2+j/5*47,48,41);
                if (selected == Control.Digit) { Digit = num; return; }
            }
            Button(Control.Delete,"Delete",cx-71,cy+103,129,38);
            Button(Control.Home,"Cancel",cx+71,cy+103,129,38);
            Button(pending>0 ? Control.Apply : Control.None,"Set time",cx,cy+164,275,50,false,true,23);
        }

        void ControlsPanel()
        {
            Label("Controls",cx,cy-218,32,Ink);
            bool drag = controls.Mode == Scheme.Drag, tilt = controls.Mode == Scheme.Tilt;
            Button(Control.Drag,"Drag & Tap",cx,cy-166,284,43,drag);
            Button(canTilt ? Control.Tilt : Control.None,canTilt ? "Tilt & Tap" : "Tilt unavailable",cx,cy-115,284,43,tilt);
            Button(Control.Classic,"Classic",cx,cy-64,284,43,controls.Mode == Scheme.Classic);
            Label(drag ? "Drag left or right to steer." : tilt ? "Hold level at start or resume." :
                "Hold either side to steer.",cx,cy-18,16,Ink,false);
            Label(drag ? "Tap anywhere to jump." : tilt ? "Tilt to steer. Tap to jump." :
                "Tap Jump in the middle.",cx,cy+4,16,Ink,false);
            if (drag || tilt)
            {
                Label("Steering sensitivity",cx,cy+44,18,Ink);
                Button(Control.Low,"Low",cx-98,cy+81,90,42,controls.Sensitivity==0);
                Button(Control.Medium,"Medium",cx,cy+81,98,42,controls.Sensitivity==1,false,17);
                Button(Control.High,"High",cx+98,cy+81,90,42,controls.Sensitivity==2);
            }
            bool haptics = Application.platform == RuntimePlatform.IPhonePlayer;
            bool showLayout = drag && ShowDragIndicator;
            if (showLayout) Button(Control.Customize,"Customize Layout",haptics ? cx-67 : cx,cy+137,haptics ? 163 : 268,44,false,false,17);
            if (haptics)
                Button(Control.Haptics,controls.Haptics ? "Haptics on" : "Haptics off",showLayout ? cx+87 : cx,cy+137,showLayout ? 123 : 196,44,controls.Haptics,false,16);
            Button(Control.Done,"Done",cx,cy+201,268,48,false,true,23);
        }

        public HighScores Scores { get; set; }
        public bool ShowDetails { get; set; }

        void Results(SkatingRun run)
        {
            float extra = portrait ? 54 : 0;
            float top = cy-256-extra, bottom = cy+256+extra;
            var latest = Scores.Latest;
            string modeName = run.Endless ? "Endless" : "Timed " + Clock(run.Duration);
            Label(modeName + (ShowDetails ? "  /  Run details" : "  /  Top 10"),cx,top+30,26,Ink);
            Fill(cx,top+72,318,40,Plum,18);
            Label("This run",cx-110,top+72,16,Frost);
            Label(latest.Score+(run.Endless ? "" : " pts"),cx-11,top+72,24);
            Label(Scores.Rank == 0 ? "Outside top 10" : "Rank #" + Scores.Rank,
                cx+99,top+72,Scores.Rank == 0 ? 14 : 18,Peach);

            if (ShowDetails)
            {
                Label(run.Endless ? System.Math.Round(run.Distance)+" m skated" :
                    run.Points == 100 ? "Perfect run!" : run.Points+" / 100 points",cx,cy-128,25,Ink);
                Label(latest.Date+"   "+latest.Time,cx,cy-96,16,Ink,false);
                Summary(run,true,cy-58);
            }
            else
            {
                const int blue = 0x186a9e;
                float stride = 25 + extra*.18f;
                float header = top+111;
                if (Scores.Rank == 0)
                {
                    Label(latest.Date+"   "+latest.Time,cx,header-5,14,Ink,false);
                    header += 19;
                    stride -= 2;
                }
                Label("#",cx-140,header,15,blue);
                Label(run.Endless ? "Survived" : "Points",cx-83,header,15,blue);
                Label("Date",cx+15,header,15,blue);
                Label("Time",cx+113,header,15,blue);
                for (int i=0; i<HighScores.Limit; i++)
                {
                    float y = header+(i+1)*stride;
                    bool recent = i+1 == Scores.Rank;
                    Fill(cx,y,318,stride-2,recent ? Peach : i%2 == 0 ? 0xd9effa : 0xeaf6fc,7);
                    if (recent) Fill(cx-155,y,5,stride-6,Orange,3);
                    Label((i+1).ToString(),cx-140,y,16,recent ? Plum : blue);
                    if (i >= Scores.Entries.Count)
                    {
                        Label("-",cx-83,y,15,0x81a3b7);
                        continue;
                    }
                    var row = Scores.Entries[i];
                    Label(row.Score,cx-83,y,17,Ink);
                    Label(row.Date,cx+15,y,14,Ink,false);
                    Label(row.Time,cx+113,y,14,Ink,false);
                }
            }
            Button(Control.Start,Application.isMobilePlatform ? "Skate again" : "Skate again  (R)",cx,bottom-96,310,48,false,true,23);
            Button(Control.ToggleResults,ShowDetails ? "Top 10" : "Run details",cx-80,bottom-39,150,42);
            Button(Control.Home,"Main menu",cx+80,bottom-39,150,42);
        }

        void Panel(ScreenMode mode,SkatingRun run,int pending)
        {
            if (paint) GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,Tint(0x0a1636,1,148),0,0);
            float height = mode == ScreenMode.Results ? (portrait ? 620 : 512) : mode == ScreenMode.Paused ? 374 : mode == ScreenMode.Timer ? 434 : 506;
            Fill(cx,cy+7,351,height+4,Ink,33,222);
            Fill(cx,cy,350,height,0xf4fbff,32);
            if (mode == ScreenMode.Timer) Timer(pending);
            if (mode == ScreenMode.Controls) ControlsPanel();
            if (mode == ScreenMode.Paused)
            {
                Label("Paused",cx,cy-140,36,Ink);
                Button(Control.Controls,"Controls",cx,cy+149,268);
                Button(Control.Resume,"Resume",cx,cy-68,268,51,false,true,24);
                Button(Control.Start,Application.isMobilePlatform ? "Restart run" : "Restart run  (R)",cx,cy+7,268);
                Button(Control.Home,"Main menu",cx,cy+78,268);
            }
            if (mode == ScreenMode.Help)
            {
                Label("How to play",cx,cy-218,32,Ink);
                Label(run.Endless ? "Last until zero. Faster every 10s." : "Keep your points until time runs out.",cx,cy-179,16,Ink,false);
                Label(Hint,cx,cy-150,16,Ink,false);
                Label("Jump cracks and logs. Avoid rocks",cx,cy-124,16,Ink,false);
                Label("and open water. Jump or steer",cx,cy-103,16,Ink,false);
                Label("around branches and small holes.",cx,cy-82,16,Ink,false);
                Summary(run,false,cy-45);
                Button(Control.Home,"Got it",cx,cy+188,268,49,false,true,23);
            }
            if (mode == ScreenMode.Results) Results(run);
        }

        public Control Layout(ScreenMode mode,SkatingRun run,bool dusk,bool muted,int pending,float steer,Vector2? tap)
        {
            Rect safe = Screen.safeArea;
            if (safe.width < 1 || safe.height < 1) safe = new Rect(0,0,Screen.width,Screen.height);
            portrait = safe.width/safe.height < 1.29f;
            scale = portrait ? Min(safe.width/385,safe.height/736) : Min(safe.height/555,safe.width/780);
            x0 = safe.xMin;
            y0 = Screen.height-safe.yMax;
            w = safe.width/scale;
            h = safe.height/scale;
            cx = w*.5f;
            cy = h*.5f;
            if (ShowDragIndicator) MeasurePads();
            paint = !tap.HasValue;
            if (!paint) point = new Vector2(tap.Value.x,Screen.height-tap.Value.y);
            selected = Control.None;
            if (mode == ScreenMode.Menu || mode == ScreenMode.Skating)
            {
                Header(mode,run,muted);
                if (mode == ScreenMode.Menu) Intro(dusk,run.Endless);
                else Steering(run,steer);
            }
            else if (mode == ScreenMode.Customize) Customize();
            else Panel(mode,run,pending);
            return selected;
        }
    }
}
