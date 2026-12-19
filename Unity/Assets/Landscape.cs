using UnityEngine;
using static UnityEngine.Mathf;
using static RapidFreeze.Geometry;

namespace RapidFreeze
{
    internal sealed class Landscape
    {
        const int Length = 18;
        const int Snow = 0xe2edff;
        readonly Geometry land = new Geometry(), ice = new Geometry(), shade = new Geometry(), twigs = new Geometry();
        readonly Mesh[] ground = new Mesh[8], sheet = new Mesh[8], shadows = new Mesh[8];
        readonly Mesh[] needles = new Mesh[8];
        readonly int[] ids = new int[8];
        readonly Mesh obstacles;
        System.Random rng;
        Obstacle firstVisible;
        float Range(float a, float b) => a + (float)rng.NextDouble()*(b-a);
        static readonly float[] Rows = { -.15f, .08f, .34f, .72f, 1.3f, 2.3f, 4, 7, 11, 16, 23, 31, 46, 69 };
        readonly Vector3[,] bank = new Vector3[Length*2+3,Rows.Length];
        readonly Vector3[,] normals = new Vector3[Length*2+3,Rows.Length];
        static float Edge(float s, int side) => (float)(River.Center(s) + side * River.HalfWidth(s));

        public Landscape(Transform parent, Material matter, Material glass, Material soft)
        {
            for (int i = 0; i < ids.Length; i++)
            {
                ids[i] = int.MinValue;
                var chunk = Node("Reach " + i, parent).transform;
                ground[i] = Surface("Forest",chunk,matter);
                needles[i] = Surface("Fine boughs",chunk,matter,2);
                sheet[i] = Surface("Ice",chunk,glass,4);
                shadows[i] = Surface("Contact shadows",chunk,soft,4);
            }
            obstacles = Surface("Open water and fallen timber",parent,matter);
        }

        public void Update(SkatingRun run)
        {
            int first = FloorToInt((float)run.Distance / Length) - 1;
            for (int n = first; n < first + ids.Length; n++)
            {
                int i = (n % ids.Length + ids.Length) % ids.Length;
                if (ids[i] == n) continue;
                ids[i] = n;
                Build(i,n);
            }
            // Endless runs recycle list indices as old obstacles leave the scene.
            var upcoming = run.First < run.Course.Count ? run.Course[run.First] : null;
            if (upcoming == firstVisible) return;
            firstVisible = upcoming;
            // At least 130 m ahead, even after a long gap before the next obstacle.
            for (int i = run.First; i < run.Course.Count; i++)
            {
                var o = run.Course[i];
                if (o.Distance > run.Distance + 155) break;
                rng = new System.Random(o.Seed);
                var p = new Vector3((float)(River.Center(o.Distance)+o.Offset), .022f, (float)o.Distance);
                switch (o.Kind)
                {
                    case Hazard.Hole: Hole(p); break;
                    case Hazard.Water: Hole(p,1.62f,1.5f); break;
                    case Hazard.Branch: Branch(p); break;
                    case Hazard.Rock:
                        land.Oval(p+Vector3.up*.49f,new Vector3(1,.96f,.91f),0x484859,8,5);
                        land.Oval(p+new Vector3(.08f,1.16f,0),new Vector3(.81f,.36f,.75f),Snow,9,5);
                        land.Oval(p+new Vector3(-.6f,.16f,-.44f),new Vector3(.47f,.46f,.48f),0x635e69,7,4);
                        land.Oval(p+new Vector3(-.6f,.54f,-.44f),new Vector3(.39f,.14f,.39f),Snow);
                        break;
                    case Hazard.Log:
                    case Hazard.Crack: Crossing(p,(float)River.HalfWidth(o.Distance),o.Kind==Hazard.Log); break;
                }
            }
            land.Flush(obstacles);
        }

        static Vector3 Bank(float z, int side, float d)
        {
            float x = Edge(z,side) + d*side + .09f*Sin(z*2.35f);
            float y = -.2f + .8f*(1-Exp(-Max(0,d)*2.1f))
                + (.085f*Sin(z*1.8f+x)+.14f*Sin(z*.39f+x*.91f)) * Clamp01(d)
                + Min(d*.044f,1.95f) * (1 + .52f*Sin(x*.5f+z*.22f));
            return new Vector3(x,y,z);
        }

