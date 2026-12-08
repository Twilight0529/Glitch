using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// A separate scene. There is deliberately no GameManager, arena director, save-reward or ranking controller.
public sealed partial class ContainmentSimulator : MonoBehaviour
{
    public const string SceneName = "ContainmentSimulator";
    internal const string CompletedKey = "glitch_simulator_complete_v1";
    internal static bool TrainingRequired => PlayerPrefs.GetInt(CompletedKey, 0) != 1;
    public enum Station { Movement, Dash, Parry, Shield, Speed, Compact, PhaseDash, Firewall, Breach }
    private const int StationCount = 9;
    private const float EffectDuration = 8f;
    private const float SweepWarning = 2.8f;
    private static readonly Vector2 Spawn = new Vector2(-8f, 0f);
    private readonly List<Vector2> checkpoints = new List<Vector2>();
    private Camera roomCamera;
    private GameObject room;
    private PlayerController player;
    private SpriteRenderer checkpoint, sweep, turret, target, aim;
    private GameObject pickup;
    private AnomalyProjectile shot;
    private ArenaBreachGate exitGate;
    private Station station;
    private int checkpointIndex, state;
    private float timer, shotDelay, toggleTime, baseline, boosted, sweepX;
    private Vector3 targetDestination;
    private bool qualified, complete, finished, menuOpen, leaving;
    private bool attemptStarted, breachNeedsRelease;
    private string feedback;

    internal static void Open()
    {
        LocalVersusModeStorage.SelectSinglePlayer();
        SceneTransitionController.LoadScene(SceneName);
    }

    private void Awake()
    {
        Time.timeScale = 1f;
        PlayerController.SetTutorialInputLocked(false);
        LocalVersusModeStorage.SelectSinglePlayer();
        var view = new GameObject("Simulator Camera", typeof(Camera), typeof(AudioListener));
        view.transform.SetParent(transform, false);
        view.transform.position = new Vector3(0, 0, -10);
        view.tag = "MainCamera";
        roomCamera = view.GetComponent<Camera>();
        roomCamera.orthographic = true;
        roomCamera.clearFlags = CameraClearFlags.SolidColor;
        roomCamera.backgroundColor = new Color(.012f,.02f,.036f);
        Cursor.visible = true;
        CacheTerminalEffects();
        BuildBackground();
        BuildStation(Station.Movement);
    }

    private void OnDestroy() { Time.timeScale = 1f; PlayerController.SetTutorialInputLocked(false); }

    private void BuildBackground()
    {
        var shell = new GameObject("Training chamber").transform;
        shell.SetParent(transform, false);
        Block(shell, Vector2.zero, new Vector2(22,9), new Color(.035f,.063f,.09f), -20);
        for (int x = -10; x <= 10; x++) Block(shell, new Vector2(x,0), new Vector2(.018f,9), new Color(.075f,.13f,.17f), -19);
        for (int y = -4; y <= 4; y++) Block(shell, new Vector2(0,y), new Vector2(22,.018f), new Color(.075f,.13f,.17f), -19);
        Wall(shell, new Vector2(0,4.6f), new Vector2(22.4f,.22f));
        Wall(shell, new Vector2(0,-4.6f), new Vector2(22.4f,.22f));
        Wall(shell, new Vector2(-11.1f,0), new Vector2(.22f,9.4f));
        Wall(shell, new Vector2(11.1f,0), new Vector2(.22f,9.4f));
    }

