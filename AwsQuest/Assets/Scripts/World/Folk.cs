using UnityEngine;

/// <summary>
/// Habitantes de Nubaria: personajes redondeados de estilo chibi, hechos con mallas suaves (Sdf),
/// con ropa, piel, peinado y sombrero variables. Devuelven un Props.Rig para animarlos.
/// </summary>
public static class Folk
{
    static Mesh torso, head, hair, hairLong;

    static readonly Color[] Skins = { new Color(1f, 0.86f, 0.72f), new Color(0.93f, 0.72f, 0.55f), new Color(0.72f, 0.5f, 0.36f), new Color(0.5f, 0.34f, 0.24f) };
    static readonly Color[] Hairs = { new Color(0.2f, 0.13f, 0.08f), new Color(0.45f, 0.28f, 0.14f), new Color(0.95f, 0.8f, 0.45f), new Color(0.12f, 0.12f, 0.14f), new Color(0.75f, 0.3f, 0.2f), new Color(0.85f, 0.85f, 0.9f) };
    static readonly Color[] Pants = { new Color(0.25f, 0.3f, 0.45f), new Color(0.35f, 0.28f, 0.22f), new Color(0.2f, 0.22f, 0.25f), new Color(0.4f, 0.45f, 0.35f) };

    static void BuildMeshes()
    {
        torso = Sdf.Build(p =>
        {
            float body = Sdf.Ellipsoid(p, new Vector3(0, 0.45f, 0), new Vector3(0.42f, 0.5f, 0.34f));
            float hips = Sdf.Ellipsoid(p, new Vector3(0, 0.12f, 0), new Vector3(0.4f, 0.22f, 0.32f));
            return Sdf.SMin(body, hips, 0.15f);
        }, p => Color.white, new Vector3(-0.55f, -0.2f, -0.5f), new Vector3(0.55f, 1.05f, 0.5f), 0.04f);

        head = Sdf.Build(p =>
        {
            float skull = Sdf.Ellipsoid(p, new Vector3(0, 0.36f, 0), new Vector3(0.4f, 0.38f, 0.38f));
            float cheeks = Sdf.Ellipsoid(p, new Vector3(0, 0.24f, 0.08f), new Vector3(0.38f, 0.26f, 0.32f));
            float nose = Sdf.Sphere(p, new Vector3(0, 0.3f, 0.38f), 0.06f);
            return Sdf.SMin(Sdf.SMin(skull, cheeks, 0.12f), nose, 0.05f);
        }, p => Color.white, new Vector3(-0.5f, -0.1f, -0.5f), new Vector3(0.5f, 0.85f, 0.55f), 0.035f);

        hair = Sdf.Build(p =>
        {
            float cap = Sdf.Ellipsoid(p, new Vector3(0, 0.46f, -0.04f), new Vector3(0.43f, 0.36f, 0.42f));
            float cut = -(p.y - 0.4f + Mathf.Max(0f, p.z) * 0.6f);   // deja la cara al descubierto
            return Mathf.Max(cap, cut);
        }, p => Color.white, new Vector3(-0.55f, 0f, -0.55f), new Vector3(0.55f, 0.9f, 0.55f), 0.035f);

        hairLong = Sdf.Build(p =>
        {
            float cap = Sdf.Ellipsoid(p, new Vector3(0, 0.42f, -0.06f), new Vector3(0.44f, 0.42f, 0.42f));
            float back = Sdf.Ellipsoid(p, new Vector3(0, 0.1f, -0.2f), new Vector3(0.38f, 0.42f, 0.22f));
            float cut = -(p.y - 0.36f + Mathf.Max(0f, p.z) * 0.9f);
            return Mathf.Max(Sdf.SMin(cap, back, 0.1f), cut);
        }, p => Color.white, new Vector3(-0.55f, -0.4f, -0.55f), new Vector3(0.55f, 0.9f, 0.55f), 0.035f);
    }

