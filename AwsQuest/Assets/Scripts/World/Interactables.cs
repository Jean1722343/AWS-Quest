using UnityEngine;

/// <summary>Algo con lo que Cody puede interactuar (botón contextual).</summary>
public abstract class Interactable : MonoBehaviour
{
    public static readonly System.Collections.Generic.List<Interactable> All = new System.Collections.Generic.List<Interactable>();
    protected virtual void OnEnable() { All.Add(this); }
    protected virtual void OnDisable() { All.Remove(this); }

    public float range = 3.6f;
    public abstract string Label { get; }
    public abstract void Use();
    public virtual bool Available { get { return true; } }
}

/// <summary>Personaje del mundo con su propio modelo, que mira a Cody y muestra un indicador de misión.</summary>
public class Npc : Interactable
{
    public NpcDef def;
    TextMesh marker;
    Transform head, body;
    float phase;

    public override string Label { get { return "Hablar con " + def.name; } }
    public override void Use() { Game.I.TalkTo(this); }

    public static Npc Create(NpcDef def)
    {
        var go = new GameObject(def.name);
        go.transform.position = World.Ground(def.pos);
        var n = go.AddComponent<Npc>();
        n.def = def;
        n.Build();
        return n;
    }

    Props.Rig person;

    void Build()
    {
        phase = Random.value * 10f;
        body = Geo.Pivot(transform, "Body", Vector3.zero);
        int index = 0;
        foreach (char ch in def.id) index += ch;
        person = Folk.Build(body, index, def.color, 2.5f, def.hat);
        if (person != null)
        {
            head = person.head != null ? person.head : body;
            // Distintivo del servicio que enseña: un aro de su color a los pies
            var ring = Geo.Mesh(Geo.FlatQuad, transform, "Aura", new Vector3(0, 0.12f, 0), Vector3.one * 2.4f, Mat.DecalInstance(new Color(def.color.r, def.color.g, def.color.b, 0.8f), Mat.Ring));
            ring.AddComponent<Spinner>().speed = new Vector3(0, 40, 0);
        }
        else
        {
            Color skin = new Color(1f, 0.86f, 0.72f);
            Geo.Caps(body, new Vector3(0, 1f, 0), new Vector3(1f, 0.95f, 0.85f), Mat.Character(def.color, 0.025f));
            head = Geo.Pivot(body, "Head", new Vector3(0, 2.25f, 0));
            Geo.Ball(head, Vector3.zero, Vector3.one * 0.85f, Mat.Character(skin, 0.025f));
        }
        var nameTag = Geo.Label(transform, def.name, new Vector3(0, 3.35f, 0), 0.075f, Color.white);
        nameTag.fontStyle = FontStyle.Bold;
        Geo.Label(transform, def.title, new Vector3(0, 3.05f, 0), 0.05f, new Color(1f, 0.9f, 0.6f));
        marker = Geo.Label(transform, "", new Vector3(0, 4f, 0), 0.22f, new Color(1f, 0.8f, 0.1f));
        marker.fontStyle = FontStyle.Bold;
        var col = gameObject.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0, 1.2f, 0);
        col.height = 2.6f;
        col.radius = 0.6f;
    }

    public void SetMarker(string m, Color c)
    {
        marker.text = m;
        marker.color = c;
    }

    void Update()
    {
        float t = Time.time + phase;
        body.localScale = new Vector3(1f, 1f + Mathf.Sin(t * 2f) * 0.015f, 1f);
        if (person != null) person.Idle(t);
        if (marker.text.Length > 0) marker.transform.localPosition = new Vector3(0, 4f + Mathf.Sin(t * 3f) * 0.15f, 0);
        var p = Player.I;
        if (p != null)
        {
            Vector3 d = p.transform.position - transform.position;
            d.y = 0;
            if (d.magnitude < 10f && d.sqrMagnitude > 0.1f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 4f);
            if (person == null) head.localRotation = Quaternion.Euler(Mathf.Sin(t) * 4f, 0, Mathf.Sin(t * 0.7f) * 5f);
            else if (d.magnitude < 6f) person.Wave(t);
        }
    }
}