    private void BuildStation(Station next)
    {
        if (room != null) { room.SetActive(false); Destroy(room); }
        room = new GameObject("Exercise: " + next);
        room.transform.SetParent(transform, false);
        station = next;
        terminalStationOpenedAt = Time.unscaledTime;
        state = checkpointIndex = 0;
        timer = toggleTime = baseline = boosted = 0f;
        shotDelay = 1.4f;
        qualified = complete = finished = false;
        attemptStarted = next != Station.Breach;
        breachNeedsRelease = false;
        feedback = "";
        checkpoints.Clear();
        pickup = null; shot = null; exitGate = null; checkpoint = sweep = turret = target = aim = null;
        var actor = NewObject("Runner", Spawn);
        var body = actor.AddComponent<Rigidbody2D>();
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        actor.AddComponent<BoxCollider2D>().size = Vector2.one * .78f;
        Render(actor, SquareSpriteProvider.Get(), GlitchUiPalette.Information, 20).transform.localScale = Vector3.one;
        player = actor.AddComponent<PlayerController>();
        player.FirewallBurstReleased += PracticeFirewall;
        switch (next)
        {
            case Station.Movement:
                Wall(room.transform, new Vector2(-3,0), new Vector2(2.8f,3.5f));
                checkpoints.Add(new Vector2(-6,2.6f)); checkpoints.Add(new Vector2(0,2.6f)); checkpoints.Add(new Vector2(5,0));
                checkpoint = Marker(checkpoints[0], GlitchUiPalette.Information); break;
            case Station.Dash:
                player.TeleportTo(new Vector2(-3,0));
                Block(room.transform, Vector2.zero, new Vector2(1.2f,8.9f), GlitchUiPalette.WithAlpha(GlitchUiPalette.Danger,.34f), -3);
                checkpoint = Marker(new Vector2(3,0), GlitchUiPalette.Information); break;
            case Station.Parry:
                player.TeleportTo(new Vector2(-4,0));
                turret = Block(room.transform,new Vector2(4,0),new Vector2(1.15f,.95f),GlitchUiPalette.Alert,4);
                aim = Block(room.transform,new Vector2(0,0),new Vector2(8,.04f),GlitchUiPalette.WithAlpha(GlitchUiPalette.Alert,.52f),-4);
                break;
            case Station.Shield:
                Supply(ArenaPowerupPickup.PickupKind.Shield, new Vector2(-4,0));
                Block(room.transform, Vector2.zero, new Vector2(1.25f,8.9f), GlitchUiPalette.WithAlpha(GlitchUiPalette.Danger,.37f), -3);
                break;
            case Station.Speed:
                for (int i = -5; i <= 5; i += 10)
                    Block(room.transform,new Vector2(i,0),new Vector2(.06f,8.8f),GlitchUiPalette.Information,-3);
                checkpoint = Marker(new Vector2(5,0), GlitchUiPalette.Information); break;
            case Station.Compact:
                BuildDivider(.57f);
                Supply(ArenaPowerupPickup.PickupKind.Compact, new Vector2(-3,2));
                checkpoint = Marker(new Vector2(2,0), GlitchUiPalette.Success); break;
            case Station.PhaseDash:
                BuildDivider(0);
                player.TeleportTo(new Vector2(-2,0));
                break;
            case Station.Firewall:
                SpawnData();
                target = Marker(new Vector2(2,0), GlitchUiPalette.Danger);
                target.transform.localScale *= 1.25f;
                break;
            case Station.Breach:
                player.TeleportTo(new Vector2(-6,0));
                Wall(room.transform,new Vector2(0,0),new Vector2(2,3.2f));
                var portal = NewObject("Breach",new Vector2(8,0));
                Render(portal,SquareSpriteProvider.Get(),GlitchUiPalette.Information,8).drawMode = SpriteDrawMode.Sliced;
                var trigger = portal.AddComponent<BoxCollider2D>(); trigger.isTrigger = true; trigger.size = new Vector2(.85f,2.1f);
                exitGate = portal.AddComponent<ArenaBreachGate>();
                exitGate.Configure(null,600,GlitchUiPalette.Information,new Vector2(.85f,2.1f));
                sweep = Block(room.transform,new Vector2(-10.7f,0),new Vector2(.13f,8.9f),GlitchUiPalette.Alert,6);
                sweepX = -10.7f;
                break;
        }
        PlayerController.SuppressGameplayInputForCurrentFrame();
    }

