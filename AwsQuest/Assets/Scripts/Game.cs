using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// AWS Quest: Las Crónicas de Cody. Punto de entrada: crea el mundo, a Cody, la interfaz y
/// coordina historia, misiones, cofres, jefes, mazmorras, gremios, recompensas y guardado.
/// </summary>
public class Game : MonoBehaviour
{
    public static Game I { get; private set; }
    public static bool SkipTitle;

    public SaveData save;
    public Player player;
    public CameraRig cam;
    public GameUI ui;
    public Boss boss;

    readonly Dictionary<string, Npc> npcs = new Dictionary<string, Npc>();
    readonly List<Chest> chests = new List<Chest>();
    readonly List<Collectible> collectibles = new List<Collectible>();

    class Slot { public SpawnDef def; public Vector3 pos; public Enemy enemy; public float timer; }
    readonly List<Slot> slots = new List<Slot>();

    float hitStop, tick, saveTimer, downTimer = -1f;
    int lastRegion = -2;
    bool titleOpen, introStarted, purposeShown, hasResume;
    Vector3 resumePos;
    float titleWave = 1.2f;
    static bool titleGreeted;
    string lastTip = "";

    // Mazmorra en curso
    public bool DungeonActive { get; private set; }
    int dungeonIndex, dungeonWave;
    readonly List<Enemy> dungeonEnemies = new List<Enemy>();
    Enemy dungeonElite;

    public bool InDialogue { get { return ui != null && ui.DialogueActive; } }
    public bool Paused { get { return titleOpen || ControlLayout.Editing || (ui != null && (ui.ModalOpen || ui.DialogueActive)); } }
    public QuestDef Quest { get { return Story.Main[Mathf.Clamp(save.mainStage, 0, Story.Main.Length - 1)]; } }

    static readonly string[] ServiceSpell = { "s3", "ec2", "lambda", "dynamo", "cloudfront", "iam" };

