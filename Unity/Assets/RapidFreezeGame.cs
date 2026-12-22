using UnityEngine;

namespace RapidFreeze
{
    internal enum ScreenMode { Menu, Skating, Paused, Results, Help, Timer, Controls, Customize }
    internal enum Control
    {
        None, Start, Pause, Resume, Home, Help, Timer, Timed, Endless, Day, Dusk, Sound, Fullscreen,
        Apply, Delete, Thirty, Sixty, Ninety, TwoMinutes, Digit, Jump, Controls, Done, Drag, Tilt, Classic, Low, Medium, High, Haptics, Customize, Swap, ResetPads, SavePads, ToggleResults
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
        bool endless = true, muted, replaceDigits;
        int pendingSeconds;
        ScreenMode mode;
        SkatingRun run;
        float steering;
        readonly MobileControls controls = new MobileControls();
        ScreenMode controlsFrom;
        ScreenOrientation orientation;
        bool CanTilt => Application.isMobilePlatform && SystemInfo.supportsAccelerometer;

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void RapidFreezeImpact(int collision);
#endif
        void Feedback(bool hit)
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (controls.Haptics) RapidFreezeImpact(hit ? 1 : 0);
#endif
        }

        void Jump()
        {
            if (run.Jump()) Feedback(false);
        }

        void ResetInput()
        {
            steering = 0;
            hud?.CancelDrag();
            jumpTouches.Clear();
            orientation = Screen.orientation;
            controls.Reset(controls.Mode == Scheme.Tilt ? Input.acceleration.x : 0);
        }

