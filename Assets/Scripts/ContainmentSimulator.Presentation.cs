using UnityEngine;

public sealed partial class ContainmentSimulator
{
    private float terminalStationOpenedAt, terminalCompletedAt;
    private float terminalMotion, terminalFlash;

    private void CacheTerminalEffects()
    {
        terminalMotion = Mathf.InverseLerp(UserSettings.MinMenuMotion, UserSettings.MaxMenuMotion, UserSettings.GetMenuMotion());
        terminalFlash = VisualAccessibility.ScaleIntensity(1f, UserSettings.GetFlashIntensity());
    }

    private void DrawTerminalShell(float width, float height, float scale, Color accent)
    {
        if (Event.current.type != EventType.Repaint) return;

        Color backdrop = roomCamera.backgroundColor;
        Fill(new Rect(0,0,width,122),backdrop);
        Fill(new Rect(0,height-133,width,133),backdrop);
        Fill(new Rect(0,121,width,1),GlitchUiPalette.WithAlpha(accent,.12f));
        Fill(new Rect(0,height-133,width,1),GlitchUiPalette.WithAlpha(accent,.12f));

        // El visor abraza la pared de la cámara por fuera, sin tintar el campo ni las señales.
        Vector3 topLeft = roomCamera.WorldToScreenPoint(new Vector3(-11.22f,4.72f,0f));
        Vector3 bottomRight = roomCamera.WorldToScreenPoint(new Vector3(11.22f,-4.72f,0f));
        float x0 = Mathf.Max(4f,topLeft.x/scale-5f);
        float x1 = Mathf.Min(width-4f,bottomRight.x/scale+5f);
        float y0 = Mathf.Max(123f,(Screen.height-topLeft.y)/scale-4f);
        float y1 = Mathf.Min(height-135f,(Screen.height-bottomRight.y)/scale+4f);
        Rect visor = Rect.MinMaxRect(x0,y0,x1,y1);
        if (visor.width <= 0f || visor.height <= 0f) return;
        GlitchUiSkin.Frame(visor,GlitchUiPalette.WithAlpha(accent,.22f));
        DrawTerminalCorners(visor,GlitchUiPalette.WithAlpha(accent,.62f),18f,1f);

        for (int i=1;i<8;i++)
        {
            float y = Mathf.Lerp(y0,y1,i/8f);
            Color ink = GlitchUiPalette.WithAlpha(accent,i==4?.46f:.20f);
            Fill(new Rect(x0-6f,y,4f,1f),ink);
            Fill(new Rect(x1+2f,y,4f,1f),ink);
        }
    }

    private void DrawTerminalHeader(float left, Color accent)
    {
        var panel = new Rect(left,14,960,94);
        TerminalPanel(panel,accent);
        Label(new Rect(left+20,19,490,23),"SIMULADOR DE CONTENCIÓN",smallStyle,GlitchUiPalette.Information);

        Rect badge = new Rect(left+20,45,54,35);
        Fill(badge,GlitchUiPalette.WithAlpha(accent,.12f));
        DrawTerminalCorners(badge,GlitchUiPalette.WithAlpha(accent,.60f),7f,1f);
        Label(badge,$"{(int)station+1:00}",terminalIndexStyle,accent);
        Label(new Rect(left+87,40,430,44),Titles[(int)station],titleStyle,GlitchUiSkin.Text);

        float entry = Envelope(terminalStationOpenedAt,.72f);
        float success = complete ? Envelope(terminalCompletedAt,1.15f) : 0f;
        for (int i=0;i<StationCount;i++)
        {
            bool current = i == (int)station;
            bool done = i < (int)station || current && complete;
            Color color = done ? GlitchUiPalette.Success : current ? accent : GlitchUiSkin.Border;
            Rect segment = new Rect(left+20+i*49f,91,42f,5f);
            Fill(segment,GlitchUiPalette.WithAlpha(color,done||current?.88f:.70f));
            if (current)
            {
                Fill(new Rect(segment.x-2f,segment.y-3f,segment.width+4f,1f),GlitchUiPalette.WithAlpha(color,.35f));
                Fill(segment,GlitchUiPalette.WithAlpha(Color.white,Mathf.Max(entry,success)*terminalFlash*.28f));
            }
        }

        if (entry <= 0f || terminalMotion <= 0f) return;
        // El barrido de arranque va por el borde de la tarjeta: nunca pasa encima del título.
        Rect track = new Rect(panel.x+56f,panel.yMax-2f,panel.width-112f,1f);
        float x = Mathf.Lerp(track.x,track.xMax-52f,1f-entry);
        Fill(new Rect(x,track.y,52f,1f),GlitchUiPalette.WithAlpha(accent,entry*terminalMotion*.52f));
    }

