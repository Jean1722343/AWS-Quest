using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Minimapa circular que gira con la cámara y mapa completo del reino.</summary>
public static class MapUI
{
    static Texture2D mapTex;
    const float ViewRadius = 70f;   // metros visibles en el minimapa

    /// <summary>Textura del mapa generada a partir de los colores del terreno.</summary>
    public static Texture2D Texture
    {
        get
        {
            if (mapTex == null) mapTex = World.BuildMapTexture();
            return mapTex;
        }
    }

    // ------------------------------------------------------------------ Niebla de exploración
    const int FogN = 64;
    static Texture2D fogTex;
    static bool[] explored;
    static bool dirty;

    public static Texture2D Fog
    {
        get
        {
            if (fogTex == null)
            {
                fogTex = new Texture2D(FogN, FogN, TextureFormat.RGBA32, false);
                fogTex.wrapMode = TextureWrapMode.Clamp;
                fogTex.filterMode = FilterMode.Bilinear;
                explored = new bool[FogN * FogN];
                Load(Game.I != null ? Game.I.save.fog : "");
            }
            return fogTex;
        }
    }

    static void Load(string data)
    {
        if (!string.IsNullOrEmpty(data))
        {
            try
            {
                var bytes = System.Convert.FromBase64String(data);
                for (int i = 0; i < explored.Length && i / 8 < bytes.Length; i++) explored[i] = (bytes[i / 8] & (1 << (i % 8))) != 0;
            }
            catch (System.FormatException) { }
        }
        Redraw();
    }

    static void Redraw()
    {
        var px = new Color[FogN * FogN];
        var fogColor = new Color(0.05f, 0.07f, 0.12f, 1f);
        for (int i = 0; i < px.Length; i++) px[i] = explored[i] ? Color.clear : fogColor;
        fogTex.SetPixels(px);
        fogTex.Apply();
        dirty = false;
    }

