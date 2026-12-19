using UnityEngine;
using static UnityEngine.Mathf;

namespace RapidFreeze
{
    internal sealed class SkatingAudio
    {
        readonly AudioSource blades, fx;
        AudioClip start, finish, hole, branch, bank;
        System.Random noise;
        const int Rate = 24000;

        public SkatingAudio(GameObject game)
        {
            blades = game.AddComponent<AudioSource>();
            fx = game.AddComponent<AudioSource>();
            blades.playOnAwake = fx.playOnAwake = false;
            blades.loop = true;
            CreateClips();
            AudioSettings.OnAudioConfigurationChanged += OnAudioChanged;
        }

        void OnAudioChanged(bool deviceWasChanged)
        {
            // Unity discards runtime-generated samples and playback state on reset.
            // Glide restarts the loop only if a run is active.
            ReleaseClips();
            CreateClips();
        }

        void CreateClips()
        {
            noise = new System.Random(6081);
            blades.clip = Sound("Blades",1,1);
            start = Sound("Start",.55f,0,523,784);
            finish = Sound("Finish",1.14f,0,523,659,784,1047);
            hole = Sound("Splash",.85f,.7f,85);
            branch = Sound("Wood",.35f,.27f,170);
            bank = Sound("Snow",.38f,.35f,85);
        }

        AudioClip Sound(string name, float length, float amount, params int[] notes)
        {
            var data = new float[RoundToInt(length*Rate)];
            var clip = AudioClip.Create(name,data.Length,1,Rate,false);
            float low = 0, smooth = 0;
            for (int i=0;i<data.Length;i++)
            {
                float t = i/(float)Rate;
                low += (.06f + amount*.39f)*(2*(float)noise.NextDouble()-1-low);
                smooth += .12f*(low-smooth);
                float value = (low-smooth)*amount*(notes.Length == 0 ? 1 : Exp(-5*t/length));
                for (int k=0;k<notes.Length;k++)
                {
                    float u = t-k*.108f;
                    if (u > 0) value += .176f*Min(1,u*100)*Sin(2*PI*notes[k]*u)*Exp(-u*8);
                }
                data[i] = value*Clamp01((length-t)*200);
            }
            clip.SetData(data,0);
            return clip;
        }

        public void Mute(bool muted)
        {
            blades.mute = fx.mute = muted;
            if (!muted) fx.PlayOneShot(start);
        }

        public void Begin() => fx.PlayOneShot(start);
        public void Finish() => fx.PlayOneShot(finish);
        public void Hit(Hazard kind) => fx.PlayOneShot(kind switch
        {
            Hazard.Hole or Hazard.Water => hole,
            Hazard.Branch or Hazard.Log => branch,
            _ => bank
        });
        public void Glide(SkatingRun run)
        {
            if (run == null || run.Height > 0)
            {
                blades.Stop();
                return;
            }
            blades.volume = .046f+.137f*Pow(Sin((float)run.Distance*.91f),8)+Abs((float)run.Velocity)*.018f;
            if (!blades.isPlaying) blades.Play();
        }

        void ReleaseClips()
        {
            if (blades)
            {
                blades.Stop();
                Object.Destroy(blades.clip);
                blades.clip = null;
            }
            if (fx) fx.Stop();
            Object.Destroy(start);
            Object.Destroy(finish);
            Object.Destroy(hole);
            Object.Destroy(branch);
            Object.Destroy(bank);
        }

        public void Dispose()
        {
            AudioSettings.OnAudioConfigurationChanged -= OnAudioChanged;
            ReleaseClips();
        }
    }
}
