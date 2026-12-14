using UnityEngine;

/// <summary>Construye personajes y escenario con figuras primitivas (sin modelos 3D externos).</summary>
public static class WorldBuilder
{
    public static readonly Quaternion CameraRotation = Quaternion.Euler(42f, 0f, 0f);

    public static GameObject Part(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale,
                                  Color color, Vector3 euler = default, bool keepCollider = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material.color = color;
        if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
        return go;
    }

    /// <summary>Texto flotante en el mundo, orientado hacia la cámara.</summary>
    public static TextMesh WorldText(Transform parent, string text, Vector3 localPos, float charSize, Color color)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.rotation = CameraRotation;
        var tm = go.AddComponent<TextMesh>();
        tm.font = UIFactory.Font;
        go.GetComponent<MeshRenderer>().sharedMaterial = UIFactory.Font.material;
        tm.text = text;
        tm.fontSize = 64;
        tm.characterSize = charSize;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        return tm;
    }

    /// <summary>Dino, el protagonista. Devuelve el nodo "Model" (hijo de root).</summary>
    public static Transform BuildDino(Transform root)
    {
        var model = new GameObject("Model").transform;
        model.SetParent(root, false);

        Color green = new Color(0.30f, 0.75f, 0.35f);
        Color dark = new Color(0.18f, 0.55f, 0.25f);
        Color belly = new Color(0.86f, 0.95f, 0.60f);
        Color spike = new Color(1f, 0.6f, 0f);

        Part(PrimitiveType.Sphere, model, "Body", new Vector3(0, 0.95f, 0), new Vector3(1.1f, 1.0f, 1.5f), green);
        Part(PrimitiveType.Sphere, model, "Belly", new Vector3(0, 0.85f, 0.14f), new Vector3(0.9f, 0.8f, 1.3f), belly);
        Part(PrimitiveType.Sphere, model, "Head", new Vector3(0, 1.62f, 0.72f), Vector3.one * 0.85f, green);
        Part(PrimitiveType.Sphere, model, "Snout", new Vector3(0, 1.5f, 1.15f), new Vector3(0.6f, 0.45f, 0.6f), green);
        Part(PrimitiveType.Sphere, model, "Tail1", new Vector3(0, 0.78f, -0.9f), new Vector3(0.6f, 0.5f, 1.0f), green);
        Part(PrimitiveType.Sphere, model, "Tail2", new Vector3(0, 0.62f, -1.5f), new Vector3(0.35f, 0.3f, 0.8f), green);

        for (int side = -1; side <= 1; side += 2)
        {
            Part(PrimitiveType.Sphere, model, "Eye", new Vector3(side * 0.22f, 1.80f, 1.02f), Vector3.one * 0.2f, Color.white);
            Part(PrimitiveType.Sphere, model, "Pupil", new Vector3(side * 0.23f, 1.81f, 1.11f), Vector3.one * 0.09f, Color.black);
            Part(PrimitiveType.Sphere, model, "Arm", new Vector3(side * 0.5f, 1.05f, 0.5f), Vector3.one * 0.22f, dark);
            Part(PrimitiveType.Cylinder, model, side < 0 ? "LegL" : "LegR",
                 new Vector3(side * 0.35f, 0.3f, 0), new Vector3(0.3f, 0.3f, 0.3f), dark);
        }

        Vector3 spikeScale = Vector3.one * 0.22f;
        Vector3 spikeRot = new Vector3(45f, 0, 0);
        Part(PrimitiveType.Cube, model, "Spike", new Vector3(0, 2.02f, 0.6f), spikeScale, spike, spikeRot);
        Part(PrimitiveType.Cube, model, "Spike", new Vector3(0, 1.45f, -0.1f), spikeScale, spike, spikeRot);
        Part(PrimitiveType.Cube, model, "Spike", new Vector3(0, 1.33f, -0.5f), spikeScale, spike, spikeRot);
        Part(PrimitiveType.Cube, model, "Spike", new Vector3(0, 1.05f, -0.98f), spikeScale, spike, spikeRot);
        return model;
    }

    public static void BuildNpc(Transform root, Color color)
    {
        Part(PrimitiveType.Capsule, root, "Body", new Vector3(0, 1f, 0), new Vector3(0.9f, 1f, 0.9f), color, default, true);
        Part(PrimitiveType.Sphere, root, "Head", new Vector3(0, 2.25f, 0), Vector3.one * 0.7f, new Color(1f, 0.87f, 0.72f));
        Part(PrimitiveType.Cube, root, "Hat", new Vector3(0, 2.68f, 0), new Vector3(0.85f, 0.2f, 0.85f), color * 0.6f);
        for (int side = -1; side <= 1; side += 2)
            Part(PrimitiveType.Sphere, root, "Eye", new Vector3(side * 0.15f, 2.3f, -0.3f), Vector3.one * 0.1f, Color.black);
    }

    public static void BuildBug(Transform root, Color color)
    {
        Color dark = color * 0.45f;
        dark.a = 1f;
        Part(PrimitiveType.Sphere, root, "Body", new Vector3(0, 0.8f, 0), new Vector3(1.3f, 1.0f, 1.5f), color);
        for (int side = -1; side <= 1; side += 2)
        {
            Part(PrimitiveType.Sphere, root, "Eye", new Vector3(side * 0.3f, 1.05f, -0.55f), Vector3.one * 0.32f, Color.white);
            Part(PrimitiveType.Sphere, root, "Pupil", new Vector3(side * 0.3f, 1.05f, -0.7f), Vector3.one * 0.14f, Color.black);
            Part(PrimitiveType.Cube, root, "Antenna", new Vector3(side * 0.22f, 1.5f, -0.3f), new Vector3(0.06f, 0.5f, 0.06f), dark,
                 new Vector3(0, 0, side * -15f));
            for (int k = -1; k <= 1; k++)
                Part(PrimitiveType.Cube, root, "Leg", new Vector3(side * 0.8f, 0.4f, k * 0.45f), new Vector3(0.7f, 0.1f, 0.1f), dark,
                     new Vector3(0, 0, side * -30f));
        }
    }

    public static void BuildTemple(Transform root, Color color, string label)
    {
        Color roof = color * 0.6f;
        roof.a = 1f;
        Color stone = new Color(0.88f, 0.88f, 0.84f);
        Part(PrimitiveType.Cube, root, "Building", new Vector3(0, 2f, 4f), new Vector3(5f, 4f, 3f), stone, default, true);
        Part(PrimitiveType.Cube, root, "Roof", new Vector3(0, 4.3f, 4f), new Vector3(5.8f, 0.6f, 3.8f), roof);
        Part(PrimitiveType.Cube, root, "Banner", new Vector3(0, 3.2f, 2.47f), new Vector3(3.2f, 0.9f, 0.08f), color);
        Part(PrimitiveType.Cube, root, "Door", new Vector3(0, 1f, 2.48f), new Vector3(1.2f, 2f, 0.08f), UIFactory.Ink);
        for (int side = -1; side <= 1; side += 2)
            Part(PrimitiveType.Cylinder, root, "Column", new Vector3(side * 2.2f, 2f, 2.2f), new Vector3(0.5f, 2f, 0.5f), color, default, true);
        WorldText(root, label, new Vector3(0, 6.3f, 4f), 0.16f, Color.white);
    }

    public static void BuildTree(Transform root, float tint)
    {
        Part(PrimitiveType.Cylinder, root, "Trunk", new Vector3(0, 1f, 0), new Vector3(0.5f, 1f, 0.5f),
             new Vector3(0.45f, 0.3f, 0.15f).ToColor(), default, true);
        Part(PrimitiveType.Sphere, root, "Leaves", new Vector3(0, 2.9f, 0), Vector3.one * 2.4f,
             new Color(0.12f + tint * 0.1f, 0.5f + tint * 0.2f, 0.2f));
    }

    static Color ToColor(this Vector3 v) { return new Color(v.x, v.y, v.z); }
}
