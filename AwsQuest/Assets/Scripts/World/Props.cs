using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Modelos 3D descargados (Kenney, CC0): los carga de Resources/Kenney, convierte sus materiales
/// al sombreado anime del juego y los escala a tamaño de mundo.
/// </summary>
public static class Props
{
    static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
    static readonly Dictionary<Material, Material> converted = new Dictionary<Material, Material>();

    public static bool Has(string path) { return Load(path) != null; }

    static GameObject Load(string path)
    {
        GameObject g;
        if (!prefabs.TryGetValue(path, out g))
        {
            g = Resources.Load<GameObject>("Kenney/" + path);
            prefabs[path] = g;
        }
        return g;
    }

    /// <summary>Instancia un modelo. scale = factor sobre el tamaño original del modelo.</summary>
    public static GameObject Spawn(string path, Transform parent, Vector3 worldPos, float yaw, float scale, bool outline = false)
    {
        var prefab = Load(path);
        if (prefab == null) return null;
        var go = Object.Instantiate(prefab);
        go.name = path;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        go.transform.localScale = Vector3.one * scale;
        foreach (var anim in go.GetComponentsInChildren<Animator>()) Object.Destroy(anim);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = Convert(mats[i], outline);
            r.sharedMaterials = mats;
        }
        return go;
    }

    static Material Convert(Material src, bool outline)
    {
        if (src == null) return Mat.Toon(Color.white);
        Material m;
        if (!outline && converted.TryGetValue(src, out m)) return m;
        Color c = src.HasProperty("_Color") ? src.color : Color.white;
        c.a = 1f;
        // Paleta más natural (verdes cálidos en vez de turquesa) para un aspecto de mundo de fantasía
        switch (src.name)
        {
            case "leafsGreen": c = new Color(0.42f, 0.76f, 0.3f); break;
            case "leafsDark": c = new Color(0.2f, 0.52f, 0.3f); break;
            case "grass": c = new Color(0.47f, 0.8f, 0.34f); break;
            case "stone": c = new Color(0.74f, 0.75f, 0.8f); break;
            case "woodBark": c = new Color(0.62f, 0.4f, 0.26f); break;
            case "woodBarkDark": c = new Color(0.45f, 0.3f, 0.22f); break;
            case "dirt": c = new Color(0.62f, 0.5f, 0.42f); break;
        }
        Texture tex = src.HasProperty("_MainTex") ? src.mainTexture : null;
        string n = src.name.ToLowerInvariant();
        float wind = n.Contains("leaf") ? 0.9f : 0f;
        if (n.Contains("water")) return Mat.Toon(new Color(0.45f, 0.8f, 1f), 0, new Color(0.1f, 0.25f, 0.35f));
        m = outline ? Mat.Character(c, 0.012f) : Mat.Toon(c, wind);
        if (tex != null)
        {
            m = new Material(m);
            m.mainTexture = tex;
            m.enableInstancing = true;
        }
        if (!outline) converted[src] = m;
        return m;
    }

    /// <summary>Añade una caja de colisión que envuelve el modelo.</summary>
    public static void Solid(GameObject go, float shrink = 0.9f)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        var col = go.AddComponent<BoxCollider>();
        Vector3 s = go.transform.lossyScale;
        col.center = go.transform.InverseTransformPoint(b.center);
        Vector3 size = Quaternion.Inverse(go.transform.rotation) * b.size;
        col.size = new Vector3(Mathf.Abs(size.x) / s.x, Mathf.Abs(size.y) / s.y, Mathf.Abs(size.z) / s.z) * shrink;
    }

    /// <summary>Personaje de bloques (Blocky Characters) con sus huesos para animarlo.</summary>
    public class Rig
    {
        public Transform root, legL, legR, armL, armR, head, torso;

        public void Walk(float phase, float amount)
        {
            float s = Mathf.Sin(phase) * 35f * amount;
            if (legL != null) legL.localRotation = Quaternion.Euler(s, 0, 0);
            if (legR != null) legR.localRotation = Quaternion.Euler(-s, 0, 0);
            if (armL != null) armL.localRotation = Quaternion.Euler(-s * 0.8f, 0, 0);
            if (armR != null) armR.localRotation = Quaternion.Euler(s * 0.8f, 0, 0);
        }

        public void Idle(float t)
        {
            if (head != null) head.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.9f) * 4f, Mathf.Sin(t * 0.5f) * 15f, 0);
            if (armL != null) armL.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 4f, 0, 0);
            if (armR != null) armR.localRotation = Quaternion.Euler(-Mathf.Sin(t * 1.3f) * 4f, 0, 0);
            if (legL != null) legL.localRotation = Quaternion.identity;
            if (legR != null) legR.localRotation = Quaternion.identity;
        }

        public void Wave(float t)
        {
            if (armR != null) armR.localRotation = Quaternion.Euler(0, 0, 150f + Mathf.Sin(t * 8f) * 20f);
        }
    }

    public static readonly string[] People = { "a", "b", "c", "d", "e", "f", "g", "h", "i", "k", "l", "m", "n", "o", "p", "q", "r" };

    public static Rig Person(Transform parent, int index, float height = 2.3f)
    {
        var go = Spawn("People/character-" + People[Mathf.Abs(index) % People.Length], parent, parent.position, parent.eulerAngles.y, height / 2.7f, true);
        if (go == null) return null;
        var rig = new Rig { root = go.transform };
        foreach (var t in go.GetComponentsInChildren<Transform>())
        {
            switch (t.name)
            {
                case "leg-left": rig.legL = t; break;
                case "leg-right": rig.legR = t; break;
                case "arm-left": rig.armL = t; break;
                case "arm-right": rig.armR = t; break;
                case "head": rig.head = t; break;
                case "torso": rig.torso = t; break;
            }
        }
        return rig;
    }

    // ------------------------------------------------------------------ Casas modulares

    /// <summary>
    /// Casa de w x d módulos (Fantasy Town Kit): paredes con puerta y ventanas y tejado en punta.
    /// </summary>
    public static void House(Transform parent, Vector3 pos, float yaw, int w, int d, bool wood, float scale)
    {
        var root = new GameObject("Casa").transform;
        root.SetParent(parent, false);
        root.position = pos;
        root.rotation = Quaternion.Euler(0, yaw, 0);
        root.localScale = Vector3.one * scale;
        string prefix = wood ? "Town/wall-wood" : "Town/wall";
        for (int floor = 0; floor < 2; floor++)
        {
            float y = floor;
            for (int i = 0; i < w; i++)
                for (int j = 0; j < d; j++)
                {
                    Vector3 cell = new Vector3(i - (w - 1) / 2f, y, j - (d - 1) / 2f);
                    if (i == 0) Piece(root, Pick(prefix, floor, i + j), cell, 0);
                    if (i == w - 1) Piece(root, Pick(prefix, floor, i + j + 1), cell, 180);
                    if (j == d - 1) Piece(root, Pick(prefix, floor, i + j + 2), cell, 90);
                    if (j == 0)
                    {
                        bool door = floor == 0 && i == w / 2;
                        Piece(root, door ? prefix + "-door" : Pick(prefix, floor, i + j + 3), cell, 270);
                    }
                }
        }
        var roof = Spawn(w >= 3 ? "Town/roof-high-point" : "Town/roof-point", root, Vector3.zero, 0, 1f);
        if (roof != null)
        {
            roof.transform.localPosition = new Vector3(0, 2f, 0);
            roof.transform.localScale = new Vector3(w / 1.1f * 1.04f, Mathf.Max(w, d) * 0.55f, d / 1.1f * 1.04f);
        }
        var chimney = Spawn("Town/chimney", root, Vector3.zero, 0, 1f);
        if (chimney != null) chimney.transform.localPosition = new Vector3(w * 0.25f, 2f, d * 0.2f);
        var col = root.gameObject.AddComponent<BoxCollider>();
        col.center = new Vector3(0, 1f, 0);
        col.size = new Vector3(w, 2f, d);
    }

    static string Pick(string prefix, int floor, int k)
    {
        if (floor == 1) return k % 2 == 0 ? prefix + "-window-small" : prefix;
        return k % 3 == 0 ? prefix : prefix + "-window-shutters";
    }

    static void Piece(Transform root, string path, Vector3 localPos, float yaw)
    {
        var p = Spawn(path, root, Vector3.zero, 0, 1f);
        if (p == null) return;
        p.transform.localPosition = localPos;
        p.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        p.transform.localScale = Vector3.one;
    }
}