/// <summary>
/// Cofre del tesoro. Su aspecto depende de la región (madera, plata o épico). Al abrirlo se encoge,
/// tiembla, la tapa salta con rebote y el botín sale volando hacia Cody.
/// </summary>
public class Chest : Interactable
{
    public int index;
    public bool opened;
    Transform lid, body, gem;
    GameObject sparkle, treasure;
    Vector3 gemScale;
    Color glowColor = new Color(1f, 0.82f, 0.35f);
    float openT = -1f, idleT;
    bool burst;

    class LootBit { public Transform t; public Vector3 apex; public float delay; }
    readonly System.Collections.Generic.List<LootBit> loot = new System.Collections.Generic.List<LootBit>();

    public override string Label { get { return "Abrir cofre"; } }
    public override bool Available { get { return !opened; } }
    public override void Use() { if (!opened) Game.I.OpenChest(this); }

    public static Chest Create(int index, Vector3 pos, bool opened)
    {
        var go = new GameObject("Cofre " + index);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, (index * 67) % 360, 0);
        go.transform.localScale = Vector3.one * 1.15f;
        var c = go.AddComponent<Chest>();
        c.index = index;
        int region = index == 0 ? 0 : World.RegionAt(pos);
        c.Build(opened, region);
        return c;
    }

    void Build(bool isOpen, int tier)
    {
        Color woodC, trimC;
        if (tier >= 4) { woodC = new Color(0.34f, 0.17f, 0.48f); trimC = new Color(1f, 0.8f, 0.3f); glowColor = new Color(1f, 0.5f, 0.95f); }
        else if (tier >= 2) { woodC = new Color(0.17f, 0.3f, 0.55f); trimC = new Color(0.86f, 0.92f, 1f); glowColor = new Color(0.4f, 0.85f, 1f); }
        else { woodC = new Color(0.58f, 0.34f, 0.17f); trimC = new Color(1f, 0.78f, 0.25f); glowColor = new Color(1f, 0.82f, 0.35f); }
        Material wood = Mat.Character(woodC, 0.02f);
        Material plank = Mat.Character(new Color(woodC.r * 0.68f, woodC.g * 0.68f, woodC.b * 0.68f), 0f);
        Material trim = Mat.Character(trimC, 0.015f, new Color(trimC.r * 0.22f, trimC.g * 0.2f, trimC.b * 0.16f));
        Material inside = Mat.Character(new Color(0.07f, 0.05f, 0.05f), 0f);
        Material gemMat = Mat.Character(glowColor, 0.01f, glowColor * 0.85f);

        body = Geo.Pivot(transform, "Cuerpo", Vector3.zero);
        // Patas, caja con tablones y refuerzos de metal
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Geo.Box(body, new Vector3(sx * 0.7f, 0.07f, sz * 0.4f), new Vector3(0.24f, 0.14f, 0.24f), trim);
                Geo.Box(body, new Vector3(sx * 0.77f, 0.52f, sz * 0.47f), new Vector3(0.14f, 0.82f, 0.14f), trim);
                Geo.Ball(body, new Vector3(sx * 0.77f, 0.3f, sz * 0.55f), Vector3.one * 0.09f, trim);
                Geo.Ball(body, new Vector3(sx * 0.77f, 0.74f, sz * 0.55f), Vector3.one * 0.09f, trim);
            }
        Geo.Box(body, new Vector3(0, 0.52f, 0), new Vector3(1.6f, 0.8f, 1f), wood);
        for (int k = -1; k <= 1; k++)
        {
            Geo.Box(body, new Vector3(k * 0.44f, 0.52f, 0.505f), new Vector3(0.36f, 0.6f, 0.03f), plank);
            Geo.Box(body, new Vector3(k * 0.44f, 0.52f, -0.505f), new Vector3(0.36f, 0.6f, 0.03f), plank);
        }
        Geo.Box(body, new Vector3(0, 0.17f, 0), new Vector3(1.68f, 0.1f, 1.08f), trim);
        Geo.Box(body, new Vector3(0, 0.9f, 0), new Vector3(1.68f, 0.08f, 1.08f), trim);
        Geo.Box(body, new Vector3(0, 0.93f, 0), new Vector3(1.44f, 0.04f, 0.84f), inside);
        // Cerradura con una gema que brilla
        Geo.Box(body, new Vector3(0, 0.68f, 0.53f), new Vector3(0.36f, 0.4f, 0.08f), trim);
        gem = Geo.Ball(body, new Vector3(0, 0.7f, 0.59f), new Vector3(0.2f, 0.2f, 0.1f), gemMat).transform;
        gemScale = gem.localScale;
        // Tesoro del interior (solo se ve al abrir)
        treasure = Geo.Ball(body, new Vector3(0, 0.9f, 0), new Vector3(1.3f, 0.34f, 0.76f), Mat.Character(new Color(1f, 0.82f, 0.25f), 0f, new Color(0.9f, 0.6f, 0.1f)));
        treasure.SetActive(false);

        // Tapa abombada (tres escalones) con sus refuerzos
        lid = Geo.Pivot(body, "Tapa", new Vector3(0, 0.94f, -0.52f));
        Geo.Box(lid, new Vector3(0, 0.09f, 0.52f), new Vector3(1.64f, 0.18f, 1.04f), wood);
        Geo.Box(lid, new Vector3(0, 0.24f, 0.52f), new Vector3(1.64f, 0.14f, 0.82f), wood);
        Geo.Box(lid, new Vector3(0, 0.35f, 0.52f), new Vector3(1.64f, 0.1f, 0.52f), wood);
        for (int sx = -1; sx <= 1; sx++)
        {
            float w = sx == 0 ? 0.2f : 0.14f;
            Geo.Box(lid, new Vector3(sx * 0.77f, 0.09f, 0.52f), new Vector3(w, 0.2f, 1.08f), trim);
            Geo.Box(lid, new Vector3(sx * 0.77f, 0.24f, 0.52f), new Vector3(w, 0.16f, 0.86f), trim);
            Geo.Box(lid, new Vector3(sx * 0.77f, 0.35f, 0.52f), new Vector3(w, 0.12f, 0.56f), trim);
        }
        Geo.Box(lid, new Vector3(0, 0.04f, 1.07f), new Vector3(0.3f, 0.2f, 0.07f), trim);

        var box = gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0, 0.65f, 0);
        box.size = new Vector3(1.7f, 1.3f, 1.1f);
        if (isOpen)
        {
            opened = true;
            lid.localRotation = Quaternion.Euler(-112f, 0, 0);
            gem.gameObject.SetActive(false);
        }
        else
        {
            sparkle = VFX.Glow(transform, new Color(glowColor.r, glowColor.g, glowColor.b, 0.55f), 3.4f, new Vector3(0, 1f, 0));
            sparkle.AddComponent<Bobber>().amplitude = 0.2f;
        }
    }

    public void PlayOpen()
    {
        opened = true;
        openT = 0f;
        burst = false;
        body.localPosition = Vector3.zero;
        if (sparkle != null) Destroy(sparkle);
    }

    /// <summary>El momento en que la tapa salta: luz, monedas y el botín que vuela hacia Cody.</summary>
    void Burst()
    {
        Vector3 p = transform.position + Vector3.up * 1.2f;
        VFX.Flash(p, glowColor, 6f, 0.35f);
        VFX.Ring(transform.position + Vector3.up * 0.15f, glowColor, 5f, 0.6f);
        VFX.Burst(p, new Color(1f, 0.85f, 0.3f), 48, 7.5f, 0.42f, 1.1f, 1.6f);
        VFX.Burst(p, glowColor, 26, 3f, 0.32f, 1.5f, -0.4f);
        VFX.Pillar(transform.position, glowColor, 10f);
        AudioFx.Play("correct", 0.45f);
        treasure.SetActive(true);
        gem.gameObject.SetActive(false);
        Material coin = Mat.Character(new Color(1f, 0.82f, 0.25f), 0.01f, new Color(0.8f, 0.55f, 0.1f));
        Material s3 = Mat.Character(Story.S3Color, 0.01f, Story.S3Color * 0.5f);
        Material orb = Mat.Character(glowColor, 0.01f, glowColor * 0.8f);
        for (int i = 0; i < 9; i++)
        {
            GameObject g;
            if (i % 3 == 0) g = Geo.Box(null, Vector3.zero, Vector3.one * 0.3f, s3);
            else if (i % 3 == 1) g = Geo.Cyl(null, Vector3.zero, new Vector3(0.36f, 0.035f, 0.36f), coin, new Vector3(90, 0, 0));
            else g = Geo.Ball(null, Vector3.zero, Vector3.one * 0.26f, orb);
            g.transform.position = p;
            float ang = i * 40f * Mathf.Deg2Rad;
            loot.Add(new LootBit { t = g.transform, delay = i * 0.05f, apex = p + new Vector3(Mathf.Sin(ang) * 1.5f, 1.7f + (i % 3) * 0.45f, Mathf.Cos(ang) * 1.5f) });
        }
    }

    void Update()
    {
        if (!opened)
        {
            // En reposo: cada pocos segundos da un saltito y la gema late
            idleT += Time.deltaTime;
            float cycle = (idleT + index * 0.7f) % 4.5f;
            float hop = cycle < 0.5f ? Mathf.Sin(cycle / 0.5f * Mathf.PI) : 0f;
            body.localPosition = new Vector3(0, hop * 0.16f, 0);
            body.localRotation = Quaternion.Euler(0, 0, hop * Mathf.Sin(cycle * 40f) * 4f);
            lid.localRotation = Quaternion.Euler(-hop * 9f, 0, 0);
            gem.localScale = gemScale * (1f + 0.16f * Mathf.Sin(idleT * 5f));
            return;
        }
        if (openT < 0f) return;
        openT += Time.deltaTime;
        const float wind = 0.45f;
        if (openT < wind)
        {
            // Anticipación: se encoge y tiembla
            float k = openT / wind;
            body.localScale = new Vector3(1f + 0.1f * k, 1f - 0.15f * k, 1f + 0.1f * k);
            body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(openT * 70f) * 3.5f * k);
            lid.localRotation = Quaternion.Euler(-7f * Mathf.Abs(Mathf.Sin(openT * 34f)) * k, 0, 0);
            return;
        }
        if (!burst) { burst = true; Burst(); }
        float u = openT - wind;
        float kb = Mathf.Clamp01(u / 0.55f) - 1f;
        float back = 1f + 2.70158f * kb * kb * kb + 1.70158f * kb * kb;   // se pasa un poco y vuelve
        lid.localRotation = Quaternion.Euler(-112f * back, 0, 0);
        float pop = Mathf.Sin(Mathf.Clamp01(u / 0.35f) * Mathf.PI);
        body.localScale = new Vector3(1f - 0.06f * pop, 1f + 0.18f * pop, 1f - 0.06f * pop);
        body.localRotation = Quaternion.identity;

        // El botín sube en abanico y después vuela hacia Cody
        Vector3 target = Player.I != null ? Player.I.transform.position + Vector3.up * 1.3f : transform.position + Vector3.up * 3f;
        Vector3 origin = transform.position + Vector3.up * 1.2f;
        for (int i = loot.Count - 1; i >= 0; i--)
        {
            var bit = loot[i];
            float t = u - bit.delay;
            if (t < 0f) continue;
            if (t < 0.55f)
            {
                float e = 1f - Mathf.Pow(1f - t / 0.55f, 3f);
                bit.t.position = Vector3.Lerp(origin, bit.apex, e);
            }
            else if (t < 1.25f)
            {
                float e = (t - 0.55f) / 0.7f;
                bit.t.position = Vector3.Lerp(bit.apex, target, e * e);
                bit.t.localScale *= 1f - Time.deltaTime * 0.9f;
            }
            else
            {
                VFX.Flash(bit.t.position, glowColor, 1.2f, 0.15f);
                Destroy(bit.t.gameObject);
                loot.RemoveAt(i);
                continue;
            }
            bit.t.Rotate(new Vector3(140f, 260f, 90f) * Time.deltaTime, Space.Self);
        }
        // El tesoro del interior se consume
        if (u > 1.2f) treasure.transform.localScale = new Vector3(1.3f, 0.34f, 0.76f) * Mathf.Clamp01(1f - (u - 1.2f) / 1.2f);
        if (u > 2.5f && loot.Count == 0)
        {
            treasure.SetActive(false);
            body.localScale = Vector3.one;
            openT = -1f;
        }
    }
}