        void Snowbank(float start, int side)
        {
            // Sample a spare row at each end for matching normals across chunk boundaries.
            for (int i=0;i<=Length*2+2;i++)
                for (int j=0;j<Rows.Length;j++)
                    bank[i,j] = Bank(start+(i-1)*.5f,side,Rows[j]);

            for (int i=1;i<=Length*2+1;i++)
                for (int j=0;j<Rows.Length;j++)
                {
                    var along = bank[i+1,j]-bank[i-1,j];
                    var across = bank[i,Min(j+1,Rows.Length-1)]-bank[i,j==0 ? 0 : j-1];
                    normals[i,j] = Vector3.Cross(along,across).normalized * side;
                    if (i==1 || j==0) continue;
                    land.Patch(bank[i-1,j-1],bank[i,j-1],bank[i,j],bank[i-1,j],
                        Tint(Snow,j < 3 ? .65f+j*.1f : .99f),
                        normals[i-1,j-1],normals[i,j-1],normals[i,j],normals[i-1,j]);
                }
        }

        void Build(int slot, int id)
        {
            rng = new System.Random(unchecked(id * 71671 + 479));
            float start = id * Length;
            for (float s = start; s < start + Length; s += .5f)
            {
                float t = s+.5f;
                ice.Quad(new Vector3(Edge(s,-1)-.5f,0,s), new Vector3(Edge(s,1)+.5f,0,s),
                         new Vector3(Edge(t,1)+.5f,0,t), new Vector3(Edge(t,-1)-.5f,0,t), Tint(Snow));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Snowbank(start,side);
                for (int j = 0; j < 11; j++)
                {
                    float s = start + Range(0,Length);
                    var p = Bank(s,side,Range(0,.47f));
                    float r = Range(.19f,.62f);
                    if (j % 3 == 0)
                    {
                        for (int k = 0; k < 9; k++)
                        {
                            var v = new Vector3(Range(-.45f,.45f),Range(.42f,1.19f),Range(-.38f,.38f));
                            land.Pole(p,p+v,.018f,.006f,0x825237,4);
                            land.Pole(p+v*.5f,p+v*.84f+Vector3.right*.12f,.011f,.002f,0x69442b,4);
                        }
                    }
                    else
                    {
                        land.Oval(p,new Vector3(r,r*.75f,r*1.4f),0x615961,7,4);
                        land.Oval(p+Vector3.up*r*.55f,new Vector3(r*.93f,r*.34f,r*1.22f),Snow,8,4);
                    }
                }
                // Thin the woods at the meadow. Leave a sightline to the cabin.
                for (int j = 0; j < 33; j++)
                {
                    float s = start + Range(.04f,Length);
                    float d = 1.8f + (j % 3)*Range(3.8f,7) + Range(0,4.7f);
                    if (j >= 22) d += 15;
                    if (d < 20 && River.Clearing(s) > Range(0,1)) continue;
                    if (side < 0 && s > -4 && s < 20 && d < 14) continue;
                    var p = Bank(s,side,d);
                    p.y -= .39f;
                    float h = Range(4.9f,12.5f);
                    if (j < 22 && Range(0,1) < .13f) Birch(p,h);
                    else Pine(p,h,d < 10);
                    // Small pools of cool shade at the base of each trunk.
                    if (d < 12)
                        shade.Disc(p+Vector3.up*.43f,h*.13f,h*.11f,Tint(0x272949,1,62));
                }
            }
            if (id == 0)
            {
                Cabin(Bank(15,-1,7.1f));
                Birch(Bank(7,-1,5.55f),8);
                Pine(Bank(4,-1,4.3f),8,true);
                Pine(Bank(13,-1,3),4,true);
            }
            land.Flush(ground[slot]);
            twigs.Flush(needles[slot]);
            ice.Flush(sheet[slot]);
            shade.Flush(shadows[slot]);
        }

