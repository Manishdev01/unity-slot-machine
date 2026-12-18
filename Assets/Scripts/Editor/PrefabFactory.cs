using SlotGame.Gameplay;
using SlotGame.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.EditorTools
{
    /// <summary>Builds the reusable prefabs in Assets/Prefabs.</summary>
    internal static class PrefabFactory
    {
        public const string Folder = "Assets/Prefabs";

        public static SymbolView CreateSymbol()
        {
            RectTransform root = UiFactory.Rect("Symbol", null);
            root.sizeDelta = new Vector2(96f, 96f);
            var image = root.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            SymbolView view = root.gameObject.AddComponent<SymbolView>();
            EditorUtil.Set(view, "image", image);
            return Save(root.gameObject, "Symbol").GetComponent<SymbolView>();
        }

        public static Reel CreateReel(SymbolView symbolPrefab)
        {
            RectTransform root = UiFactory.Rect("Reel", null);
            root.sizeDelta = new Vector2(108f, 210f);
            root.gameObject.AddComponent<RectMask2D>();
            Reel reel = root.gameObject.AddComponent<Reel>();
            EditorUtil.Set(reel, "symbolPrefab", symbolPrefab);
            EditorUtil.Set(reel, "symbolContainer", root);
            return Save(root.gameObject, "Reel").GetComponent<Reel>();
        }

        public static PaytableRow CreatePaytableRow()
        {
            RectTransform root = UiFactory.Rect("PaytableRow", null);
            root.sizeDelta = new Vector2(360f, 84f);

            var icons = new Image[3];
            for (int i = 0; i < icons.Length; i++)
            {
                icons[i] = UiFactory.Image($"Icon{i + 1}", root, null);
                icons[i].preserveAspect = true;
                UiFactory.Center(icons[i].rectTransform, -150f + i * 54f, 6f, 50f, 50f);
            }

            Text payout = UiFactory.Text("Payout", root, "x0", 36, UiFactory.Gold, TextAnchor.MiddleLeft);
            UiFactory.Center(payout.rectTransform, 75f, 14f, 170f, 46f);
            Text bonus = UiFactory.Text("Bonus", root, string.Empty, 18, UiFactory.Cyan, TextAnchor.MiddleLeft);
            UiFactory.Center(bonus.rectTransform, 75f, -22f, 170f, 26f);

            PaytableRow row = root.gameObject.AddComponent<PaytableRow>();
            EditorUtil.SetArray(row, "icons", icons);
            EditorUtil.Set(row, "payoutText", payout);
            EditorUtil.Set(row, "bonusText", bonus);
            return Save(root.gameObject, "PaytableRow").GetComponent<PaytableRow>();
        }

        public static WinBanner CreateWinBanner(AnimatorController controller)
        {
            Image box = UiFactory.Image("WinBanner", null, EditorUtil.Sprite("Panels/middle_box"));
            RectTransform root = box.rectTransform;
            root.sizeDelta = new Vector2(470f, 198f);
            CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            Animator animator = root.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            Text message = UiFactory.Text("Message", root, "WIN", 52, UiFactory.Gold);
            UiFactory.Center(message.rectTransform, 0f, 0f, 400f, 160f);

            WinBanner banner = root.gameObject.AddComponent<WinBanner>();
            EditorUtil.Set(banner, "animator", animator);
            EditorUtil.Set(banner, "canvasGroup", group);
            EditorUtil.Set(banner, "messageText", message);
            return Save(root.gameObject, "WinBanner").GetComponent<WinBanner>();
        }

        public static PopupView CreatePopup(AnimatorController controller)
        {
            RectTransform root = UiFactory.Rect("Popup", null);
            root.sizeDelta = new Vector2(1920f, 1080f);
            CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();

            Image dim = UiFactory.Image("Dim", root, null, raycastTarget: true);
            dim.color = new Color(0f, 0f, 0.05f, 0.7f);
            UiFactory.Stretch(dim.rectTransform);

            Image panel = UiFactory.Image("Panel", root, EditorUtil.Sprite("Panels/popup_panel"));
            UiFactory.Center(panel.rectTransform, 0f, 0f, 900f, 454f);
            Animator animator = panel.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            Text message = UiFactory.Text("Message", panel.rectTransform, "Message", 44, Color.white);
            UiFactory.Center(message.rectTransform, 0f, 55f, 760f, 220f);

            RectTransform buttons = UiFactory.Rect("Buttons", panel.rectTransform);
            UiFactory.Center(buttons, 0f, -125f, 700f, 100f);
            var layout = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 70f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            Button yes = UiFactory.SpriteButton("Yes", buttons, "btn_yes", hasDisabledSprite: false);
            yes.GetComponent<RectTransform>().sizeDelta = new Vector2(234f, 97f);
            Button no = UiFactory.SpriteButton("No", buttons, "btn_no", hasDisabledSprite: false);
            no.GetComponent<RectTransform>().sizeDelta = new Vector2(234f, 97f);

            PopupView popup = root.gameObject.AddComponent<PopupView>();
            EditorUtil.Set(popup, "canvasGroup", group);
            EditorUtil.Set(popup, "panelAnimator", animator);
            EditorUtil.Set(popup, "messageText", message);
            EditorUtil.Set(popup, "yesButton", yes);
            EditorUtil.Set(popup, "noButton", no);
            return Save(root.gameObject, "Popup").GetComponent<PopupView>();
        }

        private static GameObject Save(GameObject temp, string name)
        {
            string path = $"{Folder}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }
    }
}
