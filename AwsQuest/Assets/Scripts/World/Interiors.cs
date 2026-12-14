using UnityEngine;

/// <summary>Puerta de una casa del mundo: al usarla, Cody entra a su interior.</summary>
public class HouseDoor : Interactable
{
    public int index;
    public override string Label { get { return "Entrar a la casa"; } }
    public override bool Available { get { return !Interior.Inside; } }
    public override void Use() { Interior.Enter(index); }
}

/// <summary>Objeto con el que se interactúa dentro de una casa (cama, librería, habitante, salida).</summary>
public class InteriorAction : Interactable
{
    public string label;
    public System.Action action;
    public override string Label { get { return label; } }
    public override void Use() { if (action != null) action(); }
}

/// <summary>
/// Interiores de las casas: una habitación acogedora que se construye al entrar (encima del pueblo,
/// fuera de la vista) con cama para descansar, librería con consejos de AWS, chimenea y su habitante.
/// </summary>
public static class Interior
{
    public static bool Inside { get; private set; }
    static GameObject room;
    static Vector3 returnPos;
    static float returnYaw, savedDistance;

    // Las habitaciones se construyen en el cielo, sobre la plaza de la Villa Bucket (sin agua ni enemigos cerca).
    static readonly Vector3 Origin = new Vector3(0f, 420f, -100f);

    static readonly string[] Owners = { "Familia Bucket", "Casa de los Lambda", "Posada del Byte", "Taller de la Herrera", "Hogar de los Shard", "Casa del Borde" };
    public static readonly string[] ResidentLines =
    {
        "¡Bienvenido, Cody! Esta casa es como una VPC privada: nadie entra si no pasa por la puerta... y tú pasaste.",
        "Guardo las fotos de la familia en S3 con versionado. Si alguien borra una, ¡la recupero en un momento!",
        "Mi hija estudia para la certificación Cloud Practitioner. Dice que lo más importante es el modelo de responsabilidad compartida.",
        "Cuando hay fiesta en el pueblo, Auto Scaling añade más sillas solo. ¡Y las quita cuando se va la gente!",
        "¿Sabías que CloudWatch vigila esta chimenea? Si el fuego baja de cierto nivel, me manda una alarma.",
        "Descansa en la cama si estás herido. Aquí nadie te cobra por hora... no como una instancia encendida toda la noche.",
    };

    public static void Enter(int index)
    {
        if (Inside || index < 0 || index >= World.Houses.Count) return;
        var house = World.Houses[index];
        var player = Player.I;
        if (player == null) return;
        returnPos = house.door;
        returnYaw = house.yaw;
        Build(house, index);
        Inside = true;
        player.Teleport(Origin + new Vector3(0f, 0.1f, -1.5f));
        player.transform.rotation = Quaternion.identity;
        var cam = Game.I.cam;
        savedDistance = cam.distance;
        cam.distance = 5f;
        cam.SnapBehind();
        AudioFx.Play("open", 0.7f);
        Game.I.ui.RegionBanner(Owners[house.seed % Owners.Length], "Toca «Salir» junto a la puerta para volver");
    }

    public static void Exit()
    {
        if (!Inside) return;
        Inside = false;
        var player = Player.I;
        player.Teleport(returnPos);
        player.transform.rotation = Quaternion.Euler(0, returnYaw, 0);
        Game.I.cam.distance = savedDistance > 0f ? savedDistance : 10f;
        Game.I.cam.SnapBehind();
        AudioFx.Play("open", 0.5f);
        if (room != null) Object.Destroy(room);
    }

    static Material M(Color c) { return Mat.Toon(c); }

    static GameObject Box(Transform parent, Vector3 pos, Vector3 size, Material m, bool solid = false)
    {
        var b = Geo.Box(parent, pos, size, m);
        b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (solid) b.AddComponent<BoxCollider>();
        return b;
    }