    private void Update()
    {
        LayoutCamera();
        HandleSimulatorInput();
        if (leaving || menuOpen || finished || !PlayerController.CanProcessGameplayActions) return;
        if (complete)
        {
            if (station == Station.Firewall && target != null)
                target.transform.position = Vector3.MoveTowards(target.transform.position,targetDestination,12f*Time.deltaTime);
            return;
        }
        Vector2 pos = player.GetPosition();
        if (station == Station.Breach && exitGate != null && exitGate.HasAcceptedPlayer)
        {
            Pass("Cruzaste antes del barrido. Podés probar una run real.");
            return;
        }
        if (!attemptStarted && station == Station.Breach)
        {
            if (breachNeedsRelease)
            {
                if (player.CurrentMoveInput.sqrMagnitude >= .01f) return;
                breachNeedsRelease = false;
                return;
            }
            if (player.CurrentMoveInput.sqrMagnitude < .01f) return;
            attemptStarted = true;
            GlitchAudioManager.PlayBreachWarning(sweep.transform.position);
        }
        timer += Time.deltaTime;
        switch (station)
        {
            case Station.Movement:
                if (Near(pos, checkpoints[checkpointIndex],.65f))
                {
                    checkpointIndex++;
                    if (checkpointIndex == checkpoints.Count) Pass("Ya podés elegir una ruta alrededor de un obstáculo.");
                    else checkpoint.transform.position = checkpoints[checkpointIndex];
                }
                break;
            case Station.Dash:
                if (pos.x < -1.1f) qualified = false;
                if (Mathf.Abs(pos.x) < .8f && player.IsGhostDashing) qualified = true;
                if (pos.x > .85f && qualified) Pass("El Dash cruzó el peligro. Mirá cómo vuelve a cargarse.");
                else if (Mathf.Abs(pos.x) < .6f && !player.IsGhostDashing)
                    Reposition(new Vector2(-2.1f,0), "A pie no alcanza. Mantené la dirección y activá Shift antes de la franja.");
                break;
            case Station.Parry:
                if (shot == null && timer >= shotDelay)
                {
                    SpawnShot(pos); shotDelay = timer + 2.2f;
                }
                if (turret != null) turret.color = shot == null ? GlitchUiPalette.Alert : GlitchUiPalette.Danger;
                if (aim != null)
                {
                    var origin = new Vector2(4,0);
                    Vector2 delta = pos-origin;
                    aim.enabled = shot == null;
                    aim.transform.position = origin + delta * .5f;
                    aim.transform.localScale = new Vector3(delta.magnitude,.035f,1);
                    aim.transform.rotation = Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
                }
                break;
            case Station.Shield:
                RespawnSupply(ArenaPowerupPickup.PickupKind.Shield, new Vector2(-4,0), player.HasShield);
                if (Mathf.Abs(pos.x) < .65f && !player.IsGhostDashing)
                {
                    if (player.HasShield && player.TryAbsorbHit()) Pass("El escudo absorbió el impacto y se consumió.");
                    else Reposition(new Vector2(-5.4f,0),"Recogé el escudo antes de tocar la franja roja.");
                }
                else if (pos.x > .7f) Reposition(new Vector2(-2.1f,0),"En este ejercicio, cruzá caminando para probar el escudo.");
                break;
            case Station.Speed:
                UpdateSpeed(pos); break;
            case Station.Compact:
                RespawnSupply(ArenaPowerupPickup.PickupKind.Compact,new Vector2(-3,2),player.HasCompactMode);
                if (pos.x > .85f && player.HasCompactMode) Pass("El tamaño reducido te permitió cruzar la abertura.");
                else if (!player.HasCompactMode && Mathf.Abs(pos.x) < .55f) Reposition(new Vector2(-1.5f,0),"El efecto terminó. Volvé a recoger Compacto.");
                else if (pos.x > .85f) Reposition(new Vector2(-1.5f,0),"Cruzá mientras Compacto todavía está activo.");
                break;
            case Station.PhaseDash:
                if (state == 0 && player.IsGhostDashing && pos.x > -.82f && pos.x < -.45f)
                {
                    state = 1;
                    Supply(ArenaPowerupPickup.PickupKind.PhaseDash,new Vector2(-3,1.7f));
                    feedback = "El Dash normal no atraviesa paredes. Recogé Phase Dash y probá otra vez.";
                }
                if (state == 1)
                {
                    RespawnSupply(ArenaPowerupPickup.PickupKind.PhaseDash,new Vector2(-3,1.7f),player.HasPhaseDashPowerup);
                    if (pos.x < -.9f) qualified = false;
                    if (Mathf.Abs(pos.x) < .72f && player.IsIntangibleDashActive) qualified = true;
                    if (pos.x > .82f && qualified) Pass("Phase Dash permite atravesar la pared solo durante el desplazamiento.");
                }
                break;
            case Station.Firewall:
                if (state == 0 && player.IsFirewallBurstReady) state = 1;
                break;
            case Station.Breach:
                if (timer >= SweepWarning)
                {
                    if (state == 0) { state = 1; GlitchAudioManager.PlayBreachSweep(sweep.transform.position); }
                    sweepX = -10.7f + (timer - SweepWarning) * 3.6f;
                    sweep.transform.position = new Vector2(sweepX,0);
                    sweep.color = GlitchUiPalette.Danger;
                    if (pos.x - .35f <= sweepX)
                    {
                        BuildStation(station);
                        breachNeedsRelease = true;
                        feedback = "Te alcanzó el barrido. Soltá los controles y movete cuando estés listo para reintentar.";
                        break;
                    }
                }
                break;
        }
    }

