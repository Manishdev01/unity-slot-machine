using SlotGame.Audio;
using SlotGame.Core;
using SlotGame.Gameplay;
using SlotGame.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlotGame.EditorTools
{
    /// <summary>Assembles the game scene from the generated prefabs and wires every reference.</summary>
    internal static class SceneFactory
    {
        public sealed class Prefabs
        {
            public Reel Reel;
            public PaytableRow PaytableRow;
            public WinBanner WinBanner;
            public PopupView Popup;
            public AnimatorController LeverController;
        }

        // Pixel rectangles of the three reel windows and the lever in the 816x624 machine artwork.
        private static readonly RectInt[] ReelWindows =
        {
            new RectInt(229, 246, 108, 210),
            new RectInt(359, 246, 108, 210),
            new RectInt(489, 246, 108, 210)
        };
        private static readonly RectInt LeverBounds = new RectInt(673, 296, 92, 270);

        private const float MachineScale = 1.42f;

        public static void Build(string scenePath, SlotConfig config, Prefabs prefabs)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera();
            CreateEventSystem();
            RectTransform canvas = CreateCanvas();

            UiFactory.Stretch(UiFactory.Image("Background", canvas, EditorUtil.Sprite("Backgrounds/bg_gradient")).rectTransform);

            // ---------------- machine (art layers + reels + lever)
            RectTransform machine = UiFactory.Rect("SlotMachine", canvas);
            UiFactory.Place(machine, new Vector2(0.5f, 0f), new Vector2(-670f, 0f), new Vector2(816f, 624f), new Vector2(0f, 0f));
            machine.localScale = new Vector3(MachineScale, MachineScale, 1f);

            UiFactory.Stretch(UiFactory.Image("ReelWindows", machine, EditorUtil.Sprite("Machine/reel_windows")).rectTransform);

            RectTransform reelRoot = UiFactory.Stretch(UiFactory.Rect("Reels", machine));
            int reelCount = Mathf.Min(config.ReelCount, ReelWindows.Length);
            var reels = new Reel[reelCount];
            for (int i = 0; i < reelCount; i++)
            {
                Reel reel = Instantiate(prefabs.Reel, reelRoot);
                reel.name = $"Reel_{i + 1}";
                RectInt w = ReelWindows[i];
                UiFactory.PlaceInArt((RectTransform)reel.transform, w.x, w.y, w.xMax - 1, w.yMax - 1);
                reels[i] = reel;
            }

            UiFactory.Stretch(UiFactory.Image("Frame", machine, EditorUtil.Sprite("Machine/machine_frame")).rectTransform);

            // Payline markers either side of the reels.
            Image payLeft = UiFactory.Image("PaylineLeft", machine, EditorUtil.Sprite("Buttons/btn_arrow_right_normal"));
            UiFactory.PlaceInArt(payLeft.rectTransform, 198, 336, 225, 365);
            Image payRight = UiFactory.Image("PaylineRight", machine, EditorUtil.Sprite("Buttons/btn_arrow_left_normal"));
            UiFactory.PlaceInArt(payRight.rectTransform, 600, 336, 627, 365);

            LeverView lever = CreateLever(machine, prefabs.LeverController);

            Text jackpotText = UiFactory.Text("JackpotValue", machine, "0", 40, UiFactory.Gold);
            UiFactory.PlaceInArt(jackpotText.rectTransform, 215, 556, 610, 612);
            Text jackpotLabel = UiFactory.Text("JackpotLabel", machine, "PROGRESSIVE JACKPOT", 16, UiFactory.Pale);
            UiFactory.PlaceInArt(jackpotLabel.rectTransform, 215, 538, 610, 558);

            WinBanner banner = Instantiate(prefabs.WinBanner, machine);
            UiFactory.PlaceInArt((RectTransform)banner.transform, 178, 0, 647, 197);
            ((RectTransform)banner.transform).sizeDelta = new Vector2(470f, 198f);

            // ---------------- right panel: credits, bet, win, spin
            Text creditsText = InfoBox(canvas, "CreditsBox", "CREDITS", 700f, 330f, 470f, 198f, 64);
            Button betDown = UiFactory.SpriteButton("BetDown", canvas, "btn_arrow_left");
            UiFactory.Center((RectTransform)betDown.transform, 515f, 150f, 96f, 96f);
            Text betText = InfoBox(canvas, "BetBox", "BET", 700f, 150f, 262f, 110f, 44);
            Button betUp = UiFactory.SpriteButton("BetUp", canvas, "btn_arrow_right");
            UiFactory.Center((RectTransform)betUp.transform, 885f, 150f, 96f, 96f);
            Text winText = InfoBox(canvas, "WinBox", "WIN", 700f, -40f, 470f, 198f, 64);

            Text freeSpinsText = UiFactory.Text("FreeSpins", canvas, "FREE SPINS: 0", 36, UiFactory.Cyan);
            UiFactory.Center(freeSpinsText.rectTransform, 700f, -165f, 470f, 50f);

            Image spinBox = UiFactory.Image("SpinButton", canvas, EditorUtil.Sprite("Panels/middle_box"));
            UiFactory.Center(spinBox.rectTransform, 700f, -320f, 470f, 198f);
            Button spinButton = UiFactory.TintButton(spinBox);
            Text spinLabel = UiFactory.Text("Label", spinBox.rectTransform, "SPIN", 80, UiFactory.Gold);
            UiFactory.Center(spinLabel.rectTransform, 0f, 12f, 380f, 100f);
            Text spinHint = UiFactory.Text("Hint", spinBox.rectTransform, "or press SPACE", 22, UiFactory.Pale);
            UiFactory.Center(spinHint.rectTransform, 0f, -52f, 380f, 30f);

            // ---------------- left panel: paytable
            PaytableView paytable = CreatePaytable(canvas, prefabs.PaytableRow, config);

            // ---------------- top: status + exit
            Text statusText = UiFactory.Text("Status", canvas, "Pull the lever or press SPIN", 40, Color.white);
            UiFactory.Center(statusText.rectTransform, -150f, 470f, 1100f, 70f);

            Button exit = UiFactory.SpriteButton("ExitButton", canvas, "btn_close");
            UiFactory.Place((RectTransform)exit.transform, new Vector2(1f, 1f), new Vector2(-70f, -70f), new Vector2(100f, 100f));

            // ---------------- popup (always last so it draws on top)
            PopupView popup = Instantiate(prefabs.Popup, canvas);
            UiFactory.Stretch((RectTransform)popup.transform);
            popup.transform.SetAsLastSibling();

            // ---------------- systems
            HudView hud = canvas.gameObject.AddComponent<HudView>();
            EditorUtil.Set(hud, "creditsText", creditsText);
            EditorUtil.Set(hud, "betText", betText);
            EditorUtil.Set(hud, "winText", winText);
            EditorUtil.Set(hud, "jackpotText", jackpotText);
            EditorUtil.Set(hud, "freeSpinsText", freeSpinsText);
            EditorUtil.Set(hud, "statusText", statusText);

            AudioManager audio = CreateAudio();

            var controllerGo = new GameObject("GameController");
            SlotMachineController controller = controllerGo.AddComponent<SlotMachineController>();
            EditorUtil.Set(controller, "config", config);
            EditorUtil.SetArray(controller, "reels", reels);
            EditorUtil.Set(controller, "lever", lever);
            EditorUtil.Set(controller, "audioManager", audio);
            EditorUtil.Set(controller, "hud", hud);
            EditorUtil.Set(controller, "winBanner", banner);
            EditorUtil.Set(controller, "popup", popup);
            EditorUtil.Set(controller, "paytable", paytable);
            EditorUtil.Set(controller, "spinButton", spinButton);
            EditorUtil.Set(controller, "betUpButton", betUp);
            EditorUtil.Set(controller, "betDownButton", betDown);
            EditorUtil.Set(controller, "exitButton", exit);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        /// <summary>Instantiates a prefab (keeping the prefab link) and returns the requested component.</summary>
        private static T Instantiate<T>(T prefabComponent, Transform parent) where T : Component
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabComponent.gameObject, parent);
            return go.GetComponent<T>();
        }

        private static void CreateCamera()
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var cam = go.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.04f, 0.15f);
            cam.orthographic = true;
            go.transform.position = new Vector3(0f, 0f, -10f);
        }

        private static void CreateEventSystem()
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private static RectTransform CreateCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = 5 };
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return (RectTransform)go.transform;
        }

        private static LeverView CreateLever(RectTransform machine, AnimatorController controller)
        {
            Image leverImage = UiFactory.Image("Lever", machine, EditorUtil.Sprite("Machine/lever_up"));
            UiFactory.Stretch(leverImage.rectTransform);
            Animator animator = leverImage.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            // Transparent button over just the lever so the rest of the machine art doesn't catch clicks.
            Image hit = UiFactory.Image("LeverHitArea", machine, null, raycastTarget: true);
            hit.color = new Color(1f, 1f, 1f, 0f);
            UiFactory.PlaceInArt(hit.rectTransform, LeverBounds.x, LeverBounds.y, LeverBounds.xMax - 1, LeverBounds.yMax - 1);
            var button = hit.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            UiFactory.DisableNavigation(button);

            LeverView lever = leverImage.gameObject.AddComponent<LeverView>();
            EditorUtil.Set(lever, "animator", animator);
            EditorUtil.Set(lever, "hitArea", button);
            return lever;
        }

        /// <summary>Middle-box panel with a small caption and a big value. Returns the value text.</summary>
        private static Text InfoBox(Transform parent, string name, string caption, float x, float y, float w, float h, int valueSize)
        {
            Image box = UiFactory.Image(name, parent, EditorUtil.Sprite("Panels/middle_box"));
            UiFactory.Center(box.rectTransform, x, y, w, h);
            float captionSize = Mathf.Max(18f, h * 0.14f);
            Text label = UiFactory.Text("Caption", box.rectTransform, caption, Mathf.RoundToInt(captionSize), UiFactory.Pale);
            UiFactory.Center(label.rectTransform, 0f, h * 0.24f, w * 0.8f, captionSize + 8f);
            Text value = UiFactory.Text("Value", box.rectTransform, "0", valueSize, UiFactory.Gold);
            UiFactory.Center(value.rectTransform, 0f, -h * 0.1f, w * 0.82f, valueSize + 10f);
            return value;
        }

        private static PaytableView CreatePaytable(Transform parent, PaytableRow rowPrefab, SlotConfig config)
        {
            Image panel = UiFactory.Image("Paytable", parent, EditorUtil.Sprite("Panels/popup_panel"));
            panel.type = Image.Type.Sliced;
            panel.pixelsPerUnitMultiplier = 3f;
            UiFactory.Center(panel.rectTransform, -725f, 20f, 420f, 580f);

            Text header = UiFactory.Text("Header", panel.rectTransform, "PAYTABLE", 42, UiFactory.Gold);
            UiFactory.Center(header.rectTransform, 0f, 238f, 360f, 56f);

            RectTransform rows = UiFactory.Rect("Rows", panel.rectTransform);
            UiFactory.Center(rows, 0f, -5f, 370f, 380f);
            var layout = rows.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 8f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            Text footer = UiFactory.Text("Footer", panel.rectTransform,
                $"{config.ReelCount} matching symbols on the payline win.\nJackpot grows with every bet.", 19, UiFactory.Pale);
            UiFactory.Center(footer.rectTransform, 0f, -238f, 370f, 56f);

            PaytableView view = panel.gameObject.AddComponent<PaytableView>();
            EditorUtil.Set(view, "rowPrefab", rowPrefab);
            EditorUtil.Set(view, "rowContainer", rows);
            return view;
        }

        private static AudioManager CreateAudio()
        {
            var go = new GameObject("Audio");
            AudioSource sfx = go.AddComponent<AudioSource>();
            AudioSource loop = go.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            loop.playOnAwake = false;
            loop.loop = true;

            AudioManager audio = go.AddComponent<AudioManager>();
            EditorUtil.Set(audio, "sfxSource", sfx);
            EditorUtil.Set(audio, "loopSource", loop);
            SetClip(audio, "click", "ui_click");
            SetClip(audio, "leverPull", "lever_pull");
            SetClip(audio, "reelSpinLoop", "reel_spin_loop");
            SetClip(audio, "reelStop", "reel_stop");
            SetClip(audio, "anticipation", "anticipation");
            SetClip(audio, "win", "win");
            SetClip(audio, "jackpot", "jackpot");
            SetClip(audio, "coin", "coin");
            SetClip(audio, "error", "error");
            return audio;
        }

        private static void SetClip(AudioManager audio, string field, string file)
        {
            EditorUtil.Set(audio, field, EditorUtil.LoadRequired<AudioClip>($"Assets/Sounds/{file}.wav"));
        }
    }
}
