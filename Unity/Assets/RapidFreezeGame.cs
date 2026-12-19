using UnityEngine;

namespace RapidFreeze
{
    internal enum ScreenMode { Menu, Skating, Paused, Results, Help, Timer }
    internal enum Control
    {
        None, Start, Pause, Resume, Home, Help, Timer, Timed, Endless, Day, Dusk, Sound, Fullscreen,
        Apply, Delete, Thirty, Sixty, Ninety, TwoMinutes, Digit, Jump
    }

    [DisallowMultipleComponent]
    public sealed class RapidFreezeGame : MonoBehaviour
    {
        [SerializeField, Range(1,SkatingRun.MaxSeconds)] int seconds = 60;
        [SerializeField] bool dusk = true;
        readonly System.Random seeds = new System.Random();
        SkatingAudio sound;
        WinterView view;
        Hud hud;
        bool endless, muted, replaceDigits;
        int pendingSeconds;
        ScreenMode mode;
        SkatingRun run;
        int steering;
        readonly System.Collections.Generic.HashSet<int> jumpTouches = new System.Collections.Generic.HashSet<int>();

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            seconds = Mathf.Clamp(seconds,1,SkatingRun.MaxSeconds);
            sound = new SkatingAudio(gameObject);
            view = new WinterView(transform);
            hud = new Hud();
            ResetRun(true);
        }

        void ResetRun(bool preview)
        {
            uint seed = preview ? 12u : ((uint)seeds.Next()<<1) | (uint)seeds.Next(2);
            run = new SkatingRun(seconds,seed,endless);
            mode = preview ? ScreenMode.Menu : ScreenMode.Skating;
            steering = 0;
            sound.Glide(null);
            if (!preview) sound.Begin();
            view.Draw(run,0,dusk,true);
        }

        void Pause()
        {
            if (mode != ScreenMode.Skating) return;
            mode = ScreenMode.Paused;
            steering = 0;
            sound.Glide(null);
        }

        void OnApplicationPause(bool paused) { if (paused) Pause(); }
        void OnApplicationFocus(bool focused) { if (!focused) Pause(); }

        void Command(Control key, int digit = 0)
        {
            switch (key)
            {
                case Control.Start: ResetRun(false); break;
                case Control.Pause: Pause(); break;
                case Control.Resume: mode = ScreenMode.Skating; break;
                case Control.Home: ResetRun(true); break;
                case Control.Timed:
                case Control.Endless:
                    endless = key == Control.Endless;
                    ResetRun(true);
                    break;
                case Control.Day:
                case Control.Dusk: dusk = key == Control.Dusk; break;
                case Control.Help: mode = ScreenMode.Help; break;
                case Control.Sound: muted = !muted; sound.Mute(muted); break;
                case Control.Fullscreen: Screen.fullScreen = !Screen.fullScreen; break;
                case Control.Timer:
                    mode = ScreenMode.Timer;
                    pendingSeconds = seconds;
                    replaceDigits = true;
                    break;
                case Control.Thirty:
                case Control.Sixty:
                case Control.Ninety:
                case Control.TwoMinutes:
                    pendingSeconds = 30*(1+(int)key-(int)Control.Thirty);
                    replaceDigits = true;
                    break;
                case Control.Delete:
                    pendingSeconds /= 10;
                    replaceDigits = false;
                    break;
                case Control.Digit:
                    int value = (replaceDigits ? 0 : pendingSeconds)*10 + digit;
                    if (value <= SkatingRun.MaxSeconds) pendingSeconds = value;
                    replaceDigits = false;
                    break;
                case Control.Apply:
                    if (pendingSeconds < 1) break;
                    seconds = pendingSeconds;
                    ResetRun(true);
                    break;
            }
        }

        void Keys()
        {
            if ((mode == ScreenMode.Results || mode == ScreenMode.Paused) && Input.GetKeyDown(KeyCode.R))
            {
                Command(Control.Start);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Command(mode == ScreenMode.Skating ? Control.Pause :
                    mode == ScreenMode.Paused ? Control.Resume : Control.Home);
                return;
            }
            if (mode == ScreenMode.Timer)
            {
                foreach (char c in Input.inputString)
                {
                    if (c >= '0' && c <= '9') Command(Control.Digit,c-'0');
                    else if (c == '\b') Command(Control.Delete);
                }
            }
            if (!Input.GetKeyDown(KeyCode.Space) && !Input.GetKeyDown(KeyCode.Return)
                && !Input.GetKeyDown(KeyCode.KeypadEnter)) return;
            switch (mode)
            {
                case ScreenMode.Timer: Command(Control.Apply); break;
                case ScreenMode.Help: Command(Control.Home); break;
                case ScreenMode.Paused: Command(Control.Resume); break;
                case ScreenMode.Skating: Command(Control.Pause); break;
                default: Command(Control.Start); break;
            }
        }

        void InputFrame()
        {
            Keys();
            if (mode == ScreenMode.Skating && (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)))
                run.Jump();
            bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            int count = Input.touchCount;
            for (int i=0;i<Mathf.Max(1,count);i++)
            {
                Vector2 pos;
                int finger = -1;
                bool down;
                if (count > 0)
                {
                    var touch = Input.GetTouch(i);
                    finger = touch.fingerId;
                    if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        jumpTouches.Remove(finger);
                        continue;
                    }
                    pos = touch.position;
                    down = touch.phase == TouchPhase.Began;
                }
                else
                {
                    if (!Input.GetMouseButton(0)) break;
                    pos = Input.mousePosition;
                    down = Input.GetMouseButtonDown(0);
                }
                if (down)
                {
                    jumpTouches.Remove(finger);
                    var key = hud.Layout(mode,run,dusk,muted,pendingSeconds,steering,pos);
                    if (key == Control.Jump)
                    {
                        jumpTouches.Add(finger);
                        run.Jump();
                        continue;
                    }
                    if (key != Control.None) { Command(key,hud.Digit); return; }
                }
                if (jumpTouches.Contains(finger) || mode != ScreenMode.Skating || pos.y >= Screen.safeArea.yMax - hud.HeaderHeight) continue;
                if (pos.x < Screen.width*.5f) left = true;
                else right = true;
            }
            steering = (right ? 1 : 0) - (left ? 1 : 0);
        }

        void Update()
        {
            var before = mode;
            var previous = run;
            InputFrame();
            float dt = before == mode && previous == run ? Time.unscaledDeltaTime : 0;
            if (mode == ScreenMode.Skating)
            {
                int hits = run.Impacts;
                run.Advance(dt,steering);
                if (hits != run.Impacts) sound.Hit(run.LastHit);
                sound.Glide(run);
                view.Draw(run,dt,dusk,false);
                if (run.Finished)
                {
                    mode = ScreenMode.Results;
                    sound.Glide(null);
                    sound.Finish();
                }
            }
            else
            {
                bool preview = mode == ScreenMode.Menu || mode == ScreenMode.Help || mode == ScreenMode.Timer;
                view.Draw(run,mode == ScreenMode.Menu ? dt : 0,dusk,preview);
            }
        }

        void OnGUI()
        {
            if (hud != null && Event.current.type == EventType.Repaint)
                hud.Layout(mode,run,dusk,muted,pendingSeconds,steering,null);
        }

        void OnDestroy()
        {
            view?.Dispose();
            sound?.Dispose();
            hud?.Dispose();
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }
    }
}
