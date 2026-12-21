using UnityEngine;
using static UnityEngine.Mathf;

namespace RapidFreeze
{
    internal sealed partial class Hud
    {
        const string TallKey = "pads.portrait", WideKey = "pads.landscape";
        readonly PadLayout tall = LoadPads(TallKey), wide = LoadPads(WideKey);
        PadLayout pads;
        bool editingJump;
        enum Gesture { None, Move, Size, Opacity }
        Gesture gesture;
        int? editorFinger;
        Vector2 grab;
        PadLayout.Pad Target => editingJump ? pads.jump : pads.steer;

        static PadLayout LoadPads(string key)
        {
            var layout = new PadLayout();
            if (PlayerPrefs.HasKey(key+".steer.x"))
            {
                LoadPad(key+".steer",layout.steer);
                LoadPad(key+".jump",layout.jump);
                layout.initialized = true;
            }
            return layout;
        }

        static void LoadPad(string key,PadLayout.Pad pad)
        {
            pad.u = PlayerPrefs.GetFloat(key+".x");
            pad.v = PlayerPrefs.GetFloat(key+".y");
            pad.size = PlayerPrefs.GetFloat(key+".size",1);
            pad.opacity = PlayerPrefs.GetFloat(key+".opacity",1);
        }

        static void SavePad(string key,PadLayout.Pad pad)
        {
            PlayerPrefs.SetFloat(key+".x",pad.u);
            PlayerPrefs.SetFloat(key+".y",pad.v);
            PlayerPrefs.SetFloat(key+".size",pad.size);
            PlayerPrefs.SetFloat(key+".opacity",pad.opacity);
        }

        static void SaveOrientation(string key,PadLayout layout)
        {
            if (!layout.initialized) return;
            SavePad(key+".steer",layout.steer);
            SavePad(key+".jump",layout.jump);
        }

        public void SavePads()
        {
            CancelDrag();
            SaveOrientation(TallKey,tall);
            SaveOrientation(WideKey,wide);
            PlayerPrefs.Save();
        }

        public void CancelDrag()
        {
            editorFinger = null;
            gesture = Gesture.None;
        }

        public void Release(int id)
        {
            if (editorFinger == id) CancelDrag();
        }

        void MeasurePads()
        {
            var current = Screen.height >= Screen.width ? tall : wide;
            if (pads != current) CancelDrag();
            pads = current;
            pads.Fit(w,h);
        }

        Vector2 Local(Vector2 pos) => new Vector2((pos.x-x0)/scale,(Screen.height-pos.y-y0)/scale);

        public bool JumpZone(Vector2 pos)
        {
            var p = Local(pos);
            return pads.IsJump(p.x,p.y);
        }

        void DrawPads(float steer,bool grounded,bool editing)
        {
            if (!paint) return;
            if (editing)
            {
                var target = Target;
                Fill(target.x,target.y,target.halfWidth*2+10,target.halfHeight*2+10,Peach,target.halfHeight+5,210);
            }
            var a = pads.steer;
            float k = a.size;
            padOpacity = a.opacity;
            Fill(a.x,a.y,154*k,58*k,Ink,29*k,editing ? (byte)245 : (byte)180);
            Label("Drag to steer",a.x,a.y-10*k,16*k);
            Fill(a.x,a.y+14*k,110*k,4*k,Frost,2*k,164);
            Fill(a.x+steer*53*k,a.y+14*k,15*k,15*k,Orange,8*k);
            var b = pads.jump;
            padOpacity = b.opacity;
            Fill(b.x,b.y,130*b.size,58*b.size,grounded ? Orange : Plum,29*b.size);
            Label("Jump",b.x,b.y,24*b.size);
            padOpacity = 1;
        }

        void Slider(string name,float y,float ratio,int value)
        {
            Label(name,cx-130,y,16);
            Fill(cx+4,y,162,6,Frost,3,155);
            Fill(cx-77+81*ratio,y,162*ratio,6,Orange,3);
            Fill(cx-77+162*ratio,y,23,23,White,12);
            Label(value+"%",cx+137,y,17);
        }

        void Customize()
        {
            Fill(cx,78,364,154,Ink,23,243);
            Button(Control.Swap,"Swap sides",cx-114,29,117,42,false,false,16);
            Button(Control.ResetPads,"Reset",cx,29,92,42,false,false,17);
            Button(Control.SavePads,"Save",cx+114,29,117,42,false,true,18);
            Slider(editingJump ? "Jump size" : "Steer size",78,(Target.size-.8f)/.45f,RoundToInt(Target.size*100));
            Slider("Opacity",126,(Target.opacity-.25f)/.75f,RoundToInt(Target.opacity*100));
            DrawPads(0,true,true);
            if (gesture == Gesture.None && pads.steer.y-pads.steer.halfHeight > 227 &&
                pads.jump.y-pads.jump.halfHeight > 227)
            {
                Fill(cx,193,336,42,Plum,20,210);
                Label("Drag either control to move or select it",cx,193,16,White,false);
            }
        }

        public void EditPad(int id,Vector2 pos,bool down)
        {
            var p = Local(pos);
            if (down && !editorFinger.HasValue)
            {
                if (Abs(p.x-cx-4) <= 96 && Abs(p.y-78) < 24) gesture = Gesture.Size;
                else if (Abs(p.x-cx-4) <= 96 && Abs(p.y-126) < 24) gesture = Gesture.Opacity;
                else if (pads.jump.Contains(p.x,p.y,4) || pads.steer.Contains(p.x,p.y,4))
                {
                    editingJump = pads.jump.Contains(p.x,p.y,4);
                    gesture = Gesture.Move;
                    grab = p-new Vector2(Target.x,Target.y);
                }
                else return;
                editorFinger = id;
            }
            if (editorFinger != id) return;
            float ratio = Clamp01((p.x-cx+77)/162);
            var pad = Target;
            if (gesture == Gesture.Move) pads.Move(pad,p.x-grab.x,p.y-grab.y);
            if (gesture == Gesture.Opacity) pad.opacity = .25f+.75f*ratio;
            if (gesture == Gesture.Size)
            {
                pad.size = .8f+.45f*ratio;
                pads.Move(pad,pad.x,pad.y);
            }
        }

        public void SwapPads() { CancelDrag(); pads.Swap(); }
        public void ResetPads() { CancelDrag(); pads.Reset(); }
    }
}
