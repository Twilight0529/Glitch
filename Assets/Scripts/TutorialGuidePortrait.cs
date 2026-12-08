using UnityEngine;

// El instructor es parte de la interfaz: no es otro actor de la arena.
public static class TutorialGuidePortrait
{
    public const string Name = "NODO";

    public static void Draw(Rect bounds)
    {
        if (Event.current.type != EventType.Repaint) return;

        Color signal = GlitchUiPalette.Information;
        float size = Mathf.Min(bounds.width, bounds.height);
        if (size <= 0f) return;
        float x = Mathf.Round(bounds.center.x - size * 0.5f);
        float y = Mathf.Round(bounds.center.y - size * 0.5f);
        float u = size / 24f;
        Color saved = GUI.color;

        void Pixel(float px, float py, float w, float h, Color color)
        {
            GUI.color = saved * color;
            GUI.DrawTexture(new Rect(x + px * u, y + py * u, w * u, h * u), Texture2D.whiteTexture);
        }

        try
        {
            Pixel(10, 2, 4, 3, signal); // antena
            Pixel(4, 5, 16, 2, signal);
            Pixel(2, 7, 20, 12, signal);
            Pixel(4, 19, 16, 2, signal);
            Pixel(4, 8, 16, 10, GlitchUiPalette.Surface); // visor
            Pixel(6, 16, 12, 1, GlitchUiPalette.WithAlpha(signal, 0.36f));
            float eye = Time.unscaledTime % 4.8f < 0.11f ? 1f : 3f;
            Pixel(7, 13 - eye, 3, eye, Color.white);
            Pixel(14, 13 - eye, 3, eye, Color.white);
            Pixel(8, 22, 8, 1, GlitchUiPalette.WithAlpha(signal, 0.45f));
        }
        finally { GUI.color = saved; }
    }
}
