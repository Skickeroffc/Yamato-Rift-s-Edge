using UnityEngine;

namespace Rift.Yamato
{
    public sealed partial class BladeController
    {
        private const float Width = 406f, Height = 535f;
        private int press = -1;
        private GUIStyle style;
        private static readonly Color panel = new Color(.034f,.064f,.113f,.986f);
        private static readonly Color light = new Color(.91f,.96f,1f);
        private static readonly Color grey = new Color(.62f,.72f,.81f);
        private static readonly Color cyan = new Color(.49f,.93f,1f);
        private static readonly Color gold = new Color(1f,.83f,.52f);
        private static readonly Color edge = new Color(.18f,.31f,.42f);

        private float Unit
        {
            get { return Mathf.Max(.25f,Mathf.Min(Screen.width/460f,Screen.height/592f,
                       Mathf.Clamp(Screen.height/930f,.94f,1.8f))); }
        }
        private bool Stopped { get { return Global.main.Paused || Time.timeScale <= 0f; } }
        private Vector2 PanelOrigin()
        {
            var p = TargetScreen();
            float w = Screen.width/Unit, h = Screen.height/Unit;
            float x = w < Width*1.65f ? (w-Width)*.5f : (p.x < w*.5f ? w-Width-34f : 34f);
            return new Vector2(x, (h-Height)*.5f);
        }
        private Vector2 TargetScreen()
        {
            var cam = Global.main.camera;
            if (!cam) return new Vector2(-90f,-90f);
            var p = cam.WorldToScreenPoint(new Vector3(state.X,state.Y,0));
            return new Vector2(p.x,Screen.height-p.y)/Unit;
        }
        private Vector2 Mouse()
        {
            var m = Input.mousePosition;
            return new Vector2(m.x,Screen.height-m.y)/Unit-PanelOrigin();
        }
        private int HitButton()
        {
            Vector2 v = Mouse();
            if (new Rect(348,15,40,40).Contains(v)) return 5;
            if (new Rect(20,441,366,48).Contains(v)) return 4;
            for (int i=0;i<4;i++) if (new Rect(20,108+68*i,366,61).Contains(v)) return i;
            return -1;
        }
        private void MenuInput()
        {
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.LeftArrow)) state.Cycle(-1);
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.RightArrow)) state.Cycle(1);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Pressed(Mod.CastKey))
            { Cast(Vector2.zero); return; }
            if (Input.GetMouseButtonDown(0)) press = HitButton();
            if (!Input.GetMouseButtonUp(0)) return;
            int up = HitButton(), down = press;
            press = -1;
            if (up != down || up < 0) return;
            if (up == 5) Dismiss();
            else if (up == 4) Cast(Vector2.zero);
            else state.Select(up);
        }
        private void Label(float x,float y,float w,float h,string title,int size,Color colour,
                           bool bold=false, TextAnchor align=TextAnchor.MiddleLeft)
        {
            if (style == null) style = new GUIStyle(GUI.skin.label);
            style.alignment=align;
            style.fontSize=size;
            style.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
            style.normal.textColor=colour;
            style.padding=new RectOffset(0,0,0,0);
            style.wordWrap=false;
            GUI.Label(new Rect(x,y,w,h),title,style);
        }
        private static void Box(float x,float y,float w,float h,Color c)
        {
            GUI.color=c;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        private string KeyName(string id)
        {
            return InputSystem.Has(id) ? InputSystem.GetDisplayText(id) : "—";
        }
        private string Timer(int i)
        {
            float left=state.Left(i,Time.time);
            return left>0f ? (Mathf.Ceil(left*10f)/10f).ToString("0.0")+"s" : "Ready";
        }
        private void DrawPanel()
        {
            Box(-1,-1,408,537,edge);
            Box(0,0,Width,Height,panel);
            Box(0,0,94,3,cyan);
            Label(21,12,206,35,"Y A M A T O",24,light,true);
            Label(22,46,242,22,"BLADE TECHNIQUES",11,gold,true);
            GUI.DrawTexture(new Rect(179,31,158,23),Mod.Blade.texture,ScaleMode.ScaleToFit);
            int hover=HitButton();
            Label(348,15,40,40,"×",27,hover==5?cyan:grey,false,TextAnchor.MiddleCenter);
            Box(20,74,366,1,edge);
            Label(22,78,268,26,"Target locked",13,cyan);
            Label(230,78,152,26,"COOLDOWN",10,grey,true,TextAnchor.MiddleRight);
            for (int i=0;i<4;i++)
            {
                bool on=i==state.Selected;
                float y=108+68*i, left=state.Left(i,Time.time);
                Box(20,y,366,61,on ? new Color(.073f,.217f,.282f) : hover==i ? new Color(.086f,.158f,.22f) : new Color(.062f,.108f,.168f));
                if (on) Box(20,y,3,61,cyan);
                GUI.DrawTexture(new Rect(32,y+10,40,40),Mod.Icons[i]);
                Label(85,y+5,213,27,TechniqueState.Titles[i],17,on?cyan:light,true);
                Label(85,y+31,213,19,TechniqueState.English[i],10,grey);
                Label(300,y+5,71,49,left>0f ? Timer(i) : TechniqueState.Cooldown[i].ToString("0.#")+"s",
                      14,left>0?gold:grey,false,TextAnchor.MiddleRight);
                if (left>0f) Box(24,y+59,361*left/TechniqueState.Cooldown[i],2,gold);
            }
            Label(22,382,365,25,TechniqueState.Details[state.Selected],14,light);
            Label(22,406,365,24,Stopped?"Resume the game to attack":"Select with the mouse or arrow keys",13,Stopped?gold:grey);
            bool ready = state.Left(state.Selected,Time.time)==0f && !Stopped;
            Box(20,441,366,48,ready?(hover==4?Color.white:cyan):edge);
            Label(20,441,366,48,ready?"ACTIVATE    ↵":Stopped?"PAUSED":Timer(state.Selected),
                  15,ready?panel:light,true,TextAnchor.MiddleCenter);
            Label(22,495,362,31,KeyName(Mod.MenuKey)+"   Close          "+KeyName(Mod.CastKey)+"   Quick cast",13,grey,false,TextAnchor.MiddleCenter);
        }

        private void OnGUI()
        {
            if (current!=this || !Valid(this) || !Global.main || Global.main.GetPausedMenu() ||
                Event.current.type!=EventType.Repaint || DialogBox.IsAnyDialogboxOpen) return;
            if (!state.Open && (Global.ActiveUiBlock || Time.unscaledTime>hudUntil)) return;
            Matrix4x4 old=GUI.matrix;
            Color oldColour=GUI.color;
            int depth=GUI.depth;
            try
            {
                GUI.depth=-101;
                GUI.color=Color.white;
                GUI.matrix=Matrix4x4.Scale(new Vector3(Unit,Unit,1));
                if (state.Open)
                {
                    Vector2 aim=TargetScreen();
                    Box(aim.x-13,aim.y,9,2,cyan); Box(aim.x+6,aim.y,9,2,cyan);
                    Box(aim.x,aim.y-13,2,9,cyan); Box(aim.x,aim.y+6,2,9,cyan);
                    Box(aim.x,aim.y,2,2,gold);
                    GUI.matrix*=Matrix4x4.Translate(PanelOrigin());
                    DrawPanel();
                }
                else
                {
                    float x=(Screen.width/Unit-332)/2, y=Screen.height/Unit-116;
                    Box(x,y,332,63,panel); Box(x,y,3,63,cyan);
                    GUI.DrawTexture(new Rect(x+10,y+11,40,40),Mod.Icons[state.Selected]);
                    Label(x+60,y+5,184,25,TechniqueState.Titles[state.Selected],15,light,true);
                    Label(x+230,y+5,88,25,Stopped?"Paused":Timer(state.Selected),13,gold,false,TextAnchor.MiddleRight);
                    Label(x+60,y+29,265,24,KeyName(Mod.MenuKey)+"   Menu     "+KeyName(Mod.CastKey)+"   Quick cast",13,grey);
                }
            }
            finally { GUI.matrix=old; GUI.color=oldColour; GUI.depth=depth; }
        }
    }
}
