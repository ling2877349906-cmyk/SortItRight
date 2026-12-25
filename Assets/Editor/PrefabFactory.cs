using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SortItRight.EditorTools
{
    /// <summary>
    /// Builds the three prefabs required by the specification:
    /// RecyclingBinButton, ItemDisplay and FeedbackPanel.
    /// </summary>
    public static class PrefabFactory
    {
        public const string BinButtonPath = "Assets/Prefabs/RecyclingBinButton.prefab";
        public const string ItemDisplayPath = "Assets/Prefabs/ItemDisplay.prefab";
        public const string FeedbackPanelPath = "Assets/Prefabs/FeedbackPanel.prefab";

        public static void BuildAll()
        {
            BuildBinButton();
            BuildItemDisplay();
            BuildFeedbackPanel();
            AssetDatabase.SaveAssets();
            Debug.Log("[PrefabFactory] Prefabs created.");
        }

        // ------------------------------------------------------------- bin ----
        private static void BuildBinButton()
        {
            GameObject root = new GameObject("RecyclingBinButton", typeof(RectTransform));

            RectTransform rootRect = (RectTransform)root.transform;
            rootRect.sizeDelta = new Vector2(300f, 170f);

            Image background = root.AddComponent<Image>();
            background.sprite = BuildKit.Spr("UI/ui_card_9s.png");
            background.type = Image.Type.Sliced;
            background.color = Color.white;
            background.raycastTarget = true;

            CanvasGroup group = root.AddComponent<CanvasGroup>();

            Button button = root.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.ColorTint;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.94f, 0.98f, 0.94f);
            colors.pressedColor = new Color(0.84f, 0.92f, 0.84f);
            colors.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.5f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            // coloured accent bar at the bottom of the card
            Image badge = BuildKit.NewImage(root.transform, "Accent", BuildKit.Spr("UI/ui_badge_9s.png"),
                                         BuildKit.BLUE, Image.Type.Sliced);
            BuildKit.Place(badge.rectTransform, 24f, 132f, 252f, 12f);

            Image icon = BuildKit.NewImage(root.transform, "BinIcon", BuildKit.Spr("Bins/bin_paper.png"),
                                        Color.white);
            icon.preserveAspect = true;
            BuildKit.Place(icon.rectTransform, 90f, 8f, 120f, 120f);

            var label = BuildKit.NewLabel(root.transform, "Label", "Paper & Cardboard", 26f, BuildKit.INK,
                                       TMPro.TextAlignmentOptions.Center, true);
            BuildKit.Place(label.rectTransform, 8f, 142f, 284f, 34f);

            root.AddComponent<ButtonClickSound>();
            RecyclingBinButton bin = root.AddComponent<RecyclingBinButton>();

            BuildKit.WireEnum(bin, "category", (int)WasteCategory.Paper);
            BuildKit.Wire(bin, "button", button);
            BuildKit.Wire(bin, "visual", rootRect);
            BuildKit.Wire(bin, "badge", badge);
            BuildKit.Wire(bin, "icon", icon);
            BuildKit.Wire(bin, "label", label);
            BuildKit.Wire(bin, "canvasGroup", group);

            PrefabUtility.SaveAsPrefabAsset(root, BinButtonPath);
            Object.DestroyImmediate(root);
        }

        // -------------------------------------------------- item display ----
        private static void BuildItemDisplay()
        {
            GameObject root = new GameObject("ItemDisplay", typeof(RectTransform));
            RectTransform rootRect = (RectTransform)root.transform;
            rootRect.sizeDelta = new Vector2(800f, 560f);

            Image card = root.AddComponent<Image>();
            card.sprite = BuildKit.Spr("UI/ui_card_9s.png");
            card.type = Image.Type.Sliced;
            card.color = Color.white;
            card.raycastTarget = false;
            BuildKit.AddShadow(card, new Color(0.15f, 0.25f, 0.2f, 0.18f), new Vector2(0f, -8f));

            CanvasGroup group = root.AddComponent<CanvasGroup>();

            Image glow = BuildKit.NewImage(root.transform, "Glow", BuildKit.Spr("UI/ui_glow.png"),
                                        new Color(1f, 1f, 1f, 0.85f));
            BuildKit.Place(glow.rectTransform, 190f, 10f, 420f, 420f);

            Image itemImage = BuildKit.NewImage(root.transform, "ItemImage",
                                             BuildKit.Spr("Items/newspaper.png"), Color.white);
            itemImage.preserveAspect = true;
            BuildKit.Place(itemImage.rectTransform, 250f, 20f, 300f, 300f);

            var name = BuildKit.NewLabel(root.transform, "ItemName", "Newspaper", 44f, BuildKit.INK,
                                      TMPro.TextAlignmentOptions.Center, true);
            BuildKit.Place(name.rectTransform, 0f, 330f, 800f, 56f);

            var prompt = BuildKit.NewLabel(root.transform, "Prompt", "Where should this go?", 28f,
                                        BuildKit.INK_LIGHT);
            BuildKit.Place(prompt.rectTransform, 0f, 388f, 800f, 40f);

            var description = BuildKit.NewLabel(root.transform, "Description",
                                             "A clean and dry newspaper.", 22f, BuildKit.GREY);
            BuildKit.Place(description.rectTransform, 60f, 434f, 680f, 60f);

            PrefabUtility.SaveAsPrefabAsset(root, ItemDisplayPath);
            Object.DestroyImmediate(root);
        }

        // ------------------------------------------------- feedback panel ---
        private static void BuildFeedbackPanel()
        {
            GameObject root = new GameObject("FeedbackPanel", typeof(RectTransform));
            RectTransform rootRect = (RectTransform)root.transform;
            rootRect.sizeDelta = new Vector2(640f, 112f);

            Image card = root.AddComponent<Image>();
            card.sprite = BuildKit.Spr("UI/ui_card_9s.png");
            card.type = Image.Type.Sliced;
            card.color = Color.white;
            card.raycastTarget = false;
            BuildKit.AddShadow(card, new Color(0.15f, 0.25f, 0.2f, 0.22f), new Vector2(0f, -6f));

            CanvasGroup group = root.AddComponent<CanvasGroup>();

            Image badge = BuildKit.NewImage(root.transform, "Badge", BuildKit.Spr("Icons/icon_check.png"),
                                         BuildKit.GREEN);
            badge.preserveAspect = true;
            BuildKit.Place(badge.rectTransform, 16f, 12f, 88f, 88f);

            Image icon = BuildKit.NewImage(badge.transform, "FeedbackIcon",
                                        BuildKit.Spr("Icons/icon_check_white.png"), Color.white);
            icon.preserveAspect = true;
            BuildKit.Stretch(icon.rectTransform, 16f, 16f, 16f, 16f);

            var title = BuildKit.NewLabel(root.transform, "FeedbackTitle", "Correct! +10 Points", 30f,
                                       BuildKit.GREEN, TMPro.TextAlignmentOptions.Left, true);
            BuildKit.Place(title.rectTransform, 118f, 18f, 500f, 34f);

            var detail = BuildKit.NewLabel(root.transform, "FeedbackDetail",
                                        "Clean paper can be recycled into new paper products.", 20f,
                                        BuildKit.INK_LIGHT, TMPro.TextAlignmentOptions.Left);
            BuildKit.Place(detail.rectTransform, 118f, 54f, 500f, 44f);

            PrefabUtility.SaveAsPrefabAsset(root, FeedbackPanelPath);
            Object.DestroyImmediate(root);
        }
    }
}
