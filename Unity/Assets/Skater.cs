using UnityEngine;
using static UnityEngine.Mathf;
using static RapidFreeze.Geometry;

namespace RapidFreeze
{
    internal sealed class Skater
    {
        const int Red = 0xff4026, Wine = 0xb7211d, Blue = 0x284e7a, Navy = 0x192d4b;
        const int Cream = 0xffefdb, Boot = 0x141c27;
        readonly Geometry geo = new Geometry();
        readonly Transform root, body, head;
        readonly Material coat;
        readonly Mesh ribbon, tracks;
        readonly Transform[] arms = new Transform[2], thighs = new Transform[2],
            shins = new Transform[2], boots = new Transform[2], forearms = new Transform[2];
        readonly Vector3[,] prints = new Vector3[2,96];
        readonly Vector3[] spray = new Vector3[140], impulse = new Vector3[140];
        int step, particle, impacts;
        SkatingRun current;
        float lastPrint;
        readonly System.Random rand = new System.Random(431);

        Transform Part(string name, Transform parent, Vector3 offset = default)
        {
            var joint = Node(name,parent).transform;
            joint.localPosition = offset;
            geo.Flush(Surface(name+" mesh",joint,coat));
            return joint;
        }

        void Ball(int c, float x,float y,float z, float w,float h,float d) =>
            geo.Oval(new Vector3(x,y,z),new Vector3(w,h,d),c);

        void Band(int c, float bottom, float top, float r, float end) =>
            geo.Pole(Vector3.up*bottom,Vector3.up*top,r,end,c,20);

        public Skater(Transform parent, Material solid, Material soft)
        {
            root = Node("Skater",parent).transform;
            coat = solid;
            Ball(Navy,0,0,0,.26f,.166f,.2f);
            Band(Wine,.006f,.12f,.3f,.304f);
            for (int j=0;j<4;j++)
                Ball(Red,0,.135f+j*.112f,0,.311f-j*.005f,.152f,.238f-j*.003f);
            Ball(Wine,0,.49f,-.13f,.32f,.137f,.2f);
            Ball(Red,0,.54f,-.15f,.328f,.134f,.194f);
            for (int j=-6;j<=6;j++)
            {
                float t = j*.214f;
                Ball(Cream,.285f*Sin(t),.616f-.052f*Cos(t),-.282f*Cos(t),.062f,.061f,.059f);
            }
            Band(Wine,.56f,.69f,.268f,.247f);
            body = Part("Jacket",root);

            Ball(0xf4a576,0,0,.011f,.227f,.23f,.22f);
            Ball(0x613428,0,.018f,-.04f,.244f,.234f,.221f);
            for (int j=-2;j<=2;j++)
                Ball(0x623229,j*.066f,-.067f,-.19f+Abs(j)*.012f,.073f,.096f,.06f);
            Ball(Blue,0,.11f,0,.27f,.265f,.269f);
            Band(Navy,0,.111f,.282f,.28f);
            for (int j=0;j<28;j++)
                Ball(Blue,.279f*Sin(j*PI/14),.05f,.279f*Cos(j*PI/14),.015f,.054f,.014f);
            Band(Cream,.108f,.18f,.278f,.267f);
            Band(Red,.18f,.21f,.267f,.256f);
            Band(Cream,.21f,.24f,.256f,.239f);
            Ball(0xffb123,0,.39f,0,.12f,.115f,.12f);
            head = Part("Striped toque",body,new Vector3(0,.808f,.029f));
            ribbon = Surface("Scarf",root,solid);
            tracks = Surface("Tracks and spray",parent,soft,4);
            ribbon.MarkDynamic();
            tracks.MarkDynamic();
            for (int i = 0; i < 2; i++)
            {
                int side = 2*i-1;
                Ball(Red,0,-.04f,0,.134f,.15f,.145f);
                Band(Red,-.32f,-.04f,.112f,.134f);
                Band(Wine,-.26f,-.238f,.125f,.124f);
                arms[i] = Part("Sleeve",body,new Vector3(.273f*side,.447f,0));
                Ball(Red,0,.02f,0,.12f,.115f,.126f);
                Band(Red,-.224f,.02f,.096f,.122f);
                Band(Cream,-.19f,-.147f,.109f,.113f);
                Band(Navy,-.27f,-.205f,.099f,.096f);
                Ball(Navy,0,-.331f,0,.094f,.126f,.106f);
                Ball(Blue,-side*.068f,-.31f,.064f,.051f,.079f,.055f);
                forearms[i] = Part("Mitten",arms[i],Vector3.down*.325f);
                Band(Navy,0,1,.146f,.12f);
                thighs[i] = Part("Thigh",root);
                Ball(Blue,0,0,0,.122f,.28f,.121f);
                Band(Blue,0,1,.119f,.093f);
                shins[i] = Part("Shin",root);
                Band(Cream,.238f,.348f,.107f,.109f);
                Band(Red,.303f,.33f,.111f,.112f);
                Band(Boot,.13f,.279f,.114f,.11f);
                Ball(Boot,0,.14f,.064f,.118f,.103f,.212f);
                geo.Box(new Vector3(0,.095f,.048f),new Vector3(.207f,.051f,.352f),0x35485d);
                geo.Box(new Vector3(0,.054f,.048f),new Vector3(.045f,.062f,.301f),Cream);
                geo.Box(new Vector3(0,.021f,.055f),new Vector3(.023f,.038f,.411f),0xcce2ef);
                for (int k=0;k<3;k++)
                    geo.Box(new Vector3(0,.238f-k*.019f,.115f+k*.039f),new Vector3(.135f,.015f,.019f),Cream);
                boots[i] = Part("Skate",root);
            }
        }