/// <summary>Objeto de misión secundaria (objeto perdido, registro, pilar de borde).</summary>
public class Collectible : Interactable
{
    public string key;
    public int side;
    public bool pillar;

    public override string Label { get { return pillar ? "Activar pilar de borde" : "Recoger"; } }
    public override void Use() { Game.I.Collect(this); }

    public static Collectible Create(string key, int side, Vector2 pos, bool pillar, Color color)
    {
        var go = new GameObject("Coleccionable " + key);
        go.transform.position = World.Ground(pos);
        var c = go.AddComponent<Collectible>();
        c.key = key;
        c.side = side;
        c.pillar = pillar;
        if (pillar)
        {
            Geo.Cyl(go.transform, new Vector3(0, 2f, 0), new Vector3(1.2f, 2f, 1.2f), Mat.Toon(new Color(0.55f, 0.5f, 0.6f)));
            var orb = Geo.Ball(go.transform, new Vector3(0, 4.6f, 0), Vector3.one * 1f, Mat.Toon(new Color(0.5f, 0.5f, 0.55f)));
            orb.AddComponent<Bobber>();
            var beam = Geo.Mesh(Geo.Primitive(PrimitiveType.Cylinder), go.transform, "Columna", new Vector3(0, 16f, 0), new Vector3(0.8f, 12f, 0.8f),
                                Mat.FXInstance(new Color(0.75f, 0.5f, 1f, 0.28f), Mat.Solid));
            beam.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<CapsuleCollider>().center = new Vector3(0, 2f, 0);
        }
        else
        {
            var holder = Geo.Pivot(go.transform, "Item", new Vector3(0, 1.2f, 0));
            Geo.Box(holder, Vector3.zero, Vector3.one * 0.6f, Mat.Toon(color, 0, color * 0.6f), new Vector3(45, 45, 0));
            holder.gameObject.AddComponent<Spinner>().speed = new Vector3(0, 120, 0);
            holder.gameObject.AddComponent<Bobber>().amplitude = 0.25f;
            VFX.Glow(holder, new Color(color.r, color.g, color.b, 0.7f), 2.6f);
            c.range = 2.6f;
            // Columna de luz visible desde lejos para encontrar el objeto de la misión
            var beam = Geo.Mesh(Geo.Primitive(PrimitiveType.Cylinder), go.transform, "Columna", new Vector3(0, 12f, 0), new Vector3(0.7f, 12f, 0.7f),
                                Mat.FXInstance(new Color(color.r, color.g, color.b, 0.3f), Mat.Solid));
            beam.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return c;
    }

    public void Light()
    {
        if (pillar)
        {
            transform.GetChild(1).GetComponent<MeshRenderer>().sharedMaterial = Mat.Toon(Story.CloudFrontColor, 0, Story.CloudFrontColor * 0.7f);
            VFX.Glow(transform.GetChild(1), new Color(0.8f, 0.5f, 1f, 0.7f), 4f);
            VFX.Pillar(transform.position, Story.CloudFrontColor, 12f);
            enabled = false;
            Destroy(this);
        }
        else
        {
            VFX.Burst(transform.position + Vector3.up, new Color(0.6f, 0.9f, 1f), 30, 5f, 0.5f, 0.8f, -0.4f);
            Destroy(gameObject);
        }
    }
}

/// <summary>Torre Route 53: viaje rápido.</summary>
public class TowerPoint : Interactable
{
    public int index;
    public override string Label { get { return "Torre Route 53: viajar"; } }
    public override void Use() { Game.I.OpenTravel(); }
}

/// <summary>Portal de mazmorra.</summary>
public class Portal : Interactable
{
    public int index;
    public override string Label { get { return "Entrar: " + Story.Dungeons[index].name; } }
    public override bool Available { get { return !Game.I.DungeonActive; } }
    public override void Use() { Game.I.StartDungeon(index); }
}

/// <summary>Tienda de Don Billing.</summary>
public class ShopPoint : Interactable
{
    public override string Label { get { return "Tienda de Don Billing"; } }
    public override void Use() { Game.I.OpenShop(); }
}
