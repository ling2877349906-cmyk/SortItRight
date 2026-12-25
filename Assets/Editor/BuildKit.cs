using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SortItRight.EditorTools
{
    /// <summary>
    /// Small helper kit shared by the asset builder and the scene builder.
    /// The UI is laid out on a fixed 1920x1080 canvas with top-left coordinates, which keeps the
    /// layout code readable and the result identical on every machine.
    /// </summary>
    public static class BuildKit
    {
        // ----------------------------------------------------------- paths ----
        public const string ArtRoot = "Assets/Art";
        public const string ScenesRoot = "Assets/Scenes";
        public const string PrefabsRoot = "Assets/Prefabs";
        public const string ResourcesRoot = "Assets/Resources";
        public const string VideoRoot = "Assets/Video";
        public const string AudioRoot = "Assets/Audio";
        public const string FontPathBold = "Assets/Fonts/Inter-SemiBold SDF.asset";
        public const string FontPathRegular = "Assets/Fonts/Inter-Regular SDF.asset";
        public const string MixerPath = "Assets/Audio/MainMixer.mixer";
        public const string SpriteLibraryPath = "Assets/Resources/ItemSpriteLibrary.asset";
        public const string RenderTexturePath = "Assets/Video/VideoRenderTexture.renderTexture";

        public const float W = 1920f;
        public const float H = 1080f;

        // ---------------------------------------------------------- colours ---
        public static Color Hex(string hex)
        {
            Color c;
            if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.magenta;
            return c;
        }

        public static readonly Color BG = Hex("#EAF5E8");
        public static readonly Color GREEN = Hex("#2E7D32");
        public static readonly Color GREEN_DARK = Hex("#1B5E20");
        public static readonly Color GREEN_LIGHT = Hex("#A5D6A7");
        public static readonly Color GREEN_PALE = Hex("#C8E6C9");
        public static readonly Color BLUE = Hex("#2196F3");
        public static readonly Color YELLOW = Hex("#FFC107");
        public static readonly Color AMBER = Hex("#FFA000");
        public static readonly Color ORANGE = Hex("#FF9800");
        public static readonly Color RED = Hex("#E53935");
        public static readonly Color WHITE = Hex("#FFFFFF");
        public static readonly Color INK = Hex("#263238");
        public static readonly Color INK_LIGHT = Hex("#546E7A");
        public static readonly Color GREY = Hex("#90A4AE");
        public static readonly Color METAL = Hex("#607D8B");
        public static readonly Color CYAN = Hex("#4DD0E1");
        public static readonly Color BROWN_GREY = Hex("#8D6E63");
        public static readonly Color DIM = new Color(0.15f, 0.20f, 0.22f, 0.62f);

        public static Color CategoryColor(WasteCategory c)
        {
            switch (c)
            {
                case WasteCategory.Paper: return BLUE;
                case WasteCategory.Plastic: return AMBER;
                case WasteCategory.Metal: return METAL;
                case WasteCategory.Glass: return CYAN;
                default: return BROWN_GREY;
            }
        }

        // ---------------------------------------------------------- sprites ---
        public static Sprite Spr(string relative)
        {
            string path = ArtRoot + "/" + relative;
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) Debug.LogWarning("[BuildKit] Missing sprite: " + path);
            return s;
        }

        public static TMP_FontAsset FontBold()
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPathBold);
        }

        public static TMP_FontAsset FontRegular()
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPathRegular);
        }

        // ------------------------------------------------------ serialisation --
        public static void Wire(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            SetProperty(target, field, p => p.objectReferenceValue = value);
        }

        public static void WireArray(UnityEngine.Object target, string field, IList<UnityEngine.Object> values)
        {
            SetProperty(target, field, p =>
            {
                p.arraySize = values.Count;
                for (int i = 0; i < values.Count; i++)
                    p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            });
        }

        public static void WireEnum(UnityEngine.Object target, string field, int value)
        {
            SetProperty(target, field, p => p.enumValueIndex = value);
        }

        public static void WireFloat(UnityEngine.Object target, string field, float value)
        {
            SetProperty(target, field, p => p.floatValue = value);
        }

        public static void WireBool(UnityEngine.Object target, string field, bool value)
        {
            SetProperty(target, field, p => p.boolValue = value);
        }

        private static void SetProperty(UnityEngine.Object target, string field, Action<SerializedProperty> apply)
        {
            if (target == null)
            {
                Debug.LogError("[BuildKit] Wire: target is null for field " + field);
                return;
            }
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
            {
                Debug.LogError("[BuildKit] Field '" + field + "' not found on " + target.GetType().Name);
                return;
            }
            apply(p);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------ canvas ---
        public static Canvas CreateCanvas(string name = "Canvas")
        {
            GameObject go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(W, H);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static Camera CreateCamera(Color background)
        {
            GameObject go = new GameObject("Main Camera", typeof(Camera));
            go.tag = "MainCamera";
            Camera cam = go.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            go.transform.position = new Vector3(0f, 0f, -10f);
            go.AddComponent<AudioListener>();
            return cam;
        }

        public static void CreateEventSystem()
        {
            // EventSystem + StandaloneInputModule gives mouse hover / click handling for the UI.
            GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            go.GetComponent<EventSystem>().sendNavigationEvents = false;
        }

        // -------------------------------------------------------- primitives --
        public static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.localScale = Vector3.one;
            return rt;
        }

        /// <summary>Places a rect using top-left pixel coordinates on the 1920x1080 canvas.</summary>
        public static RectTransform Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>Places a rect centred on (cx, cy).</summary>
        public static RectTransform PlaceCentered(RectTransform rt, float cx, float cy, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(cx, -cy);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image NewImage(Transform parent, string name, Sprite sprite, Color color,
                                  Image.Type type = Image.Type.Simple, bool raycast = false)
        {
            RectTransform rt = NewRect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sprite != null ? type : Image.Type.Simple;
            img.raycastTarget = raycast;
            img.preserveAspect = false;
            return img;
        }

        public static Image NewSprite(Transform parent, string name, Sprite sprite, Color color,
                                   float x, float y, float w, float h, bool preserveAspect = true)
        {
            Image img = NewImage(parent, name, sprite, color);
            img.preserveAspect = preserveAspect;
            img.raycastTarget = false;
            Place(img.rectTransform, x, y, w, h);
            return img;
        }

        public static Image NewCard(Transform parent, string name, float x, float y, float w, float h,
                                 Color? color = null, Sprite sprite = null)
        {
            Sprite use = sprite != null ? sprite : Spr("UI/ui_card_9s.png");
            Image img = NewImage(parent, name, use, color ?? Color.white, Image.Type.Sliced, true);
            Place(img.rectTransform, x, y, w, h);
            return img;
        }

        public static TextMeshProUGUI NewLabel(Transform parent, string name, string text, float size,
                                            Color color, TextAlignmentOptions align = TextAlignmentOptions.Center,
                                            bool bold = false)
        {
            RectTransform rt = NewRect(name, parent);
            TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = bold ? FontBold() : FontRegular();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.enableAutoSizing = false;
            tmp.margin = new Vector4(2f, 2f, 2f, 2f);
            return tmp;
        }

        public static TextMeshProUGUI NewLabelAt(Transform parent, string name, string text, float size, Color color,
                                              float x, float y, float w, float h,
                                              TextAlignmentOptions align = TextAlignmentOptions.Center,
                                              bool bold = false)
        {
            TextMeshProUGUI tmp = NewLabel(parent, name, text, size, color, align, bold);
            Place(tmp.rectTransform, x, y, w, h);
            return tmp;
        }

        // ----------------------------------------------------------- widgets --
        public static Button NewButton(Transform parent, string name, string label, float x, float y, float w, float h,
                                    Sprite background, Color tint, Color textColor, float fontSize,
                                    UnityAction onClick, bool bold = true, Image.Type type = Image.Type.Sliced)
        {
            Image img = NewImage(parent, name, background, tint, type, true);
            Place(img.rectTransform, x, y, w, h);

            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;

            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.93f, 0.97f, 0.93f, 1f);
            colors.pressedColor = new Color(0.82f, 0.90f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.5f);
            colors.colorMultiplier = 1.15f;
            colors.fadeDuration = 0.1f;
            btn.colors = colors;

            TextMeshProUGUI text = NewLabel(img.transform, "Label", label, fontSize, textColor,
                                         TextAlignmentOptions.Center, bold);
            Stretch(text.rectTransform, 10f, 4f, 10f, 4f);

            img.gameObject.AddComponent<ButtonClickSound>();
            if (onClick != null) UnityEventTools.AddPersistentListener(btn.onClick, onClick);
            return btn;
        }

        /// <summary>Icon-only square button (pause button, panel close buttons...).</summary>
        public static Button IconButton(Transform parent, string name, Sprite background, Sprite icon,
                                        float x, float y, float size, Color tint, UnityAction onClick)
        {
            Button btn = NewButton(parent, name, "", x, y, size, size, background, tint, INK, 1f, onClick);
            Image iconImage = NewSprite(btn.transform, "Icon", icon, Color.white,
                                     size * 0.14f, size * 0.14f, size * 0.72f, size * 0.72f);
            iconImage.raycastTarget = false;
            return btn;
        }

        public static Slider NewSlider(Transform parent, string name, float x, float y, float w,
                                    Color fillColor)
        {
            RectTransform root = NewRect(name, parent);
            Place(root, x, y, w, 48f);

            Image background = NewImage(root, "Background", Spr("UI/slider_bg_9s.png"),
                                     new Color(0.82f, 0.86f, 0.82f, 1f), Image.Type.Sliced, true);
            Place(background.rectTransform, 0f, 20f, w, 10f);

            RectTransform fillArea = NewRect("Fill Area", root);
            Place(fillArea, 4f, 20f, w - 8f, 10f);
            fillArea.pivot = new Vector2(0f, 0.5f);

            Image fill = NewImage(fillArea, "Fill", Spr("UI/slider_fill_9s.png"), fillColor, Image.Type.Sliced);
            Stretch(fill.rectTransform);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);

            RectTransform handleArea = NewRect("Handle Slide Area", root);
            Place(handleArea, 0f, 4f, w, 40f);

            Image handle = NewImage(handleArea, "Handle", Spr("UI/slider_handle.png"), Color.white);
            Place(handle.rectTransform, 0f, 0f, 34f, 34f);
            handle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            handle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            handle.rectTransform.anchorMax = new Vector2(0f, 0.5f);

            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.value = 0.7f;
            return slider;
        }

        public static void AddShadow(Graphic graphic, Color color, Vector2 distance)
        {
            Shadow shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = distance;
            shadow.useGraphicAlpha = true;
        }
    }
}