        readonly System.Collections.Generic.HashSet<int> jumpTouches = new System.Collections.Generic.HashSet<int>();

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            seconds = Mathf.Clamp(seconds,1,SkatingRun.MaxSeconds);
            sound = new SkatingAudio(gameObject);
            view = new WinterView(transform);
            int defaultMode = Application.isMobilePlatform ? (int)Scheme.Drag : (int)Scheme.Classic;
            controls.Mode = (Scheme)Mathf.Clamp(PlayerPrefs.GetInt("controls.mode",defaultMode),0,2);
            if (!CanTilt && controls.Mode == Scheme.Tilt) controls.Mode = Scheme.Drag;
            controls.Sensitivity = Mathf.Clamp(PlayerPrefs.GetInt("controls.sensitivity",1),0,2);
            controls.Haptics = PlayerPrefs.GetInt("controls.haptics",1) != 0;
            hud = new Hud(controls, CanTilt);
            ResetRun(true);
        }

        void ResetRun(bool preview)
        {
            uint seed = preview ? 12u : ((uint)seeds.Next()<<1) | (uint)seeds.Next(2);
            run = new SkatingRun(seconds,seed,endless);
            mode = preview ? ScreenMode.Menu : ScreenMode.Skating;
            ResetInput();
            sound.Glide(null);
            if (!preview) sound.Begin();
            view.Draw(run,0,dusk,true);
        }

        void Pause()
        {
            if (mode != ScreenMode.Skating) return;
            mode = ScreenMode.Paused;
            ResetInput();
            sound.Glide(null);
        }

        void OnApplicationPause(bool paused) { if (paused) { hud?.CancelDrag(); Pause(); } }
        void OnApplicationFocus(bool focused) { if (!focused) Pause(); }

        void Command(Control key, int digit = 0)
        {
            switch (key)
            {
                case Control.ToggleResults: hud.ShowDetails = !hud.ShowDetails; break;
                case Control.Start: ResetRun(false); break;
                case Control.Pause: Pause(); break;
                case Control.Resume: ResetInput(); mode = ScreenMode.Skating; break;
                case Control.Controls:
                    controlsFrom = mode;
                    mode = ScreenMode.Controls;
                    break;
                case Control.Customize: mode = ScreenMode.Customize; break;
                case Control.Swap: hud.SwapPads(); break;
                case Control.ResetPads: hud.ResetPads(); break;
                case Control.SavePads:
                    hud.SavePads();
                    mode = ScreenMode.Controls;
                    break;
                case Control.Done:
                    PlayerPrefs.SetInt("controls.mode",(int)controls.Mode);
                    PlayerPrefs.SetInt("controls.sensitivity",controls.Sensitivity);
                    PlayerPrefs.SetInt("controls.haptics",controls.Haptics ? 1 : 0);
                    PlayerPrefs.Save();
                    mode = controlsFrom;
                    break;
                case Control.Drag: controls.Mode = Scheme.Drag; break;
                case Control.Tilt: if (CanTilt) controls.Mode = Scheme.Tilt; break;
                case Control.Classic: controls.Mode = Scheme.Classic; break;
                case Control.Low:
                case Control.Medium:
                case Control.High: controls.Sensitivity = (int)key - (int)Control.Low; break;
                case Control.Haptics: controls.Haptics = !controls.Haptics; break;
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
                Command(mode == ScreenMode.Customize ? Control.SavePads : mode == ScreenMode.Skating ? Control.Pause :
                    mode == ScreenMode.Paused ? Control.Resume : mode == ScreenMode.Controls ? Control.Done : Control.Home);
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
                case ScreenMode.Customize: Command(Control.SavePads); break;
                case ScreenMode.Controls: Command(Control.Done); break;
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
            if (Application.isMobilePlatform && orientation != Screen.orientation) ResetInput();
            if (mode == ScreenMode.Skating && (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)))
                Jump();
            bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            int count = Input.touchCount;
            float span = Mathf.Max(1,Mathf.Min(Screen.width,Screen.height));
            bool mouseHeld = !Application.isMobilePlatform && Input.GetMouseButton(0);
            double now = Time.unscaledTimeAsDouble;
            if (count == 0 && !Application.isMobilePlatform && Input.GetMouseButtonUp(0))
            {
                var mouse = Input.mousePosition;
                if (controls.End(-1,mouse.x/span,mouse.y/span,now) && mode == ScreenMode.Skating) Jump();
            }
            if (count == 0 && !mouseHeld)
            {
                hud.CancelDrag();
                if (controls.Tracking) controls.Reset(0);
            }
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
                        hud.Release(finger);
                        if (controls.End(finger,touch.position.x/span,touch.position.y/span,now,
                            touch.phase == TouchPhase.Canceled) && mode == ScreenMode.Skating) Jump();
                        continue;
                    }
                    pos = touch.position;
                    down = touch.phase == TouchPhase.Began;
                }
                else
                {
                    if (!mouseHeld) break;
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
                        Jump();
                        continue;
                    }
                    if (key != Control.None) { Command(key,hud.Digit); return; }
                }
                if (mode == ScreenMode.Customize)
                {
                    hud.EditPad(finger,pos,down);
                    continue;
                }
                if (jumpTouches.Contains(finger) || mode != ScreenMode.Skating) continue;
                if (controls.Mode != Scheme.Drag && pos.y >= Screen.safeArea.yMax - hud.HeaderHeight && (down || controls.Mode == Scheme.Classic)) continue;
                if (controls.Mode != Scheme.Classic)
                {
                    if (controls.Touch(finger,down,pos.x/span,pos.y/span,now)) Jump();
                    continue;
                }
                if (pos.x < Screen.width*.5f) left = true;
                else right = true;
            }
            steering = (right ? 1 : 0) - (left ? 1 : 0);
            if (!left && !right && mode == ScreenMode.Skating)
                steering = controls.Mode == Scheme.Tilt
                    ? controls.Tilt(Input.acceleration.x,Time.unscaledDeltaTime) : controls.DragValue;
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
                if (hits != run.Impacts) { sound.Hit(run.LastHit); Feedback(true); }
                sound.Glide(run);
                view.Draw(run,dt,dusk,false);
                if (run.Finished)
                {
                    mode = ScreenMode.Results;
                    string key = HighScores.Key(run);
                    var scores = new HighScores(run,System.DateTime.Now,PlayerPrefs.GetString(key,""));
                    hud.Scores = scores;
                    hud.ShowDetails = false;
                    if (scores.Rank != 0)
                    {
                        PlayerPrefs.SetString(key,scores.Serialize());
                        PlayerPrefs.Save();
                    }
                    sound.Glide(null);
                    sound.Finish();
                }
            }
            else
            {
                bool preview = mode == ScreenMode.Menu || mode == ScreenMode.Help || mode == ScreenMode.Timer ||
                    ((mode == ScreenMode.Controls || mode == ScreenMode.Customize) && controlsFrom == ScreenMode.Menu);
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
