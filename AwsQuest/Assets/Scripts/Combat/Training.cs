using UnityEngine;

/// <summary>Muñeco de entrenamiento: recibe golpes y nunca muere (tutorial interactivo).</summary>
public class PracticeDummy : Unit
{
    Transform body;

    public static PracticeDummy Create(Vector3 pos)
    {
        var go = new GameObject("Bug de prácticas");
        go.transform.position = pos;
        var d = go.AddComponent<PracticeDummy>();
        d.displayName = "Bug de prácticas";
        d.maxHp = d.hp = 999999f;
        d.radius = 0.9f;
        Material wood = Mat.Character(new Color(0.6f, 0.42f, 0.25f), 0.02f);
        Material straw = Mat.Character(new Color(0.95f, 0.82f, 0.45f), 0.02f);
        Geo.Cyl(go.transform, new Vector3(0, 0.9f, 0), new Vector3(0.22f, 0.9f, 0.22f), wood);
        d.body = Geo.Pivot(go.transform, "Cuerpo", new Vector3(0, 1.2f, 0));
        Geo.Ball(d.body, new Vector3(0, 0.4f, 0), new Vector3(1.2f, 1.3f, 1f), straw);
        Geo.Ball(d.body, new Vector3(0, 1.3f, 0), Vector3.one * 0.8f, straw);
        for (int s = -1; s <= 1; s += 2)
        {
            Geo.Ball(d.body, new Vector3(s * 0.18f, 1.38f, 0.33f), Vector3.one * 0.2f, Mat.Character(Color.white, 0.01f));
            Geo.Ball(d.body, new Vector3(s * 0.18f, 1.38f, 0.42f), Vector3.one * 0.09f, Mat.Character(Color.black, 0f));
            Geo.Box(d.body, new Vector3(s * 0.7f, 0.6f, 0), new Vector3(0.9f, 0.15f, 0.15f), wood);
        }
        Geo.Label(go.transform, "Bug de prácticas", new Vector3(0, 3.6f, 0), 0.07f, new Color(1f, 0.9f, 0.6f));
        go.AddComponent<CapsuleCollider>().center = new Vector3(0, 1f, 0);
        d.CacheRenderers();
        return d;
    }

    void Update()
    {
        UpdateFlash();
        if (body != null) body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.identity, Time.deltaTime * 6f);
    }

    protected override void OnHit(float amount)
    {
        hp = maxHp;
        if (body != null) body.localRotation = Quaternion.Euler(Random.Range(-25f, -10f), 0, Random.Range(-15f, 15f));
        AudioFx.Play("hit", 0.5f);
    }

    protected override void Die() { hp = maxHp; }
}

/// <summary>Bucket de prácticas: cuenta los Objetos S3 que le disparan (PUT de objetos).</summary>
public class PracticeBucket : Unit
{
    public int objects;
    TextMesh counter;

    public static PracticeBucket Create(Vector3 pos)
    {
        var go = new GameObject("Bucket de prácticas");
        go.transform.position = pos;
        var b = go.AddComponent<PracticeBucket>();
        b.displayName = "Bucket de prácticas";
        b.maxHp = b.hp = 999999f;
        b.radius = 1.3f;
        Material green = Mat.Character(Story.S3Color, 0.03f);
        Geo.Cyl(go.transform, new Vector3(0, 1.1f, 0), new Vector3(2.2f, 1.1f, 2.2f), green);
        Geo.Cyl(go.transform, new Vector3(0, 2.25f, 0), new Vector3(2.5f, 0.08f, 2.5f), Mat.Character(new Color(0.15f, 0.4f, 0.15f), 0.02f));
        Geo.Cyl(go.transform, new Vector3(0, 2.2f, 0), new Vector3(1.9f, 0.05f, 1.9f), Mat.Character(new Color(0.08f, 0.2f, 0.08f), 0f));
        Geo.Label(go.transform, "s3://cody-entrenamiento", new Vector3(0, 3.6f, 0), 0.06f, new Color(0.7f, 1f, 0.7f));
        b.counter = Geo.Label(go.transform, "0 objetos", new Vector3(0, 3.1f, 0), 0.08f, Color.white);
        go.AddComponent<CapsuleCollider>().center = new Vector3(0, 1.1f, 0);
        b.CacheRenderers();
        return b;
    }

    void Update() { UpdateFlash(); }

    protected override void OnHit(float amount)
    {
        hp = maxHp;
        if (!ProjectileHit) return;
        objects++;
        counter.text = objects + (objects == 1 ? " objeto" : " objetos");
        VFX.Number(transform.position + Vector3.up * 3f, "PUT objeto " + objects, Story.S3Color + new Color(0.3f, 0.3f, 0.3f), 0.09f);
        AudioFx.Play("coin", 0.6f);
    }

    protected override void Die() { hp = maxHp; }
}
