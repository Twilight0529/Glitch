using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed partial class ContainmentSimulator
{
    private static readonly string[] Titles = { "Movimiento", "Dash", "Parry", "Escudo", "Velocidad", "Compacto", "Phase Dash", "Firewall Burst", "Breach" };
    private static readonly Color Panel = new Color(.022f,.041f,.065f,.98f);
    [SerializeField] private Font displayFont;
    [SerializeField] private Font readingFont;
    private GUIStyle titleStyle, smallStyle, bodyStyle, buttonStyle, guideNameStyle;
    private static float UiScale => Mathf.Min(Screen.width / 1000f, Screen.height / 590f, 1.45f);

    private void LayoutCamera()
    {
        float scale = UiScale;
        float bottom = 133f * scale / Screen.height;
        float top = 122f * scale / Screen.height;
        roomCamera.rect = new Rect(0,bottom,1,1-bottom-top);
        float aspect = Screen.width / Mathf.Max(1f, Screen.height * roomCamera.rect.height);
        roomCamera.orthographicSize = Mathf.Max(5f, 11.65f / aspect);
    }

    private void HandleSimulatorInput()
    {
        if (leaving || finished || SceneTransitionController.IsFading) return;
        bool escape = false, confirm = false;
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            escape = keyboard.escapeKey.wasPressedThisFrame;
            confirm = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        escape |= Input.GetKeyDown(KeyCode.Escape);
        confirm |= Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
        if (escape) SetMenuOpen(!menuOpen);
        else if (confirm && !menuOpen && complete) Advance();
    }

    private void SetMenuOpen(bool value)
    {
        menuOpen = value;
        Time.timeScale = value ? 0f : 1f;
        PlayerController.SuppressGameplayInputForCurrentFrame();
        GlitchAudioManager.PlayMenuToggle();
    }

    private void Leave(string scene)
    {
        if (leaving || SceneTransitionController.IsFading) return;
        leaving = true;
        PlayerController.SetTutorialInputLocked(true);
        Time.timeScale = 1f;
        GlitchAudioManager.PlayMenuConfirm();
        SceneTransitionController.LoadScene(scene);
    }

    private void EnsureStyles()
    {
        if (titleStyle != null) return;
        Font readable = readingFont != null ? readingFont : GUI.skin.label.font;
        titleStyle = new GUIStyle(GUI.skin.label) { font = displayFont != null ? displayFont : readable, fontSize = 29 };
        smallStyle = new GUIStyle(GUI.skin.label) { font = readable, fontSize = 16, alignment = TextAnchor.MiddleLeft };
        bodyStyle = new GUIStyle(smallStyle) { fontSize = 20, wordWrap = true, alignment = TextAnchor.UpperLeft };
        buttonStyle = new GUIStyle(smallStyle) { fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        guideNameStyle = new GUIStyle(smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 13, fontStyle = FontStyle.Bold };
    }

    private void OnGUI()
    {
        if (roomCamera == null || leaving) return;
        EnsureStyles();
        float s = UiScale;
        if (Event.current.type == EventType.Repaint && !menuOpen && !finished) DrawWorldLabels(s);
        var old = GUI.matrix;
        try
        {
            GUI.matrix = Matrix4x4.Scale(new Vector3(s,s,1)) * old;
            float width = Screen.width / s, height = Screen.height / s, left = (width-960f)*.5f;
            Fill(new Rect(0,0,width,122),roomCamera.backgroundColor);
            Fill(new Rect(0,height-133,width,133),roomCamera.backgroundColor);
            var accent = Accent();
            Surface(new Rect(left,14,960,94),accent);
            Label(new Rect(left+20,21,580,23),"SIMULADOR DE CONTENCIÓN",smallStyle,GlitchUiPalette.Information);
            Label(new Rect(left+20,45,530,42),$"{(int)station+1:00}  {Titles[(int)station]}",titleStyle,Color.white);
            for (int i=0;i<StationCount;i++)
            {
                bool done = i < (int)station || i == (int)station && complete;
                Color fill = done ? GlitchUiPalette.Success : i == (int)station ? accent : new Color(.16f,.23f,.31f);
                Fill(new Rect(left+22+i*45,92,38,3), fill);
            }
            DrawMechanicMeter(left+565,43);
            if (!menuOpen && !finished && Action(new Rect(left+825,31,115,44),"Menú · Esc",GlitchUiPalette.Neutral))
                SetMenuOpen(true);

            Surface(new Rect(left,height-118,960,102),complete?GlitchUiPalette.Success:accent);
            TutorialGuidePortrait.Draw(new Rect(left+19,height-103,54,54));
            Label(new Rect(left+12,height-50,68,23),TutorialGuidePortrait.Name,guideNameStyle,GlitchUiPalette.Information);
            Label(new Rect(left+91,height-112,complete?609:838,28),complete?"EJERCICIO COMPLETADO":ControlLabel(),smallStyle,
                complete?GlitchUiPalette.Success:accent);
            Label(new Rect(left+91,height-82,complete?609:838,57),string.IsNullOrEmpty(feedback)?Instruction():feedback,bodyStyle,GlitchUiPalette.Neutral);
            if (complete && !menuOpen && !finished && Action(new Rect(left+728,height-89,212,55),
                station==Station.Breach?"Finalizar · Enter":"Continuar · Enter",GlitchUiPalette.Success)) Advance();
            if (menuOpen || finished) DrawOptions(width,height);
        }
        finally { GUI.matrix = old; }
    }

    private void DrawOptions(float w,float h)
    {
        Fill(new Rect(0,0,w,h),new Color(.005f,.012f,.025f,.82f));
        float x=(w-530)*.5f, y=(h-270)*.5f;
        Surface(new Rect(x,y,530,270),finished?GlitchUiPalette.Success:GlitchUiPalette.Information);
        Label(new Rect(x+24,y+20,482,44),finished?"Entrenamiento completo":"Simulador en pausa",titleStyle,Color.white);
        Label(new Rect(x+24,y+72,482,48),finished?"Ya probaste los controles, los cuatro powerups y la salida por Breach."
            :"Podés repetir este ejercicio sin perder las estaciones anteriores.",bodyStyle,GlitchUiPalette.Neutral);
        if (finished)
        {
            if (Action(new Rect(x+24,y+129,482,48),"Jugar contención",GlitchUiPalette.Success)) Leave("Level1");
        }
        else
        {
            if (Action(new Rect(x+24,y+129,232,48),"Continuar",GlitchUiPalette.Information)) SetMenuOpen(false);
            if (Action(new Rect(x+274,y+129,232,48),"Repetir ejercicio",GlitchUiPalette.Alert))
            { BuildStation(station); SetMenuOpen(false); }
        }
        if (Action(new Rect(x+24,y+194,482,48),"Volver al menú principal",GlitchUiPalette.Neutral)) Leave("MainMenu");
    }

    private void DrawMechanicMeter(float x,float y)
    {
        if (player == null) return;
        string name; float fraction; Sprite icon = null;
        Color accent = Accent(); float seconds;
        switch (station)
        {
            case Station.Dash: name = player.IsGhostDashReady ? "DASH LISTO" : "RECARGA DASH"; fraction = player.GhostDashCooldownNormalized; break;
            case Station.Parry: name = player.IsParryReady ? "PARRY LISTO" : "RECARGA PARRY"; fraction = player.ParryCooldownNormalized; break;
            case Station.Shield:
                seconds = player.ShieldTimeRemaining; fraction = player.ShieldTimeNormalized; name = "ESCUDO"; icon = ShieldSpriteProvider.Get(); goto powerup;
            case Station.Speed:
                seconds = player.SpeedBoostTimeRemaining; fraction = player.SpeedBoostTimeNormalized; name = "VELOCIDAD"; icon = LightningSpriteProvider.Get(); goto powerup;
            case Station.Compact:
                seconds = player.CompactTimeRemaining; fraction = player.CompactTimeNormalized; name = "COMPACTO"; icon = CompactSpriteProvider.Get(); goto powerup;
            case Station.PhaseDash:
                seconds = player.PhaseDashTimeRemaining; fraction = player.PhaseDashTimeNormalized; name = "PHASE DASH"; icon = PhaseDashSpriteProvider.Get(); goto powerup;
            case Station.Firewall:
                fraction = player.FirewallChargeNormalized; name = player.IsFirewallBurstReady ? "FIREWALL LISTO" : $"FIREWALL · {Mathf.RoundToInt(fraction*100)}%";
                if (player.IsFirewallBurstReady) accent = GlitchUiPalette.Alert;
                break;
            case Station.Breach:
                name = !attemptStarted ? "ESPERANDO MOVIMIENTO" : state==0 ? "AVISO DE BARRIDO" : "BARRIDO ACTIVO";
                fraction = state==0 ? 1f-timer/SweepWarning : Mathf.InverseLerp(-10.7f,8f,sweepX);
                accent = state==0 ? GlitchUiPalette.Alert : GlitchUiPalette.Danger; break;
            default: return;
        }
        goto meter;
        powerup:
        name += seconds > 0 ? $" · {seconds:0.0}s" : " · SIN EFECTO";
        if (seconds > 0 && seconds <= 3) accent = GlitchUiPalette.Alert;
        meter:
        if (icon != null) GUI.DrawTexture(new Rect(x,y+1,23,23),icon.texture,ScaleMode.ScaleToFit);
        Label(new Rect(x+(icon==null?0:29),y,235,25),name,smallStyle,accent);
        Fill(new Rect(x,y+31,220,6),new Color(.13f,.20f,.26f));
        Fill(new Rect(x,y+31,220*Mathf.Clamp01(fraction),6),accent);
    }

    private void DrawWorldLabels(float scale)
    {
        if (pickup != null && !complete) WorldLabel(pickup.transform.position+Vector3.up*.9f,"RECOGÉ",Accent(),scale);
        if (checkpoint != null && !complete) WorldLabel(checkpoint.transform.position+Vector3.up*.94f,
            station==Station.Movement?$"{checkpointIndex+1}/{checkpoints.Count}":"META",Accent(),scale);
        if (station == Station.Speed && !complete)
            WorldLabel(new Vector3(-5,1.6f),"INICIO",GlitchUiPalette.Information,scale);
        if (station == Station.Shield && !complete)
            WorldLabel(new Vector3(0,2.6f),"IMPACTO",GlitchUiPalette.Danger,scale);
        if (station == Station.Parry && !complete)
            WorldLabel(new Vector3(4,1),shot==null?"PREPARANDO":"PROYECTIL",shot==null?GlitchUiPalette.Alert:GlitchUiPalette.Danger,scale);
        if (station == Station.Firewall && !complete)
            WorldLabel(new Vector3(2,1),"OBJETIVO DE PRÁCTICA",GlitchUiPalette.Alert,scale);
        if (station == Station.Breach && !complete)
        {
            WorldLabel(new Vector3(8,1.6f),"SALIDA",GlitchUiPalette.Information,scale);
            WorldLabel(new Vector3(Mathf.Clamp(sweepX+1.35f,-9.35f,7),3.4f),">  >  >",state==0?GlitchUiPalette.Alert:GlitchUiPalette.Danger,scale);
        }
    }
    private void WorldLabel(Vector3 point,string label,Color color,float scale)
    {
        var pixel = roomCamera.WorldToScreenPoint(point);
        var old = GUI.matrix;
        try
        {
            GUI.matrix = Matrix4x4.TRS(new Vector3(pixel.x,Screen.height-pixel.y),Quaternion.identity,Vector3.one*scale)*old;
            float w=smallStyle.CalcSize(new GUIContent(label)).x+20;
            Fill(new Rect(-w*.5f,-11,w,22),Panel);
            Label(new Rect(-w*.5f+7,-11,w-14,22),label,smallStyle,color);
        }
        finally { GUI.matrix=old; }
    }

    private Color Accent() => station switch
    {
        Station.Parry or Station.Shield => GlitchUiPalette.Special,
        Station.Compact => GlitchUiPalette.Success,
        Station.Breach => GlitchUiPalette.Alert,
        _ => GlitchUiPalette.Information
    };
    private string ControlLabel() => station switch
    {
        Station.Dash => "DIRECCIÓN + SHIFT",
        Station.Parry => "ESPACIO / E / CLIC IZQUIERDO",
        Station.Firewall when player.IsFirewallBurstReady => "Q / R / CLIC DERECHO",
        Station.PhaseDash => "DIRECCIÓN + SHIFT",
        _ => "WASD / FLECHAS"
    };
    private string Instruction() => station switch
    {
        Station.Movement => "Soy NODO, la IA de entrenamiento. Para empezar, rodeá el bloque y tocá las tres marcas en orden.",
        Station.Dash => "Cruzá la franja roja durante el Dash. Empezá cerca del borde para cubrir toda la distancia.",
        Station.Parry => "Esperá a que el proyectil se acerque y devolvelo con un Parry. La torreta vuelve a disparar si fallás.",
        Station.Shield => "Recogé el Escudo y caminá hacia la franja roja. Observá qué pasa con el ícono al recibir el golpe.",
        Station.Speed => "Cruzá entre las líneas de inicio y meta sin usar Dash. Después repetí el recorrido con Velocidad.",
        Station.Compact => "Recogé Compacto y cruzá por la abertura central antes de que termine el efecto.",
        Station.PhaseDash => "Probá un Dash hacia la pared sólida con Shift. Todavía no tenés el powerup.",
        Station.Firewall when player.IsFirewallBurstReady => "Acercate al objetivo y liberá Firewall Burst para apartarlo.",
        Station.Firewall => "Recogé los cuatro Datos de práctica para llenar la barra de Firewall.",
        _ => "Las flechas muestran la dirección del barrido. Rodeá el bloque y entrá al portal antes de que te alcance."
    };
    private static void Fill(Rect rect,Color color)
    { Color saved=GUI.color; GUI.color=color; GUI.DrawTexture(rect,Texture2D.whiteTexture); GUI.color=saved; }
    private static void Surface(Rect rect,Color accent)
    {
        Fill(rect,Panel); Fill(new Rect(rect.x,rect.y,rect.width,1),GlitchUiPalette.WithAlpha(accent,.5f));
        Fill(new Rect(rect.x,rect.y,3,rect.height),accent);
    }
    private static void Label(Rect rect,string content,GUIStyle style,Color color)
    { Color saved=GUI.contentColor; GUI.contentColor=color; GUI.Label(rect,content,style); GUI.contentColor=saved; }
    private bool Action(Rect rect,string label,Color accent)
    {
        bool hover=rect.Contains(Event.current.mousePosition);
        Fill(rect,GlitchUiPalette.WithAlpha(accent,hover?.26f:.13f));
        Fill(new Rect(rect.x,rect.yMax-2,rect.width,2),GlitchUiPalette.WithAlpha(accent,hover?.9f:.48f));
        return GUI.Button(rect,label,buttonStyle);
    }
}
