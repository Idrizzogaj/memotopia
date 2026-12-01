using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Shared look of the refreshed Memotopia screens: Montserrat type, soft rounded cards with a gentle shadow,
// and the hand-drawn game icons under Resources/UiArt (see tools/ui-refresh/make_icons.py).
public static class UiArt
{
    static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
    static Font font;
    static Sprite soft, shadow;

    // The same Montserrat that the original Memotopia screens use; built-in font only if it is missing.
    public static Font Font
    {
        get
        {
            if (font != null) return font;
            font = Resources.Load<Font>("Fonts/Montserrat/Montserrat-SemiBold");
            if (font == null)
            {
#if UNITY_2022_2_OR_NEWER
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
            }
            return font;
        }
    }

    public static Sprite Icon(string name)
    {
        Sprite sprite;
        if (icons.TryGetValue(name, out sprite) && sprite != null) return sprite;
        sprite = Resources.Load<Sprite>("UiArt/" + name);
        icons[name] = sprite;
        return sprite;
    }

    // Big corner radius (about 44 units) for cards and tiles: the soft, cute shape of the original app.
    public static Sprite Soft()
    {
        if (soft != null) return soft;
        const int size = 128; const float radius = 56f;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius), 0f);
                float dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius), 0f);
                float a = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        soft = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        return soft;
    }

    // A blurred rounded edge, used behind a card as its shadow.
    public static Sprite Shadow()
    {
        if (shadow != null) return shadow;
        const int size = 128; const float radius = 40f; const float blur = 22f;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius + blur - x - 0.5f, x + 0.5f - (size - radius - blur), 0f);
                float dy = Mathf.Max(radius + blur - y - 0.5f, y + 0.5f - (size - radius - blur), 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d + blur * 0.5f) / blur));
                tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
            }
        tex.Apply();
        shadow = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(60, 60, 60, 60));
        return shadow;
    }

    // Puts a soft shadow behind a card. The shadow is a sibling placed just below the card in the hierarchy.
    public static void AddShadow(RectTransform card, float alpha = 0.22f, float grow = 10f, float drop = 8f)
    {
        var parent = card.parent;
        var go = new GameObject(card.name + " shadow", typeof(RectTransform), typeof(Image));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.SetSiblingIndex(card.GetSiblingIndex());
        r.anchorMin = card.anchorMin; r.anchorMax = card.anchorMax; r.pivot = card.pivot;
        r.sizeDelta = card.sizeDelta + new Vector2(grow * 2f, grow * 2f);
        r.anchoredPosition = card.anchoredPosition + new Vector2(0f, -drop);
        r.localScale = card.localScale; r.localRotation = card.localRotation;
        var image = go.GetComponent<Image>();
        image.sprite = Shadow(); image.type = Image.Type.Sliced; image.color = new Color(0.1f, 0f, 0.3f, alpha); image.raycastTarget = false;
    }

    public static Image IconImage(Transform parent, string name, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
        var image = go.GetComponent<Image>();
        image.sprite = Icon(name); image.preserveAspect = true; image.raycastTarget = false;
        image.enabled = image.sprite != null;
        return image;
    }
}