    private void PracticeFirewall(Vector2 origin, float radius)
    {
        if (station != Station.Firewall || complete || target == null) return;
        Vector2 delta = (Vector2)target.transform.position - origin;
        if (delta.sqrMagnitude > radius * radius)
        {
            state = 0; SpawnData();
            feedback = "El objetivo estaba fuera del alcance. Recargá y acercate más.";
            return;
        }
        targetDestination = target.transform.position + (Vector3)((delta.sqrMagnitude > .01f ? delta.normalized : Vector2.right) * 2f);
        target.color = GlitchUiPalette.Success;
        Pass("El Burst abrió espacio. Para volver a usarlo, necesitás cargar la barra.");
    }

    private void UpdateSpeed(Vector2 pos)
    {
        if (state == 0 && pos.x >= -5f) { state = 1; toggleTime = timer; qualified = !player.IsGhostDashing; }
        if (state == 1 && player.IsGhostDashing) qualified = false;
        if (state == 1 && pos.x >= 5f)
        {
            if (!qualified) { state = 0; Reposition(Spawn,"Hacé la primera pasada sin Dash para comparar."); return; }
            baseline = timer - toggleTime; state = 2; player.TeleportTo(Spawn);
            Supply(ArenaPowerupPickup.PickupKind.SpeedBurst, new Vector2(-6.3f,0));
            feedback = "Ahora recogé Velocidad y repetí el mismo tramo sin Dash.";
        }
        if (state >= 2)
        {
            if (!player.HasSpeedBoost && pickup == null)
            {
                state = 2; Reposition(Spawn,"El efecto venció. Probá otra vez con el pickup.");
                Supply(ArenaPowerupPickup.PickupKind.SpeedBurst,new Vector2(-6.3f,0)); return;
            }
            if (state == 2 && player.HasSpeedBoost && pos.x < -5.05f) qualified = true;
            if (state == 2 && player.HasSpeedBoost && pos.x >= -5f && qualified) { state = 3; toggleTime = timer; }
            if (state == 3 && player.IsGhostDashing)
            { state = 2; qualified = false; Reposition(Spawn,"Repetí el tramo sin Dash para distinguir el efecto."); return; }
            if (state == 3 && pos.x >= 5f && player.HasSpeedBoost)
            { boosted = timer - toggleTime; Pass($"Tus pasadas: {baseline:0.0} s normal · {boosted:0.0} s con Velocidad."); }
        }
    }

