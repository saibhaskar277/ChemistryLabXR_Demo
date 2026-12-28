using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChemistryLab.Presentation
{
    // Design coordinates are in a 960 x 720 frame, scaled to the existing world canvas.
    internal static class LabSurface
    {
        internal static readonly Color Ink = Hex("#091526"), Tile = Hex("#203D58"),
            Mint = Hex("#65E5C5"), Soft = Hex("#BBCFDF"), White = Hex("#F5FAFF");

        // Reuse a single nine-sliced skin and one tinted illustration per element color.
        private static Sprite skin;
        private static readonly Dictionary<Color, Sprite> models = new();

        private static Sprite Skin()
        {
            if (skin != null) return skin;
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float dx = Mathf.Max(0, Mathf.Abs(x - 31.5f) - 8);
                float dy = Mathf.Max(0, Mathf.Abs(y - 31.5f) - 8);
                float distance = 24 - Mathf.Sqrt(dx * dx + dy * dy);
                float light = Mathf.Lerp(.64f, 1f, y / 63f);
                var pixel = new Color(light, light, light, Mathf.Clamp01(distance + .5f));
                tex.SetPixel(x, y, pixel);
            }
            tex.Apply(false, true);
            skin = Sprite.Create(tex, new Rect(0, 0, 64, 64), Vector2.one * .5f, 100, 0,
                SpriteMeshType.FullRect, new Vector4(25, 25, 25, 25));
            return skin;
        }

        internal static Sprite Orbit(Color tint)
        {
            if (models.TryGetValue(tint, out var sprite) && sprite != null) return sprite;
            const int side = 192;
            var tex = new Texture2D(side, side, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[side * side];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = (i % side - 95.5f) / 96, y = (i / side - 95.5f) / 96;
                float r = Mathf.Sqrt(x*x + y*y);
                Color c = tint;
                c.a = .45f * Mathf.Clamp01(1 - r);
                for (int j = -1; j <= 1; j++)
                {
                    float a = j * Mathf.PI / 3 + .35f;
                    float u = x * Mathf.Cos(a) + y * Mathf.Sin(a);
                    float v = y * Mathf.Cos(a) - x * Mathf.Sin(a);
                    float ring = Mathf.Abs(Mathf.Sqrt(u*u + 7*v*v) - .91f);
                    c.a = Mathf.Max(c.a, .8f * Mathf.Clamp01((.035f - ring) * 52));
                    if ((u-.91f)*(u-.91f) + v*v < .004f) c = Color.Lerp(tint, Color.white, .55f);
                }
                if (r < .345f)
                {
                    float z = Mathf.Sqrt(.12f - r*r);
                    float lit = Mathf.Clamp01((-x + y + z) * 1.7f);
                    c = Color.Lerp(tint * .32f, tint, lit);
                    c = Color.Lerp(c, Color.white, .85f * Mathf.Pow(lit, 12));
                    c.a = 1;
                }
                pixels[i] = c;
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return models[tint] = Sprite.Create(tex, new Rect(0, 0, side, side), Vector2.one * .5f);
        }

        internal static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value, out var color);
            return color;
        }

        internal static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, -y);
            return rect;
        }

        internal static Image Block(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var image = Node(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            if (w >= 64 && h >= 64)
            {
                image.sprite = Skin();
                image.type = Image.Type.Sliced;
            }
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal static TMP_Text Label(Transform parent, string value, float x, float y, float w, float h,
            float size, Color color, bool bold = false, bool center = false)
        {
            var label = Node(parent, "Label", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.raycastTarget = false;
            label.richText = false;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Min(24, size);
            label.fontSizeMax = size;
            label.fontSize = size;
            label.color = color;
            label.alignment = center ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.text = value;
            return label;
        }

        internal static RectTransform Panel(Transform host, string name)
        {
            var canvas = host.GetComponentInParent<Canvas>();
            var parent = (RectTransform)canvas.transform;
            var panel = Block(parent, name, 0, 0, 960, 720, Ink).rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one * .5f;
            panel.anchoredPosition = Vector2.zero;
            panel.localScale = Vector3.one * Mathf.Min(parent.rect.width / 960f, parent.rect.height / 720f) * .94f;
            Block(panel, "Divider", 40, 114, 880, 2, Tile);
            return panel;
        }

        internal static Button ActionTile(Transform parent, float x, float y, float w, float h, Action pressed)
        {
            var image = Block(parent, "Action", x, y, w, h, Color.white);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Tile;
            colors.highlightedColor = Hex("#285771");
            colors.selectedColor = Tile;
            colors.pressedColor = Hex("#107363");
            colors.disabledColor = Hex("#122537");
            colors.fadeDuration = .09f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => pressed());
            return button;
        }
    }

    internal sealed class LabPages<T>
    {
        readonly List<T> items;
        readonly int rows;
        readonly Action<T, RectTransform> draw;
        readonly RectTransform grid;
        readonly TMP_Text count;
        readonly Button previous, next;
        int page;
        int Capacity => rows * 2;
        int Pages => Mathf.Max(1, (items.Count + Capacity - 1) / Capacity);

        internal LabPages(RectTransform panel, List<T> items, int rows, Action<T, RectTransform> draw)
        {
            this.items = items;
            this.rows = rows;
            this.draw = draw;
            grid = LabSurface.Node(panel, "Grid", 40, 132, 880, 446);
            previous = LabSurface.ActionTile(panel, 40, 602, 192, 86, () => Show(page - 1));
            next = LabSurface.ActionTile(panel, 728, 602, 192, 86, () => Show(page + 1));
            LabSurface.Label(previous.transform, "<", 0, 0, 192, 86, 50, LabSurface.White, true, true);
            LabSurface.Label(next.transform, ">", 0, 0, 192, 86, 50, LabSurface.White, true, true);
            count = LabSurface.Label(panel, "", 240, 602, 480, 86, 34, LabSurface.Soft, false, true);
            Show(0);
        }

        internal void Show(int target)
        {
            page = Mathf.Clamp(target, 0, Pages - 1);
            foreach (Transform child in grid)
            {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
            for (int i = 0; i < Capacity && page * Capacity + i < items.Count; i++)
            {
                float height = 462f / rows;
                var cell = LabSurface.Node(grid, "Cell", i % 2 * 448, i / 2 * height, 432, height - 16);
                draw(items[page * Capacity + i], cell);
            }
            previous.gameObject.SetActive(Pages > 1);
            next.gameObject.SetActive(Pages > 1);
            previous.interactable = page > 0;
            next.interactable = page + 1 < Pages;
            count.text = items.Count == 0 ? "No entries" : Pages > 1 ? $"{page + 1} / {Pages}" : typeof(T) == typeof(AtomViewItemData) ? "Select an element to spawn an atom" : "";
        }
    }
}