        void Pine(Vector3 p, float h, bool near)
        {
            land.Pole(p,p+Vector3.up*h,.021f*h,.017f,0x583c32);
            int levels = near ? 14 : 7;
            float twist = Range(0,6), width = Range(.155f,.245f)*h;
            int needle = Range(0,1) < .55f ? 0x21423d : 0x273944;
            for (int j = 0; j < levels; j++)
            {
                float f = j/(float)levels;
                var c = p + Vector3.up * (h*(.24f+.78f*f));
                int limbs = near ? 10 : 6;
                twist += 1.7f;
                for (int k = 0; k < limbs; k++)
                {
                    float a = twist + (k+Range(-.16f,.16f))*2*PI/limbs;
                    var v = new Vector3(Cos(a),0,Sin(a));
                    float r = width*(1-.93f*f)*Range(.78f,1.17f);
                    var w = new Vector3(-v.z,0,v.x)*r*(near ? .277f : .53f);
                    var mid = c + v*r*.59f - Vector3.up*r*Range(.13f,.35f);
                    var end = mid + v*r*.45f - Vector3.up*r*Range(.05f,.28f);
                    var dark = Tint(needle,Range(.65f,1.1f));
                    land.Tri(c,mid-w, end,dark);
                    land.Tri(c,mid+w, end,dark);
                    if (near)
                    {
                        // Smaller drooping sprays hang below the snow on each bough.
                        for (int m = -1; m <= 1; m += 2)
                        {
                            for (int spray=0;spray<3;spray++)
                            {
                                var fork = Vector3.Lerp(c,end,.18f+spray*.22f);
                                var tip = fork + v*.25f*r + w*m*(1.44f-spray*.29f)
                                    - Vector3.up*r*(.26f+.10f*Sin(j*13+k*7+m*spray));
                                twigs.Tri(fork-w*m*.31f,fork+w*m*.72f,tip,dark);
                                twigs.Tri(fork+v*.24f*r,tip,fork+w*m*.65f,dark);
                                twigs.Tri(fork+Vector3.up*r*.085f,tip+Vector3.up*r*.11f,
                                    fork+v*.23f*r,Tint(Snow,.75f+.055f*spray));
                            }
                        }
                    }
                    var high = mid + Vector3.up*r*.16f;
                    var cap = c + Vector3.up*(r*.15f);
                    var lip = end - v*r*.05f + Vector3.up*r*.035f;
                    var frost = Tint(Snow,Range(.76f,1.03f));
                    land.Quad(cap,mid+w*.93f,lip,high,frost);
                    land.Quad(cap,mid-w*.93f,lip,high,frost);
                }
            }
        }

        void Birch(Vector3 p, float h)
        {
            var trunk = new Vector3(Range(-.7f,.7f),h,.3f);
            land.Pole(p,p+trunk,h*.014f,.014f,0xe3dacf,8);
            for (int n = 0; n < 18; n++)
            {
                float f = Range(.16f,.92f);
                var root = p+trunk*f;
                float r = h*.014f*(1-f)+.018f;
                land.Pole(root,root+Vector3.up*Range(.02f,.09f),r,r,0x544641);
                if (f < .31f) continue;
                var a = new Vector3(Range(-2,2),Range(.65f,1.69f),Range(-1.7f,1.7f));
                land.Pole(root,root+a,.046f,.014f,0x867674);
                for (int k = 0; k < 5; k++)
                {
                    var q = root+a*Range(.54f,1);
                    var tip = q + new Vector3(Range(-.75f,.75f),Range(.37f,1.15f),Range(-.6f,.6f));
                    land.Pole(q,tip,.022f,.002f,0x554753,4);
                }
            }
        }

        void Cabin(Vector3 p)
        {
            Vector3 V(float x,float y,float z) => p+new Vector3(x,y,z);
            void Box(float x,float y,float z,float w,float h,float d,int c) =>
                land.Box(V(x,y,z),new Vector3(w,h,d),c);

            Box(0,1,0,5,3.6f,4,0x5f342a);
            for (int i = 0; i < 19; i++)
            {
                float y = .03f+i*.225f, x = Min(2.62f,(4.28f-y)*1.7f);
                land.Pole(V(-x,y,-2),V(x,y,-2),.138f,.138f, i%2==0 ? 0x985539 : 0x804332,8);
            }
            for (int s = -1; s <= 1; s+=2)
            {
                float x = s*1.53f;
                Box(x,1.46f,-2.17f,1.17f,1.32f,.13f,0x422526);
                Box(x,1.46f,-2.26f,.93f,1.09f,.09f,0xffcc66);
                Box(x,1.46f,-2.33f,.045f,1.11f,.08f,0x4c2820);
                Box(x,1.46f,-2.33f,1,.05f,.08f,0x4c2820);
                Box(x,.83f,-2.31f,1.27f,.1f,.28f,Snow);
                for (int k=0;k<2;k++)
                {
                    float y = 4.23f + k*.14f;
                    land.Quad(V(0,y,-2.62f),V(s*3,y-1.78f,-2.62f),V(s*3,y-1.78f,2.5f),
                        V(0,y,2.5f),Tint(k==0 ? 0x4f2a28 : Snow));
                    land.Pole(V(0,y,-2.62f),V(s*3,y-1.78f,-2.62f),.11f,.11f,k==0 ? 0x703728 : Snow);
                }
            }
            Box(.94f,4,.8f,.54f,2,.58f,0x90503c);
            Box(.94f,5,.8f,.76f,.19f,.79f,Snow);
            Box(0,1,-2.23f,1.04f,2.33f,.15f,0x472329);
            Box(0,1,-2.34f,.82f,2.18f,.09f,0x924938);
            Box(0,3.19f,-2.19f,.42f,.42f,.11f,0xffcb64);
            for (int x = -4; x<=4; x+=2)
            {
                Box(x,.36f,-3.27f,.18f,1.71f,.18f,0x73432e);
                Box(x,1.23f,-3.27f,.24f,.08f,.24f,Snow);
            }
            Box(0,.75f,-3.27f,8,.17f,.12f,0x864232);
            Box(0,.86f,-3.27f,8,.065f,.14f,Snow);
        }

