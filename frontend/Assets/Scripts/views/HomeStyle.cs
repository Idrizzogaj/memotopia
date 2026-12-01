using UnityEngine;
using UnityEngine.UI;

// Small touches that bring the Home and Account screens in line with the refreshed look: the same Montserrat type
// everywhere (the small grey lines were still the built-in font) and soft rounded Save / username shapes.
public static class HomeStyle
{
    public static void Apply(MenuNavigation menu)
    {
        if (menu == null) return;
        foreach (var screen in new[] { menu.homeScreen, menu.accountScreen })
        {
            if (screen == null) continue;
            foreach (var text in screen.GetComponentsInChildren<Text>(true))
                if (text.font == null || text.font.name.StartsWith("LegacyRuntime") || text.font.name.StartsWith("Arial")) text.font = UiArt.Font;
        }
        if (menu.accountScreen == null) return;
        Soften(menu.accountScreen.transform.Find("SaveBtn"), new Color32(123, 31, 255, 255));
        Soften(menu.accountScreen.transform.Find("UsernameInput"), new Color32(238, 234, 255, 255));
    }

    static void Soften(Transform t, Color color)
    {
        var image = t == null ? null : t.GetComponent<Image>();
        if (image == null) return;
        image.sprite = UiArt.Soft(); image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 1.4f; image.color = color;
    }
}
