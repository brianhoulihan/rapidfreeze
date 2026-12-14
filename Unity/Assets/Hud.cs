using UnityEngine;
using static RapidFreeze.Geometry;
using static UnityEngine.Mathf;

namespace RapidFreeze
{
    // Painting and hit testing share a layout measured inside the phone's safe area.
    internal sealed class Hud
    {
        const int Ink = 0x102e53, Plum = 0x251e49, Frost = 0xd9f7ff;
        const int Orange = 0xff6426, Peach = 0xffdaa9, White = 0xffffff;
        static readonly string[] Names = { "Ice hole", "Branch", "Riverbank" };
        readonly Font title = Resources.Load<Font>("LilitaOne");
        readonly Font text = Resources.Load<Font>("Nunito");
        readonly Texture2D star = ScoreStar();
        readonly GUIStyle style = new GUIStyle
        {
            alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow,
            richText = false, wordWrap = false
        };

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

        void Fill(float x,float y,float width,float height,int color,float radius = 0,byte opacity = 255)
        {
            if (!paint) return;
            GUI.DrawTexture(Area(x,y,width,height),Texture2D.whiteTexture,ScaleMode.StretchToFill,
                true,0,Tint(color,1,opacity),0,radius*scale);
        }

        void Label(string caption,float x,float y,float size,int color = White,bool display = true)
        {
            if (!paint) return;
            style.font = display ? title : text;
            style.fontSize = RoundToInt(size*scale);
            style.normal.textColor = Tint(color);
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
            const string name = "RAPID FREEZE";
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
            Button(menu ? Control.Timer : Control.None,Clock(run.Remaining)+(menu ? "  v" : ""),
                167,y,100,42,false,false,22);
            Button(Control.Sound,muted ? "Muted" : "Sound",w-106,y,74,42,!muted,false,16);
            Button(menu ? Control.Help : Control.Pause, menu ? "?" : "II",w-40,y,47,44,false,false,23);
            if (!portrait && !Application.isMobilePlatform)
                Button(Control.Fullscreen, Screen.fullScreen ? "Window" : "Full screen",w-204,y,106,42,false,false,16);
        }

        void Intro(bool dusk)
        {
            if (paint) Logo();
            float x = portrait ? cx : 105, y = portrait ? h-154 : h-44;
            Fill(x,y+3,177,45,Ink,24,154);
            Fill(x,y,177,45,Plum,23,236);
            Button(Control.Day,"Day",x-42,y,79,37,!dusk);
            Button(Control.Dusk,"Dusk",x+42,y,79,37,dusk);
            Button(Control.Start,"Start skating",cx,h-80,226,55,false,true,27);
            string help = Input.touchSupported ? "Hold left or right to steer" : "Steer with A / D or the arrow keys";
            Fill(cx,h-27,287,31,Ink,16,152);
            Label(help,cx,h-27,15,White,false);
        }

        void Steering(SkatingRun run,int steer)
        {
            if (run.ImpactAge < 1.15)
            {
                float y = 99+(float)run.ImpactAge*15;
                Fill(cx,y,188,41,0x862d47,20,231);
                Label(Names[(int)run.LastHit]+(run.LastLoss>0 ? "  -"+run.LastLoss : ""),cx,y,21);
            }
            for (int s=-1;s<=1;s+=2)
            {
                float x = s<0 ? 56 : w-56;
                Fill(x,h-63,72,65,steer==s ? Orange : Ink,27,steer==s ? (byte)234 : (byte)122);
                Label(s<0 ? "<" : ">",x,h-64,37,White,false);
            }
        }

        void Summary(SkatingRun run,bool results,float start)
        {
            for (int j=0;j<3;j++)
            {
                float y = start+35*j;
                Fill(cx,y,288,31,0xd6ebf6,11);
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

        void Panel(ScreenMode mode,SkatingRun run,int pending)
        {
            if (paint) GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,Tint(0x0a1636,1,148),0,0);
            float height = mode == ScreenMode.Paused ? 304 : 434;
            Fill(cx,cy+7,351,height+4,Ink,33,222);
            Fill(cx,cy,350,height,0xf4fbff,32);
            if (mode == ScreenMode.Timer) Timer(pending);
            if (mode == ScreenMode.Paused)
            {
                Label("Paused",cx,cy-99,36,Ink);
                Button(Control.Resume,"Resume",cx,cy-26,268,51,false,true,24);
                Button(Control.Start,"Restart run",cx,cy+37,268);
                Button(Control.Home,"Main menu",cx,cy+94,268);
            }
            if (mode == ScreenMode.Help)
            {
                Label("How to play",cx,cy-168,34,Ink);
                Label("Keep as many of your 100 points",cx,cy-115,17,Ink,false);
                Label("as you can until the timer ends.",cx,cy-92,17,Ink,false);
                Label(Input.touchSupported ? "Hold either side of the ice to steer." : "Use A / D or the arrow keys to steer.",cx,cy-49,16,Ink,false);
                Label(Input.touchSupported ? "Tap II to pause." : "Press Space to pause.",cx,cy-23,16,Ink,false);
                Summary(run,false,cy+23);
                Button(Control.Home,"Got it",cx,cy+158,268,49,false,true,23);
            }
            if (mode == ScreenMode.Results)
            {
                Label(run.Points == 100 ? "Perfect run!" : "Run complete",cx,cy-165,34,Ink);
                Label(run.Points+" / 100",cx,cy-103,44,0x186a9e);
                Summary(run,true,cy-35);
                Button(Control.Start,"Skate again",cx,cy+102,268,52,false,true,24);
                Button(Control.Home,"Main menu",cx,cy+163,268);
            }
        }

        public Control Layout(ScreenMode mode,SkatingRun run,bool dusk,bool muted,int pending,int steer,Vector2? tap)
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
            paint = !tap.HasValue;
            if (!paint) point = new Vector2(tap.Value.x,Screen.height-tap.Value.y);
            selected = Control.None;
            if (mode == ScreenMode.Menu || mode == ScreenMode.Skating)
            {
                Header(mode,run,muted);
                if (mode == ScreenMode.Menu) Intro(dusk);
                else Steering(run,steer);
            }
            else Panel(mode,run,pending);
            return selected;
        }
    }
}
