using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Punto de entrada del juego. Se crea solo al pulsar Play (no hace falta ponerlo en la escena):
/// construye el mundo, la interfaz y controla misiones, combates y progreso guardado.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager I { get; private set; }

    const float TempleRadius = 24f;
    static readonly Vector3 BossPos = new Vector3(0f, 0f, 42f);

    // Progreso
    public int level = 1, xp, hp, maxHp = 100, score;
    bool[] talked, badge;
    bool bossDefeated;

    // Mundo
    PlayerController player;
    Transform[] npcs;
    TextMesh[] npcMarks;
    GameObject[] enemies;
    GameObject boss;

    // Interfaz
    DialogueUI dialogue;
    BattleUI battle;
    LeaderboardUI leaderboard;
    TitleUI title;
    GameObject controls;
    VirtualJoystick joystick;
    Button actionBtn;
    Text actionLabel, statsText, hpText, badgesText, objectiveText, toast;
    RectTransform hpFill;
    float toastUntil;
    int nearNpc = -1;

    public bool Busy
    {
        get
        {
            return (dialogue != null && dialogue.Active) || (battle != null && battle.Active)
                   || (leaderboard != null && leaderboard.Active) || (title != null && title.Active);
        }
    }

    static int Count { get { return GameData.Services.Length; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (I == null) new GameObject("GameManager").AddComponent<GameManager>();
    }

    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        Screen.orientation = ScreenOrientation.LandscapeLeft;

        gameObject.AddComponent<AudioFx>();
        Load();
        BuildUI();
        BuildWorld();
        RefreshHud();
        title.Show(HasProgress());
    }

    bool HasProgress()
    {
        for (int i = 0; i < Count; i++) if (talked[i]) return true;
        return false;
    }

    void StartPlaying()
    {
        if (!HasProgress()) dialogue.Show("Dino", new Color(0.30f, 0.75f, 0.35f), GameData.Intro);
    }

    /// <summary>Borra el progreso (conserva el nombre y el id del ranking) y vuelve a empezar.</summary>
    void NewGame()
    {
        foreach (var key in new[] { "level", "xp", "score", "talked", "badges", "boss" }) PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        Load();
        for (int i = 0; i < Count; i++)
        {
            if (enemies[i] != null) Destroy(enemies[i]);
            enemies[i] = null;
        }
        if (boss != null) Destroy(boss);
        boss = null;
        player.Teleport(new Vector3(0f, 0.1f, 0f));
        RefreshHud();
        StartPlaying();
    }

    // ---------------------------------------------------------------- Guardado

    void Load()
    {
        level = PlayerPrefs.GetInt("level", 1);
        xp = PlayerPrefs.GetInt("xp", 0);
        score = PlayerPrefs.GetInt("score", 0);
        int talkedMask = PlayerPrefs.GetInt("talked", 0);
        int badgeMask = PlayerPrefs.GetInt("badges", 0);
        bossDefeated = PlayerPrefs.GetInt("boss", 0) == 1;
        talked = new bool[Count];
        badge = new bool[Count];
        for (int i = 0; i < Count; i++)
        {
            talked[i] = (talkedMask & (1 << i)) != 0;
            badge[i] = (badgeMask & (1 << i)) != 0;
        }
        maxHp = MaxHpFor(level);
        hp = maxHp;
    }

    void Save()
    {
        int talkedMask = 0, badgeMask = 0;
        for (int i = 0; i < Count; i++)
        {
            if (talked[i]) talkedMask |= 1 << i;
            if (badge[i]) badgeMask |= 1 << i;
        }
        PlayerPrefs.SetInt("level", level);
        PlayerPrefs.SetInt("xp", xp);
        PlayerPrefs.SetInt("score", score);
        PlayerPrefs.SetInt("talked", talkedMask);
        PlayerPrefs.SetInt("badges", badgeMask);
        PlayerPrefs.SetInt("boss", bossDefeated ? 1 : 0);
        PlayerPrefs.Save();
    }

    static int MaxHpFor(int lvl) { return 100 + (lvl - 1) * 15; }
    static int XpToNext(int lvl) { return lvl * 60; }

    public int BadgeCount()
    {
        int n = 0;
        for (int i = 0; i < Count; i++) if (badge[i]) n++;
        return n;
    }

    /// <summary>Puntos para el ranking. Solo se suman al ganar un combate, así no se pueden acumular repitiendo.</summary>
    public void AddScore(int points)
    {
        score += points;
    }

    bool GainXp(int amount)
    {
        bool leveled = false;
        xp += amount;
        while (xp >= XpToNext(level))
        {
            xp -= XpToNext(level);
            level++;
            maxHp = MaxHpFor(level);
            hp = maxHp;
            leveled = true;
        }
        return leveled;
    }

    // ---------------------------------------------------------------- Mundo

    static Vector3 TemplePos(int i)
    {
        float a = (30f + 60f * i) * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * TempleRadius;
    }

    static Vector3 EnemyHome(int i)
    {
        Vector3 t = TemplePos(i);
        Vector3 dir = t.normalized;
        return t * 0.55f + new Vector3(dir.z, 0f, -dir.x) * 5f;
    }

    void BuildWorld()
    {
        // Cámara
        var cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
        }
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.53f, 0.78f, 0.96f);
        cam.fieldOfView = 50f;

        // Luz
        var lightGo = new GameObject("Sun");
        var sun = lightGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 0.9f;
        sun.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.36f, 0.38f, 0.44f);

        var world = new GameObject("World").transform;

        // Suelo, plaza y caminos
        WorldBuilder.Part(PrimitiveType.Plane, world, "Ground", Vector3.zero, new Vector3(11f, 1f, 11f),
                          new Color(0.42f, 0.72f, 0.38f), default, true);
        Color sand = new Color(0.90f, 0.82f, 0.62f);
        WorldBuilder.Part(PrimitiveType.Cylinder, world, "Plaza", new Vector3(0, 0.01f, 0), new Vector3(9f, 0.02f, 9f), sand);
        WorldBuilder.WorldText(world, "Plaza de la Nube", new Vector3(0, 0.3f, 3.2f), 0.14f, new Color(0.35f, 0.27f, 0.15f));
        for (int i = 0; i < Count; i++) BuildPath(world, TemplePos(i), sand);
        BuildPath(world, BossPos, new Color(0.45f, 0.4f, 0.5f));

        // Templos, guardianes y enemigos
        npcs = new Transform[Count];
        npcMarks = new TextMesh[Count];
        enemies = new GameObject[Count];
        for (int i = 0; i < Count; i++)
        {
            var info = GameData.Services[i];
            var temple = new GameObject("Templo " + info.serviceName).transform;
            temple.SetParent(world, false);
            temple.position = TemplePos(i);
            WorldBuilder.BuildTemple(temple, info.color, info.serviceName);

            var npc = new GameObject(info.npcName).transform;
            npc.SetParent(world, false);
            npc.position = TemplePos(i);
            WorldBuilder.BuildNpc(npc, info.color);
            npcMarks[i] = WorldBuilder.WorldText(npc, "", new Vector3(0, 3.7f, 0), 0.2f, Color.yellow);
            npcs[i] = npc;

            if (talked[i] && !badge[i]) SpawnEnemy(i);
        }

        // Zona del jefe
        WorldBuilder.Part(PrimitiveType.Cylinder, world, "BossArena", BossPos + Vector3.up * 0.01f, new Vector3(12f, 0.02f, 12f),
                          new Color(0.3f, 0.25f, 0.35f));
        WorldBuilder.WorldText(world, "Zona de Desastre", BossPos + new Vector3(0, 0.4f, 6.5f), 0.16f, new Color(1f, 0.8f, 0.8f));
        if (BadgeCount() == Count && !bossDefeated) SpawnBoss();

        BuildTrees(world);

        // Dino
        var dino = new GameObject("Dino");
        dino.transform.position = new Vector3(0f, 0.1f, 0f);
        dino.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        WorldBuilder.BuildDino(dino.transform);
        var cc = dino.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.6f;
        cc.center = new Vector3(0f, 1f, 0f);
        player = dino.AddComponent<PlayerController>();
        player.joystick = joystick;

        var follow = cam.gameObject.GetComponent<CameraFollow>();
        if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
        follow.target = dino.transform;
        cam.transform.rotation = WorldBuilder.CameraRotation;
        cam.transform.position = dino.transform.position + Vector3.up * 1.2f - cam.transform.forward * follow.distance;
    }

    static void BuildPath(Transform world, Vector3 to, Color color)
    {
        float len = to.magnitude;
        float angle = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        WorldBuilder.Part(PrimitiveType.Cube, world, "Path", to * 0.5f + Vector3.up * 0.005f, new Vector3(2f, 0.02f, len),
                          color, new Vector3(0f, angle, 0f));
    }

    static void BuildTrees(Transform world)
    {
        var rng = new System.Random(7);
        int placed = 0;
        for (int attempt = 0; attempt < 400 && placed < 55; attempt++)
        {
            var p = new Vector3((float)rng.NextDouble() * 100f - 50f, 0f, (float)rng.NextDouble() * 100f - 50f);
            if (p.magnitude < 9f || (p - BossPos).magnitude < 10f || DistToSegment(p, BossPos) < 3.5f) continue;
            bool blocked = false;
            for (int i = 0; i < Count && !blocked; i++)
            {
                Vector3 t = TemplePos(i);
                blocked = (p - t - new Vector3(0, 0, 2f)).magnitude < 8f
                          || (p - EnemyHome(i)).magnitude < 6f
                          || DistToSegment(p, t) < 3.5f;
            }
            if (blocked) continue;
            var tree = new GameObject("Tree").transform;
            tree.SetParent(world, false);
            tree.position = p;
            WorldBuilder.BuildTree(tree, (float)rng.NextDouble());
            placed++;
        }
    }

    /// <summary>Distancia de p al segmento que va del origen al punto "end".</summary>
    static float DistToSegment(Vector3 p, Vector3 end)
    {
        float t = Mathf.Clamp01(Vector3.Dot(p, end) / end.sqrMagnitude);
        return (p - end * t).magnitude;
    }

    void SpawnEnemy(int i)
    {
        if (enemies[i] != null) return;
        var info = GameData.Services[i];
        var go = new GameObject(info.enemyName);
        go.transform.position = EnemyHome(i);
        WorldBuilder.BuildBug(go.transform, Color.Lerp(info.color, Color.black, 0.35f));
        WorldBuilder.WorldText(go.transform, info.enemyName, new Vector3(0, 2.4f, 0), 0.14f, new Color(1f, 0.85f, 0.85f));
        go.AddComponent<EnemyActor>().home = EnemyHome(i);
        enemies[i] = go;
    }

    void SpawnBoss()
    {
        if (boss != null) return;
        boss = new GameObject(GameData.BossName);
        boss.transform.position = BossPos;
        boss.transform.localScale = Vector3.one * 2.4f;
        WorldBuilder.BuildBug(boss.transform, new Color(0.35f, 0.1f, 0.45f));
        WorldBuilder.WorldText(boss.transform, GameData.BossName, new Vector3(0, 2.4f, 0), 0.1f, new Color(1f, 0.6f, 0.6f));
        var actor = boss.AddComponent<EnemyActor>();
        actor.home = BossPos;
        actor.radius = 1f;
    }

    // ---------------------------------------------------------------- Interfaz

    void BuildUI()
    {
        UIFactory.EnsureEventSystem();
        var canvas = UIFactory.CreateCanvas("HudCanvas", 0, transform);

        // Estado de Dino (arriba a la izquierda)
        var stats = UIFactory.Box(canvas.transform, "Stats", UIFactory.PanelBg);
        UIFactory.Place(stats.rectTransform, new Vector2(0, 1), new Vector2(24, -24), new Vector2(520, 130));
        var statsArea = UIFactory.Rect(stats.transform, "Line");
        UIFactory.SetAnchors(statsArea, 0.04f, 0.5f, 0.96f, 0.95f);
        statsText = UIFactory.Label(statsArea, "", 34, TextAnchor.MiddleLeft, Color.white);
        RectTransform bar;
        hpFill = UIFactory.Bar(stats.transform, new Color(0, 0, 0, 0.6f), new Color(0.25f, 0.9f, 0.35f), out bar);
        UIFactory.SetAnchors(bar, 0.04f, 0.12f, 0.96f, 0.45f);
        hpText = UIFactory.Label(bar, "", 26, TextAnchor.MiddleCenter, Color.white);

        // Objetivo (arriba al centro)
        var objective = UIFactory.Box(canvas.transform, "Objective", UIFactory.PanelBg);
        UIFactory.Place(objective.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(760, 100));
        objectiveText = UIFactory.Label(objective.transform, "", 32, TextAnchor.MiddleCenter, Color.white, 10f);
        objectiveText.resizeTextForBestFit = true;
        objectiveText.resizeTextMinSize = 20;
        objectiveText.resizeTextMaxSize = 32;

        // Insignias (arriba a la derecha)
        var badges = UIFactory.Box(canvas.transform, "Badges", UIFactory.PanelBg);
        UIFactory.Place(badges.rectTransform, new Vector2(1, 1), new Vector2(-24, -24), new Vector2(460, 76));
        badgesText = UIFactory.Label(badges.transform, "", 30, TextAnchor.MiddleCenter, UIFactory.Orange, 6f);

        // Aviso temporal
        var toastArea = UIFactory.Rect(canvas.transform, "Toast");
        UIFactory.Place(toastArea, new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(1300, 100));
        toast = UIFactory.Label(toastArea, "", 44, TextAnchor.MiddleCenter, Color.white);
        toast.fontStyle = FontStyle.Bold;
        toast.gameObject.AddComponent<Outline>().effectColor = Color.black;
        toast.enabled = false;

        // Controles táctiles
        var controlsRt = UIFactory.Rect(canvas.transform, "Controls");
        UIFactory.Stretch(controlsRt);
        controls = controlsRt.gameObject;

        var stick = UIFactory.Box(controlsRt, "Joystick", new Color(1, 1, 1, 0.25f));
        stick.sprite = UIFactory.Circle;
        UIFactory.Place(stick.rectTransform, new Vector2(0, 0), new Vector2(90, 80), new Vector2(300, 300));
        var knob = UIFactory.Box(stick.transform, "Knob", new Color(1, 1, 1, 0.7f));
        knob.sprite = UIFactory.Circle;
        knob.raycastTarget = false;
        UIFactory.Place(knob.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130, 130));
        joystick = stick.gameObject.AddComponent<VirtualJoystick>();
        joystick.knob = knob.rectTransform;

        actionBtn = UIFactory.Btn(controlsRt, "Hablar", 40, UIFactory.Orange, OnAction, out actionLabel);
        UIFactory.Place(actionBtn.image.rectTransform, new Vector2(1, 0), new Vector2(-80, 110), new Vector2(420, 140));
        actionBtn.gameObject.SetActive(false);

        Text rankingLabel;
        var rankingBtn = UIFactory.Btn(controlsRt, "Ranking", 32, UIFactory.Ink, () => leaderboard.Open(), out rankingLabel);
        UIFactory.Place(rankingBtn.image.rectTransform, new Vector2(1, 1), new Vector2(-24, -112), new Vector2(240, 72));

        dialogue = gameObject.AddComponent<DialogueUI>();
        dialogue.Build();
        battle = gameObject.AddComponent<BattleUI>();
        battle.Build();
        leaderboard = gameObject.AddComponent<LeaderboardUI>();
        leaderboard.Build();
        title = gameObject.AddComponent<TitleUI>();
        title.Build(StartPlaying, NewGame, () => leaderboard.Open());
    }

    void ShowToast(string message)
    {
        toast.text = message;
        toast.enabled = true;
        toastUntil = Time.time + 3.5f;
    }

    void RefreshHud()
    {
        statsText.text = "Dino  ·  Nivel " + level + "  ·  XP " + xp + "/" + XpToNext(level);
        hp = Mathf.Clamp(hp, 0, maxHp);
        UIFactory.SetBar(hpFill, (float)hp / maxHp);
        hpText.text = "Vida " + hp + " / " + maxHp;
        badgesText.text = "Insignias " + BadgeCount() + "/" + Count + "  ·  " + score + " pts";

        for (int i = 0; i < Count; i++)
        {
            npcMarks[i].text = badge[i] ? "OK" : (talked[i] ? "..." : "!");
            npcMarks[i].color = badge[i] ? new Color(0.5f, 1f, 0.5f) : Color.yellow;
        }
        objectiveText.text = CurrentObjective();
    }

    string CurrentObjective()
    {
        if (bossDefeated) return "¡Eres Arquitecto de la Nube! Sigue explorando el reino.";
        if (BadgeCount() == Count) return "Ve al norte, a la Zona de Desastre, y derrota a " + GameData.BossName + ".";
        for (int i = 0; i < Count; i++)
            if (talked[i] && !badge[i])
                return "Derrota a " + GameData.Services[i].enemyName + " cerca del templo de " + GameData.Services[i].serviceName + ".";
        return "Habla con los guardianes marcados con \"!\" para aprender sus servicios.";
    }

    // ---------------------------------------------------------------- Bucle de juego

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    void Update()
    {
        bool busy = Busy;
        if (controls.activeSelf == busy) controls.SetActive(!busy);
        if (toast.enabled && Time.time > toastUntil) toast.enabled = false;
        if (busy) return;

        Vector3 p = player.transform.position;

        nearNpc = -1;
        for (int i = 0; i < Count; i++)
            if (FlatDistance(npcs[i].position, p) < 3.6f) nearNpc = i;
        if (actionBtn.gameObject.activeSelf != (nearNpc >= 0)) actionBtn.gameObject.SetActive(nearNpc >= 0);
        if (nearNpc >= 0) actionLabel.text = "Hablar con " + GameData.Services[nearNpc].npcName;

        for (int i = 0; i < Count; i++)
            if (enemies[i] != null && FlatDistance(enemies[i].transform.position, p) < 2.4f)
            {
                StartBattle(i);
                return;
            }
        if (boss != null && FlatDistance(boss.transform.position, p) < 4f) StartBattle(-1);
    }

    void OnAction()
    {
        if (nearNpc >= 0 && !Busy) Talk(nearNpc);
    }

    void Talk(int i)
    {
        var info = GameData.Services[i];
        if (!talked[i])
        {
            var lines = new List<string>(info.teach);
            lines.Add("Un bug llamado " + info.enemyName + " ronda cerca de mi templo. ¡Derrótalo respondiendo sobre " + info.serviceName + "!");
            dialogue.Show(info.npcName, info.color, lines.ToArray(), () =>
            {
                talked[i] = true;
                SpawnEnemy(i);
                Save();
                RefreshHud();
            });
        }
        else if (!badge[i])
        {
            hp = maxHp;
            RefreshHud();
            var lines = new List<string> { "Te he curado. Repasemos antes de que te enfrentes a " + info.enemyName + "." };
            lines.AddRange(info.teach);
            dialogue.Show(info.npcName, info.color, lines.ToArray());
        }
        else
        {
            dialogue.Show(info.npcName, info.color, new[] { "¡Ya dominas " + info.serviceName + "! " + info.tip });
        }
    }

    void StartBattle(int index)
    {
        bool isBoss = index < 0;
        var questions = new List<Question>();
        if (isBoss)
            foreach (var s in GameData.Services) questions.AddRange(s.questions);
        else
            questions.AddRange(GameData.Services[index].questions);

        string enemyName = isBoss ? GameData.BossName : GameData.Services[index].enemyName;
        Color color = isBoss ? new Color(0.35f, 0.1f, 0.45f) : GameData.Services[index].color;
        battle.Begin(enemyName, color, isBoss ? 8 : 3, isBoss ? 25 : 20, questions, win => OnBattleEnd(index, win));
    }

    void OnBattleEnd(int index, bool win)
    {
        Color dinoColor = new Color(0.30f, 0.75f, 0.35f);
        if (!win)
        {
            AudioFx.Defeat();
            hp = maxHp;
            player.Teleport(new Vector3(0f, 0.1f, 0f));
            RefreshHud();
            ShowToast("Dino descansa en la plaza y recupera fuerzas. ¡Inténtalo de nuevo!");
            return;
        }

        bool isBoss = index < 0;
        bool leveled = GainXp(isBoss ? 200 : 45);
        hp = Mathf.Min(maxHp, hp + 30);
        var lines = new List<string>();

        int points = battle.Hits * 10 + (isBoss ? 500 : 100);
        bool perfect = battle.Misses == 0;
        if (perfect) points += 50;
        AddScore(points);
        if (leveled) AudioFx.LevelUp(); else AudioFx.Victory();

        if (isBoss)
        {
            bossDefeated = true;
            Destroy(boss);
            boss = null;
            lines.Add("¡" + GameData.BossName + " ha sido derrotada! El Reino de la Nube vuelve a estar disponible.");
            lines.Add("Dominas S3, EC2, Lambda, DynamoDB, CloudFront e IAM. ¡Ya eres Arquitecto de la Nube!");
        }
        else
        {
            var info = GameData.Services[index];
            badge[index] = true;
            Destroy(enemies[index]);
            enemies[index] = null;
            lines.Add("¡Victoria! Conseguiste la insignia de " + info.serviceName + ".");
            if (BadgeCount() == Count)
            {
                SpawnBoss();
                lines.Add("¡Tienes las seis insignias! Algo enorme se mueve al norte: " + GameData.BossName + " te espera en la Zona de Desastre.");
            }
        }
        lines.Add("+" + points + " puntos" + (perfect ? " (¡combate perfecto, +50!)" : "") + ".");
        if (leveled) lines.Add("¡Subiste al nivel " + level + "! Tu vida máxima ahora es " + maxHp + ".");

        Save();
        RefreshHud();
        leaderboard.Sync();
        dialogue.Show("Dino", dinoColor, lines.ToArray());
    }
}