        static void Bone(Transform joint, Vector3 a, Vector3 b)
        {
            joint.localPosition = a;
            joint.localRotation = Quaternion.FromToRotation(Vector3.up,b-a);
            joint.localScale = new Vector3(1,(b-a).magnitude,1);
        }

        bool airborne;

        public void Pose(SkatingRun run, float time, float dt, bool preview)
        {
            float s = (float)run.Distance, phase = 1.12f+(preview ? .075f*Sin(time*2) : s*.91f);
            float wave = Sin(phase), steer = (float)run.Velocity/7.6f;
            float fall = Sin(PI*Clamp01((float)run.ImpactAge/.86f));
            float dip = run.InWater ? fall : 0;
            float jump = (float)run.Height, age = (float)run.JumpAge;
            float land = age - (float)(SkatingRun.Windup + SkatingRun.Flight);
            float bendLegs = Clamp01(1-Abs(age-.07f)/.09f) + Clamp01(1-Abs(land-.06f)/.14f);
            float tuck = Clamp01(jump*1.35f);
            wave *= 1-tuck;
            float wobble = fall * run.ImpactSide, lean = steer*.34f-wave*.12f;
            root.position = new Vector3((float)(River.Center(s)+run.Offset),jump-dip*.92f,s);
            root.rotation = Quaternion.Euler(0,Rad2Deg*(Atan((float)River.Heading(s))+.3f*steer),0);
            var hip = new Vector3(-wave*.106f+steer*.08f,.923f-.045f*wave*wave+.009f*Sin(time*3),0);
            hip.y -= .19f*bendLegs + .08f*tuck;
            body.localPosition = hip;
            body.localRotation = Quaternion.Euler(25+fall*32+17*bendLegs-12*tuck,11*wave,-lean*57+wobble*30);
            head.localRotation = Quaternion.Euler(-17,-10*wave+14*steer,lean*21);
            for (int i=0;i<2;i++)
            {
                int side = 2*i-1;
                arms[i].localRotation = Quaternion.Euler(wave*side*60+10,0,side*(52+fall*44+40*tuck)+wave*7-lean*57);
                forearms[i].localRotation = Quaternion.Euler(-38+20*wave*side,0,side*5);
                float t = phase+PI*i, stroke = Max(0,Sin(t))*(1-tuck);
                float lift = .27f*stroke*Max(0,-Cos(t)*2)+.11f*stroke*stroke*stroke;
                var foot = new Vector3(side*(.14f+stroke*.59f)-lean*.11f,
                    lift+Max(0,wobble*side)*.3f,.12f-stroke*.63f-side*wobble*.21f);
                foot += new Vector3(0,.13f,side*.16f-.1f)*tuck;
                boots[i].localPosition = foot;
                boots[i].localRotation = Quaternion.Euler(lift*76,side*(5+stroke*26),-side*stroke*14);
                // Solve a two-link knee in the forward plane from the planted blade.
                var socket = hip + Vector3.right*(side*.125f);
                var ankle = foot + boots[i].localRotation*(Vector3.up*.28f);
                var axis = socket-ankle;
                var forward = Vector3.ProjectOnPlane(new Vector3(side*.27f,0,1),axis).normalized;
                float bend = Sqrt(Max(.012f,.405f*.405f-axis.sqrMagnitude*.25f));
                var knee = (socket+ankle)*.5f + forward*bend;
                Bone(thighs[i],socket,knee);
                Bone(shins[i],knee,ankle);
            }

            var start = body.localPosition + body.localRotation*new Vector3(-.12f,.6f,-.21f);
            var q = start;
            for (int j=1;j<=17;j++)
            {
                float x = j/17f;
                var end = start + x*new Vector3(-.86f-.24f*steer+.09f*Sin(6*x-time*4),
                    .11f*Sin(8*x-time*5)+.14f,-.54f);
                Vector3 width = Vector3.up*.066f;
                geo.Quad(q-width,q+width,end+width,end-width,Tint(j==12 || j==15 ? Cream : Red),Vector3.back);
                q = end;
            }
            geo.Flush(ribbon);
            Traces(run,dt,preview);
        }