    /// <summary>Descubre el mapa alrededor de una posición.</summary>
    public static void Reveal(Vector3 world, float radius = 40f)
    {
        var tex = Fog;
        Vector2 uv = ToUV(world);
        float cell = World.Size / FogN;
        int r = Mathf.CeilToInt(radius / cell);
        int cx = Mathf.FloorToInt(uv.x * FogN), cy = Mathf.FloorToInt(uv.y * FogN);
        for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
            {
                if (x < 0 || y < 0 || x >= FogN || y >= FogN) continue;
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > r * r) continue;
                int i = x + y * FogN;
                if (!explored[i]) { explored[i] = true; dirty = true; }
            }
        if (dirty) Redraw();
    }

    public static bool IsExplored(Vector3 world)
    {
        var tex = Fog;
        Vector2 uv = ToUV(world);
        int x = Mathf.Clamp(Mathf.FloorToInt(uv.x * FogN), 0, FogN - 1), y = Mathf.Clamp(Mathf.FloorToInt(uv.y * FogN), 0, FogN - 1);
        return explored[x + y * FogN];
    }

    public static float ExploredPercent()
    {
        var tex = Fog;
        int n = 0;
        foreach (bool b in explored) if (b) n++;
        return 100f * n / explored.Length;
    }

    public static string Serialize()
    {
        if (explored == null) return Game.I != null ? Game.I.save.fog : "";
        var bytes = new byte[explored.Length / 8];
        for (int i = 0; i < explored.Length; i++) if (explored[i]) bytes[i / 8] |= (byte)(1 << (i % 8));
        return System.Convert.ToBase64String(bytes);
    }

    public static void ResetFog() { fogTex = null; explored = null; }

    static void FogOverlay(RectTransform parent)
    {
        var fog = new GameObject("Niebla", typeof(RectTransform)).AddComponent<RawImage>();
        fog.transform.SetParent(parent, false);
        fog.texture = Fog;
        fog.raycastTarget = false;
        UIFactory.Stretch(fog.rectTransform);
    }

    public static Vector2 ToUV(Vector3 world)
    {
        return new Vector2((world.x + World.Size / 2f) / World.Size, (world.z + World.Size / 2f) / World.Size);
    }

    // ------------------------------------------------------------------ Minimapa

    public class Mini : MonoBehaviour
    {
        RectTransform rotator, map, questDot, ring, me;
        readonly System.Collections.Generic.List<RectTransform> villages = new System.Collections.Generic.List<RectTransform>();
        RectTransform[] towerDots;
        readonly System.Collections.Generic.List<Image> mates = new System.Collections.Generic.List<Image>();
        RectTransform beacon;
        float size;

        public static Mini Build(Transform parent, Vector2 anchor, Vector2 pos, float size)
        {
            var frame = UIFactory.Box(parent, "Minimapa", new Color(0.05f, 0.07f, 0.12f, 0.85f));
            frame.sprite = UIFactory.Circle;
            UIFactory.Place(frame.rectTransform, anchor, pos, new Vector2(size + 10, size + 10));
            var maskImg = UIFactory.Box(frame.transform, "Mask", Color.white);
            maskImg.sprite = UIFactory.Circle;
            UIFactory.Place(maskImg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            maskImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            maskImg.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            maskImg.raycastTarget = false;

            // Tocar el minimapa abre el mapa completo
            frame.raycastTarget = true;
            frame.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (Game.I != null && !Game.I.Paused) { AudioFx.Click(); Game.I.ui.OpenMenu(1); } });
            var m = frame.gameObject.AddComponent<Mini>();
            m.size = size;
            m.rotator = UIFactory.Rect(maskImg.transform, "Rotator");
            UIFactory.Place(m.rotator, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            m.rotator.pivot = new Vector2(0.5f, 0.5f);
            var raw = new GameObject("Map", typeof(RectTransform)).AddComponent<RawImage>();
            raw.transform.SetParent(m.rotator, false);
            raw.texture = Texture;
            raw.raycastTarget = false;
            m.map = raw.rectTransform;
            float full = size * World.Size / (ViewRadius * 2f);
            m.map.anchorMin = m.map.anchorMax = new Vector2(0.5f, 0.5f);
            m.map.sizeDelta = new Vector2(full, full);

            FogOverlay(m.map);
            m.towerDots = new RectTransform[Story.Towers.Length];
            for (int i = 0; i < Story.Towers.Length; i++)
            {
                var d = UIFactory.Box(m.map, "Torre", new Color(0.75f, 0.5f, 1f));
                d.sprite = UIFactory.Circle;
                d.raycastTarget = false;
                d.rectTransform.anchorMin = d.rectTransform.anchorMax = ToUV(World.Ground(Story.Towers[i]));
                d.rectTransform.sizeDelta = new Vector2(16, 16);
                m.towerDots[i] = d.rectTransform;
            }
            var q = UIFactory.Box(maskImg.transform, "Quest", new Color(1f, 0.8f, 0.2f));
            q.sprite = UIFactory.Circle;
            q.raycastTarget = false;
            q.rectTransform.anchorMin = q.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            q.rectTransform.sizeDelta = new Vector2(22, 22);
            q.gameObject.AddComponent<Outline>().effectColor = Color.black;
            m.questDot = q.rectTransform;

            // Cody en el centro (flecha)
            var arrow = UIFactory.Box(maskImg.transform, "Cody", Cody.Skin);
            arrow.sprite = Icons.Get("arrow");
            arrow.raycastTarget = false;
            UIFactory.Place(arrow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
            arrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            arrow.gameObject.AddComponent<Outline>().effectColor = Color.white;
            m.me = arrow.rectTransform;
            // Iconos de los pueblos
            for (int i = 0; i < VillagePos.Length; i++)
            {
                var vi = Icon(m.map, World.Ground(VillagePos[i]), VillageIcon[i], VillageColor[i], 24);
                m.villages.Add(vi.rectTransform);
            }
            var north = UIFactory.Rect(frame.transform, "N");
            UIFactory.Place(north, new Vector2(0.5f, 1f), new Vector2(0, -2), new Vector2(40, 34));
            UIFactory.Label(north, "N", 24, TextAnchor.MiddleCenter, Color.white).fontStyle = FontStyle.Bold;
            m.ring = north;
            return m;
        }

        void LateUpdate()
        {
            var g = Game.I;
            if (g == null || g.player == null) return;
            Vector3 p = g.player.transform.position;
            float full = map.sizeDelta.x;
            Vector2 uv = ToUV(p);
            map.anchoredPosition = new Vector2((0.5f - uv.x) * full, (0.5f - uv.y) * full);
            float yaw = CameraRig.Cam != null ? CameraRig.Cam.transform.eulerAngles.y : 0f;
            rotator.localRotation = Quaternion.Euler(0, 0, yaw);
            if (me != null) me.localRotation = Quaternion.Euler(0, 0, yaw - g.player.transform.eulerAngles.y);
            for (int i = 0; i < villages.Count; i++)
            {
                villages[i].localRotation = Quaternion.Euler(0, 0, -yaw);   // los iconos quedan derechos aunque el mapa gire
                villages[i].gameObject.SetActive(IsExplored(World.Ground(VillagePos[i])));
            }
            // La "N" gira alrededor del borde
            float r = size / 2f + 2f;
            float a = yaw * Mathf.Deg2Rad;
            ring.anchorMin = ring.anchorMax = new Vector2(0.5f, 0.5f);
            ring.anchoredPosition = new Vector2(-Mathf.Sin(a) * r, Mathf.Cos(a) * r) * 0f + new Vector2(Mathf.Sin(-a), Mathf.Cos(-a)) * r;
            for (int i = 0; i < towerDots.Length; i++)
            {
                bool on = (g.save.towers & (1 << i)) != 0;
                towerDots[i].GetComponent<Image>().color = on ? new Color(0.8f, 0.55f, 1f) : new Color(0.5f, 0.5f, 0.55f);
                towerDots[i].gameObject.SetActive(on || IsExplored(World.Ground(Story.Towers[i])));
            }
            // Otros jugadores de la sala y la señal de «Vengan aquí»
            int shown = 0;
            if (Net.I != null)
                foreach (var rp in Net.I.Players)
                {
                    if (rp == null) continue;
                    if (shown >= mates.Count)
                    {
                        var dot = UIFactory.Box(map, "Jugador", Color.white);
                        dot.sprite = UIFactory.Circle;
                        dot.raycastTarget = false;
                        dot.rectTransform.sizeDelta = new Vector2(20, 20);
                        dot.gameObject.AddComponent<Outline>().effectColor = Color.black;
                        mates.Add(dot);
                    }
                    var md = mates[shown++];
                    md.gameObject.SetActive(true);
                    md.color = rp.Tint;
                    md.rectTransform.anchorMin = md.rectTransform.anchorMax = ToUV(rp.transform.position);
                }
            for (int i = shown; i < mates.Count; i++) mates[i].gameObject.SetActive(false);
            bool signal = g.BeaconUntil > Time.time;
            if (signal && beacon == null)
            {
                var bd = UIFactory.Box(map, "Señal", new Color(1f, 0.85f, 0.3f));
                bd.sprite = Icons.Get("ring");
                bd.raycastTarget = false;
                bd.rectTransform.sizeDelta = new Vector2(34, 34);
                beacon = bd.rectTransform;
            }
            if (beacon != null)
            {
                beacon.gameObject.SetActive(signal);
                beacon.anchorMin = beacon.anchorMax = ToUV(g.BeaconPos);
                beacon.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f));
            }
            // Objetivo de la misión, pegado al borde si está lejos
            Vector3 t = g.TrackTarget;
            Vector2 d = new Vector2(t.x - p.x, t.z - p.z) / ViewRadius * (size / 2f);
            d = (Vector2)(Quaternion.Euler(0, 0, yaw) * d);
            if (d.magnitude > size / 2f - 12f) d = d.normalized * (size / 2f - 12f);
            questDot.anchoredPosition = d;
        }
    }

    // ------------------------------------------------------------------ Mapa completo

    // Pueblos con el icono de su servicio (mismos colores de categoría que los carteles holográficos)
    static readonly Vector2[] VillagePos = { new Vector2(0, -100), new Vector2(-102, -42), new Vector2(-132, 2), new Vector2(54, -20), new Vector2(-80, 78), new Vector2(96, 102) };
    static readonly string[] VillageIcon = { "s3", "ec2", "lambda", "dynamo", "cloudfront", "iam" };
    static readonly Color[] VillageColor =
    {
        new Color(0.48f, 0.63f, 0.09f), new Color(0.93f, 0.44f, 0f), new Color(0.93f, 0.44f, 0f),
        new Color(0.79f, 0.15f, 0.82f), new Color(0.55f, 0.31f, 1f), new Color(0.87f, 0.2f, 0.3f)
    };

    static Image Icon(RectTransform parent, Vector3 world, string icon, Color tile, float size, bool rounded = true)
    {
        var bg = UIFactory.Box(parent, "Icono", tile);
        bg.sprite = rounded ? Icons.RoundedSmall : UIFactory.Circle;
        if (rounded) bg.type = Image.Type.Sliced;
        bg.raycastTarget = false;
        bg.rectTransform.anchorMin = bg.rectTransform.anchorMax = ToUV(world);
        bg.rectTransform.sizeDelta = new Vector2(size, size);
        marks.Add(ToUV(world));
        bg.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
        var ic = UIFactory.Box(bg.transform, "Simbolo", Color.white);
        ic.sprite = Icons.Get(icon);
        ic.raycastTarget = false;
        ic.preserveAspect = true;
        UIFactory.SetAnchors(ic.rectTransform, 0.15f, 0.15f, 0.85f, 0.85f);
        return bg;
    }

    // ---- Mapa interactivo: tocar un icono dice qué es y a qué distancia está; a las torres activadas se viaja desde aquí
    static readonly List<Vector2> marks = new List<Vector2>();
    static Text selTitle, selDetail;
    static GameObject selTravel;
    static RectTransform selRing;
    static int selTower = -1;
    static readonly string[] VillageService = { "Amazon S3", "Amazon EC2", "AWS Lambda", "Amazon DynamoDB", "Amazon CloudFront", "AWS IAM" };
    static readonly string[] VillagePlace = { "Villa Bucket", "Aldea Instancia", "Bosque de Cómputo", "Puerto Partición", "Refugio del Borde", "Ciudadela IAM" };

    static Text T(Transform parent, string text, int size, TextAnchor align, Color color, float x0, float y0, float x1, float y1, bool bold = false)
    {
        var r = UIFactory.Rect(parent, "Texto");
        UIFactory.SetAnchors(r, x0, y0, x1, y1);
        var t = UIFactory.Label(r, text, size, align, color);
        t.raycastTarget = false;
        if (bold) t.fontStyle = FontStyle.Bold;
        return t;
    }

    /// <summary>Zona de toque (más grande que el icono, pensada para el dedo) que selecciona el icono.</summary>
    static void Tap(Image icon, string title, string detail, Vector3 world, int tower = -1)
    {
        var hit = UIFactory.Box(icon.transform, "Toque", new Color(0, 0, 0, 0));
        hit.rectTransform.anchorMin = hit.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        hit.rectTransform.sizeDelta = new Vector2(56, 56);
        var b = hit.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.onClick.AddListener(() => Select(icon.rectTransform, title, detail, world, tower));
    }

    static void Select(RectTransform icon, string title, string detail, Vector3 world, int tower)
    {
        var g = Game.I;
        if (g == null || selTitle == null) return;
        AudioFx.Play("click");
        Vector3 d = world - g.player.transform.position;
        d.y = 0;
        selTitle.text = title;
        selDetail.text = (string.IsNullOrEmpty(detail) ? "" : detail + "  ·  ") + "a " + Mathf.RoundToInt(d.magnitude) + " m";
        selTower = tower;
        selTravel.SetActive(tower >= 0);
        selRing.gameObject.SetActive(true);
        selRing.anchorMin = selRing.anchorMax = icon.anchorMin;
        selRing.sizeDelta = icon.sizeDelta + new Vector2(24, 24);
    }

    static void Travel()
    {
        var g = Game.I;
        if (g == null || selTower < 0) return;
        if (g.DungeonActive || (g.boss != null && g.boss.engaged))
        {
            AudioFx.Play("error");
            selDetail.text = "No puedes viajar en mitad de un combate.";
            return;
        }
        int tower = selTower;
        g.ui.CloseModal();
        g.TravelTo(tower);
    }

    /// <summary>Sitio para el rótulo de una región donde no tape ningún icono.</summary>
    static Vector2 LabelSpot(Vector2 uv, string text)
    {
        float halfW = text.Length * 6.5f / 730f + 0.03f;
        float[] tries = { 0.045f, 0.08f, -0.05f, 0.115f, -0.085f, 0.15f };
        foreach (float dy in tries)
        {
            Vector2 c = uv + new Vector2(0, dy);
            if (c.y > 0.965f || c.y < 0.035f) continue;
            bool free = true;
            foreach (var m in marks)
                if (Mathf.Abs(m.x - c.x) < halfW && Mathf.Abs(m.y - c.y) < 0.05f) { free = false; break; }
            if (free) return c;
        }
        return uv + new Vector2(0, 0.045f);
    }

    static void LegendRow(RectTransform parent, int row, string icon, Color c, string text, bool rounded = true)
    {
        float y = 0.93f - row * 0.075f;
        var bg = UIFactory.Box(parent, "Leyenda", c);
        bg.sprite = rounded ? Icons.RoundedSmall : UIFactory.Circle;
        if (rounded) bg.type = Image.Type.Sliced;
        UIFactory.SetAnchors(bg.rectTransform, 0.02f, y - 0.03f, 0.1f, y + 0.03f);
        bg.preserveAspect = true;
        var ic = UIFactory.Box(bg.transform, "Simbolo", Color.white);
        ic.sprite = Icons.Get(icon);
        ic.preserveAspect = true;
        UIFactory.SetAnchors(ic.rectTransform, 0.15f, 0.15f, 0.85f, 0.85f);
        var l = UIFactory.Rect(parent, "Texto");
        UIFactory.SetAnchors(l, 0.13f, y - 0.035f, 1f, y + 0.035f);
        UIFactory.Label(l, text, 22, TextAnchor.MiddleLeft, Color.white);
    }

    /// <summary>Mapa completo: relieve ilustrado, iconos de servicios, torres, jefes, mazmorras, cofres y la flecha de Cody.</summary>
    public static void BuildFull(RectTransform body)
    {
        var g = Game.I;
        var frame = UIFactory.Box(body, "Marco", new Color(0.86f, 0.72f, 0.45f, 1f));
        frame.sprite = Icons.Rounded;
        frame.type = Image.Type.Sliced;
        frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = new Vector2(0.36f, 0.5f);
        frame.rectTransform.sizeDelta = new Vector2(760, 760);
        var holder = UIFactory.Rect(frame.transform, "Mapa");
        UIFactory.Place(holder, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(730, 730));
        holder.pivot = new Vector2(0.5f, 0.5f);
        var raw = new GameObject("Map", typeof(RectTransform)).AddComponent<RawImage>();
        raw.transform.SetParent(holder, false);
        raw.texture = Texture;
        UIFactory.Stretch(raw.rectTransform);
        FogOverlay(raw.rectTransform);

        marks.Clear();
        selTower = -1;
        // Aro que rodea el icono seleccionado (debajo de los iconos, para no estorbar el toque)
        var ring = UIFactory.Box(holder, "Seleccion", new Color(1f, 0.92f, 0.5f, 0.9f));
        ring.sprite = Icons.Get("ring");
        ring.raycastTarget = false;
        selRing = ring.rectTransform;
        ring.gameObject.AddComponent<MapPulse>();
        ring.gameObject.SetActive(false);

        for (int i = 0; i < World.ChestSpots.Count; i++)
            if (!g.save.chests.Contains(i) && IsExplored(World.ChestSpots[i]))
                Tap(Icon(holder, World.ChestSpots[i], "diamond", new Color(0.9f, 0.65f, 0.15f), 20, false), "Cofre sin abrir", "", World.ChestSpots[i]);
        for (int i = 0; i < VillagePos.Length; i++)
            if (IsExplored(World.Ground(VillagePos[i])))
                Tap(Icon(holder, World.Ground(VillagePos[i]), VillageIcon[i], VillageColor[i], 38), VillageService[i], VillagePlace[i], World.Ground(VillagePos[i]));
        // Jugadores de tu sala, con su nombre, y la señal activa
        if (Net.I != null)
            foreach (var rp in Net.I.Players)
            {
                if (rp == null) continue;
                Tap(Dot(holder, rp.transform.position, rp.Tint, 24), rp.PlayerName, "Jugador de tu sala  ·  nivel " + rp.Level, rp.transform.position);
                var nl = UIFactory.Rect(holder, "Nombre");
                nl.anchorMin = nl.anchorMax = ToUV(rp.transform.position) + new Vector2(0, 0.028f);
                nl.sizeDelta = new Vector2(220, 30);
                var nt = UIFactory.Label(nl, rp.PlayerName, 18, TextAnchor.MiddleCenter, Color.white);
                nt.raycastTarget = false;
                nt.fontStyle = FontStyle.Bold;
                nt.gameObject.AddComponent<Outline>().effectColor = Color.black;
            }
        if (g.BeaconUntil > Time.time) Icon(holder, g.BeaconPos, "ring", new Color(1f, 0.85f, 0.3f), 40, false).gameObject.AddComponent<MapPulse>();
        for (int i = 0; i < Story.Bosses.Length; i++)
            if ((g.save.bosses & (1 << i)) == 0 && IsExplored(World.Ground(Story.Bosses[i].arena)))
                Tap(Icon(holder, World.Ground(Story.Bosses[i].arena), "burst", new Color(0.85f, 0.12f, 0.18f), 34, false),
                    Story.Bosses[i].name, "Jefe  ·  " + Story.Bosses[i].title, World.Ground(Story.Bosses[i].arena));
        foreach (var d in Story.Dungeons)
            if (IsExplored(World.Ground(d.pos)))
                Tap(Icon(holder, World.Ground(d.pos), "ring", d.color, 30, false), d.name, "Mazmorra  ·  nivel " + d.level + " recomendado", World.Ground(d.pos));
        for (int i = 0; i < Story.Towers.Length; i++)
            if (IsExplored(World.Ground(Story.Towers[i])))
            {
                bool on = (g.save.towers & (1 << i)) != 0;
                Tap(Icon(holder, World.Ground(Story.Towers[i]), "map", on ? new Color(0.62f, 0.38f, 0.95f) : new Color(0.4f, 0.4f, 0.45f), 30, false),
                    Story.Regions[i].name, on ? "Torre Route 53 activada" : "Torre Route 53 sin activar: acércate para activarla", World.Ground(Story.Towers[i]), on ? i : -1);
            }

        // Objetivo de la misión (pulsa) y Cody con flecha según hacia dónde mira
        var quest = Icon(holder, g.TrackTarget, "diamond", new Color(1f, 0.78f, 0.15f), 36, false);
        quest.gameObject.AddComponent<MapPulse>();
        Tap(quest, "Objetivo de la misión", g.TrackTitle, g.TrackTarget);
        var coliseum = Icon(holder, World.Ground(Story.Coliseum), "attack", new Color(0.85f, 0.45f, 0.1f), 32);
        Tap(coliseum, "Coliseo", "Duelos entre jugadores con apuesta de créditos", World.Ground(Story.Coliseum));
        var me = UIFactory.Box(holder, "Cody", Cody.Skin);
        me.sprite = Icons.Get("arrow");
        me.raycastTarget = false;
        me.rectTransform.anchorMin = me.rectTransform.anchorMax = ToUV(g.player.transform.position);
        me.rectTransform.sizeDelta = new Vector2(40, 40);
        me.rectTransform.localRotation = Quaternion.Euler(0, 0, -g.player.transform.eulerAngles.y);
        me.gameObject.AddComponent<Outline>().effectColor = Color.white;
        marks.Add(ToUV(g.player.transform.position));

        // Nombres de las regiones: al final y donde no tapen ningún icono
        for (int i = 0; i < Story.Regions.Length; i++)
        {
            var reg = Story.Regions[i];
            if (!IsExplored(World.Ground(reg.center))) continue;
            var l = UIFactory.Rect(holder, "Region");
            Vector2 spot = LabelSpot(ToUV(World.Ground(reg.center)), reg.name);
            for (float x = -0.5f; x <= 0.5f; x += 0.1f) marks.Add(spot + new Vector2(x * reg.name.Length * 13f / 730f, 0f));   // el propio rótulo ocupa sitio
            l.anchorMin = l.anchorMax = spot;
            l.sizeDelta = new Vector2(300, 40);
            var t = UIFactory.Label(l, reg.name, 22, TextAnchor.MiddleCenter, new Color(1f, 0.97f, 0.88f));
            t.raycastTarget = false;
            t.fontStyle = FontStyle.Bold;
            t.gameObject.AddComponent<Outline>().effectColor = new Color(0.2f, 0.12f, 0.05f);
        }

        // Leyenda
        var legend = UIFactory.Box(body, "Leyenda", new Color(0f, 0f, 0f, 0.35f));
        legend.sprite = Icons.Rounded;
        legend.type = Image.Type.Sliced;
        UIFactory.SetAnchors(legend.rectTransform, 0.66f, 0.02f, 0.995f, 0.98f);
        var lr = legend.rectTransform;
        LegendRow(lr, 0, "arrow", Cody.Skin, "Cody (la flecha indica hacia dónde mira)", false);
        LegendRow(lr, 1, "diamond", new Color(1f, 0.78f, 0.15f), "Objetivo de la misión", false);
        LegendRow(lr, 2, "s3", VillageColor[0], "Pueblo y su servicio de AWS");
        LegendRow(lr, 3, "map", new Color(0.62f, 0.38f, 0.95f), "Torre Route 53 (gris: sin activar)", false);
        LegendRow(lr, 4, "burst", new Color(0.85f, 0.12f, 0.18f), "Jefe por derrotar", false);
        LegendRow(lr, 5, "ring", new Color(0.3f, 0.6f, 0.95f), "Mazmorra", false);
        LegendRow(lr, 6, "diamond", new Color(0.9f, 0.65f, 0.15f), "Cofre sin abrir", false);
        LegendRow(lr, 7, "user", new Color(0.3f, 0.6f, 1f), "Jugador de tu sala", false);
        var stats = UIFactory.Rect(lr, "Resumen");
        UIFactory.SetAnchors(stats, 0.04f, 0.2f, 0.98f, 0.375f);
        var txt = UIFactory.Label(stats,
            "Mapa explorado: " + Mathf.RoundToInt(ExploredPercent()) + " %\nCofres abiertos: " + g.save.chests.Count + "/" + World.ChestSpots.Count +
            "\nJefes derrotados: " + g.save.Count(g.save.bosses) + "/6\nTorres activadas: " + g.save.Count(g.save.towers) + "/" + Story.Towers.Length,
            23, TextAnchor.UpperLeft, Color.white);
        txt.lineSpacing = 1.1f;

        // Ficha del icono seleccionado
        var card = UIFactory.Box(lr, "Seleccionado", new Color(1f, 1f, 1f, 0.08f));
        card.sprite = Icons.Rounded;
        card.type = Image.Type.Sliced;
        UIFactory.SetAnchors(card.rectTransform, 0.03f, 0.02f, 0.97f, 0.19f);
        selTitle = T(card.transform, "Toca un icono del mapa", 25, TextAnchor.MiddleLeft, new Color(1f, 0.82f, 0.35f), 0.04f, 0.5f, 0.64f, 0.96f, true);
        selDetail = T(card.transform, "Verás qué es y a qué distancia está. A las torres activadas puedes viajar desde aquí.", 19, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.88f), 0.04f, 0.04f, 0.97f, 0.5f);
        Text travelText;
        var travel = UIFactory.Btn(card.transform, "Viajar", 24, new Color(0.55f, 0.35f, 0.85f), Travel, out travelText);
        UIFactory.SetAnchors((RectTransform)travel.transform, 0.66f, 0.52f, 0.97f, 0.94f);
        selTravel = travel.gameObject;
        selTravel.SetActive(false);
    }

    static Image Dot(RectTransform parent, Vector3 world, Color c, float size)
    {
        var d = UIFactory.Box(parent, "Dot", c);
        d.sprite = UIFactory.Circle;
        d.raycastTarget = false;
        d.rectTransform.anchorMin = d.rectTransform.anchorMax = ToUV(world);
        d.rectTransform.sizeDelta = new Vector2(size, size);
        d.gameObject.AddComponent<Outline>().effectColor = Color.black;
        marks.Add(ToUV(world));
        return d;
    }
}

/// <summary>Pulso suave del icono del objetivo en el mapa.</summary>
public class MapPulse : MonoBehaviour
{
    void Update() { transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.15f); }
}
