using System.Collections.Generic;
using UnityEngine;

namespace Rift.Yamato
{
    public static class Mod
    {
        internal const string MenuKey = "rift.yamato.menu.v1";
        internal const string CastKey = "rift.yamato.cast.v1";
        internal static Sprite Blade, Ghost, Streak, Aura;
        internal static readonly Texture2D[] Icons = new Texture2D[4];
        internal static AudioClip Cut, Rush, Chime;

        public static void OnLoad()
        {
            ModAPI.RegisterInput("[Yamato] Ability menu", MenuKey, KeyCode.U);
            ModAPI.RegisterInput("[Yamato] Cast technique", CastKey, KeyCode.P);
        }

        public static void Main()
        {
            Blade = ModAPI.LoadSprite("Art/yamato.png", 4f);
            Ghost = ModAPI.LoadSprite("Art/mirage.png", 3f);
            Streak = ModAPI.LoadSprite("Art/streak.png", 1f, false);
            Aura = ModAPI.LoadSprite("Art/aura.png", 1f, false);
            for (int i = 0; i < Icons.Length; i++)
                Icons[i] = ModAPI.LoadTexture("Art/skill" + i + ".png");
            Cut = ModAPI.LoadSound("Audio/cut.wav");
            Rush = ModAPI.LoadSound("Audio/rush.wav");
            Chime = ModAPI.LoadSound("Audio/rift.wav");
            ModAPI.Register(new SpawnableModification
            {
                OriginalItem = ModAPI.FindSpawnable("Sword"),
                NameOverride = "Yamato | Rift’s Edge",
                NameToOrderByOverride = "01_Swords_01_ymt",
                DescriptionOverride = "Aim at a target and press U to lock your aim. Choose a technique and press Enter. Press P to cast it again at the cursor. Rebind both keys under Controls > Modded > [Yamato].",
                CategoryOverride = ModAPI.FindCategory("Melee"),
                ThumbnailOverride = ModAPI.LoadSprite("Art/cover.png"),
                AfterSpawn = Attach
            });
        }

        private static Vector2 Point(float x, float y)
        {
            return new Vector2((x - 112f) / 140f, (16f - y) / 140f);
        }

        private static void Attach(GameObject go)
        {
            if (go.GetComponent<BladeController>()) return;
            var pb = go.GetComponent<PhysicalBehaviour>();
            go.GetComponent<SpriteRenderer>().sprite = Blade;
            foreach (var original in go.GetComponents<Collider2D>())
            {
                original.enabled = false;
                Object.Destroy(original);
            }
            var shape = go.AddComponent<PolygonCollider2D>();
            shape.sharedMaterial = pb.Properties.PhysicMaterial;
            shape.points = new Vector2[] {
                Point(0,13), Point(45,13), Point(47,7), Point(54,6), Point(54,14),
                Point(114,15), Point(161,13), Point(193,10), Point(224,6),
                Point(215,15), Point(192,19), Point(160,21), Point(112,22),
                Point(55,22), Point(55,28), Point(48,26), Point(46,23), Point(0,23)
            };
            pb.HoldingPositions = new Vector3[] { Point(26,18), Point(13,18), Point(39,18) };
            pb.colliders = new Collider2D[] { shape };
            pb.SlashColliders = new Collider2D[] { shape };
            pb.RefreshOutline();
            var blade = go.AddComponent<BladeController>();
            blade.Initialise(pb);
        }
    }

    public sealed partial class BladeController : MonoBehaviour, Messages.IUse, Messages.IOnGripped, Messages.IOnDrop
    {
        private static readonly List<BladeController> blades = new List<BladeController>();
        private static BladeController current;
        private static int processedFrame = -1;
        private static int releaseFrame = -1;
        private readonly TechniqueState state = new TechniqueState();
        private readonly List<GripBehaviour> grips = new List<GripBehaviour>();
        private PhysicalBehaviour physical;
        private Global blocker;
        private float hudUntil;
        private int lastCastFrame = -1;
        private bool loaded;

        public void Initialise(PhysicalBehaviour item)
        {
            physical = item;
            loaded = true;
            if (isActiveAndEnabled && !blades.Contains(this)) blades.Add(this);
        }

        private void Start()
        {
            if (!loaded) Initialise(GetComponent<PhysicalBehaviour>());
            StartCoroutine(RefreshShape());
            physical.ContextMenuOptions.Buttons.Add(new ContextMenuButton(
                "rift.yamato.focus.v1", "Yamato • Set as active blade",
                "Use this katana for keyboard attacks.",
                () => { Focus(this); hudUntil = Time.unscaledTime + 2.2f; }));
            if (!current) { Focus(this); hudUntil = Time.unscaledTime + 4f; }
        }