    // ------------------------------------------------------------------ Arranque

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded += (s, m) => { if (I == null) new GameObject("Game").AddComponent<Game>(); };
    }

    void Awake()
    {
        I = this;
        // Fluidez: usar la frecuencia de la pantalla (hasta 120 fps) en vez de quedarse en 60
        ApplyFps();
#if ENABLE_LEGACY_INPUT_MANAGER
        Input.simulateMouseWithTouches = false;   // los dedos no son un ratón: dos dedos a la vez contaban como clic derecho
#endif
        QualitySettings.shadowCascades = 1;
        QualitySettings.skinWeights = SkinWeights.TwoBones;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        QualitySettings.shadowDistance = 55f;
        // Calidad automática: en celulares modestos, sin sombras por defecto.
        bool lowEnd = SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 3500;
        QualitySettings.shadows = PlayerPrefs.GetInt("shadows", lowEnd ? 0 : 1) == 1 ? ShadowQuality.HardOnly : ShadowQuality.Disable;
        if (lowEnd) QualitySettings.shadowDistance = 35f;
        Unit.All.Clear();
        Interactable.All.Clear();

        save = SaveData.Load();
        // Partidas anteriores: se insertó la misión de entrenamiento después de la primera
        if (save.storyVersion < 2)
        {
            if (save.mainStage >= 1) save.mainStage++;
            save.storyVersion = 2;
        }
        MapUI.ResetFog();
        gameObject.AddComponent<AudioFx>();
        SetupAtmosphere();
        World.Build();

        // En el menú de inicio Cody posa siempre en la plaza, despejada; al entrar vuelve adonde guardó
        Vector3 start = World.Ground(Story.StartPos);
        if (save.hasPos)
        {
            Vector3 saved = World.Ground(save.px, save.pz);
            if (SkipTitle) start = saved;
            else { resumePos = saved; hasResume = true; }
        }
        player = Player.Create(start);
        player.transform.rotation = Quaternion.Euler(0, 180f, 0);
        if (!string.IsNullOrEmpty(save.playerClass)) player.rig.SetAccent(Story.Class(save.playerClass).color);
        player.rig.SetArmor(save.armors);
        player.ResetStats();
        cam = CameraRig.Create();
        cam.gameObject.AddComponent<PostFX>();
        cam.target = player.transform;
        cam.SnapBehind();

        PopulateWorld();
        Ambience.Create();
        MapUI.Reveal(player.transform.position);
        ui = gameObject.AddComponent<GameUI>();
        ui.Build(this);
        gameObject.AddComponent<Net>();
        gameObject.AddComponent<VoiceChat>();

        if (save.mainStage >= Story.Main.Length - 2 && World.GateBarrier != null) Destroy(World.GateBarrier);
        if (save.epilogueSeen) World.Purify();   // Lord Downtime ya cayó: el castillo queda sin su corona de corrupción
        RefreshMarkers();
        AudioFx.Music("village");

        if (SkipTitle)
        {
            SkipTitle = false;
            BeginPlay();
        }
        else
        {
            titleOpen = true;
            ui.ShowTitle(SaveData.Exists(), () =>
            {
                titleOpen = false;
                if (hasResume)
                {
                    hasResume = false;
                    player.Teleport(resumePos);
                    cam.SnapBehind();
                }
                BeginPlay();
            }, NewGame);
        }
    }

    void SetupAtmosphere()
    {
        var sunGo = new GameObject("Sol");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.94f, 0.82f);
        sun.intensity = 1.05f;
        sun.shadows = LightShadows.Hard;
        sun.shadowStrength = 0.6f;
        sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        RenderSettings.sun = sun;
        sunGo.AddComponent<DayNight>();
        RenderSettings.skybox = Mat.Sky();
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.6f, 0.75f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.62f, 0.68f, 0.72f);
        RenderSettings.ambientGroundColor = new Color(0.42f, 0.46f, 0.36f);
        var sky = Mat.Sky();
        sky.SetColor("_Top", new Color(0.16f, 0.45f, 0.95f));
        sky.SetColor("_Horizon", new Color(0.72f, 0.9f, 1f));
        sky.SetColor("_CloudShade", new Color(0.78f, 0.84f, 0.98f));
        sky.SetFloat("_CloudAmount", 0.62f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.74f, 0.88f, 1f);
        RenderSettings.fogStartDistance = 95f;
        RenderSettings.fogEndDistance = 330f;
    }

    void PopulateWorld()
    {
        foreach (var def in Story.Npcs)
        {
            var n = Npc.Create(def);
            npcs[def.id] = n;
        }
        for (int i = 0; i < CodeScrolls.All.Length; i++)
            if (CodeScrolls.All[i].pos != Vector2.zero) ScrollPickup.Create(i);
        for (int i = 0; i < World.Houses.Count; i++)
        {
            var door = new GameObject("Puerta " + i).AddComponent<HouseDoor>();
            door.transform.position = World.Houses[i].door;
            door.index = i;
            door.range = 2.6f;
        }
        for (int i = 0; i < World.ChestSpots.Count; i++)
            chests.Add(Chest.Create(i, World.ChestSpots[i], save.chests.Contains(i)));
        for (int i = 0; i < World.Towers.Length; i++)
        {
            var tp = new GameObject("Route53 " + i).AddComponent<TowerPoint>();
            tp.transform.position = World.Ground(Story.Towers[i]);
            tp.index = i;
            tp.range = 5f;
            if ((save.towers & (1 << i)) != 0) World.ActivateTower(i);
        }
        for (int i = 0; i < Story.Dungeons.Length; i++)
        {
            var p = new GameObject("Portal " + i).AddComponent<Portal>();
            p.transform.position = World.Ground(Story.Dungeons[i].pos);
            p.index = i;
            p.range = 5f;
        }
        foreach (var def in Story.Spawns)
        {
            // Semilla igual en todos los dispositivos (el hash de cadenas de .NET cambia entre plataformas), para que
            // los jugadores de una sala tengan los enemigos en los mismos sitios
            var rng = new System.Random(StableHash(def.name) ^ (int)def.center.x);
            for (int k = 0; k < def.count; k++)
            {
                Vector2 off = new Vector2((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f) * def.radius;
                slots.Add(new Slot { def = def, pos = World.Ground(def.center + off) });
            }
        }
        if (EnemySync.I == null) Debug.LogWarning("Sin sincronización de enemigos");
        for (int s = 0; s < Story.Sides.Length; s++) if (save.sideState[s] == 1) SpawnCollectibles(s);
        if (Story.Main[save.mainStage].kind == QuestKind.Boss) SpawnBossFor(Story.Main[save.mainStage].arg);
    }

    public bool CinematicActive { get; private set; }
    /// <summary>Fotogramas por segundo (media suavizada), para el indicador de Ajustes.</summary>
    public static float Fps = 60f;

    public static readonly string[] ThreatNames = { "Normal", "Incidente", "Caos" };
    static readonly float[] ThreatEnemy = { 1f, 1.4f, 1.9f }, ThreatLoot = { 1f, 1.3f, 1.7f };
    /// <summary>Nivel de amenaza elegido: enemigos más fuertes a cambio de más créditos y experiencia.</summary>
    public static float ThreatScale { get { return I != null ? ThreatEnemy[Mathf.Clamp(I.save.threat, 0, 2)] : 1f; } }
    public static float LootScale { get { return I != null ? ThreatLoot[Mathf.Clamp(I.save.threat, 0, 2)] : 1f; } }

    /// <summary>Multiplicador de dificultad según los jugadores de la sala (+35 % por jugador extra, hasta +150 %).</summary>
    public static float PartyScale
    {
        get
        {
            int n = Net.I != null && Net.I.IsConnected ? Net.I.RoomPlayers : 1;
            return Mathf.Min(2.5f, 1f + 0.35f * Mathf.Max(0, n - 1));
        }
    }

    /// <summary>
    /// Historia de origen: el reino flotante visto desde lejos, los Núcleos de Servicio, la paz del pueblo,
    /// Lord Downtime surgiendo del abismo, el rugido que apaga los Núcleos, sus generales y el despertar de Cody.
    /// </summary>
    System.Collections.IEnumerator Intro(Action done)
    {
        CinematicActive = true;
        cam.cinematic = true;
        ui.ShowHud(false);
        var lines = Story.Prologue;
        bool voice = AudioFx.Voice("prologo_0");
        float total = voice ? AudioFx.VoiceLength : 0f;
        int chars = 0;
        foreach (var l in lines) chars += l.Length;
        var dur = new float[lines.Length];
        for (int i = 0; i < lines.Length; i++) dur[i] = voice ? total * lines[i].Length / chars : 2.5f + lines[i].Length * 0.06f;
        bool skipped = false;
        ui.Cinematic(lines, dur, () => skipped = true);
        AudioFx.Music("explore");

        // Vista lejana: más plano de corte y menos niebla durante la cinemática
        var camera = CameraRig.Cam;
        float far0 = camera.farClipPlane, fogS0 = RenderSettings.fogStartDistance, fogE0 = RenderSettings.fogEndDistance;
        camera.farClipPlane = 2600f;
        var cull0 = camera.layerCullDistances;
        camera.layerCullDistances = new float[32];   // en la cinemática se ve todo, también de lejos
        RenderSettings.fogStartDistance = 400f;
        RenderSettings.fogEndDistance = 2200f;

        float fov0 = camera.fieldOfView;
        var cine = new GameObject("Cinemática").transform;

        // Lord Downtime, colosal, en el abismo al norte del reino (asoma por detrás de su castillo)
        var lordRoot = new GameObject("Lord (cinemática)").transform;
        lordRoot.SetParent(cine, false);
        lordRoot.position = new Vector3(0, -340f, 300f);
        lordRoot.rotation = Quaternion.Euler(0, 180f, 0);
        var lord = MonsterModel.Spawn("Quaternius/Bosses/Knight_Golden_Male", lordRoot, 190f, new Color(0.3f, 0.02f, 0.08f));
        VFX.Glow(lordRoot, new Color(1f, 0.1f, 0.2f, 0.45f), 260f, new Vector3(0, 120f, 0));
        // Corona de cristales oscuros girando sobre su cabeza
        var crown = Geo.Pivot(lordRoot, "Corona", new Vector3(0, 205f, 0));
        Material crownMat = Mat.Toon(new Color(1f, 0.2f, 0.18f), 0, new Color(1f, 0.15f, 0.1f));
        for (int i = 0; i < 10; i++)
        {
            float a = i * 36f * Mathf.Deg2Rad;
            var cr = Geo.Pivot(crown, "Cristal", new Vector3(Mathf.Sin(a) * 42f, (i % 2) * 6f, Mathf.Cos(a) * 42f));
            Geo.PyramidObj(cr, Vector3.zero, new Vector3(7f, 13f, 7f), crownMat);
            Geo.PyramidObj(cr, Vector3.zero, new Vector3(7f, 13f, 7f), crownMat, new Vector3(180f, 0, 0));
        }
        crown.gameObject.AddComponent<Spinner>().speed = new Vector3(0, 30f, 0);
        lordRoot.gameObject.SetActive(false);
        Vector3 lordHead = new Vector3(0, 120f, 300f);

        // Los Núcleos de Servicio: un cristal y un haz de luz sobre cada región
        Color[] svc = { Story.S3Color, Story.EC2Color, Story.LambdaColor, Story.DynamoColor, Story.CloudFrontColor, Story.IAMColor };
        var cores = new GameObject[svc.Length];
        for (int k = 0; k < svc.Length; k++)
        {
            Vector3 gp = World.Ground(Story.Regions[k].center);
            var core = new GameObject("Núcleo").transform;
            core.SetParent(cine, false);
            core.position = gp;
            Color c = Color.Lerp(svc[k], Color.white, 0.25f);
            Geo.Cyl(core, new Vector3(0, 230f, 0), new Vector3(5f, 190f, 5f), Mat.FXInstance(new Color(c.r, c.g, c.b, 0.34f), Mat.Solid)).AddComponent<Pulse>();
            var gem = Geo.Pivot(core, "Cristal", new Vector3(0, 48f, 0));
            Material gm = Mat.Toon(c, 0, c * 0.9f);
            Geo.PyramidObj(gem, Vector3.zero, new Vector3(11f, 15f, 11f), gm);
            Geo.PyramidObj(gem, Vector3.zero, new Vector3(11f, 15f, 11f), gm, new Vector3(180f, 0, 0));
            gem.gameObject.AddComponent<Spinner>().speed = new Vector3(0, 50f, 0);
            VFX.Glow(core, new Color(c.r, c.g, c.b, 0.5f), 60f, new Vector3(0, 48f, 0));
            cores[k] = core.gameObject;
        }
        GameObject codyBeam = null;

        Vector3 cody = player.transform.position, f = player.transform.forward, side = Vector3.Cross(Vector3.up, f);
        float plaza = World.Height(0, -100);   // altura del suelo en la plaza de la Villa Bucket
        var shots = new[]
        {
            // 0 El reino flotante al amanecer   1 Los núcleos   2 La paz de la Villa Bucket
            new[] { new Vector3(-660, 300, -580), new Vector3(-430, 190, -560), new Vector3(0, 10, 0) },
            new[] { new Vector3(120, 95, -190), new Vector3(-110, 120, -120), new Vector3(0, 35, 10) },
            // La cámara baja entre los tejados hasta la fuente de la plaza, con los aldeanos a la vista
            new[] { new Vector3(1, plaza + 11f, -66), new Vector3(-3, plaza + 4.2f, -82), new Vector3(0, plaza + 3f, -100) },
            // 3 Lord Downtime se alza tras su castillo   4 Apaga los núcleos   5 Sus generales   6 Cody
            new[] { new Vector3(95, 38, 55), new Vector3(-30, 62, 92), new Vector3(0, 95, 300) },
            new[] { new Vector3(-60, 210, -200), new Vector3(40, 240, -130), new Vector3(0, 10, 90) },
            new[] { new Vector3(-170, 95, -40), new Vector3(170, 95, 20), new Vector3(0, 0, 60) },
            new[] { cody + f * 15f + side * 7f + Vector3.up * 9f, cody + f * 4.2f + side * 1.2f + Vector3.up * 2.2f, cody + Vector3.up * 1.3f },
        };
        float[] hourA = { 6.3f, 7.1f, 8.2f, 9.5f, 9.5f, 9.5f, 6.5f }, hourB = { 7.1f, 8.2f, 9.5f, 9.5f, 9.5f, 9.5f, 7.2f };
        float[] doomA = { 0f, 0f, 0f, 0f, 1f, 1f, 0.9f }, doomB = { 0f, 0f, 0f, 1f, 1f, 1f, 0.15f };
        float[] fovA = { 48f, 60f, 55f, 74f, 62f, 62f, 58f }, fovB = { 58f, 60f, 50f, 66f, 62f, 62f, 46f };
        for (int s = 0; s < shots.Length && !skipped; s++)
        {
            Vector3 from = shots[s][0], to = shots[s][1], look = shots[s][2];
            float t = 0f, fx = 0f, len = Mathf.Max(2f, dur[Mathf.Min(s, dur.Length - 1)]);
            int strike = 0;
            bool card = false;
            if (s == 0) ui.CinematicCard("NUBARIA", "El reino sobre las nubes", new Color(1f, 0.86f, 0.5f), Mathf.Min(4.5f, len * 0.6f));
            if (s == 1) for (int k = 0; k < 6; k++) VFX.Pillar(World.Ground(Story.Regions[k].center), svc[k], 60f);
            if (s == 3) { lordRoot.gameObject.SetActive(true); AudioFx.Music("final"); }
            if (s == 6)
            {
                lordRoot.gameObject.SetActive(false);
                AudioFx.Music("village");
                codyBeam = Geo.Cyl(cine, cody, new Vector3(1.4f, 0.1f, 1.4f), Mat.FXInstance(new Color(1f, 0.75f, 0.25f, 0.55f), Mat.Solid));
            }
            while (t < 1f && !skipped)
            {
                t += Time.unscaledDeltaTime / len;
                float e = t * t * (3f - 2f * t);
                Vector3 pos = Vector3.Lerp(from, to, e);
                DayNight.CinematicHour = Mathf.Lerp(hourA[s], hourB[s], t);
                DayNight.Doom = Mathf.Lerp(doomA[s], doomB[s], Mathf.Clamp01(t * 1.6f));
                camera.fieldOfView = Mathf.Lerp(fovA[s], fovB[s], e);
                fx -= Time.unscaledDeltaTime;
                if (s == 3)
                {
                    // Surge del abismo entre rayos, se alza sobre su castillo y ruge
                    lordRoot.position = new Vector3(0, Mathf.Lerp(-340f, -70f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t * 1.5f), 2f)), 300f);
                    if (t > 0.5f && strike == 0)
                    {
                        strike = 1;
                        AudioFx.Play("roar", 1f);
                        CameraRig.Shake(1.2f);
                        if (lord != null) lord.Attack();
                        VFX.Ring(new Vector3(0, 40f, 240f), new Color(1f, 0.15f, 0.15f), 260f, 2.2f);
                        VFX.Flash(lordHead, new Color(1f, 0.2f, 0.2f), 220f, 0.6f);
                    }
                    if (t > 0.5f && !card)
                    {
                        card = true;
                        ui.CinematicCard("LORD DOWNTIME", "El Señor de la Gran Caída", new Color(1f, 0.25f, 0.22f), Mathf.Min(4f, len * 0.45f));
                    }
                    look = Vector3.Lerp(look, lordRoot.position + Vector3.up * 175f, 0.5f);
                }
                if (s == 6 && codyBeam != null)
                {
                    // La chispa de Cody: un haz dorado que sube hasta el cielo
                    float h = Mathf.Lerp(0.1f, 110f, Mathf.Clamp01((t - 0.35f) * 2.2f));
                    codyBeam.transform.localScale = new Vector3(1.4f, h, 1.4f);
                    codyBeam.transform.position = cody + Vector3.up * h;
                    if (t > 0.6f && !card)
                    {
                        card = true;
                        ui.CinematicCard("AWS QUEST", "Las Crónicas de Cody", new Color(1f, 0.6f, 0.1f), Mathf.Max(2.5f, len * 0.38f));
                        VFX.Ring(cody + Vector3.up * 0.2f, new Color(1f, 0.8f, 0.3f), 40f, 1.6f);
                    }
                }
                if (fx <= 0f)
                {
                    if (s == 0 || s == 1)
                    {
                        // Los núcleos laten uno tras otro
                        fx = s == 0 ? 1.1f : 0.8f;
                        Vector3 gp = World.Ground(Story.Regions[strike % svc.Length].center);
                        VFX.Ring(gp + Vector3.up * 2f, svc[strike % svc.Length], 46f, 1.4f);
                        strike++;
                    }
                    else if (s == 2)
                    {
                        // Luces doradas flotando sobre la villa en paz
                        fx = 0.45f;
                        VFX.Burst(new Vector3(UnityEngine.Random.Range(-16f, 16f), plaza + UnityEngine.Random.Range(1.5f, 6f), -98f + UnityEngine.Random.Range(-14f, 12f)), new Color(1f, 0.9f, 0.5f), 10, 1.5f, 0.5f, 2.6f, -0.12f);
                    }
                    else if (s == 3)
                    {
                        // Rayos rojos y brasas alrededor del coloso
                        fx = 0.32f;
                        Vector3 top = lordRoot.position + new Vector3(UnityEngine.Random.Range(-120f, 120f), 330f, UnityEngine.Random.Range(-40f, 40f));
                        Vector3 bottom = new Vector3(UnityEngine.Random.Range(-90f, 90f), 20f, 200f + UnityEngine.Random.Range(0f, 60f));
                        VFX.Lightning(top, bottom, new Color(1f, 0.2f, 0.2f), 3f);
                        VFX.Burst(new Vector3(UnityEngine.Random.Range(-70f, 70f), 10f, 250f), new Color(1f, 0.4f, 0.15f), 26, 34f, 5f, 2.4f, -0.8f);
                        if (t > 0.2f) AudioFx.Play("zap", 0.35f);
                        CameraRig.Shake(0.25f);
                    }
                    else if (s == 4)
                    {
                        // Un rayo a cada Núcleo de Servicio: su luz se apaga
                        fx = Mathf.Max(0.5f, len / (svc.Length + 2.5f));
                        int k = strike % svc.Length;
                        Vector3 hit = World.Ground(Story.Regions[k].center);
                        VFX.Lightning(lordHead, hit + Vector3.up * 48f, new Color(1f, 0.15f, 0.2f), 5f);
                        VFX.Burst(hit + Vector3.up * 48f, svc[k], 50, 30f, 4f, 1.4f, 0.6f);
                        VFX.Burst(hit, new Color(1f, 0.3f, 0.2f), 30, 18f, 2f, 1f);
                        VFX.Ring(hit + Vector3.up * 2f, new Color(0.9f, 0.1f, 0.12f), 60f, 1.2f);
                        VFX.Pillar(hit, new Color(0.2f, 0.05f, 0.08f), 50f);
                        if (strike < cores.Length && cores[k] != null) { Destroy(cores[k]); cores[k] = null; }
                        AudioFx.Play("zap", 0.7f);
                        AudioFx.Play("slam", 0.4f);
                        CameraRig.Shake(0.6f);
                        strike++;
                    }
                    else if (s == 5)
                    {
                        // Los generales caen sobre sus regiones
                        fx = 0.8f;
                        var boss = Story.Bosses[strike % (Story.Bosses.Length - 1)];
                        Vector3 hit = World.Ground(boss.arena);
                        VFX.Lightning(hit + Vector3.up * 120f, hit, boss.color + new Color(0.3f, 0.1f, 0.1f), 3.5f);
                        VFX.Burst(hit, boss.color, 34, 18f, 2.2f, 1.2f);
                        VFX.Ring(hit, boss.color, 34f, 1f);
                        VFX.Pillar(hit, boss.color, 70f);
                        AudioFx.Play("slam", 0.5f);
                        CameraRig.Shake(0.35f);
                        strike++;
                    }
                    else if (s == 6) { fx = 99f; VFX.Pillar(cody, Story.AwsOrange, 12f); AudioFx.Play("idea", 0.8f); }
                    else fx = 1f;
                }
                cam.transform.position = pos;
                cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(look - pos),
                                                          t < 0.04f ? 1f : Time.unscaledDeltaTime * 3f);
                yield return null;
            }
        }
        AudioFx.StopVoice();
        Destroy(cine.gameObject);
        DayNight.Doom = 0f;
        DayNight.CinematicHour = 10f;
        DayNight.Hour = 8f;
        camera.fieldOfView = fov0;
        camera.farClipPlane = far0;
        camera.layerCullDistances = cull0;
        RenderSettings.fogStartDistance = fogS0;
        RenderSettings.fogEndDistance = fogE0;
        ui.EndCinematic();
        cam.cinematic = false;
        cam.SnapBehind();
        CinematicActive = false;
        AudioFx.Music("village");
        done();
    }

    /// <summary>
    /// Final: la tormenta se disipa sobre el castillo, los Núcleos de Servicio se reencienden, el reino vuelve a brillar,
    /// la Villa Bucket lo celebra con fuegos artificiales y Cody despierta de nuevo en la plaza del pueblo.
    /// </summary>
    System.Collections.IEnumerator Ending()
    {
        CinematicActive = true;
        cam.cinematic = true;
        cam.focus = null;
        ui.ShowHud(false);
        var lines = Story.Epilogue;
        bool voice = AudioFx.Voice("epilogo_0");
        float total = voice ? AudioFx.VoiceLength : 0f;
        int chars = 0;
        foreach (var l in lines) chars += l.Length;
        var dur = new float[lines.Length];
        for (int i = 0; i < lines.Length; i++) dur[i] = voice ? total * lines[i].Length / chars : 2.5f + lines[i].Length * 0.06f;
        bool skipped = false;
        ui.Cinematic(lines, dur, () => skipped = true);
        AudioFx.Music("village");

        var camera = CameraRig.Cam;
        float far0 = camera.farClipPlane, fogS0 = RenderSettings.fogStartDistance, fogE0 = RenderSettings.fogEndDistance, fov0 = camera.fieldOfView;
        camera.farClipPlane = 2600f;
        var cull0 = camera.layerCullDistances;
        camera.layerCullDistances = new float[32];
        RenderSettings.fogStartDistance = 400f;
        RenderSettings.fogEndDistance = 2200f;
        var cine = new GameObject("Cinemática final").transform;

        // Cody vuelve a la plaza de la Villa Bucket, de cara a la fuente
        Vector3 home = World.Ground(Story.StartPos);
        player.Teleport(home);
        player.transform.rotation = Quaternion.LookRotation(Vector3.back);
        player.hp = player.MaxHp;

        // La corona de corrupción sigue sobre el castillo hasta que estalla en el primer plano
        if (World.KeepCrown != null) World.KeepCrown.SetActive(true);
        Vector3 crown = World.Ground(0, 191) + Vector3.up * 74f;

        Color[] svc = { Story.S3Color, Story.EC2Color, Story.LambdaColor, Story.DynamoColor, Story.CloudFrontColor, Story.IAMColor };
        Color[] party = { new Color(1f, 0.8f, 0.3f), new Color(0.4f, 0.9f, 1f), new Color(1f, 0.45f, 0.75f), new Color(0.55f, 1f, 0.5f), new Color(1f, 0.55f, 0.2f), new Color(0.75f, 0.55f, 1f) };
        Action<int> lightCore = k =>
        {
            Vector3 gp = World.Ground(Story.Regions[k].center);
            var core = new GameObject("Núcleo").transform;
            core.SetParent(cine, false);
            core.position = gp;
            Color c = Color.Lerp(svc[k], Color.white, 0.25f);
            Geo.Cyl(core, new Vector3(0, 230f, 0), new Vector3(5f, 190f, 5f), Mat.FXInstance(new Color(c.r, c.g, c.b, 0.34f), Mat.Solid)).AddComponent<Pulse>();
            var gem = Geo.Pivot(core, "Cristal", new Vector3(0, 48f, 0));
            Material gm = Mat.Toon(c, 0, c * 0.9f);
            Geo.PyramidObj(gem, Vector3.zero, new Vector3(11f, 15f, 11f), gm);
            Geo.PyramidObj(gem, Vector3.zero, new Vector3(11f, 15f, 11f), gm, new Vector3(180f, 0, 0));
            gem.gameObject.AddComponent<Spinner>().speed = new Vector3(0, 50f, 0);
            VFX.Glow(core, new Color(c.r, c.g, c.b, 0.5f), 60f, new Vector3(0, 48f, 0));
            VFX.Pillar(gp, c, 70f);
            VFX.Ring(gp + Vector3.up * 2f, c, 60f, 1.6f);
            VFX.Burst(gp + Vector3.up * 48f, c, 50, 30f, 4f, 1.6f, 0.4f);
            AudioFx.Play("magic", 0.6f);
        };
        Action<Vector3, float> firework = (p, size) =>
        {
            Color c = party[UnityEngine.Random.Range(0, party.Length)];
            VFX.Burst(p, c, 60, 15f * size, 0.9f * size, 1.8f, 0.4f);
            VFX.Burst(p, Color.Lerp(c, Color.white, 0.6f), 24, 7f * size, 0.6f * size, 1.3f, 0.3f);
            VFX.Flash(p, c, 16f * size, 0.4f);
            AudioFx.Play("shoot", 0.25f);
        };

        var shots = new[]
        {
            // 0 El castillo: la corrupción estalla   1 Los núcleos se reencienden   2 El reino en línea
            new[] { new Vector3(70, 48, 78), new Vector3(-26, 66, 96), new Vector3(0, 78, 191) },
            new[] { new Vector3(-60, 210, -200), new Vector3(40, 240, -130), new Vector3(0, 10, 90) },
            new[] { new Vector3(120, 95, -190), new Vector3(-110, 120, -120), new Vector3(0, 35, 10) },
            // 3 Fiesta en la Villa Bucket   4 Cody en la plaza
            new[] { new Vector3(46, home.y + 20f, -50), new Vector3(26, home.y + 11f, -68), new Vector3(0, home.y + 15f, -106) },
            new[] { home + new Vector3(7, 9, -15), home + new Vector3(3.2f, 2.4f, -4.4f), home + Vector3.up * 1.3f },
        };
        float[] hourA = { 9.5f, 9.8f, 10.4f, 17.3f, 17.9f }, hourB = { 9.8f, 10.4f, 11f, 17.9f, 18.3f };
        float[] doomA = { 1f, 0.2f, 0f, 0f, 0f }, doomB = { 0.2f, 0f, 0f, 0f, 0f };
        float[] fovA = { 70f, 62f, 60f, 55f, 58f }, fovB = { 62f, 62f, 56f, 50f, 46f };
        bool purified = false;
        for (int s = 0; s < shots.Length && !skipped; s++)
        {
            Vector3 from = shots[s][0], to = shots[s][1], look = shots[s][2];
            float t = 0f, fx = 0.3f, len = Mathf.Max(2.5f, dur[Mathf.Min(s, dur.Length - 1)]);
            int n = 0;
            bool card = false;
            float dance = 0f;
            while (t < 1f && !skipped)
            {
                t += Time.unscaledDeltaTime / len;
                float e = t * t * (3f - 2f * t);
                Vector3 pos = Vector3.Lerp(from, to, e);
                DayNight.CinematicHour = Mathf.Lerp(hourA[s], hourB[s], t);
                DayNight.Doom = Mathf.Lerp(doomA[s], doomB[s], s == 0 ? Mathf.Clamp01((t - 0.3f) * 1.7f) : t);
                camera.fieldOfView = Mathf.Lerp(fovA[s], fovB[s], e);
                fx -= Time.unscaledDeltaTime;
                if (s == 0)
                {
                    if (!purified && t > 0.3f)
                    {
                        // El cristal de corrupción estalla en luz dorada y la tormenta se abre
                        purified = true;
                        World.Purify();
                        VFX.Flash(crown, new Color(1f, 0.9f, 0.6f), 160f, 0.7f);
                        VFX.Burst(crown, new Color(1f, 0.3f, 0.25f), 90, 46f, 3.5f, 1.8f, 0.9f);
                        VFX.Burst(crown, new Color(1f, 0.85f, 0.4f), 70, 30f, 3f, 2.2f, -0.2f);
                        VFX.Ring(World.Ground(0, 175) + Vector3.up * 3f, new Color(1f, 0.85f, 0.4f), 240f, 2.6f);
                        VFX.Pillar(World.Ground(0, 191), new Color(1f, 0.9f, 0.5f), 150f);
                        AudioFx.Play("boss_down", 0.8f);
                        CameraRig.Shake(1f);
                    }
                    if (t > 0.45f && !card)
                    {
                        card = true;
                        ui.CinematicCard("LA TORMENTA SE DISIPA", "Lord Downtime ha caído", new Color(1f, 0.86f, 0.5f), Mathf.Min(4f, len * 0.5f));
                    }
                    if (fx <= 0f && purified) { fx = 0.5f; VFX.Burst(crown + UnityEngine.Random.insideUnitSphere * 30f, new Color(1f, 0.9f, 0.55f), 16, 8f, 2f, 2f, -0.3f); }
                }
                else if (s == 1)
                {
                    // Un núcleo tras otro vuelve a encenderse
                    if (fx <= 0f && n < svc.Length) { fx = Mathf.Max(0.45f, len / (svc.Length + 1.5f)); lightCore(n); n++; }
                }
                else if (s == 2)
                {
                    while (n < svc.Length) { lightCore(n); n++; }   // por si el plano anterior fue muy corto
                    if (!card && t > 0.15f)
                    {
                        card = true;
                        ui.CinematicCard("99,99 %", "Nubaria vuelve a estar en línea", new Color(0.55f, 1f, 0.7f), Mathf.Min(4.5f, len * 0.6f));
                        AudioFx.Victory();
                    }
                    if (fx <= 0f)
                    {
                        fx = 0.7f;
                        int k = UnityEngine.Random.Range(0, svc.Length);
                        VFX.Ring(World.Ground(Story.Regions[k].center) + Vector3.up * 2f, svc[k], 46f, 1.4f);
                    }
                }
                else
                {
                    // Fuegos artificiales sobre la villa y Cody celebrando en la plaza
                    if (fx <= 0f)
                    {
                        fx = s == 3 ? 0.28f : 0.4f;
                        Vector3 sky = s == 3
                            ? new Vector3(UnityEngine.Random.Range(-40f, 40f), home.y + UnityEngine.Random.Range(18f, 36f), -112f + UnityEngine.Random.Range(-26f, 14f))
                            : home + new Vector3(UnityEngine.Random.Range(-20f, 20f), UnityEngine.Random.Range(9f, 20f), UnityEngine.Random.Range(10f, 34f));
                        firework(sky, s == 3 ? 2.2f : 1.3f);
                    }
                    dance -= Time.unscaledDeltaTime;
                    if (dance <= 0f && player.rig != null && !player.rig.Busy) { dance = 3.2f; player.rig.PlayEmote(n % 2 == 0 ? 4 : 2); n++; }
                    if (s == 4 && !card && t > 0.35f)
                    {
                        card = true;
                        ui.CinematicCard("FIN", "Gracias por jugar AWS Quest: Las Crónicas de Cody", new Color(1f, 0.6f, 0.1f), Mathf.Max(3f, len * 0.6f));
                        VFX.Ring(home + Vector3.up * 0.2f, new Color(1f, 0.8f, 0.3f), 30f, 1.6f);
                    }
                }
                cam.transform.position = pos;
                cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(look - pos),
                                                          t < 0.04f ? 1f : Time.unscaledDeltaTime * 3f);
                yield return null;
            }
        }
        AudioFx.StopVoice();
        Destroy(cine.gameObject);
        World.Purify();
        DayNight.Doom = 0f;
        DayNight.CinematicHour = 10f;
        DayNight.Hour = 9f;
        camera.fieldOfView = fov0;
        camera.farClipPlane = far0;
        camera.layerCullDistances = cull0;
        RenderSettings.fogStartDistance = fogS0;
        RenderSettings.fogEndDistance = fogE0;
        ui.EndCinematic();
        ui.ShowHud(true);
        // De vuelta al juego, en la plaza del pueblo
        player.Teleport(home);
        player.transform.rotation = Quaternion.LookRotation(Vector3.back);
        cam.cinematic = false;
        cam.SnapBehind();
        CinematicActive = false;
        AudioFx.Music("village");
        RefreshMarkers();
        SaveNow();
        VFX.Pillar(home, new Color(1f, 0.85f, 0.4f), 14f);
        ui.Notice("¡Nubaria está a salvo!", "Has derrotado a Lord Downtime y la disponibilidad vuelve al 99,99 %.\n\nEstás de nuevo en la Villa Bucket. Sigue explorando: misiones secundarias, mazmorras, contratos de gremio, la Biblioteca de AWS y combinaciones por descubrir.", null);
    }

    void BeginPlay()
    {
        ui.ForgetTitle();
        if (!save.prologueSeen)
        {
            save.prologueSeen = true;
            if (!GameUI.Autopilot)
            {
                StartCoroutine(Intro(BeginPlay));
                return;
            }
        }
        if (string.IsNullOrEmpty(save.playerClass) && !purposeShown && !GameUI.Autopilot)
        {
            purposeShown = true;
            ui.Dialogue("Nubaria", new Color(0.4f, 0.5f, 0.85f), Story.Purpose, BeginPlay, "proposito");
            return;
        }
        if (string.IsNullOrEmpty(save.playerClass))
        {
            ui.ShowClassSelect(id =>
            {
                save.playerClass = id;
                player.rig.SetAccent(Story.Class(id).color);
                player.ResetStats();
                ui.BigText(Story.Class(id).name, Story.Class(id).perks);
                BeginPlay();
            });
            return;
        }
        ui.ShowHud(true);
        if (save.mainStage == 0 && !introStarted)
        {
            introStarted = true;
            {
                StartStage();
                if (Desktop) ui.Hint(0, "Teclado y ratón", "Muévete con W, A, S, D. Haz clic en el juego y el ratón moverá la cámara (Esc lo suelta). Clic izquierdo golpea, clic derecho patea, Espacio salta y E habla. Con H ves todas las teclas.");
                else ui.Hint(0, "Moverse", "Usa el joystick de la izquierda para caminar y arrastra el dedo en la mitad derecha para girar la cámara. Sigue la flecha dorada de la misión y el punto dorado del minimapa.");
            }
        }
        else if (save.mainStage == 0) StartStage();
        lastRegion = -2;
        AudioFx.Music("village");
    }

    void NewGame()
    {
        SaveData.Delete();
        SkipTitle = true;
        I = null;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitToTitle()
    {
        SaveNow();
        I = null;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ------------------------------------------------------------------ Bucle principal

    void Update()
    {
        float udt = Time.unscaledDeltaTime;
        if (Paused) Time.timeScale = 0f;
        else if (hitStop > 0f) { hitStop -= udt; Time.timeScale = 0.25f; }
        else Time.timeScale = 1f;

        Fps = Mathf.Lerp(Fps, 1f / Mathf.Max(0.0001f, udt), 0.05f);
        if (titleOpen)
        {
            // En el menú de inicio Cody saluda una y otra vez (la primera, con su voz)
            if (player != null && player.rig != null)
            {
                player.rig.unscaled = true;
                titleWave -= udt;
                if (titleWave <= 0f)
                {
                    titleWave = 6f;
                    player.rig.PlayEmote(0);
                    if (!titleGreeted) { titleGreeted = true; AudioFx.Voice("emote0_0"); }
                }
            }
            return;
        }
        if (player != null && player.rig != null && player.rig.unscaled) { player.rig.unscaled = false; player.rig.StopEmote(); titleWave = 1.2f; }
        save.playTime += Time.deltaTime;
        UpdateTutorial();
        ReadKeyboard();

        if (downTimer >= 0f)
        {
            downTimer += udt;
            if (downTimer > 1.8f && !ui.ModalOpen)
            {
                downTimer = -1f;
                ui.ShowDeath(Respawn);
            }
        }

        // Interacción contextual
        Interactable best = null;
        float bestD = float.MaxValue;
        Vector3 pp = player.transform.position;
        foreach (var it in Interactable.All)
        {
            if (it == null || !it.Available) continue;
            if (Mathf.Abs(it.transform.position.y - pp.y) > 8f) continue;
            float d = Vector3.Distance(new Vector3(pp.x, 0, pp.z), new Vector3(it.transform.position.x, 0, it.transform.position.z));
            if (d < it.range && d < bestD) { bestD = d; best = it; }
        }
        ui.SetInteract(Paused || !player.Alive ? null : best);

        tick -= Time.unscaledDeltaTime;
        if (tick <= 0f && !Paused)
        {
            tick = 0.4f;
            SlowUpdate();
        }
        saveTimer += udt;
        if (saveTimer > 12f) { saveTimer = 0f; SaveNow(); }
    }

    /// <summary>Último momento en que se usó un mando (para ocultar los controles táctiles).</summary>
    public float PadTime = -100f;
    public bool PadActive { get { return Time.unscaledTime - PadTime < 15f; } }

    /// <summary>Mandos de Xbox y PlayStation (y cualquier mando compatible) con el Input System.</summary>
    Vector2 ReadGamepad()
    {
#if ENABLE_INPUT_SYSTEM
        var gp = UnityEngine.InputSystem.Gamepad.current;
        if (gp == null) return Vector2.zero;
        Vector2 move = gp.leftStick.ReadValue();
        Vector2 look = gp.rightStick.ReadValue();
        bool any = move.sqrMagnitude > 0.04f || look.sqrMagnitude > 0.04f;
        if (look.sqrMagnitude > 0.02f && !Paused) cam.dragInput += new Vector2(look.x * 170f, look.y * 110f) * Time.unscaledDeltaTime;

        if (gp.startButton.wasPressedThisFrame)
        {
            any = true;
            if (ui.ModalOpen && !titleOpen) ui.CloseModal();
            else if (!Paused) ui.OpenMenu(0);
        }
        if (ui.DialogueActive)
        {
            if (gp.buttonSouth.wasPressedThisFrame) { ui.AdvanceDialogue(); any = true; }
        }
        else if (!Paused)
        {
            // Distribución tipo Genshin: A saltar · X atacar · B rodar (mantener: correr) · Y interactuar
            if (gp.buttonSouth.wasPressedThisFrame) { player.Jump(); any = true; }
            if (gp.buttonWest.wasPressedThisFrame) { player.Attack(); any = true; }
            if (gp.buttonEast.wasPressedThisFrame) { player.Dodge(); padEastDown = Time.unscaledTime; any = true; }
            if (gp.buttonEast.isPressed && Time.unscaledTime - padEastDown > 0.35f && !player.sprinting && player.cap > 5f) player.sprinting = true;
            if (gp.buttonEast.wasReleasedThisFrame && player.sprinting && Time.unscaledTime - padEastDown > 0.35f) player.sprinting = false;
            if (gp.buttonNorth.wasPressedThisFrame) { if (ui.CurrentInteract != null) ui.CurrentInteract.Use(); else player.Kick(); any = true; }
            if (gp.rightShoulder.wasPressedThisFrame) { player.Cast(1); any = true; }
            if (gp.rightTrigger.wasPressedThisFrame) { player.Cast(2); any = true; }
            if (gp.leftShoulder.wasPressedThisFrame) { player.Cast(3); any = true; }
            if (gp.leftTrigger.wasPressedThisFrame) { player.Cast(4); any = true; }
            if (gp.dpad.up.wasPressedThisFrame) { player.Cast(5); any = true; }
            if (gp.dpad.down.wasPressedThisFrame) { player.UsePotion(); any = true; }
            if (gp.dpad.left.wasPressedThisFrame) { player.Emote(0); any = true; }
            if (gp.dpad.right.wasPressedThisFrame) { player.Cast(0); any = true; }
            if (gp.selectButton.wasPressedThisFrame) { ui.ToggleEmotes(); any = true; }
            if (gp.rightStickButton.wasPressedThisFrame || gp.leftStickButton.wasPressedThisFrame) { player.Ultimate(); any = true; }
        }
        if (any)
        {
            if (!PadActive) Toast("Mando conectado: A saltar · X atacar · B rodar (mantén: correr) · Y interactuar · Start menú");
            PadTime = Time.unscaledTime;
        }
        return move;
#else
        return Vector2.zero;
#endif
    }

    float padEastDown;
    public static Vector2 TestMove;   // solo para las pruebas automáticas: simula la palanca de movimiento

    void ReadKeyboard()
    {
        Vector2 move = ui.JoystickValue + ReadGamepad() + TestMove;
#if ENABLE_LEGACY_INPUT_MANAGER
        // W, A, S, D mueven a Cody; las flechas quedan para girar la cámara (ver CameraRig)
        move += new Vector2((Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f), (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f));
#endif
        player.moveInput = Paused ? Vector2.zero : Vector2.ClampMagnitude(move, 1f);
#if ENABLE_LEGACY_INPUT_MANAGER
        // Con una ventana o un diálogo abiertos (o jugando con mando o con los dedos) el ratón queda libre para pulsar botones
        if (Paused || PadActive || !MouseOk) ReleaseMouse();
        // Los diálogos se pasan con Espacio, Enter o E; las ventanas se cierran con Esc o Tab
        if (ui.DialogueActive)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E)) ui.AdvanceDialogue();
            return;
        }
        if (Paused)
        {
            if ((Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab)) && ui.ModalOpen && ui.ModalClosable) ui.CloseModal();
            return;
        }
        if (Input.GetKeyDown(KeyCode.M)) { ui.OpenMenu(1); return; }
        if (Input.GetKeyDown(KeyCode.I)) { ui.OpenMenu(2); return; }
        if (Input.GetKeyDown(KeyCode.H) || Input.GetKeyDown(KeyCode.F1)) { ui.ShowControls(); return; }
        if (Input.GetKeyDown(KeyCode.V) && VoiceChat.I != null) VoiceChat.I.Toggle();
        if (Input.GetKeyDown(KeyCode.T)) ui.ToggleEmotes();
        // Cada clic es un golpe; si se deja pulsado sin arrastrar, Cody sigue encadenando el combo
        if (MouseOk)
        {
            bool locked = MouseLook;
            if (Input.GetMouseButtonDown(0))
            {
                clickAttack = locked || ClickOnGame();
                clickFrom = Input.mousePosition;
                // El primer clic sobre el juego captura el ratón: desde ahí mover el ratón mueve la cámara (Esc lo suelta)
                if (clickAttack && !locked && !PadActive) CaptureMouse();
            }
            if (!Input.GetMouseButton(0)) clickAttack = false;
            // Clic derecho: patada. Con el ratón suelto el botón derecho también gira la cámara arrastrando,
            // así que ahí solo cuenta como patada si no se arrastró
            if (Input.GetMouseButtonDown(1)) { rightOnGame = locked || ClickOnGame(); rightFrom = Input.mousePosition; if (locked) player.Kick(); }
            if (Input.GetMouseButtonUp(1) && rightOnGame && !locked && ((Vector2)Input.mousePosition - rightFrom).sqrMagnitude < 14f * 14f) player.Kick();
        }
        else clickAttack = false;
        bool swing = clickAttack && (Input.GetMouseButtonDown(0) || MouseLook || ((Vector2)Input.mousePosition - clickFrom).sqrMagnitude < 40f * 40f);
        if (Input.GetKeyDown(KeyCode.J) || swing) player.Attack();
        if (Input.GetKeyDown(KeyCode.Space)) player.Jump();
        if (Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.C)) player.Dodge();
        if (Input.GetKeyDown(KeyCode.LeftShift)) player.sprinting = player.cap > 5f;
        if (Input.GetKeyUp(KeyCode.LeftShift)) player.sprinting = false;
        if (Input.GetKeyDown(KeyCode.L)) player.Cast(0);
        if (Input.GetKeyDown(KeyCode.F)) player.Kick();
        for (int i = 1; i <= 5; i++) if (Input.GetKeyDown(KeyCode.Alpha0 + i)) player.Cast(i);
        if (Input.GetKeyDown(KeyCode.Q)) player.UsePotion();
        if (Input.GetKeyDown(KeyCode.R)) player.Ultimate();
        if (Input.GetKeyDown(KeyCode.E) && ui.CurrentInteract != null) ui.CurrentInteract.Use();
        if (Input.GetKeyDown(KeyCode.Escape) && MouseLook) { ReleaseMouse(); return; }   // Esc: primero suelta el ratón
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab)) ui.OpenMenu(0);
#endif
    }

    // ------------------------------------------------------------------ Entrenamiento interactivo

    int tutStep = -1, tutBase;
    float tutTimer, tutYaw;
    PracticeDummy tutDummy;
    PracticeBucket tutBucket;
    GameObject tutMarker;
    public bool TutorialActive { get { return tutStep >= 0; } }

    void StartTutorial()
    {
        Vector3 c = World.Ground(Story.TrainingGround);
        if (tutDummy == null) tutDummy = PracticeDummy.Create(c + new Vector3(-4f, 0, 7f));
        if (tutBucket == null) tutBucket = PracticeBucket.Create(c + new Vector3(5f, 0, 8f));
        tutBucket.gameObject.SetActive(false);
        save.ammo = Mathf.Max(save.ammo, 12);
        save.potions = Mathf.Max(save.potions, 1);
        save.spells |= 1;
        save.tutorial |= (1 << 0) | (1 << 2) | (1 << 3) | (1 << 6);
        TutorialStep(0);
    }

    void TutorialStep(int s)
    {
        int total = Story.TutorialSteps.GetLength(0);
        tutStep = s;
        tutTimer = 0f;
        if (tutMarker != null) Destroy(tutMarker);
        if (s >= total)
        {
            tutStep = -1;
            ui.TutorialPanel(null, null, null, 0, 0);
            if (tutDummy != null) Destroy(tutDummy.gameObject);
            if (tutBucket != null) Destroy(tutBucket.gameObject);
            CompleteStage();
            return;
        }
        ui.TutorialPanel(Story.TutorialSteps[s, 0], Desktop ? Story.TutorialStepsPc[s] : Story.TutorialSteps[s, 1], Story.TutorialSteps[s, 2], s, total);
        if (!AudioFx.Voice("tuto" + s + "_0")) AudioFx.Play("idea", 0.5f);
        Vector3 c = World.Ground(Story.TrainingGround);
        switch (s)
        {
            case 0:
                tutMarker = new GameObject("Marca");
                tutMarker.transform.position = c;
                VFX.Glow(tutMarker.transform, new Color(1f, 0.8f, 0.25f, 0.5f), 5f, Vector3.up * 0.3f);
                VFX.Pillar(c, new Color(1f, 0.8f, 0.25f), 10f);
                break;
            case 1: tutYaw = cam.yaw; break;
            case 2: tutBase = player.Jumps; break;
            case 3: tutBase = player.ComboFinishers; break;
            case 4: tutBase = player.Dodges; break;
            case 5:
                tutDummy.gameObject.SetActive(false);
                tutBucket.gameObject.SetActive(true);
                tutBucket.objects = 0;
                save.ammo = Mathf.Max(save.ammo, 6);
                VFX.Pillar(tutBucket.transform.position, Story.S3Color, 8f);
                break;
            case 6:
                tutBucket.gameObject.SetActive(false);
                tutDummy.gameObject.SetActive(true);
                tutBase = player.PotionsUsed;
                save.potions = Mathf.Max(save.potions, 1);
                player.hp = player.MaxHp * 0.4f;
                VFX.Burst(player.transform.position + Vector3.up, new Color(1f, 0.3f, 0.2f), 16, 5f, 0.4f, 0.6f);
                AudioFx.Play("hurt");
                CameraRig.Shake(0.3f);
                break;
        }
    }

    void UpdateTutorial()
    {
        if (tutStep < 0 || Paused) return;
        tutTimer += Time.deltaTime;
        // Que ningún paso se quede atascado: en el de curarse la vida no se recupera sola y siempre hay un Snapshot;
        // en el del bucket nunca faltan Objetos S3. Si aun así el jugador tarda, sale una pista y luego «Saltar paso».
        if (tutStep == 6 && player.PotionsUsed == tutBase)
        {
            player.hp = Mathf.Min(player.hp, player.MaxHp * 0.45f);
            if (save.potions < 1) save.potions = 1;
        }
        if (tutStep == 5 && save.ammo < 3) save.ammo = 6;
        ui.TutorialHelp(tutTimer, tutStep >= Story.TutorialHints.Length ? null : Desktop ? Story.TutorialHintsPc[tutStep] : Story.TutorialHints[tutStep]);
        bool done = false;
        Vector3 pp = player.transform.position;
        switch (tutStep)
        {
            case 0: done = Vector2.Distance(new Vector2(pp.x, pp.z), Story.TrainingGround) < 4f; break;
            case 1: done = Mathf.Abs(Mathf.DeltaAngle(cam.yaw, tutYaw)) > 60f; break;
            case 2: done = player.Jumps > tutBase; break;
            case 3: done = player.ComboFinishers > tutBase; break;
            case 4: done = player.Dodges > tutBase; break;
            case 5: done = tutBucket != null && tutBucket.objects >= 3; break;
            case 6: done = player.PotionsUsed > tutBase; break;
        }
        if (done && tutTimer > 0.8f)
        {
            AudioFx.Correct();
            VFX.Burst(pp + Vector3.up, new Color(1f, 0.85f, 0.3f), 24, 6f, 0.4f, 0.7f);
            Toast("¡Bien hecho! Paso completado");
            GiveXp(5);
            TutorialStep(tutStep + 1);
        }
    }

    /// <summary>Botón «Saltar paso» del entrenamiento (aparece si el jugador se queda atascado).</summary>
    public void TutorialSkipStep()
    {
        if (tutStep < 0) return;
        if (tutStep == 6) player.hp = player.MaxHp;
        Toast("Paso saltado: puedes practicarlo cuando quieras");
        TutorialStep(tutStep + 1);
    }

    /// <summary>Para las pruebas automáticas: completa el entrenamiento.</summary>
    public void SkipTutorial()
    {
        if (tutStep < 0) return;
        TutorialStep(Story.TutorialSteps.GetLength(0));
    }

    void SlowUpdate()
    {
        Vector3 pp = player.transform.position;

        GuideReminder();
        // Regiones: cartel de nombre y música
        int region = World.RegionAt(pp);
        if (region != lastRegion)
        {
            if (region >= 0 && lastRegion != -2) ui.RegionBanner(Story.Regions[region].name, Story.Regions[region].subtitle);
            lastRegion = region;
        }
        if ((boss == null || !boss.engaged || boss.Puppet) && !(BossSync.I != null && BossSync.I.Joined))
        {
            bool inVillage = Vector2.Distance(new Vector2(pp.x, pp.z), new Vector2(0, -100)) < 35f
                             || Vector2.Distance(new Vector2(pp.x, pp.z), new Vector2(-102, -42)) < 25f
                             || Vector2.Distance(new Vector2(pp.x, pp.z), new Vector2(54, -20)) < 22f;
            // Música: batalla si hay enemigos atacando; si no, la de la aldea o la de la región en la que estás
            bool inBattle = Time.time - Enemy.LastCombat < 5f && Time.time > 5f;
            string regionTrack = region >= 0 && region < RegionTracks.Length ? RegionTracks[region] : "explore";
            AudioFx.Music(DungeonActive ? "boss" : inBattle ? "battle" : inVillage ? "village" : regionTrack);
            AudioFx.Prepare("battle");
        }

        // Torres Route 53
        for (int i = 0; i < World.Towers.Length; i++)
        {
            if ((save.towers & (1 << i)) != 0) continue;
            if (Vector3.Distance(pp, World.Ground(Story.Towers[i])) < 10f)
            {
                save.towers |= 1 << i;
                World.ActivateTower(i);
                VFX.Pillar(World.Ground(Story.Towers[i]), new Color(0.7f, 0.45f, 1f), 14f);
                AudioFx.Play("magic");
                Toast("Torre Route 53 activada: ya puedes viajar aquí.");
                GiveXp(25);
            }
        }

        // Misión de visita y puerta de la fortaleza
        var q = Quest;
        if (q.kind == QuestKind.Visit && Vector2.Distance(new Vector2(pp.x, pp.z), q.target) < q.amount) CompleteStage();
        if (q.kind == QuestKind.Gate && Vector2.Distance(new Vector2(pp.x, pp.z), Story.GatePos) < 12f) OpenGate();

        // Misión secundaria de cofres
        CheckChestSide();

        // Enemigos del mundo (aparecen cerca del jugador y desaparecen lejos)
        foreach (var s in slots)
        {
            float d = Vector3.Distance(pp, s.pos);
            if (s.enemy == null)
            {
                s.timer -= 0.4f;
                if (s.timer <= 0f && d < 95f && d > 22f && !DungeonActive)
                {
                    s.enemy = Enemy.Create(s.def, s.pos);
                    s.enemy.slot = slots.IndexOf(s);
                    s.timer = RespawnTime;
                }
            }
            else if (d > 135f && !s.enemy.isBoss)
            {
                Destroy(s.enemy.gameObject);
                s.enemy = null;
                s.timer = 0f;
            }
        }

        UpdateDungeon();
        MapUI.Reveal(pp);
        if (!save.squidDone && squid == null && Vector2.Distance(new Vector2(pp.x, pp.z), Story.LakeCenter) < Story.LakeRadius + 40f) SpawnSquid();
        if (player.swimming) ui.Hint(12, "Nadar", "¡Cody nada! Toca Saltar para bucear hasta el fondo y vuelve a tocarlo para subir. Cuidado con el aire.");
        Teammate = Net.I != null ? Net.I.NearbyTeammate(pp, 30f) : null;
        if (Net.I != null) Net.I.SendState();
        TutorialTriggers(pp);
    }

    /// <summary>Pausa de impacto. Solo en los golpes fuertes y muy corta: en los normales se notaba como un tirón.</summary>
    public void HitStop(float t) { if (t >= 0.06f) hitStop = Mathf.Max(hitStop, Mathf.Min(t, 0.09f) * 0.5f); }

    public static readonly string[] FpsNames = { "30", "60", "Máxima" };
    /// <summary>Límite de fotogramas (Ajustes > Fluidez). En celulares, 60 por defecto: es más estable que perseguir los 120.</summary>
    public static int FpsLevel
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("fpscap", Application.isMobilePlatform ? 1 : 2), 0, 2); }
        set { PlayerPrefs.SetInt("fpscap", Mathf.Clamp(value, 0, 2)); ApplyFps(); }
    }

    public static void ApplyFps()
    {
        int hz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
        QualitySettings.vSyncCount = 0;
        int level = FpsLevel;
        Application.targetFrameRate = level == 0 ? 30 : level == 1 ? 60 : Mathf.Clamp(hz <= 0 ? 60 : hz, 60, 120);
    }

    /// <summary>Se juega con teclado y ratón: computadora o versión web sin pantalla táctil en uso.</summary>
    bool clickAttack, rightOnGame;
    Vector2 clickFrom, rightFrom;

    /// <summary>El ratón está capturado y mueve la cámara, como en los juegos de PC. Lo captura un clic sobre el juego y lo suelta Esc.</summary>