        void Traces(SkatingRun run,float dt,bool preview)
        {
            if (current != run)
            {
                current = run;
                airborne = false;
                step = particle = impacts = 0;
                lastPrint = -1;
                System.Array.Clear(spray,0,spray.Length);
            }
            Vector3 p = root.position;
            p.y = .012f;
            geo.Disc(p,.63f,.44f,Tint(0x171f49,1,77));
            geo.Disc(p-Vector3.forward*.18f,.96f,.75f,Tint(0x322451,1,40));
            bool splash = run.Impacts != impacts && run.InWater;
            bool landed = airborne && run.Height == 0 && !splash;
            airborne = run.Height > 0;
            impacts = run.Impacts;
            float RandomSigned() => (float)rand.NextDouble()*2-1;
            bool advance = landed || run.Distance > lastPrint+.063f;
            for (int i=0;i<2;i++)
            {
                if (advance)
                {
                    var f = boots[i].position;
                    prints[i,step%96] = f;
                    int count = splash ? 60 : landed ? 18 : !preview && !airborne && f.y < .06f ? 2 : 0;
                    for (int j=0;j<count;j++)
                    {
                        int k = particle++ % spray.Length;
                        spray[k] = new Vector3(f.x,.045f,f.z);
                        impulse[k] = new Vector3(RandomSigned(),1+RandomSigned(),-1+RandomSigned())*(splash ? 1.94f : landed ? 1.12f : .53f);
                    }
                }
                int latest = advance ? step : step-1;
                for (int j=1;j<=Min(latest,95);j++)
                {
                    var a = prints[i,(latest-j)%96];
                    var b = prints[i,(latest-j+1)%96];
                    if (a.y > .12f || b.y > .12f || a.y < -.01f) continue;
                    a.y = b.y = .017f;
                    var w = Vector3.right*.012f;
                    geo.Quad(a-w,a+w,b+w,b-w,Tint(0xe3ffff,1,(byte)(171-j)));
                }
            }
            if (advance) { step++; lastPrint = (float)run.Distance; }
            for (int k=0;k<spray.Length;k++)
            {
                if (spray[k].y<=0) continue;
                impulse[k].y -= 6.2f*dt;
                spray[k] += impulse[k]*dt;
                var v = spray[k];
                geo.Tri(v-Vector3.right*.02f,v+Vector3.right*.019f,v+Vector3.up*.045f,Tint(0xddf8ff,1,204));
            }
            geo.Flush(tracks);
        }
    }
}