        private System.Collections.IEnumerator RefreshShape()
        {
            yield return null;
            if (!physical) yield break;
            physical.ResetColliderArray();
            physical.BakeColliderGridPoints();
            physical.RefreshOutline();
        }

        private void OnEnable()
        {
            if (loaded && !blades.Contains(this)) blades.Add(this);
        }

        private void OnDisable()
        {
            Dismiss();
            StopAllCoroutines();
            blades.Remove(this);
            if (current == this) current = null;
        }

        private void OnApplicationFocus(bool focus) { if (!focus) Dismiss(); }
        private void OnDestroy() { Dismiss(); blades.Remove(this); if (current == this) current = null; }
        public void OnGripped(GripBehaviour grip)
        {
            if (grip && !grips.Contains(grip)) grips.Add(grip);
            if (!current || !current.state.Open) Focus(this);
        }
        public void OnDrop(GripBehaviour former) { grips.Remove(former); }

        private static void Focus(BladeController blade)
        {
            if (current && current != blade) current.Dismiss();
            current = blade;
        }

        private static bool Valid(BladeController blade)
        {
            return blade && blade.isActiveAndEnabled && blade.physical && !blade.physical.isDisintegrated;
        }

        private static BladeController Pick(Vector2 cursor)
        {
            var sel = SelectionController.Main;
            BladeController chosen = null;
            float best = float.MaxValue;
            int rank = -1;
            foreach (var blade in blades)
            {
                if (!Valid(blade)) continue;
                int r = (sel != null && sel.CurrentlyUnderMouse == blade.physical) ? 4 :
                    (sel != null && sel.SelectedObjects.Contains(blade.physical)) ? 3 :
                    blade == current ? 2 : blade.physical.beingHeldByGripper ? 1 : 0;
                float dist = ((Vector2)blade.transform.position - cursor).sqrMagnitude;
                if (r > rank || (rank == r && dist < best))
                { best = dist; chosen = blade; rank = r; }
            }
            return chosen;
        }

        private void Show(Vector2 point)
        {
            Focus(this);
            state.Show(point.x, point.y);
            if (!blocker)
            {
                blocker = Global.main;
                blocker.AddUiBlocker();
            }
        }

        private void Dismiss()
        {
            if (state.Open) releaseFrame = Time.frameCount;
            state.Close();
            if (blocker) blocker.RemoveUiBlocker();
            blocker = null;
            press = -1;
        }

        private static bool Pressed(string id)
        {
            return InputSystem.Has(id) && InputSystem.Down(id);
        }

        private void Update()
        {
            if (processedFrame == Time.frameCount || !Global.main) return;
            processedFrame = Time.frameCount;
            if (!Valid(current) && current) { current.Dismiss(); current = null; }
            if (Global.main.GetPausedMenu() || DialogBox.IsAnyDialogboxOpen)
            {
                if (current && current.state.Open) current.Dismiss();
                return;
            }
            if (current && current.state.Open)
            {
                if (Global.main.ActiveUiBlockers > 1 || Pressed(Mod.MenuKey) || Input.GetKeyDown(KeyCode.Escape))
                { current.Dismiss(); return; }
                current.MenuInput();
                return;
            }
            if (Global.ActiveUiBlock || releaseFrame == Time.frameCount) return;
            bool menu = Pressed(Mod.MenuKey);
            if (!menu && !Pressed(Mod.CastKey)) return;
            Vector2 point = Global.main.MousePosition;
            var blade = Pick(point);
            if (!blade) return;
            Focus(blade);
            if (menu) blade.Show(point);
            else blade.Cast(point);
        }

        public void Use(ActivationPropagation activation)
        {
            if (!Valid(this) || !Global.main || Global.main.GetPausedMenu() ||
                Global.ActiveUiBlock || DialogBox.IsAnyDialogboxOpen ||
                releaseFrame == Time.frameCount || (current && current.state.Open)) return;
            Focus(this);
            Cast(Global.main.MousePosition);
        }

        private void Cast(Vector2 point)
        {
            if (lastCastFrame == Time.frameCount) return;
            hudUntil = Time.unscaledTime + 2.1f;
            if (!state.TryCast(Time.time, Global.main.Paused || Time.timeScale <= 0f, point.x, point.y)) return;
            lastCastFrame = Time.frameCount;
            if (blocker) { releaseFrame = Time.frameCount; Dismiss(); }
            Begin(state.Selected, new Vector2(state.X, state.Y));
        }
    }
}