    static GameObject Prop(Transform parent, string name, Vector3 pos, float yaw, float height)
    {
        var go = Props.Spawn("Quaternius/Village/" + name, parent, pos, yaw, 1f);
        if (go == null) return null;
        var b = Props.WorldBounds(go);
        go.transform.localScale *= height / Mathf.Max(0.01f, b.size.y);
        Props.Settle(go, pos);
        Props.Solid(go, 0.9f);
        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    static void Action(Transform parent, Vector3 pos, string label, float range, System.Action action)
    {
        var go = new GameObject(label);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var a = go.AddComponent<InteriorAction>();
        a.label = label;
        a.range = range;
        a.action = action;
    }

    static void Build(World.HouseInfo house, int index)
    {
        if (room != null) Object.Destroy(room);
        room = new GameObject("Interior " + index);
        var t = room.transform;
        t.position = Vector3.zero; // las piezas usan coordenadas de mundo
        var rng = new System.Random(house.seed);

        Color plaster = new Color(0.95f, 0.9f, 0.78f), wood = new Color(0.55f, 0.36f, 0.22f), dark = new Color(0.36f, 0.24f, 0.16f);
        Color stone = new Color(0.62f, 0.62f, 0.68f);
        Material mPlaster = M(plaster), mWood = M(wood), mDark = M(dark), mStone = M(stone);
        const float W = 6.5f, D = 7f, H = 5.5f;

        // Suelo de tablones, paredes, techo con vigas
        Box(t, Origin + new Vector3(0, -0.15f, 0), new Vector3(W * 2, 0.3f, D * 2), mWood, true);
        for (int k = -5; k <= 5; k++) Box(t, Origin + new Vector3(k * 1.2f, 0.005f, 0), new Vector3(0.05f, 0.02f, D * 2), mDark);
        Box(t, Origin + new Vector3(0, H / 2, D), new Vector3(W * 2, H, 0.3f), mPlaster, true);
        Box(t, Origin + new Vector3(0, H / 2, -D), new Vector3(W * 2, H, 0.3f), mPlaster, true);
        Box(t, Origin + new Vector3(W, H / 2, 0), new Vector3(0.3f, H, D * 2), mPlaster, true);
        Box(t, Origin + new Vector3(-W, H / 2, 0), new Vector3(0.3f, H, D * 2), mPlaster, true);
        Box(t, Origin + new Vector3(0, H + 0.15f, 0), new Vector3(W * 2, 0.3f, D * 2), mPlaster, true);
        for (int k = -2; k <= 2; k++)
        {
            Box(t, Origin + new Vector3(k * 2.6f, H - 0.2f, 0), new Vector3(0.35f, 0.4f, D * 2), mDark);
            Box(t, Origin + new Vector3(k * 2.6f, H / 2, D - 0.2f), new Vector3(0.3f, H, 0.12f), mDark);
            Box(t, Origin + new Vector3(k * 2.6f, H / 2, -D + 0.2f), new Vector3(0.3f, H, 0.12f), mDark);
        }
        Box(t, Origin + new Vector3(0, 0.2f, D - 0.2f), new Vector3(W * 2, 0.4f, 0.12f), mDark);
        Box(t, Origin + new Vector3(0, 0.2f, -D + 0.2f), new Vector3(W * 2, 0.4f, 0.12f), mDark);

        // Ventanas con luz del día
        Material glass = Mat.Toon(new Color(0.75f, 0.9f, 1f), 0, new Color(0.55f, 0.75f, 0.95f));
        for (int s = -1; s <= 1; s += 2)
            for (int k = -1; k <= 1; k += 2)
            {
                Box(t, Origin + new Vector3(s * (W - 0.18f), 2.6f, k * 2.4f), new Vector3(0.08f, 1.5f, 1.3f), glass);
                Box(t, Origin + new Vector3(s * (W - 0.2f), 2.6f, k * 2.4f), new Vector3(0.1f, 1.7f, 0.12f), mDark);
                Box(t, Origin + new Vector3(s * (W - 0.2f), 2.6f, k * 2.4f), new Vector3(0.1f, 0.12f, 1.5f), mDark);
            }

        // Alfombra con el color del tejado
        Box(t, Origin + new Vector3(0, 0.02f, 0), new Vector3(5f, 0.04f, 3.6f), M(Color.Lerp(house.roof, Color.white, 0.15f)));
        Box(t, Origin + new Vector3(0, 0.03f, 0), new Vector3(4.2f, 0.04f, 2.8f), M(Color.Lerp(house.roof, Color.black, 0.2f)));

        // Chimenea con fuego
        Box(t, Origin + new Vector3(0, 1.6f, D - 0.7f), new Vector3(3.2f, 3.2f, 1.2f), mStone, true);
        Box(t, Origin + new Vector3(0, 0.9f, D - 1.25f), new Vector3(1.8f, 1.4f, 0.1f), M(new Color(0.12f, 0.08f, 0.08f)));
        var fire = Box(t, Origin + new Vector3(0, 0.6f, D - 1.3f), new Vector3(1.1f, 0.7f, 0.1f), Mat.Toon(new Color(1f, 0.6f, 0.15f), 0, new Color(1f, 0.45f, 0.05f)));
        fire.AddComponent<Pulse>();
        Box(t, Origin + new Vector3(0, H - 0.9f, D - 0.7f), new Vector3(1.4f, 1.8f, 1f), mStone);
        var lightGo = new GameObject("Luz chimenea");
        lightGo.transform.SetParent(t, false);
        lightGo.transform.position = Origin + new Vector3(0, 2f, D - 2f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.7f, 0.4f);
        light.range = 12f;
        light.intensity = 1.6f;

        // Cama: descansar restaura salud y capacidad
        Vector3 bed = Origin + new Vector3(-W + 1.6f, 0, 2.2f);
        Box(t, bed + new Vector3(0, 0.35f, 0), new Vector3(2.2f, 0.5f, 3.4f), mWood, true);
        Box(t, bed + new Vector3(0, 0.7f, 0.1f), new Vector3(2f, 0.25f, 3.1f), M(Color.white));
        Box(t, bed + new Vector3(0, 0.85f, -0.4f), new Vector3(2.05f, 0.12f, 2.2f), M(house.roof));
        Box(t, bed + new Vector3(0, 0.92f, 1.2f), new Vector3(1.3f, 0.25f, 0.6f), M(new Color(0.98f, 0.96f, 0.9f)));
        Box(t, bed + new Vector3(0, 1f, 1.7f), new Vector3(2.2f, 1.6f, 0.2f), mDark);
        Action(t, bed + new Vector3(1.6f, 0, -0.4f), "Descansar en la cama", 2.6f, () =>
        {
            var p = Player.I;
            p.hp = p.MaxHp;
            p.cap = p.MaxCap;
            VFX.Ring(p.transform.position, new Color(0.5f, 1f, 0.6f), 3f, 0.6f);
            VFX.Burst(p.transform.position + Vector3.up, new Color(0.6f, 1f, 0.7f), 20, 3f, 0.4f, 1f, -2f);
            AudioFx.Play("heal");
            Game.I.Toast("Auto Scaling restauró tu vida y tu capacidad. ¡Como nuevo!");
            Game.I.SaveNow();
        });

        // Librería: consejos de AWS
        Vector3 shelf = Origin + new Vector3(W - 0.6f, 0, 1.2f);
        Box(t, shelf + new Vector3(0, 1.6f, 0), new Vector3(0.8f, 3.2f, 2.6f), mDark, true);
        for (int row = 0; row < 4; row++)
            for (int b = 0; b < 7; b++)
            {
                float h = 0.45f + (float)rng.NextDouble() * 0.2f;
                Box(t, shelf + new Vector3(-0.42f, 0.35f + row * 0.75f + h / 2f, -1.1f + b * 0.32f), new Vector3(0.12f, h, 0.26f),
                    M(Color.HSVToRGB((float)rng.NextDouble(), 0.55f, 0.75f)));
            }
        Action(t, shelf + new Vector3(-1.4f, 0, 0), "Leer un libro de la librería", 2.4f, () =>
        {
            // Primero, fragmentos de código que aún no has encontrado; si ya los tienes todos, un consejo
            int sc = CodeScrolls.NextBookScroll(Game.I.save, house.seed);
            if (sc >= 0) { Game.I.ReadScroll(sc); return; }
            string tip = Story.Tips[Random.Range(0, Story.Tips.Length)];
            Game.I.ui.Dialogue("Guía de arquitectura", Story.AwsOrange, new[] { tip }, null);
        });

        // Mesa con sillas y objetos
        Vector3 table = Origin + new Vector3(2.4f, 0, -1.4f);
        Box(t, table + new Vector3(0, 1f, 0), new Vector3(2.2f, 0.15f, 1.4f), mWood, true);
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Box(t, table + new Vector3(sx * 0.95f, 0.5f, sz * 0.55f), new Vector3(0.15f, 1f, 0.15f), mDark);
        for (int sx = -1; sx <= 1; sx += 2)
        {
            Box(t, table + new Vector3(sx * 1.6f, 0.55f, 0), new Vector3(0.7f, 0.1f, 0.7f), mWood);
            Box(t, table + new Vector3(sx * 1.6f, 0.28f, 0), new Vector3(0.12f, 0.55f, 0.12f), mDark);
        }
        Box(t, table + new Vector3(0.3f, 1.2f, 0), new Vector3(0.3f, 0.25f, 0.3f), M(new Color(0.85f, 0.45f, 0.3f)));
        Box(t, table + new Vector3(-0.4f, 1.12f, 0.2f), new Vector3(0.5f, 0.06f, 0.4f), M(new Color(0.95f, 0.92f, 0.85f)));
        Prop(t, "Barrel", Origin + new Vector3(W - 0.9f, 0, -D + 0.9f), 0, 1.1f);
        Prop(t, "Barrel", Origin + new Vector3(W - 2.1f, 0, -D + 0.8f), 40, 1.1f);
        Prop(t, "Crate", Origin + new Vector3(-W + 0.9f, 0, -D + 0.9f), 15, 0.9f);
        Prop(t, "Bags", Origin + new Vector3(-W + 2f, 0, -D + 0.8f), 0, 0.6f);
        Prop(t, "Cauldron", Origin + new Vector3(1.8f, 0, D - 1.2f), 0, 0.7f);

        // Habitante
        var resident = new GameObject("Habitante");
        resident.transform.SetParent(t, false);
        resident.transform.position = Origin + new Vector3(-1.6f, 0, 0.6f);
        resident.transform.rotation = Quaternion.Euler(0, 160f, 0);
        var body = Geo.Pivot(resident.transform, "Body", Vector3.zero);
        // El habitante coincide con la voz de su frase: frases pares, voz masculina; impares, femenina
        int lineIdx = house.seed % ResidentLines.Length;
        int rseed = house.seed + 11;
        for (int k = 0; k < 20 && Props.IsFemale(Props.Villagers[Mathf.Abs(rseed) % Props.Villagers.Length]) != (lineIdx % 2 == 1); k++) rseed++;
        var rig = Folk.Build(body, rseed, Color.HSVToRGB((float)rng.NextDouble(), 0.5f, 0.8f), 2.2f);
        if (rig != null) resident.AddComponent<RigIdle>().rig = rig;
        string line = ResidentLines[house.seed % ResidentLines.Length];
        string owner = Owners[house.seed % Owners.Length];
        Action(t, resident.transform.position, "Hablar con el habitante", 3f, () =>
        {
            if (rig != null) rig.Wave(Time.time);
            Game.I.ui.Dialogue(owner, house.roof, new[] { line }, null, "casa" + lineIdx);
        });

        // Puerta de salida
        Box(t, Origin + new Vector3(0, 1.4f, -D + 0.2f), new Vector3(1.8f, 2.8f, 0.15f), mDark);
        Box(t, Origin + new Vector3(0, 1.4f, -D + 0.28f), new Vector3(1.5f, 2.5f, 0.1f), M(new Color(0.6f, 0.4f, 0.24f)));
        Box(t, Origin + new Vector3(0.5f, 1.3f, -D + 0.36f), new Vector3(0.14f, 0.14f, 0.1f), M(new Color(0.95f, 0.8f, 0.3f)));
        Action(t, Origin + new Vector3(0, 0, -D + 1.2f), "Salir de la casa", 2.2f, Exit);
    }
}

/// <summary>Mantiene en reposo a un personaje animado.</summary>
public class RigIdle : MonoBehaviour
{
    public Props.Rig rig;
    void Update() { if (rig != null) rig.Idle(Time.time); }
}