    private void DrawTerminalComms(Rect rect, Color accent)
    {
        TerminalPanel(rect,accent);
        Rect screen = new Rect(rect.x+15f,rect.y+10f,62f,67f);
        Fill(screen,GlitchUiSkin.Control);
        DrawTerminalCorners(screen,GlitchUiPalette.WithAlpha(GlitchUiPalette.Information,.44f),9f,1f);
        Fill(new Rect(rect.x+81f,rect.y+13f,1f,rect.height-26f),GlitchUiPalette.WithAlpha(accent,.24f));

        for (int i=0;i<7;i++)
        {
            float h = 2f + (i%3)*1.4f + terminalMotion*3.8f*(.5f+.5f*Mathf.Sin(Time.unscaledTime*4f+i*.92f));
            Fill(new Rect(screen.center.x-17f+i*5f,screen.yMax-h-2f,2f,h),GlitchUiPalette.WithAlpha(accent,.60f));
        }

        float success = complete ? Envelope(terminalCompletedAt,1.15f) : 0f;
        if (success <= 0f || terminalFlash <= 0f) return;
        Fill(new Rect(rect.x+2f,rect.y+1f,rect.width-4f,3f),GlitchUiPalette.WithAlpha(accent,success*terminalFlash*.44f));
        Fill(new Rect(rect.x+2f,rect.yMax-3f,rect.width-4f,2f),GlitchUiPalette.WithAlpha(accent,success*terminalFlash*.27f));
    }

    private void DrawTerminalMeter(Rect panel, string name, float fraction, Color accent, Sprite icon)
    {
        Fill(panel,GlitchUiSkin.Control);
        GlitchUiSkin.Frame(panel,GlitchUiPalette.WithAlpha(accent,.26f));
        float textLeft = panel.x+13f;
        if (icon != null)
        {
            GUI.DrawTexture(new Rect(textLeft,panel.y+6f,20f,20f),icon.texture,ScaleMode.ScaleToFit);
            textLeft += 25f;
        }
        Label(new Rect(textLeft,panel.y+4f,panel.xMax-textLeft-10f,25f),name,smallStyle,accent);
        Rect track = new Rect(panel.x+12f,panel.yMax-17f,panel.width-24f,7f);
        float filled = track.width*Mathf.Clamp01(fraction);
        Fill(track,GlitchUiPalette.WithAlpha(accent,.16f));
        if (filled > 0f) Fill(new Rect(track.x,track.y,filled,track.height),GlitchUiPalette.WithAlpha(accent,.84f));
        if (filled > 12f && terminalMotion > 0f)
        {
            float sweep = Mathf.Repeat(Time.unscaledTime*(.22f+.18f*terminalMotion),1f);
            float glint = Mathf.Sin(sweep*Mathf.PI)*terminalMotion*terminalFlash*.30f;
            Fill(new Rect(track.x+sweep*(filled-10f),track.y,10f,1f),GlitchUiPalette.WithAlpha(Color.white,glint));
        }
        for (int i=1;i<8;i++)
            Fill(new Rect(track.x+track.width*i/8f,track.y,1f,track.height),GlitchUiPalette.Surface);
    }

    private static void TerminalPanel(Rect rect, Color accent)
    {
        GlitchUiSkin.Panel(rect,Panel,accent);
        Fill(new Rect(rect.x+1f,rect.y+12f,2f,rect.height-24f),GlitchUiPalette.WithAlpha(accent,.68f));
        DrawTerminalCorners(rect,GlitchUiPalette.WithAlpha(accent,.68f),12f,1f);
    }

    private static void DrawTerminalCorners(Rect r, Color color, float span, float thickness)
    {
        if (Event.current.type != EventType.Repaint) return;
        float x1 = r.xMax-thickness, y1 = r.yMax-thickness;
        Fill(new Rect(r.x,r.y,span,thickness),color);
        Fill(new Rect(r.xMax-span,r.y,span,thickness),color);
        Fill(new Rect(r.x,y1,span,thickness),color);
        Fill(new Rect(r.xMax-span,y1,span,thickness),color);
        Fill(new Rect(r.x,r.y,thickness,span),color);
        Fill(new Rect(x1,r.y,thickness,span),color);
        Fill(new Rect(r.x,r.yMax-span,thickness,span),color);
        Fill(new Rect(x1,r.yMax-span,thickness,span),color);
    }

    private static float Envelope(float start, float seconds)
        => 1f-Mathf.SmoothStep(0f,1f,Mathf.Clamp01((Time.unscaledTime-start)/seconds));
}
