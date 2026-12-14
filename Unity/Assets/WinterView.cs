using UnityEngine;
using static UnityEngine.Mathf;
using static RapidFreeze.Geometry;

namespace RapidFreeze
{
    internal sealed class WinterView
    {
        readonly Transform scene;
        readonly Camera main, mirror;
        readonly Landscape landscape;
        readonly Skater skater;
        readonly Material snow, ice, transparent, sky, previousSky;
        readonly Geometry particles = new Geometry();
        readonly Mesh flakes;
        readonly Vector3[] field = new Vector3[780];
        RenderTexture reflection;
        float clock, chase;

        static Material MaterialFor(string name)
        {
            var shader = Resources.Load<Shader>(name);
            if (shader == null || !shader.isSupported)
                throw new System.InvalidOperationException("Unavailable game shader: " + name);
            return new Material(shader);
        }

        Camera Lens(string name, int depth)
        {
            var cam = Node(name,scene).AddComponent<Camera>();
            cam.depth = depth;
            cam.nearClipPlane = .075f;
            cam.farClipPlane = 168;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = false;
            cam.useOcclusionCulling = false;
            return cam;
        }

        public WinterView(Transform owner)
        {
            scene = Node("Winter valley",owner).transform;
            previousSky = RenderSettings.skybox;
            sky = MaterialFor("Alpenglow");
            snow = MaterialFor("Snowpack");
            ice = MaterialFor("BlueIce");
            transparent = MaterialFor("Flurries");
            RenderSettings.skybox = sky;
            main = Lens("Chase camera",0);
            // Only the player camera needs the small sprays of pine needles.
            var limits = new float[32];
            limits[2] = Application.isMobilePlatform ? 34 : 53;
            main.layerCullDistances = limits;
            main.tag = "MainCamera";
            main.gameObject.AddComponent<AudioListener>();
            mirror = Lens("Reflected landscape",-2);
            mirror.allowMSAA = false;
            mirror.cullingMask = 1; // Exclude fine needles (2), ice and particles (4).
            landscape = new Landscape(scene,snow,ice,transparent);
            skater = new Skater(scene,snow,transparent);
            flakes = Surface("Falling snow",scene,transparent,4);
            flakes.MarkDynamic();
            var rng = new System.Random(1474);
            for (int i=0;i<field.Length;i++)
                field[i] = new Vector3((float)rng.NextDouble()*32,(float)rng.NextDouble()*15,(float)rng.NextDouble()*32);
        }

        void MirrorTarget()
        {
            int w = Max(64,Min(800,main.pixelWidth/2));
            int h = Max(64,Min(800,main.pixelHeight/2));
            if (reflection && reflection.width == w && reflection.height == h) return;
            if (reflection) Object.Destroy(reflection);
            reflection = new RenderTexture(w,h,16,RenderTextureFormat.ARGB32)
            {
                name = "Frozen river reflection", wrapMode = TextureWrapMode.Clamp
            };
            mirror.targetTexture = reflection;
            ice.SetTexture("_IceMirror",reflection);
        }

        public void Draw(SkatingRun run, float dt, bool dusk, bool preview)
        {
            clock += dt;
            chase = preview ? 0 : Min(1,chase+dt*1.6f);
            float f = SmoothStep(0,1,chase);
            float narrow = Clamp01((1.25f-main.aspect)/.78f);
            float s = (float)run.Distance;
            float center = (float)River.Center(s);
            float yaw = Atan(Lerp((float)River.Heading(s), ((float)River.Center(s+14)-center)/14,.47f));
            float dist = Lerp(7.3f,6.35f,f) + narrow*.53f;
            var eye = new Vector3(center+(float)run.Offset*(.67f+narrow*.29f)-Sin(yaw)*dist,
                Lerp(2.81f,3.48f,f)+narrow*1.27f, s-Cos(yaw)*dist);
            float tilt = dusk ? Lerp(.042f,.051f,f)*(1-narrow) : 0;
            float pitch = Rad2Deg*(Lerp(.139f,.207f,f)+narrow*.063f-tilt);
            main.fieldOfView = 52+narrow*19+(dusk ? 6*(1-narrow) : 0);
            main.transform.SetPositionAndRotation(eye, Quaternion.Euler(pitch,yaw*Rad2Deg,0));
            MirrorTarget();
            mirror.aspect = main.aspect;
            mirror.fieldOfView = main.fieldOfView;
            mirror.transform.SetPositionAndRotation(new Vector3(eye.x,-eye.y,eye.z), Quaternion.Euler(-pitch,yaw*Rad2Deg,0));

            Shader.SetGlobalFloat("_Evening",dusk ? 1 : 0);
            Shader.SetGlobalFloat("_RiverTime",clock);
            Shader.SetGlobalVector("_SunDir",(dusk ? new Vector3(.42f,.17f,1) : new Vector3(-.58f,.79f,.75f)).normalized);
            landscape.Update(run);
            skater.Pose(run,clock,dt,preview);
            Snow(eye);
        }

        void Snow(Vector3 eye)
        {
            var origin = eye + main.transform.forward*11;
            for (int i=0;i<field.Length;i++)
            {
                var a = field[i];
                var q = new Vector3(origin.x+Repeat(a.x+Sin(clock*.7f+i)+.36f*clock-origin.x,32)-16,
                    Repeat(a.y-clock*(.58f+.041f*(i%14)),15),
                    origin.z+Repeat(a.z-origin.z,32)-16);
                float d = (q-eye).sqrMagnitude;
                if (d < 1 || d > 800) continue;
                float r = .009f+.0036f*(i%6);
                var w = main.transform.right*r;
                var h = main.transform.up*r*1.15f;
                particles.Quad(q+w,q+h,q-w,q-h,Tint(0xf7fcff,1,(byte)(207-97*d/800)));
            }
            particles.Flush(flakes);
        }

        public void Dispose()
        {
            RenderSettings.skybox = previousSky;
            if (mirror) mirror.targetTexture = null;
            if (reflection) Object.Destroy(reflection);
            if (scene)
            {
                foreach (var filter in scene.GetComponentsInChildren<MeshFilter>())
                    Object.Destroy(filter.sharedMesh);
                Object.Destroy(scene.gameObject);
            }
            Object.Destroy(snow);
            Object.Destroy(ice);
            Object.Destroy(transparent);
            Object.Destroy(sky);
        }
    }
}