        void Crossing(Vector3 p,float width,bool log)
        {
            if (log)
            {
                var a = p + new Vector3(-width,.21f,-.1f);
                var b = p + new Vector3(width,.19f,.1f);
                land.Pole(a,b,.25f,.21f,0x5c301b,12);
                land.Pole(a+Vector3.up*.18f,b+Vector3.up*.16f,.12f,.1f,Snow,9);
                for (int i=0;i<12;i++)
                {
                    var q=Vector3.Lerp(a,b,Range(.06f,.94f));
                    land.Pole(q,q+new Vector3(.18f,.12f,-.33f),.08f,.045f,0x77401f);
                    land.Pole(q+Vector3.up*.23f,q+new Vector3(.48f,.21f,0),.09f,.05f,Snow);
                }
                return;
            }
            var prev = p-Vector3.right*width;
            for (int i=1;i<=24;i++)
            {
                var next = p+new Vector3(width*(i/12f-1),0,Range(-.19f,.19f));
                var rim = Vector3.forward*.18f;
                land.Quad(prev-rim,prev+rim,next+rim,next-rim,Tint(0x071932),Vector3.up);
                for (int side=-1;side<=1;side+=2)
                {
                    var a=prev+side*rim;
                    var b=next+side*rim;
                    var lip=side*rim*.46f+Vector3.up*.035f;
                    land.Quad(a,b,b+lip,a+lip,Tint(0x9cddec),Vector3.up);
                    land.Tri(a,b,a+lip*Range(2,4),Tint(0xe3fbff));
                }
                prev=next;
            }
        }

        void Hole(Vector3 p,float rx=1,float rz=1)
        {
            Vector3 Point(float t) => p + new Vector3(1.23f*rx*Cos(t),0,rz*Sin(t))*Range(.88f,1.09f);
            var first = Point(0);
            var a = first;
            for (int i = 1; i <= 23; i++)
            {
                var b = i == 23 ? first : Point(i*2*PI/23);
                land.Tri(p,a,b,Tint(0x082236));
                land.Quad(a,b,b+(b-p)*.17f+Vector3.up*.056f,a+(a-p)*.17f+Vector3.up*.056f,
                    Tint(0x96d3ed,Range(.79f,1.12f)));
                var q = Vector3.Lerp(a,b,.55f);
                land.Tri(q, q+(q-p)*Range(.27f,.64f),q+(b-a)*.12f,Tint(0xc1e2fe));
                land.Disc(Vector3.Lerp(p,a,Range(.3f,.84f))+Vector3.up*.008f,.04f,.014f,Tint(0x83cfe9),6);
                a = b;
            }
        }

        void Branch(Vector3 p)
        {
            Vector3 V(float x,float y,float z) => p+new Vector3(x,y,z);
            var a = V(-1.39f,.09f,.11f);
            var b = V(.32f,.19f,-.1f);
            var c = V(1.37f,.12f,-.19f);
            land.Pole(a,b,.069f,.11f,0x683119,8);
            land.Pole(b,c,.11f,.129f,0x532619,8);
            land.Pole(a+Vector3.up*.063f,b+Vector3.up*.105f,.025f,.043f,Snow);
            for (int i=0;i<4;i++)
            {
                var u = Vector3.Lerp(a,b,Range(.23f,.97f));
                var tip = u+new Vector3(Range(-.6f,.15f),Range(.18f,.69f),Range(-.43f,.36f));
                land.Pole(u,tip,.044f,.012f,0x55291d);
                land.Pole(Vector3.Lerp(u,tip,.62f),tip+new Vector3(.23f,.12f,0),.02f,.004f,0x592719);
            }
        }
    }
}