    private void Advance()
    {
        if (!complete || finished) return;
        GlitchAudioManager.PlayMenuConfirm();
        if ((int)station + 1 < StationCount) BuildStation(station + 1);
        else
        {
            finished = true; Time.timeScale = 0;
            PlayerPrefs.SetInt(CompletedKey, 1); PlayerPrefs.Save();
        }
    }
    private void Pass(string message)
    {
        complete = true;
        terminalCompletedAt = Time.unscaledTime;
        feedback = message;
        GlitchAudioManager.PlayMenuConfirm();
    }
    private void Reposition(Vector2 pos,string message) { player.TeleportTo(pos); qualified = false; feedback = message; }
    private void SpawnShot(Vector2 toward)
    {
        var go = NewObject("Practice projectile",new Vector2(4,0));
        Render(go,CircleSpriteProvider.Get(),GlitchUiPalette.Danger,12);
        go.transform.localScale = Vector3.one * .43f;
        go.AddComponent<CircleCollider2D>().isTrigger = true;
        shot = go.AddComponent<AnomalyProjectile>();
        shot.Configure(toward - (Vector2)go.transform.position,5.4f,3.7f,0,null);
        shot.Reflected += OnPracticeShotReflected;
    }
    private void OnPracticeShotReflected()
    {
        if (station == Station.Parry && !complete && !leaving)
            Pass("¡Proyectil devuelto! Un Parry acertado también carga Firewall.");
    }
    private void SpawnData()
    {
        for (int i = 0; i < 4; i++)
        {
            var go = NewObject("Training data",new Vector2(-7 + i * 2,0));
            Render(go,SquareSpriteProvider.Get(),GlitchUiPalette.Information,8);
            go.transform.localScale = Vector3.one * .62f;
            go.AddComponent<CircleCollider2D>().isTrigger = true;
            go.AddComponent<ArenaScorePickup>().Configure(null,null,20,600);
        }
    }
    private void RespawnSupply(ArenaPowerupPickup.PickupKind kind,Vector2 pos,bool hasEffect)
    { if (pickup == null && !hasEffect) Supply(kind,pos); }
    private void Supply(ArenaPowerupPickup.PickupKind kind,Vector2 pos)
    {
        pickup = NewObject(kind.ToString(),pos);
        Render(pickup,SquareSpriteProvider.Get(),GlitchUiPalette.Information,8);
        pickup.transform.localScale = Vector3.one * .7f;
        var trigger = pickup.AddComponent<CircleCollider2D>(); trigger.isTrigger = true; trigger.radius = .78f;
        pickup.AddComponent<ArenaPowerupPickup>().Configure(null,kind,600f,1.45f,EffectDuration,EffectDuration,
            EffectDuration,.58f,.85f,EffectDuration);
    }
    private void BuildDivider(float opening)
    {
        if (opening <= 0) { Wall(room.transform,Vector2.zero,new Vector2(.45f,9f)); return; }
        float length = (9f - opening) * .5f;
        Wall(room.transform,new Vector2(0,opening*.5f + length*.5f),new Vector2(.55f,length));
        Wall(room.transform,new Vector2(0,-opening*.5f-length*.5f),new Vector2(.55f,length));
    }
    private SpriteRenderer Marker(Vector2 pos, Color color)
    {
        var marker = NewObject("Training marker",pos);
        marker.transform.localScale = Vector3.one * 1.1f;
        return Render(marker,ContainmentRingSpriteProvider.Get(),color,6);
    }
    private GameObject NewObject(string label,Vector2 pos)
    {
        var go = new GameObject(label); go.transform.SetParent(room.transform,false); go.transform.position = pos; return go;
    }
    private static SpriteRenderer Render(GameObject go,Sprite sprite,Color color,int order)
    { var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite=sprite; renderer.color=color; renderer.sortingOrder=order; return renderer; }
    private static SpriteRenderer Block(Transform parent,Vector2 pos,Vector2 size,Color color,int order)
    {
        var go=new GameObject("Panel"); go.transform.SetParent(parent,false); go.transform.position=pos;
        go.transform.localScale=new Vector3(size.x,size.y,1); return Render(go,SquareSpriteProvider.Get(),color,order);
    }
    private static void Wall(Transform parent,Vector2 pos,Vector2 size)
    {
        var shell=new GameObject("Bulkhead"); shell.transform.SetParent(parent,false); shell.transform.position=pos;
        shell.AddComponent<BoxCollider2D>().size=size;
        Block(shell.transform,pos,size,new Color(.20f,.38f,.48f),1);
        Block(shell.transform,pos,new Vector2(Mathf.Max(.08f,size.x-.08f),Mathf.Max(.08f,size.y-.08f)),new Color(.09f,.17f,.23f),2);
    }
    private static bool Near(Vector2 a,Vector2 b,float radius) => (a-b).sqrMagnitude <= radius*radius;
}