#if UNITY_WEBGL && !UNITY_EDITOR
    // En el navegador la captura va por código propio: la de Unity enseña un aviso de error si el navegador la rechaza
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void MouseLockRequest();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void MouseLockExit();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern int MouseLockState();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern float MouseLockDX();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern float MouseLockDY();
    static int webFrame = -1;
    static bool webLocked;
    static Vector2 webDelta;

    static void PollWeb()
    {
        if (webFrame == Time.frameCount) return;
        webFrame = Time.frameCount;
        webLocked = MouseLockState() != 0;
        // Mismas unidades que los ejes "Mouse X" y "Mouse Y" de Unity: décimas de píxel, con Y hacia arriba
        webDelta = webLocked ? new Vector2(MouseLockDX(), -MouseLockDY()) * 0.1f : Vector2.zero;
    }

    public static bool MouseLook { get { PollWeb(); return webLocked; } }
    /// <summary>Movimiento del ratón capturado en este fotograma.</summary>
    public static Vector2 MouseDelta { get { PollWeb(); return webDelta; } }
    static void CaptureMouse() { MouseLockRequest(); }
    static void ReleaseMouse() { MouseLockExit(); }
#else
    public static bool MouseLook { get { return Cursor.lockState == CursorLockMode.Locked; } }
    /// <summary>Movimiento del ratón capturado en este fotograma.</summary>
    public static Vector2 MouseDelta { get { return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")); } }
    static void CaptureMouse() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

    static void ReleaseMouse()
    {
        if (Cursor.lockState == CursorLockMode.None) return;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
#endif
    static readonly System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult> clickHits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();

    /// <summary>
    /// Con ratón, cualquier clic izquierdo es un ataque, caiga donde caiga de la pantalla, salvo que
    /// acierte en un botón u otro control de la interfaz (que entonces hace lo suyo).
    /// </summary>
    static bool ClickOnGame()
    {
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es == null) return true;
        var ped = new UnityEngine.EventSystems.PointerEventData(es) { position = Input.mousePosition };
        clickHits.Clear();
        es.RaycastAll(ped, clickHits);
        if (clickHits.Count == 0) return true;
        var go = clickHits[0].gameObject;
        if (go.GetComponentInParent<CameraDrag>() != null) return true;
        return UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerClickHandler>(go) == null
            && UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerDownHandler>(go) == null
            && UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IDragHandler>(go) == null;
    }

    public static bool Desktop { get { return !Application.isMobilePlatform && Time.unscaledTime - lastTouch > 1f; } }

    static float lastTouch = -10f;
    /// <summary>Hay un ratón de verdad en uso (no dedos en una pantalla táctil).</summary>
    public static bool MouseOk
    {
        get
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount > 0) lastTouch = Time.unscaledTime;
            return Input.touchCount == 0 && Time.unscaledTime - lastTouch > 1f && !Application.isMobilePlatform;
#else
            return false;
#endif
        }
    }

    void TutorialTriggers(Vector3 pp)
    {
        if (ui.CurrentInteract is Chest)
            ui.Hint(1, "Cofres", "Toca el botón naranja «Abrir cofre». Los cofres dan créditos AWS, Objetos S3 (munición) y Snapshots EBS para curarte.");
        if (Unit.Nearest(pp, 14f) != null)
            ui.Hint(2, "Combate", "Toca «Atacar» varias veces: el tercer golpe es un giro de cola. «Rodar» te hace invulnerable un instante: úsalo cuando un enemigo brille antes de atacar.");
        if ((save.spells & 1) != 0 && save.mainStage >= 2)
            ui.Hint(3, "Lanzador de Objetos (S3)", "El botón verde S3 dispara Objetos S3 al enemigo más cercano. Cada disparo gasta munición: el número de abajo.");
        if (save.Count(save.spells) >= 2)
            ui.Hint(4, "Hechizos de servicios", "Cada servicio aprendido es un hechizo que gasta Capacidad (barra azul). Prueba a lanzar S3 y justo después λ: ¡es un combo con su propio diagrama de arquitectura!");
        if (player.Alive && player.hp < player.MaxHp * 0.35f && save.potions > 0)
            ui.Hint(6, "¡Poca vida!", "Toca el botón verde EBS para restaurar un Snapshot EBS y recuperar vida. Fuera de combate la vida también se regenera poco a poco.");
        if (save.towers != 0)
            ui.Hint(7, "Torres Route 53", "Las torres que activas te permiten viajar rápido: acércate a una y toca «Torre Route 53: viajar». Si caes, reapareces en la más cercana.");
        if (save.quizzesPassed >= 1)
            ui.Hint(8, "Códex y mapa", "En Menú > Códex puedes repasar los diagramas de cada servicio y combinación. En Menú > Mapa ves todo el reino, las torres y los jefes.");
        if (save.mainStage >= 5)
            ui.Hint(9, "Gremios y mazmorras", "En la Villa Bucket, la Maestra Certa te une a un gremio con contratos y rangos de certificación. Busca también los portales de mazmorra en el mapa.");
    }

    public void Toast(string msg) { if (ui != null && !titleOpen && !CinematicActive) ui.Toast(msg); }

    public void SaveNow()
    {
        save.fog = MapUI.Serialize();
        // En el menú de inicio Cody no está donde guardó: se conserva la posición de la partida
        if (!hasResume)
        {
            save.px = player.transform.position.x;
            save.pz = player.transform.position.z;
            save.hasPos = true;
        }
        save.Save();
    }

    // ------------------------------------------------------------------ Recompensas

    public void GiveXp(int amount)
    {
        save.xp += amount;
        bool leveled = false;
        while (save.xp >= SaveData.XpToNext(save.level))
        {
            save.xp -= SaveData.XpToNext(save.level);
            save.level++;
            leveled = true;
        }
        if (leveled)
        {
            player.ResetStats();
            VFX.Pillar(player.transform.position, new Color(1f, 0.85f, 0.3f), 12f);
            VFX.Ring(player.transform.position, new Color(1f, 0.85f, 0.3f), 8f, 0.8f);
            AudioFx.LevelUp();
            ui.BigText("¡NIVEL " + save.level + "!", "Vida, capacidad y poder aumentados");
            if (Net.I != null) Net.I.SendEvent("¡" + LeaderboardUI.PlayerName + " ha subido al nivel " + save.level + "!");
        }
    }

    public void GiveCredits(int amount)
    {
        if (amount <= 0) return;
        save.credits += amount;
        AudioFx.Play("coin", 0.5f);
    }

    void Reward(int credits, int xp, string extra = null)
    {
        GiveCredits(credits);
        GiveXp(xp);
        var parts = new List<string>();
        if (credits > 0) parts.Add("+" + credits + " créditos AWS");
        if (xp > 0) parts.Add("+" + xp + " XP");
        if (!string.IsNullOrEmpty(extra)) parts.Add(extra);
        if (parts.Count > 0) Toast(string.Join("   ·   ", parts.ToArray()));
    }

    // ------------------------------------------------------------------ Historia principal

    void StartStage()
    {
        var q = Quest;
        RefreshMarkers();
        save.stageKills = 0;
        if (q.kind == QuestKind.Boss) SpawnBossFor(q.arg);
        if (q.kind == QuestKind.Done && !save.epilogueSeen)
        {
            save.epilogueSeen = true;
            World.Purify();
            if (!GameUI.Autopilot) { StartCoroutine(Ending()); return; }
            ui.Dialogue("Nubaria", new Color(0.4f, 0.5f, 0.85f), Story.Epilogue, () =>
                ui.Notice("¡Has terminado la historia!", "Gracias por jugar AWS Quest: Las Crónicas de Cody.\n\nSigue explorando: misiones secundarias, mazmorras, contratos de gremio y combinaciones por descubrir.", null), "epilogo");
            return;
        }
        if (q.kind == QuestKind.Tutorial)
        {
            if (q.start != null && q.start.Length > 0) ui.Dialogue("Maestra Ada", Story.Npc("ada").color, q.start, null, "inicio" + save.mainStage);
            StartTutorial();
            ui.QuestUpdated(q.title);
            SaveNow();
            return;
        }
        if (q.start != null && q.start.Length > 0) ui.Dialogue("Cody", Cody.Skin, q.start, null, "inicio" + save.mainStage);
        ui.QuestUpdated(q.title);
        // Si el cofre de la misión ya se abrió antes, la misión no debe quedarse atascada
        if (q.kind == QuestKind.Chest && save.chests.Contains(0))
        {
            StartCoroutine(CompleteSoon("Ya habías abierto el cofre de la Maestra Ada: ¡misión cumplida!"));
            return;
        }
        SaveNow();
    }

    System.Collections.IEnumerator CompleteSoon(string msg)
    {
        yield return null;
        while (ui.DialogueActive) yield return null;
        Toast(msg);
        if (Quest.kind == QuestKind.Chest) CompleteStage();
    }

    void CompleteStage()
    {
        var q = Quest;
        if (q.kind == QuestKind.Done) return;
        save.mainStage++;
        AudioFx.Play("quest", 0.9f);
        Reward(q.credits, q.xp);
        string speaker = (q.kind == QuestKind.Talk || q.kind == QuestKind.Learn) && Story.Npc(q.arg) != null ? Story.Npc(q.arg).name : "Cody";
        Color color = Story.Npc(q.arg) != null ? Story.Npc(q.arg).color : Cody.Skin;
        if (q.kind == QuestKind.Tutorial) { speaker = "Maestra Ada"; color = Story.Npc("ada").color; }
        if (q.finish != null && q.finish.Length > 0)
            ui.Dialogue(speaker, color, q.finish, StartStage, "mision" + (save.mainStage - 1));
        else StartStage();
        SaveNow();
        LeaderboardUI.SyncNow();
    }

    void RefreshMarkers()
    {
        foreach (var kv in npcs)
        {
            string m = "";
            Color c = new Color(1f, 0.8f, 0.1f);
            var q = Quest;
            if ((q.kind == QuestKind.Talk || q.kind == QuestKind.Learn) && q.arg == kv.Key) m = "!";
            for (int s = 0; s < Story.Sides.Length; s++)
            {
                if (Story.Sides[s].giver != kv.Key) continue;
                if (save.sideState[s] == 0 && m == "") { m = "?"; c = new Color(0.5f, 0.85f, 1f); }
                if (save.sideState[s] == 2) { m = "!"; c = new Color(0.5f, 1f, 0.5f); }
            }
            if (kv.Key == "gremio" && save.contractKind >= 0 && save.contractProgress >= save.contractGoal) { m = "!"; c = new Color(0.5f, 1f, 0.5f); }
            kv.Value.SetMarker(m, c);
        }
    }

    public void TalkTo(Npc npc)
    {
        var def = npc.def;
        var q = Quest;
        AudioFx.Play("open", 0.5f);

        if (def.id == "billing") { ui.Dialogue(def.name, def.color, new[] { "¡Bienvenido, bienvenida! Aquí solo pagas por lo que compras. ¿Qué te llevas?" }, OpenShop, "billing_hola"); return; }
        if (def.id == "gremio") { ui.OpenGuild(); return; }

        if (q.kind == QuestKind.Talk && q.arg == def.id)
        {
            CompleteStage();
            if (q.arg == "ada")
            {
                save.spells |= 1 << 0;
                save.ammo += 30;
            }
            return;
        }
        if (q.kind == QuestKind.Learn && q.arg == def.id)
        {
            Lesson(def, q.amount);
            return;
        }
        for (int s = 0; s < Story.Sides.Length; s++)
        {
            var side = Story.Sides[s];
            if (side.giver != def.id) continue;
            if (save.sideState[s] == 0) { OfferSide(s, def); return; }
            if (save.sideState[s] == 2) { ClaimSide(s, def); return; }
            if (save.sideState[s] == 1)
            {
                ui.Dialogue(def.name, def.color, new[] { side.description + "  (" + SideProgressText(s) + ")" }, null);
                return;
            }
        }
        // Charla del personaje (con voz) y, a veces, además un consejo
        int ck = UnityEngine.Random.Range(0, def.chatter.Length);
        ui.Dialogue(def.name, def.color, new[] { def.chatter[ck] }, null, "charla_" + def.id + "_" + ck);
        if (UnityEngine.Random.value < 0.4f) ui.Dialogue(def.name, def.color, new[] { Story.Tips[UnityEngine.Random.Range(0, Story.Tips.Length)] }, null);
    }

    /// <summary>Lección de un servicio: explicación, diagrama y Prueba de Certificación (3 preguntas, 2 aciertos).</summary>
    void Lesson(NpcDef def, int service)
    {
        var info = GameData.Services[service];
        var lines = new List<string>(info.teach);
        lines.Add("Mira este diagrama: así se conecta " + info.serviceName + " con otros servicios.");
        ui.DialogueV("leccion" + service, def.name, def.color, lines.ToArray(), () =>
            ui.ShowLesson(service, () =>
                ui.DialogueV("prueba_" + def.id, def.name, def.color, new[] { "Ahora, la Prueba de Certificación: responde bien 2 de 3 preguntas." }, () =>
                    ui.Quiz("Prueba de Certificación: " + info.serviceName, PickQuestions(service, 3), 2, (passed, score) =>
                    {
                        if (!passed)
                        {
                            ui.DialogueV("casi_" + def.id, def.name, def.color, new[] { "Casi. Repasa lo que te conté y vuelve a hablar conmigo. ¡Tú puedes!" }, null);
                            return;
                        }
                        save.quizzesPassed++;
                        int spell = Story.SpellIndex(ServiceSpell[service]);
                        bool isNew = (save.spells & (1 << spell)) == 0;
                        save.spells |= 1 << spell;
                        if (service == 0) save.ammo += 20;
                        if (isNew || service == 0)
                            ui.BigText("¡Hechizo aprendido!", Story.Spells[spell].name + " (" + Story.Spells[spell].service + ")");
                        CompleteStage();
                    }))));
    }

    List<Question> PickQuestions(int service, int count)
    {
        var all = new List<Question>(GameData.Services[service].questions);
        Shuffle(all);
        return all.GetRange(0, Mathf.Min(count, all.Count));
    }

    List<Question> PickAnyQuestions(int count)
    {
        var all = new List<Question>();
        foreach (var s in GameData.Services) all.AddRange(s.questions);
        Shuffle(all);
        return all.GetRange(0, Mathf.Min(count, all.Count));
    }

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            var t = list[i]; list[i] = list[j]; list[j] = t;
        }
    }

    // ------------------------------------------------------------------ Misiones secundarias

    void OfferSide(int s, NpcDef def)
    {
        var side = Story.Sides[s];
        var lines = new List<string>(side.offer);
        lines.Add("Recompensa: " + side.rewardText + ".");
        ui.DialogueV("oferta" + s, def.name, def.color, lines.ToArray(), () =>
            ui.Confirm("Misión secundaria: " + side.title, side.description + "\n\nRecompensa: " + side.rewardText, "Aceptar", "Ahora no", () =>
            {
                save.sideState[s] = 1;
                save.sideProgress[s] = 0;
                save.tracked = s;   // la misión recién aceptada pasa a ser la que se sigue
                AudioFx.Play("quest", 0.7f);
                Toast("Misión aceptada: " + side.title);
                if (side.kind == SideKind.Quiz)
                {
                    ui.Quiz("Examen avanzado de IAM", PickQuestions(5, 5), 4, (passed, score) =>
                    {
                        if (passed) { save.sideState[s] = 2; save.quizzesPassed++; ClaimSide(s, def); }
                        else ui.Dialogue(def.name, def.color, new[] { score + " de 5. Necesitas 4. Vuelve cuando quieras repetirlo." }, null);
                    });
                    save.sideState[s] = save.sideState[s] == 1 ? 0 : save.sideState[s];
                }
                SpawnCollectibles(s);
                CheckChestSide();
                RefreshMarkers();
            }));
    }

    void ClaimSide(int s, NpcDef def)
    {
        var side = Story.Sides[s];
        save.sideState[s] = 3;
        ui.DialogueV("hecho" + s, def.name, def.color, side.done, () =>
        {
            string extra = null;
            if (!string.IsNullOrEmpty(side.armor) && !save.armors.Contains(side.armor))
            {
                save.armors.Add(side.armor);
                player.rig.SetArmor(save.armors);
                var a = Story.Armor(side.armor);
                ui.BigText("¡Nueva armadura!", a.name + ": " + a.description);
                player.hp = player.MaxHp;
            }
            if (side.ammo > 0) { save.ammo += side.ammo; extra = "+" + side.ammo + " Objetos S3"; }
            AudioFx.Victory();
            Reward(side.credits, side.xp, extra);
            RefreshMarkers();
            SaveNow();
        });
    }

    // ------------------------------------------------------------------ Misión seguida
    // El jugador elige qué misión sigue (la historia o una secundaria): el panel, la brújula, la flecha y el mapa
    // apuntan a ella.

    /// <summary>-1: la historia principal; 0 en adelante: esa misión secundaria (mientras no esté terminada).</summary>
    public int Tracked
    {
        get { int t = save.tracked; return t >= 0 && t < Story.Sides.Length && save.sideState[t] < 3 ? t : -1; }
    }

    public void TrackMission(int side)
    {
        save.tracked = side;
        AudioFx.Play("quest", 0.6f);
        SaveNow();
    }

    public string TrackTitle { get { int t = Tracked; return t < 0 ? Quest.title : Story.Sides[t].title; } }
    public bool TrackDone { get { return Tracked < 0 && Quest.kind == QuestKind.Done; } }

    public string TrackDesc
    {
        get
        {
            int t = Tracked;
            if (t < 0) return Quest.description + (Quest.kind == QuestKind.Kills ? "  (" + save.stageKills + "/" + Quest.amount + ")" : "");
            var side = Story.Sides[t];
            string giver = Story.Npc(side.giver).name;
            if (save.sideState[t] == 0) return "Habla con " + giver + " para aceptarla.";
            if (save.sideState[t] == 2) return "¡Hecha! Vuelve con " + giver + " a por tu recompensa.";
            return side.description + "  (" + SideProgressText(t) + ")";
        }
    }

    /// <summary>Qué hay que hacer ahora, paso a paso y con palabras sencillas (ventana «¿Qué hago ahora?»).</summary>
    public string TrackSteps
    {
        get
        {
            const string follow = "1. Sigue la flecha dorada del suelo (o la brújula del panel de misión) hasta el rayo de luz.\n";
            int t = Tracked;
            if (t >= 0)
            {
                var side = Story.Sides[t];
                string giver = Story.Npc(side.giver).name;
                if (save.sideState[t] == 0) return follow + "2. Acércate a " + giver + " y toca el botón naranja «Hablar» para aceptar la misión.";
                if (save.sideState[t] == 2) return follow + "2. Habla con " + giver + ": ya cumpliste, te dará la recompensa.";
                switch (side.kind)
                {
                    case SideKind.Collect: return follow + "2. Recoge cada objeto brillante acercándote y tocando el botón naranja. La flecha siempre apunta al más cercano.\n3. Cuando los tengas todos, vuelve con " + giver + ".";
                    case SideKind.Kills: return "1. Busca enemigos (los puntos rojos del minimapa).\n2. Derrótalos con la espada; rueda con el botón azul cuando brillen.\n3. Al completar la cuenta, vuelve con " + giver + ".";
                    case SideKind.Chests: return follow + "2. Abre cada cofre acercándote y tocando el botón naranja. La flecha te lleva al siguiente.\n3. Al completar la cuenta, vuelve con " + giver + ".";
                    case SideKind.Visit: return follow + "2. Llega a cada lugar marcado. Cuando los visites todos, vuelve con " + giver + ".";
                    default: return follow + "2. Habla con " + giver + " y responde sus preguntas: si fallas, puedes volver a intentarlo.";
                }
            }
            var q = Quest;
            string who = Story.Npc(q.arg) != null ? Story.Npc(q.arg).name : "el personaje";
            switch (q.kind)
            {
                case QuestKind.Talk: return follow + "2. Acércate a " + who + " y toca el botón naranja «Hablar».";
                case QuestKind.Tutorial: return "Sigue el panel de entrenamiento de arriba: el botón que hay que tocar tiene un aro y el rótulo «TOCA AQUÍ».\nSi un paso se te resiste, espera unos segundos: sale una pista y después el botón «Saltar paso».";
                case QuestKind.Chest: return follow + "2. Acércate al cofre y toca el botón naranja «Abrir».";
                case QuestKind.Kills: return follow + "2. Derrota " + q.amount + " enemigos (llevas " + save.stageKills + "): espada para golpear, botón azul para rodar y esquivar.\n3. Si te queda poca vida, usa el botón verde del frasco.";
                case QuestKind.Learn: return follow + "2. Habla con " + who + ": te explica el servicio con un diagrama, paso a paso (toca «Siguiente paso»).\n3. Al final responde tocando una caja del diagrama y aprueba la prueba de certificación.";
                case QuestKind.Boss: return follow + "2. Derrota al jefe: cuando brille va a atacar, rueda con el botón azul y contraataca después.\n3. Usa tus hechizos (botones de colores) y la Definitiva cuando esté cargada.";
                case QuestKind.Visit: return follow + "2. Solo tienes que llegar al lugar marcado.";
                case QuestKind.Gate: return follow + "2. Acércate a la puerta: se abre si ya tienes todo lo que pide la misión.";
                default: return "¡Completaste la historia! Puedes seguir con las misiones secundarias, las mazmorras, el gremio, el Coliseo y el Taller de Arquitectura (Menú > Misiones).";
            }
        }
    }

    float guideBest = float.MaxValue, guideSince, guideLast = -100f;
    string guideFor = "";

    /// <summary>Si pasas un rato sin acercarte al objetivo, un aviso recuerda hacia dónde ir.</summary>
    void GuideReminder()
    {
        if (player == null || TrackDone || Paused || TutorialActive || DungeonActive || CinematicActive || (boss != null && boss.engaged)) { guideSince = Time.time; return; }
        Vector3 to = TrackTarget - player.transform.position;
        to.y = 0f;
        float dist = to.magnitude;
        string key = TrackTitle + Tracked;
        if (key != guideFor) { guideFor = key; guideBest = dist; guideSince = Time.time; return; }
        if (dist < guideBest - 3f || dist < 14f) { guideBest = Mathf.Min(guideBest, dist); guideSince = Time.time; return; }
        if (Time.time - Enemy.LastCombat < 8f) { guideSince = Time.time; return; }
        if (Time.time - guideSince > 50f && Time.time - guideLast > 100f)
        {
            guideLast = guideSince = Time.time;
            guideBest = dist;
            Toast("¿No sabes a dónde ir? Sigue la flecha dorada: tu objetivo está a " + Mathf.RoundToInt(dist) + " m. Toca el panel de misión para ver los pasos.");
        }
    }

    /// <summary>A dónde apunta la flecha: el objetivo de la historia o, en una secundaria, lo pendiente más cercano.</summary>
    public Vector3 TrackTarget
    {
        get
        {
            int t = Tracked;
            if (t < 0) return World.Ground(Quest.target);
            var side = Story.Sides[t];
            if (save.sideState[t] == 1 && player != null)
            {
                Vector3 me = player.transform.position, best = Vector3.zero;
                float bestDist = float.MaxValue;
                foreach (var c in collectibles)
                    if (c != null && c.side == t && (c.transform.position - me).sqrMagnitude < bestDist) { bestDist = (c.transform.position - me).sqrMagnitude; best = c.transform.position; }
                if (side.kind == SideKind.Chests)
                    for (int i = 0; i < World.ChestSpots.Count; i++)
                        if (!save.chests.Contains(i) && (World.ChestSpots[i] - me).sqrMagnitude < bestDist) { bestDist = (World.ChestSpots[i] - me).sqrMagnitude; best = World.ChestSpots[i]; }
                if (bestDist < float.MaxValue) return best;
            }
            return World.Ground(Story.Npc(side.giver).pos);
        }
    }

    public float MainProgress { get { return Mathf.Clamp01(save.mainStage / (float)Mathf.Max(1, Story.Main.Length - 1)); } }

    public float SideProgress(int s)
    {
        if (save.sideState[s] >= 2) return 1f;
        if (save.sideState[s] == 0) return 0f;
        var side = Story.Sides[s];
        int prog = side.kind == SideKind.Chests ? save.chests.Count : save.sideProgress[s];
        return Mathf.Clamp01(prog / (float)Mathf.Max(1, side.amount));
    }

    string SideProgressText(int s)
    {
        var side = Story.Sides[s];
        int prog = side.kind == SideKind.Chests ? save.chests.Count : save.sideProgress[s];
        return Mathf.Min(prog, side.amount) + "/" + side.amount;
    }

    void SpawnCollectibles(int s)
    {
        var side = Story.Sides[s];
        if (side.points == null || save.sideState[s] != 1) return;
        for (int i = 0; i < side.points.Length; i++)
        {
            string key = side.id + i;
            if (save.collected.Contains(key)) continue;
            bool exists = false;
            foreach (var c in collectibles) if (c != null && c.key == key) exists = true;
            if (exists) continue;
            collectibles.Add(Collectible.Create(key, s, side.points[i], side.kind == SideKind.Visit,
                                                s == 0 ? new Color(0.4f, 0.75f, 1f) : new Color(0.3f, 0.9f, 0.85f)));
        }
    }

    public void Collect(Collectible c)
    {
        if (save.collected.Contains(c.key)) return;
        save.collected.Add(c.key);
        save.sideProgress[c.side]++;
        AudioFx.Play(c.pillar ? "magic" : "coin");
        c.Light();
        var side = Story.Sides[c.side];
        Toast(side.title + ": " + SideProgressText(c.side));
        if (save.sideProgress[c.side] >= side.amount && save.sideState[c.side] == 1)
        {
            save.sideState[c.side] = 2;
            Toast("¡Misión completada! Vuelve con " + Story.Npc(side.giver).name);
            AudioFx.Play("quest");
        }
        GiveXp(15);
        RefreshMarkers();
    }

    void CheckChestSide()
    {
        for (int s = 0; s < Story.Sides.Length; s++)
        {
            if (Story.Sides[s].kind != SideKind.Chests || save.sideState[s] != 1) continue;
            if (save.chests.Count >= Story.Sides[s].amount)
            {
                save.sideState[s] = 2;
                Toast("¡" + Story.Sides[s].title + " completada! Vuelve con " + Story.Npc(Story.Sides[s].giver).name);
                RefreshMarkers();
            }
        }
    }

    // ------------------------------------------------------------------ Cofres

    /// <summary>Añade un arma al inventario; si es la primera, la equipa.</summary>
    public void GiveWeapon(Weapons.WeaponDef w)
    {
        if (w == null || save.weapons.Contains(w.id)) return;
        bool first = save.weapons.Count == 0;
        save.weapons.Add(w.id);
        if (first) EquipWeapon(w.id);
        ui.Hint(14, "Armas de AWS", "¡Conseguiste un arma! Cada arma representa un servicio y tiene su propio efecto. Cámbiala en Menú > Equipo.");
    }

    public void EquipWeapon(string id)
    {
        if (id != "garras" && !save.weapons.Contains(id)) return;
        save.weapon = id;
        player.rig.SetWeapon(id);
        AudioFx.Play("magic", 0.5f);
        SaveNow();
    }

    /// <summary>Despliega una arquitectura del Taller: gasta sus cartas y da su mejora permanente.</summary>
    public bool Craft(int recipe)
    {
        if (!Crafting.CanCraft(save, recipe)) return false;
        var r = Crafting.Recipes[recipe];
        foreach (var c in r.cards) save.cards[Crafting.CardIndex(c)]--;
        save.crafted |= 1 << recipe;
        save.potions += r.potions;
        save.ammo += r.ammo;
        player.ResetStats();
        AudioFx.Play("magic");
        VFX.Pillar(player.transform.position, Story.AwsOrange, 14f);
        VFX.Ring(player.transform.position, Story.AwsOrange, 8f, 0.8f);
        GiveXp(60);
        SaveNow();
        ui.ShowDiagram(r.diagram, () => ui.BigText("¡Arquitectura desplegada!", r.name + "  ·  " + r.reward));
        return true;
    }

    public void OpenChest(Chest chest)
    {
        if (save.chests.Contains(chest.index)) return;
        save.chests.Add(chest.index);
        chest.PlayOpen();
        AudioFx.Play("chest");
        var rng = new System.Random(chest.index * 31 + 7);
        int region = World.RegionAt(chest.transform.position);
        int tier = region < 0 ? 1 : region + 1;
        int credits = 30 + tier * 25 + rng.Next(40);
        int ammo = 8 + rng.Next(10);
        int potions = rng.NextDouble() < 0.6 ? 1 : 0;
        if (chest.index == 0) { credits = 40; ammo = 10; potions = 2; }
        save.ammo += ammo;
        save.potions += potions;
        GiveCredits(credits);
        GiveXp(20 + tier * 5);
        string cards = Crafting.GiveCards(save, chest.index == 0 ? 2 : 1 + (rng.NextDouble() < 0.4 ? 1 : 0), rng);
        string loot = "+" + credits + " créditos   ·   +" + ammo + " Objetos S3" + (potions > 0 ? "   ·   +" + potions + " Snapshot EBS" : "") + "\nCartas: " + cards;
        // Armas: el primer cofre da la Espada Lambda; después, de vez en cuando
        Weapons.WeaponDef wd = chest.index == 0 && !save.weapons.Contains("lambda") ? Weapons.Get("lambda") : (rng.NextDouble() < 0.22 ? Weapons.Drop(save, rng, false) : null);
        if (wd != null) { GiveWeapon(wd); loot += "\nArma: " + wd.name + " (" + wd.rarity + ")"; }
        ui.Hint(10, "Taller de Arquitectura", "¡Conseguiste cartas de servicio! En Menú > Taller combínalas en arquitecturas reales de AWS (S3 + CloudFront = sitio web global) para mejoras permanentes.");
        ui.BigText("¡Cofre abierto!", loot);
        if (Quest.kind == QuestKind.Chest) CompleteStage();
        if (save.contractKind == 1) ContractProgress(1);
        CheckChestSide();
        SaveNow();
    }

    // ------------------------------------------------------------------ Enemigos y jefes

    // ------------------------------------------------------------------ Misiones en equipo

    public string Teammate { get; private set; }
    public int WorldKills { get; private set; }
    public int WorldGoal { get; private set; }
    float lastContribution = -9999f;
    int lastWorldToast;

    public void OnWorldProgress(int kills, int goal)
    {
        WorldKills = kills;
        WorldGoal = goal;
        if (kills / 25 != lastWorldToast / 25 && kills > 0) Toast("Incidente global: la comunidad lleva " + kills + "/" + goal + " bugs derrotados");
        lastWorldToast = kills;
    }

    public void OnWorldWin(int goal)
    {
        WorldKills = 0;
        bool helped = Time.unscaledTime - lastContribution < 900f;
        AudioFx.Victory();
        ui.BigText("¡Incidente global resuelto!", helped ? "La comunidad lo logró y tú ayudaste: +250 créditos" : "La comunidad de Nubaria derrotó " + goal + " bugs");
        if (helped) Reward(250, 250);
    }

    // ------------------------------------------------------------------ Lago: nadar, bucear y el calamar del fondo

    Enemy squid;
    bool diveHinted;

    /// <summary>Lee un fragmento de código de AWS (pergamino o libro) y lo guarda en el Códex.</summary>
    public void ReadScroll(int index)
    {
        bool first = !CodeScrolls.Found(save, index);
        save.scrolls |= 1 << index;
        AudioFx.Play("magic", 0.6f);
        ui.ShowScroll(CodeScrolls.All[index], null);
        if (first)
        {
            GiveXp(30);
            Toast("Fragmento de código guardado en el Códex (" + CodeScrolls.CountFound(save) + "/" + CodeScrolls.All.Length + ")  ·  +30 XP");
            ui.Hint(13, "Fragmentos de código", "Los pergaminos brillantes y los libros de las casas guardan código real de AWS. Los encontrados quedan en Menú > Códex con su explicación y su diagrama.");
        }
        SaveNow();
    }

    void SpawnSquid()
    {
        if (save.squidDone || squid != null) return;
        var def = new SpawnDef("Calamar del Cold Start", EnemyKind.Slime, new Color(0.45f, 0.2f, 0.75f), Story.LakeCenter, 6f, 1, 6);
        Enemy.ModelOverride = "Quaternius/Cute/Cthulhu";
        squid = Enemy.Create(def, World.Ground(Story.LakeCenter), 6);
        squid.requiresDive = true;
        squid.maxHp = squid.hp = squid.maxHp * 2.5f;
        squid.transform.localScale = Vector3.one * 2f;
        squid.isBoss = false;
        squid.gameObject.AddComponent<LakeLeash>();
    }

    public void OnDive()
    {
        if (diveHinted || save.squidDone) return;
        diveHinted = true;
        ui.Hint(11, "Bucear", "Buceando tienes 10 segundos de aire (las burbujas). En el fondo del lago vive el Calamar del Cold Start: solo puedes golpearlo buceando. Toca Saltar otra vez para subir a respirar.");
    }

    /// <summary>Pista de música de cada región, en el orden de Story.Regions.</summary>
    static readonly string[] RegionTracks = { "village", "forest", "lake", "peaks", "citadel", "fortress" };

    /// <summary>Segundos que tarda en volver un enemigo derrotado.</summary>
    const float RespawnTime = 22f;

    static int StableHash(string s)
    {
        unchecked
        {
            int h = 23;
            for (int i = 0; i < s.Length; i++) h = h * 31 + s[i];
            return h;
        }
    }

    // ------------------------------------------------------------------ Enemigos compartidos (EnemySync)
    public int SlotCount { get { return slots.Count; } }
    public Enemy SlotEnemy(int i) { return slots[i].enemy; }

    /// <summary>Crea aquí el enemigo de un hueco porque otro jugador lo tiene vivo en su pantalla.</summary>
    public Enemy SlotSpawn(int i, Vector3 pos)
    {
        var s = slots[i];
        if (s.enemy != null) return s.enemy;
        if (DungeonActive) return null;
        s.enemy = Enemy.Create(s.def, pos);
        s.enemy.home = s.pos;
        s.enemy.slot = i;
        s.timer = RespawnTime;
        return s.enemy;
    }

    /// <summary>Otro jugador mató al enemigo de ese hueco: aquí tampoco reaparece hasta que pase su tiempo.</summary>
    public void SlotKilled(int i)
    {
        if (slots[i].enemy == null) slots[i].timer = Mathf.Max(slots[i].timer, RespawnTime);
    }

    public void OnEnemyKilled(Enemy e)
    {
        if (e == squid)
        {
            save.squidDone = true;
            squid = null;
            ui.BigText("¡Calamar del Cold Start derrotado!", "Tus funciones ya no tardan en despertar  ·  +300 créditos  ·  Cartas: " + Crafting.GiveCards(save, 2, new System.Random()));
            Reward(300, 250);
        }
        save.kills++;
        player.ChargeUltimate(e == dungeonElite ? 30f : 8f);
        lastContribution = Time.unscaledTime;
        if (Net.I != null && !e.NetKilled) Net.I.SendKill();   // al incidente global lo suma solo quien lo simulaba
        int xp = 10 + e.level * 6;
        if (!string.IsNullOrEmpty(Teammate))
        {
            xp = Mathf.RoundToInt(xp * 1.25f);
            if (!save.teamDone)
            {
                save.teamKills++;
                if (save.teamKills >= 10)
                {
                    save.teamDone = true;
                    ui.BigText("¡Trabajo en equipo!", "Misión en equipo completada con " + Teammate);
                    Reward(300, 300, "+3 Snapshot EBS");
                    save.potions += 3;
                }
                else Toast("Trabajo en equipo con " + Teammate + ": " + save.teamKills + "/10");
            }
        }
        if (e == dungeonElite) xp *= 4;
        xp = Mathf.RoundToInt(xp * LootScale);
        GiveXp(xp);
        int credits = Mathf.RoundToInt((4 + e.level * 3 + UnityEngine.Random.Range(0, 6)) * LootScale);
        GiveCredits(credits);
        VFX.Number(e.Center + Vector3.up * 1.5f, "+" + credits + "¢", new Color(1f, 0.75f, 0.2f), 0.09f);
        if (UnityEngine.Random.value < 0.35f) { save.ammo += 3; VFX.Number(e.Center + Vector3.up * 2.2f, "+3 S3", Story.S3Color, 0.08f); }
        if (UnityEngine.Random.value < 0.12f)
        {
            string card = Crafting.GiveCards(save, 1, new System.Random());
            VFX.Number(e.Center + Vector3.up * 2.9f, "Carta: " + card, new Color(1f, 0.8f, 0.3f), 0.08f);
        }
        if (UnityEngine.Random.value < 0.06f) { save.potions++; Toast("¡Snapshot EBS encontrado!"); }

        if (Quest.kind == QuestKind.Kills)
        {
            save.stageKills++;
            if (save.stageKills >= Quest.amount) CompleteStage();
            else ui.QuestUpdated(Quest.title + "  " + save.stageKills + "/" + Quest.amount);
        }
        for (int s = 0; s < Story.Sides.Length; s++)
        {
            if (Story.Sides[s].kind != SideKind.Kills || save.sideState[s] != 1) continue;
            if (World.RegionAt(e.transform.position) != 1) continue;
            save.sideProgress[s]++;
            if (save.sideProgress[s] >= Story.Sides[s].amount)
            {
                save.sideState[s] = 2;
                Toast("¡" + Story.Sides[s].title + " completada! Vuelve con " + Story.Npc(Story.Sides[s].giver).name);
                RefreshMarkers();
            }
            else Toast(Story.Sides[s].title + ": " + SideProgressText(s));
        }
        if (save.contractKind == 0) ContractProgress(0);
        dungeonEnemies.Remove(e);
    }

    void SpawnBossFor(string id)
    {
        int idx = Story.BossIndex(id);
        if (idx < 0 || (save.bosses & (1 << idx)) != 0 || boss != null) return;
        boss = Boss.Create(Story.Bosses[idx], save.level);
    }

    public void OnBossEngaged(Boss b)
    {
        cam.focus = b.transform;
        ui.ShowBoss(b);
        AudioFx.Music(b.def.id == "lord" ? "final" : "boss");
        ui.Hint(5, "Jefes", "Los círculos rojos del suelo marcan dónde caerá el próximo ataque: sal de ellos o rueda en el último momento. Las ondas expansivas se esquivan rodando.");
        ui.BigText(b.def.name, b.def.title);
        AudioFx.Play("roar");
        ui.Dialogue(b.def.name, b.def.color + new Color(0.3f, 0.2f, 0.3f), b.def.intro, null, "jefe_" + b.def.id);
    }

    /// <summary>Entras en la arena donde otro jugador pelea con un jefe: te unes como refuerzo.</summary>
    public void OnBossJoined(Boss b, string owner)
    {
        cam.focus = b.transform;
        ui.ShowBoss(b);
        AudioFx.Music(b.def.id == "lord" ? "final" : "boss");
        AudioFx.Play("roar");
        ui.BigText("¡Refuerzos!", "Te unes a la lucha de " + owner + " contra " + b.def.name + "\nCon más jugadores, el jefe tiene más vida y pega más fuerte");
    }

    public void OnBossLeft()
    {
        cam.focus = null;
        ui.HideBoss();
        AudioFx.Music("explore");
    }

    /// <summary>Cayó el jefe de otro jugador mientras le ayudabas: recompensa de refuerzo.</summary>
    public void OnBossHelped(BossDef def, string owner)
    {
        cam.focus = null;
        ui.HideBoss();
        AudioFx.Victory();
        int credits = 80 + save.level * 10, xp = 60 + save.level * 8;
        GiveCredits(credits);
        GiveXp(xp);
        ui.BigText("¡JEFE DERROTADO EN EQUIPO!", "Ayudaste a " + owner + " contra " + def.name + "\n+" + credits + " créditos  ·  +" + xp + " de experiencia");
        AudioFx.Music("explore");
        SaveNow();
    }

    public void OnBossReset(Boss b)
    {
        if (BossSync.I != null) BossSync.I.OwnerEnd(b, false);
        cam.focus = null;
        ui.HideBoss();
        AudioFx.Music("explore");
        Toast("Te has alejado: " + b.def.name + " recupera su vida.");
    }

    public void OnBossPhase(Boss b, string[] lines)
    {
        ui.BigText("FASE " + b.phase, b.phase == 2 ? "Corte de región" : "Caída total");
        ui.Dialogue(b.def.name, new Color(1f, 0.3f, 0.3f), lines, null, "lord_fase" + b.phase);
    }

    public void OnBossDefeated(Boss b)
    {
        cam.focus = null;
        ui.HideBoss();
        int idx = Story.BossIndex(b.def.id);
        save.bosses |= 1 << idx;
        boss = null;
        AudioFx.Victory();
        var bossWeapon = Weapons.Drop(save, new System.Random(), true);
        if (bossWeapon != null) GiveWeapon(bossWeapon);
        ui.BigText("¡JEFE DERROTADO!", b.def.name + "\nCartas: " + Crafting.GiveCards(save, 3, new System.Random()) +
                   (bossWeapon != null ? "\nArma: " + bossWeapon.name + " (" + bossWeapon.rarity + ")" : ""));
        if (!b.Puppet)
        {
            if (BossSync.I != null) BossSync.I.OwnerEnd(b, true);
            if (Net.I != null) Net.I.SendCode(10, b.def.name);
        }
        ui.Dialogue(b.def.name, b.def.color + new Color(0.3f, 0.2f, 0.3f), b.def.defeat, () =>
        {
            if (Quest.kind == QuestKind.Boss && Quest.arg == b.def.id) CompleteStage();
        }, "derrota_" + b.def.id);
        AudioFx.Music("explore");
        SaveNow();
    }

    void OpenGate()
    {
        if (World.GateBarrier != null)
        {
            VFX.Burst(World.GateBarrier.transform.position, new Color(1f, 0.3f, 0.3f), 80, 12f, 1f, 1.2f);
            VFX.Pillar(World.Ground(Story.GatePos), new Color(1f, 0.85f, 0.4f), 20f);
            CameraRig.Shake(0.6f);
            Destroy(World.GateBarrier);
            World.GateBarrier = null;
        }
        CompleteStage();
    }

    // ------------------------------------------------------------------ Combate: avisos

    public void OnCombo(ComboDef c)
    {
        int idx = Array.IndexOf(Story.Combos, c);
        bool first = (save.combos & (1 << idx)) == 0;
        save.combos |= 1 << idx;
        AudioFx.Play("combo");
        CameraRig.Shake(0.3f);
        ui.ShowCombo(c, first);
        if (first) GiveXp(60);
    }

    public void OnSpellCast(string id) { }

    public void OnPlayerHurt() { ui.HurtFlash(); }

    public void OnPlayerDown()
    {
        AudioFx.Defeat();
        downTimer = 0f;
        if (DungeonActive) EndDungeon(false);
    }

    void Respawn()
    {
        // Revive en la torre activada más cercana (o en la villa)
        Vector3 best = World.Ground(Story.StartPos);
        float bestD = float.MaxValue;
        for (int i = 0; i < Story.Towers.Length; i++)
        {
            if ((save.towers & (1 << i)) == 0) continue;
            float d = Vector3.Distance(player.transform.position, World.Ground(Story.Towers[i]));
            if (d < bestD) { bestD = d; best = World.Ground(Story.Towers[i] + new Vector2(0, -6)); }
        }
        player.Revive(best);
        cam.SnapBehind();
        if (boss != null && !boss.engaged) { }
    }

    /// <summary>Lo que dice Cody en cada baile o gesto (la voz está en Resources/Voice/emote{n}_{variante}).</summary>
    public static readonly string[][] EmoteLines =
    {
        new[] { "¡Hola, hola! ¡Cody en la nube!", "¡Qué onda, arquitectos!" },
        new[] { "¡Síganme, conozco la ruta más corta!", "¡Por aquí! Route 53 nunca falla." },
        new[] { "¡Despliegue exitoso! ¡A bailar!", "¡Cero errores en producción, vamos!" },
        new[] { "¡Ya sé! ¡Hagámoslo serverless!", "¡Eureka! Nos faltaba un índice." },
        new[] { "¡Disponibilidad del 99,99 %! ¡Sí!", "¡Otro incidente resuelto!" },
        new[] { "¡Así escala un cocodrilo!", "¡Elástico como Auto Scaling!" },
    };
    int emoteTurn;

    public void OnEmote(int id)
    {
        if (id >= 0 && id < EmoteLines.Length)
        {
            int v = emoteTurn++ % EmoteLines[id].Length;
            SpeechBubble.Show(player.transform, EmoteLines[id][v]);
            AudioFx.Voice("emote" + id + "_" + v);
        }
        if (Net.I != null) Net.I.SendState(true);
    }

    // ------------------------------------------------------------------ Multijugador: chat rápido, señales y botín compartido

    public static readonly string[] ChatLines = { "¡Hola!", "¡Vengan aquí!", "¡Necesito ayuda!", "¡Buen trabajo!", "¡Vamos por el jefe!", "¡Gracias!" };
    public Vector3 BeaconPos;
    public float BeaconUntil;

    /// <summary>Frase rápida: bocadillo sobre Cody y aviso a los jugadores de la sala. «Vengan aquí» y «Necesito ayuda» dejan una señal.</summary>
    public void QuickChat(int i)
    {
        if (player == null || i < 0 || i >= ChatLines.Length) return;
        SpeechBubble.Show(player.transform, ChatLines[i]);
        AudioFx.Play("click", 0.6f);
        if (i == 1 || i == 2) Beacon(player.transform.position, i == 2);
        if (Net.I != null) Net.I.SendCode(1 + i);
        if (Net.I == null || Net.I.Online <= 1) Toast("Ahora mismo no hay nadie más en tu sala. Cambia de sala en Menú > Ranking.");
    }

    /// <summary>Columna de luz visible desde lejos y marca en el mapa durante 25 segundos.</summary>
    void Beacon(Vector3 pos, bool help)
    {
        BeaconPos = pos;
        BeaconUntil = Time.time + 25f;
        Color c = help ? new Color(1f, 0.3f, 0.3f) : new Color(1f, 0.85f, 0.3f);
        var b = new GameObject("Señal");
        b.transform.position = pos;
        Geo.Cyl(b.transform, new Vector3(0, 22f, 0), new Vector3(0.8f, 22f, 0.8f), Mat.FXInstance(new Color(c.r, c.g, c.b, 0.5f), Mat.Solid)).AddComponent<Pulse>();
        Destroy(b, 25f);
        VFX.Ring(pos + Vector3.up * 0.2f, c, 8f, 1f);
        AudioFx.Play("idea", 0.7f);
    }

    /// <summary>Evento de otro jugador de la sala.</summary>
    public void OnNetEvent(RemotePlayer from, int code, string msg)
    {
        if (player == null || titleOpen) return;
        string who = from != null ? from.PlayerName : "Un arquitecto";
        if (code >= Duel.Challenge && code <= Duel.TimeUp) { if (Duel.I != null) Duel.I.OnEvent(from, code, msg); return; }
        if (code == EnemySync.States || code == EnemySync.Damage) { if (EnemySync.I != null) EnemySync.I.OnEvent(from, code, msg); return; }
        if (code >= BossSync.State && code <= BossSync.End) { if (BossSync.I != null) BossSync.I.OnEvent(from, code, msg); return; }
        if (code >= 1 && code <= ChatLines.Length)
        {
            string line = ChatLines[code - 1];
            if (from != null) SpeechBubble.Show(from.transform, line);
            Toast(who + ": " + line);
            if ((code == 2 || code == 3) && from != null)
            {
                Beacon(from.transform.position, code == 3);
                Toast(who + (code == 3 ? " pide ayuda" : " te llama") + ": sigue la columna de luz o mira el mapa.");
            }
        }
        else if (code == 10)
        {
            // Botín compartido: cuando alguien de la sala derrota a un jefe, todos ganan
            int credits = 40 + save.level * 6;
            GiveCredits(credits);
            GiveXp(30 + save.level * 4);
            AudioFx.Play("levelup", 0.6f);
            ui.BigText("¡Botín compartido!", who + " ha derrotado a " + msg + "\n+" + credits + " créditos para toda la sala");
        }
        else if (code == 11 && from != null && player.Alive && Vector3.Distance(from.transform.position, player.transform.position) < 16f)
        {
            player.HealBy(0.3f);
            Toast(who + " compartió su Snapshot EBS contigo: +30 % de vida");
        }
    }

    // ------------------------------------------------------------------ Tienda y viaje rápido

    public void OpenShop() { ui.OpenShop(); }

    /// <summary>Por qué no se puede comprar algo ahora mismo (o null si se puede): la tienda lo muestra en el propio botón.</summary>
    public string BuyBlock(Story.ShopItem item)
    {
        if (item.id == "multiaz" && save.armors.Contains("multiaz")) return "Ya lo tienes";
        if (item.id == "charge" && !save.armors.Contains("multiaz")) return "Necesitas el amuleto";
        if (item.id == "charge" && save.multiAzCharged) return "Ya está cargado";
        if (save.credits < item.price) return "Te faltan ¢" + (item.price - save.credits);
        return null;
    }

    public bool Buy(Story.ShopItem item)
    {
        string block = BuyBlock(item);
        if (block != null) { AudioFx.Play("error"); Toast(item.name + ": " + block.ToLowerInvariant() + "."); return false; }
        switch (item.id)
        {
            case "snapshot": save.potions++; break;
            case "ammo": save.ammo += 15; break;
            case "capacity": save.capacityBonus += 20f; player.cap = player.MaxCap; break;
            case "multiaz":
                save.armors.Add("multiaz");
                player.rig.SetArmor(save.armors);
                save.multiAzCharged = true;
                break;
            case "charge": save.multiAzCharged = true; break;
        }
        save.credits -= item.price;
        AudioFx.Play("coin");
        Toast("Comprado: " + item.name);
        SaveNow();
        return true;
    }

    public void OpenTravel() { ui.OpenTravel(); }

    public void TravelTo(int tower)
    {
        VFX.Pillar(player.transform.position, new Color(0.7f, 0.45f, 1f), 10f);
        player.Teleport(World.Ground(Story.Towers[tower] + new Vector2(0, -6)));
        cam.SnapBehind();
        VFX.Pillar(player.transform.position, new Color(0.7f, 0.45f, 1f), 10f);
        AudioFx.Play("blink");
        Toast("Route 53 resolvió tu destino: " + Story.Regions[tower].name);
    }

    // ------------------------------------------------------------------ Gremios

    public void JoinGuild(string id)
    {
        save.guild = id;
        player.ResetStats();
        AudioFx.Play("quest");
        foreach (var g in Story.Guilds) if (g.id == id) ui.BigText("¡Te has unido!", g.name);
        SaveNow();
    }

    public string ContractText()
    {
        if (save.contractKind < 0) return "Sin contrato activo.";
        string[] names = { "Derrota a {0} enemigos", "Abre {0} cofres", "Completa {0} mazmorra", "Supera el simulacro de examen" };
        return string.Format(names[save.contractKind], save.contractGoal) + "  (" + Mathf.Min(save.contractProgress, save.contractGoal) + "/" + save.contractGoal + ")";
    }

    public void TakeContract()
    {
        int rank = save.GuildRank;
        save.contractKind = UnityEngine.Random.Range(0, 4);
        if (save.contractKind == 1 && save.chests.Count >= World.ChestSpots.Count - 1) save.contractKind = 0;
        save.contractGoal = save.contractKind == 0 ? 6 + rank * 2 : save.contractKind == 1 ? 2 : 1;
        save.contractProgress = 0;
        AudioFx.Play("quest", 0.6f);
        if (save.contractKind == 3)
        {
            ui.Quiz("Simulacro de examen (" + Story.GuildRanks[Mathf.Min(rank + 1, Story.GuildRanks.Length - 1)] + ")", PickAnyQuestions(5), 4, (passed, score) =>
            {
                if (passed) { save.quizzesPassed++; ContractProgress(3); }
                else { Toast(score + "/5. Contrato fallido: inténtalo con otro contrato."); save.contractKind = -1; }
                RefreshMarkers();
            });
        }
        RefreshMarkers();
    }

    void ContractProgress(int kind)
    {
        if (save.contractKind != kind) return;
        save.contractProgress++;
        if (save.contractProgress == save.contractGoal)
        {
            Toast("¡Contrato de gremio completado! Cobra la recompensa con la Maestra Certa.");
            AudioFx.Play("quest");
            RefreshMarkers();
        }
    }

    public void ClaimContract()
    {
        if (save.contractKind < 0 || save.contractProgress < save.contractGoal) return;
        int rank = save.GuildRank;
        save.contractKind = -1;
        save.guildXp += 120;
        Reward(90 + rank * 50, 80 + rank * 40);
        if (save.GuildRank > rank)
        {
            ui.BigText("¡Ascenso en el gremio!", "Ahora eres " + Story.GuildRanks[save.GuildRank]);
            AudioFx.LevelUp();
            save.potions += 2;
        }
        RefreshMarkers();
        SaveNow();
    }

    // ------------------------------------------------------------------ Mazmorras (oleadas + guardián)

    public void StartDungeon(int index)
    {
        if (DungeonActive) return;
        var d = Story.Dungeons[index];
        ui.Confirm(d.name, d.description + "\nNivel recomendado: " + d.level + "\n\nTres oleadas de enemigos y un guardián. Si caes o te alejas, fracasas.",
                   "Entrar", "Todavía no", () =>
        {
            DungeonActive = true;
            dungeonIndex = index;
            dungeonWave = 0;
            dungeonElite = null;
            dungeonEnemies.Clear();
            ui.BigText(d.name, "¡Que empiece el desafío!");
            AudioFx.Music("boss");
            NextWave();
        });
    }

    void NextWave()
    {
        var d = Story.Dungeons[dungeonIndex];
        dungeonWave++;
        Vector3 c = World.Ground(d.pos);
        int lvl = Mathf.Max(d.level, save.level - 1);
        if (dungeonWave <= 3)
        {
            ui.DungeonStatus(d.name + "  ·  Oleada " + dungeonWave + "/3");
            int count = 3 + dungeonWave;
            for (int i = 0; i < count; i++)
            {
                string name = d.enemies[i % d.enemies.Length];
                var def = FindSpawn(name);
                float a = i * Mathf.PI * 2f / count;
                var pos = World.Ground(c.x + Mathf.Cos(a) * 9f, c.z + Mathf.Sin(a) * 9f);
                VFX.Pillar(pos, d.color, 4f);
                var e = Enemy.Create(def, pos, lvl);
                e.fromDungeon = true;
                e.leash = 40f;
                dungeonEnemies.Add(e);
            }
        }
        else
        {
            ui.DungeonStatus(d.name + "  ·  ¡Guardián!");
            var def = FindSpawn(d.enemies[0]);
            var guardian = new SpawnDef("Guardián de " + d.name, def.kind, d.color * 0.9f, Vector2.zero, 0, 1, lvl + 2);
            var e = Enemy.Create(guardian, World.Ground(c.x, c.z + 6f), lvl + 2);
            e.maxHp = e.hp = e.maxHp * 4f;
            e.damage *= 1.4f;
            e.transform.localScale = Vector3.one * 1.7f;
            e.radius *= 1.7f;
            e.fromDungeon = true;
            e.leash = 40f;
            dungeonElite = e;
            dungeonEnemies.Add(e);
            VFX.Pillar(e.transform.position, d.color, 12f);
            AudioFx.Play("roar");
        }
    }

    SpawnDef FindSpawn(string name)
    {
        foreach (var s in Story.Spawns) if (s.name == name) return s;
        return Story.Spawns[0];
    }

    void UpdateDungeon()
    {
        if (!DungeonActive) return;
        dungeonEnemies.RemoveAll(e => e == null);
        var d = Story.Dungeons[dungeonIndex];
        if (Vector3.Distance(player.transform.position, World.Ground(d.pos)) > 45f) { EndDungeon(false); return; }
        if (dungeonEnemies.Count == 0)
        {
            if (dungeonWave >= 4) EndDungeon(true);
            else NextWave();
        }
    }

    void EndDungeon(bool won)
    {
        DungeonActive = false;
        ui.DungeonStatus(null);
        foreach (var e in dungeonEnemies) if (e != null) Destroy(e.gameObject);
        dungeonEnemies.Clear();
        var d = Story.Dungeons[dungeonIndex];
        if (!won)
        {
            Toast("Mazmorra fallida: " + d.name);
            return;
        }
        bool first = (save.dungeons & (1 << dungeonIndex)) == 0;
        save.dungeons |= 1 << dungeonIndex;
        save.dungeonRuns++;
        int credits = (first ? 250 : 120) + d.level * 20;
        int xp = (first ? 300 : 150) + d.level * 25;
        save.potions += first ? 3 : 1;
        save.ammo += 30;
        AudioFx.Victory();
        VFX.Pillar(player.transform.position, new Color(1f, 0.85f, 0.4f), 16f);
        Reward(credits, xp, (first ? "+3" : "+1") + " Snapshot EBS · +30 Objetos S3");
        ui.BigText("¡Mazmorra superada!", d.name + (first ? " (¡primera vez!)" : ""));
        if (save.contractKind == 2) ContractProgress(2);
        if (Net.I != null) Net.I.SendEvent("¡" + LeaderboardUI.PlayerName + " ha superado " + d.name + "!");
        SaveNow();
    }

    void OnApplicationPause(bool paused) { if (paused && player != null) SaveNow(); }
    void OnApplicationQuit() { if (player != null) SaveNow(); }
}

/// <summary>Mantiene a una criatura dentro del lago (el calamar del fondo no sale a tierra).</summary>
public class LakeLeash : MonoBehaviour
{
    void LateUpdate()
    {
        Vector2 p = new Vector2(transform.position.x, transform.position.z);
        Vector2 d = p - Story.LakeCenter;
        float max = Story.LakeRadius - 10f;
        if (d.magnitude > max)
        {
            p = Story.LakeCenter + d.normalized * max;
            transform.position = World.Ground(p);
        }
    }
}
