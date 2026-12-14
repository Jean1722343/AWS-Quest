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

    void Build()
    {
        phase = Random.value * 10f;
        Color skin = new Color(1f, 0.86f, 0.72f);
        body = Geo.Pivot(transform, "Body", Vector3.zero);
        Geo.Caps(body, new Vector3(0, 1f, 0), new Vector3(1f, 0.95f, 0.85f), Mat.Character(def.color, 0.025f));
        Geo.Box(body, new Vector3(0, 0.7f, 0), new Vector3(1.05f, 0.18f, 0.9f), Mat.Character(def.color * 0.6f, 0.01f));
        for (int s = -1; s <= 1; s += 2)
            Geo.Caps(body, new Vector3(s * 0.55f, 1.15f, 0.05f), new Vector3(0.25f, 0.45f, 0.25f), Mat.Character(def.color * 0.85f, 0.02f), new Vector3(0, 0, s * 12));
        head = Geo.Pivot(body, "Head", new Vector3(0, 2.25f, 0));
        Geo.Ball(head, Vector3.zero, Vector3.one * 0.85f, Mat.Character(skin, 0.025f));
        for (int s = -1; s <= 1; s += 2)
        {
            Geo.Ball(head, new Vector3(s * 0.17f, 0.05f, 0.36f), new Vector3(0.16f, 0.2f, 0.1f), Mat.Character(new Color(0.1f, 0.1f, 0.15f), 0f));
            Geo.Ball(head, new Vector3(s * 0.28f, -0.1f, 0.3f), new Vector3(0.12f, 0.07f, 0.05f), Mat.Character(new Color(1f, 0.6f, 0.6f), 0f));
        }
        Material hat = Mat.Character(def.color * 0.7f, 0.02f);
        switch (def.hat)
        {
            case 0: // sombrero de ala
                Geo.Cyl(head, new Vector3(0, 0.38f, 0), new Vector3(1.3f, 0.04f, 1.3f), hat);
                Geo.Cyl(head, new Vector3(0, 0.58f, 0), new Vector3(0.7f, 0.2f, 0.7f), hat);
                break;
            case 1: // capucha de mago
                Geo.ConeObj(head, new Vector3(0, 0.2f, -0.05f), new Vector3(1f, 1.2f, 1f), hat, new Vector3(-10, 0, 0));
                break;
            case 2: // casco
                Geo.Ball(head, new Vector3(0, 0.15f, -0.02f), new Vector3(0.95f, 0.75f, 0.95f), Mat.Character(new Color(0.7f, 0.72f, 0.78f), 0.02f));
                Geo.Box(head, new Vector3(0, 0.55f, 0), new Vector3(0.1f, 0.3f, 0.7f), hat);
                break;
            default: // corona / tricornio
                Geo.Cyl(head, new Vector3(0, 0.42f, 0), new Vector3(0.7f, 0.15f, 0.7f), Mat.Character(new Color(0.95f, 0.78f, 0.3f), 0.02f));
                break;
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
        body.localScale = new Vector3(1f, 1f + Mathf.Sin(t * 2f) * 0.02f, 1f);
        if (marker.text.Length > 0) marker.transform.localPosition = new Vector3(0, 4f + Mathf.Sin(t * 3f) * 0.15f, 0);
        var p = Player.I;
        if (p != null)
        {
            Vector3 d = p.transform.position - transform.position;
            d.y = 0;
            if (d.magnitude < 10f && d.sqrMagnitude > 0.1f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 4f);
            head.localRotation = Quaternion.Euler(Mathf.Sin(t) * 4f, 0, Mathf.Sin(t * 0.7f) * 5f);
        }
    }
}

/// <summary>Cofre del tesoro: se abre con animación y suelta botín.</summary>
public class Chest : Interactable
{
    public int index;
    public bool opened;
    Transform lid;
    GameObject sparkle;
    float openT = -1f;

    public override string Label { get { return "Abrir cofre"; } }
    public override bool Available { get { return !opened; } }
    public override void Use() { if (!opened) Game.I.OpenChest(this); }

    public static Chest Create(int index, Vector3 pos, bool opened)
    {
        var go = new GameObject("Cofre " + index);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, (index * 67) % 360, 0);
        var c = go.AddComponent<Chest>();
        c.index = index;
        c.Build(opened);
        return c;
    }

    void Build(bool isOpen)
    {
        Material wood = Mat.Character(new Color(0.6f, 0.36f, 0.18f), 0.02f);
        Material gold = Mat.Character(new Color(1f, 0.78f, 0.25f), 0.015f, new Color(0.25f, 0.15f, 0f));
        Geo.Box(transform, new Vector3(0, 0.45f, 0), new Vector3(1.6f, 0.9f, 1f), wood);
        Geo.Box(transform, new Vector3(0, 0.45f, 0), new Vector3(1.66f, 0.15f, 1.06f), gold);
        for (int s = -1; s <= 1; s += 2) Geo.Box(transform, new Vector3(s * 0.6f, 0.45f, 0), new Vector3(0.12f, 0.92f, 1.04f), gold);
        lid = Geo.Pivot(transform, "Lid", new Vector3(0, 0.9f, -0.5f));
        Geo.Box(lid, new Vector3(0, 0.18f, 0.5f), new Vector3(1.62f, 0.36f, 1.02f), wood);
        Geo.Box(lid, new Vector3(0, 0.18f, 1.02f), new Vector3(0.3f, 0.3f, 0.06f), gold);
        for (int s = -1; s <= 1; s += 2) Geo.Box(lid, new Vector3(s * 0.6f, 0.18f, 0.5f), new Vector3(0.12f, 0.38f, 1.04f), gold);
        var box = gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0, 0.6f, 0);
        box.size = new Vector3(1.6f, 1.2f, 1f);
        if (isOpen)
        {
            opened = true;
            lid.localRotation = Quaternion.Euler(-110f, 0, 0);
        }
        else
        {
            sparkle = VFX.Glow(transform, new Color(1f, 0.85f, 0.4f, 0.55f), 3.2f, new Vector3(0, 1f, 0));
            sparkle.AddComponent<Bobber>().amplitude = 0.2f;
        }
    }

    public void PlayOpen()
    {
        opened = true;
        openT = 0f;
        if (sparkle != null) Destroy(sparkle);
        VFX.Burst(transform.position + Vector3.up * 1.2f, new Color(1f, 0.85f, 0.3f), 40, 6f, 0.5f, 1f, -0.5f);
        VFX.Pillar(transform.position, new Color(1f, 0.85f, 0.4f), 6f);
    }

    void Update()
    {
        if (openT < 0f || openT > 1f) return;
        openT += Time.deltaTime * 2.5f;
        float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(openT), 3f);
        lid.localRotation = Quaternion.Euler(-110f * e, 0, 0);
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