    /// <summary>Crea un personaje. hat: -1 ninguno, 0 sombrero, 1 capucha, 2 casco, 3 corona.</summary>
    public static Props.Rig Build(Transform parent, int seed, Color shirt, float height = 2.3f, int hat = -1)
    {
        if (torso == null) BuildMeshes();
        var rng = new System.Random(seed);
        Color skin = Skins[rng.Next(Skins.Length)];
        Color hairC = Hairs[rng.Next(Hairs.Length)];
        Color pants = Pants[rng.Next(Pants.Length)];
        bool longHair = rng.NextDouble() < 0.45;

        // Personaje animado descargado (Quaternius) si está disponible; si no, el modelo SDF propio.
        var model = Props.Villagers[Mathf.Abs(seed) % Props.Villagers.Length];
        var animated = Props.Character(parent, model, height, skin, shirt);
        if (animated != null) return animated;

        var root = new GameObject("Habitante").transform;
        root.SetParent(parent, false);
        root.localScale = Vector3.one * (height / 2.3f);
        var rig = new Props.Rig { root = root };
        Material shirtM = Mat.Character(shirt, 0.02f), skinM = Mat.Character(skin, 0.02f), pantsM = Mat.Character(pants, 0.02f);
        Material hairM = Mat.Character(hairC, 0.02f), dark = Mat.Character(new Color(0.08f, 0.08f, 0.1f), 0f);

        rig.legL = Geo.Pivot(root, "leg-left", new Vector3(-0.17f, 0.72f, 0));
        rig.legR = Geo.Pivot(root, "leg-right", new Vector3(0.17f, 0.72f, 0));
        foreach (var leg in new[] { rig.legL, rig.legR })
        {
            Geo.Caps(leg, new Vector3(0, -0.36f, 0), new Vector3(0.24f, 0.36f, 0.24f), pantsM);
            Geo.Ball(leg, new Vector3(0, -0.7f, 0.07f), new Vector3(0.26f, 0.14f, 0.36f), Mat.Character(new Color(0.3f, 0.2f, 0.15f), 0.015f));
        }
        rig.torso = Geo.Pivot(root, "torso", new Vector3(0, 0.62f, 0));
        Geo.Mesh(torso, rig.torso, "Cuerpo", Vector3.zero, Vector3.one, shirtM);
        Geo.Ball(rig.torso, new Vector3(0, 0.1f, 0), new Vector3(0.84f, 0.12f, 0.7f), Mat.Character(shirt * 0.6f, 0.015f));
        rig.armL = Geo.Pivot(rig.torso, "arm-left", new Vector3(-0.42f, 0.78f, 0));
        rig.armR = Geo.Pivot(rig.torso, "arm-right", new Vector3(0.42f, 0.78f, 0));
        foreach (var arm in new[] { rig.armL, rig.armR })
        {
            float s = arm == rig.armL ? -1f : 1f;
            Geo.Caps(arm, new Vector3(s * 0.05f, -0.28f, 0), new Vector3(0.2f, 0.3f, 0.2f), shirtM);
            Geo.Ball(arm, new Vector3(s * 0.06f, -0.6f, 0), Vector3.one * 0.18f, skinM);
        }
        rig.head = Geo.Pivot(rig.torso, "head", new Vector3(0, 1f, 0));
        Geo.Mesh(head, rig.head, "Cabeza", Vector3.zero, Vector3.one, skinM);
        Geo.Mesh(longHair ? hairLong : hair, rig.head, "Pelo", Vector3.zero, Vector3.one, hairM);
        for (int s = -1; s <= 1; s += 2)
        {
            Geo.Ball(rig.head, new Vector3(s * 0.14f, 0.38f, 0.33f), new Vector3(0.09f, 0.13f, 0.06f), dark);
            Geo.Ball(rig.head, new Vector3(s * 0.12f, 0.41f, 0.36f), Vector3.one * 0.03f, Mat.Character(Color.white, 0f));
            Geo.Ball(rig.head, new Vector3(s * 0.24f, 0.24f, 0.3f), new Vector3(0.1f, 0.05f, 0.04f), Mat.Character(new Color(1f, 0.55f, 0.55f), 0f));
        }
        Geo.Ball(rig.head, new Vector3(0, 0.16f, 0.35f), new Vector3(0.12f, 0.04f, 0.04f), Mat.Character(new Color(0.5f, 0.2f, 0.2f), 0f));

        Material hatM = Mat.Character(shirt * 0.75f, 0.02f);
        switch (hat)
        {
            case 0:
                Geo.Cyl(rig.head, new Vector3(0, 0.74f, 0), new Vector3(1.05f, 0.03f, 1.05f), hatM);
                Geo.Cyl(rig.head, new Vector3(0, 0.88f, 0), new Vector3(0.56f, 0.16f, 0.56f), hatM);
                break;
            case 1:
                Geo.ConeObj(rig.head, new Vector3(0, 0.6f, -0.04f), new Vector3(0.9f, 0.95f, 0.9f), hatM, new Vector3(-10, 0, 0));
                break;
            case 2:
                Geo.Ball(rig.head, new Vector3(0, 0.5f, -0.02f), new Vector3(0.88f, 0.7f, 0.88f), Mat.Character(new Color(0.72f, 0.74f, 0.8f), 0.02f));
                Geo.Box(rig.head, new Vector3(0, 0.88f, 0), new Vector3(0.08f, 0.25f, 0.6f), hatM);
                break;
            case 3:
                Geo.Cyl(rig.head, new Vector3(0, 0.78f, 0), new Vector3(0.62f, 0.12f, 0.62f), Mat.Character(new Color(0.95f, 0.78f, 0.3f), 0.02f));
                break;
        }
        return rig;
    }
}
