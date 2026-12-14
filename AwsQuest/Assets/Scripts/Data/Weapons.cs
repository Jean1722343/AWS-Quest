using UnityEngine;

/// <summary>
/// Armas con temática de AWS (botín al estilo de Minecraft Dungeons): cada una tiene rareza, un efecto
/// inspirado en su servicio y un modelo que Cody lleva en la mano.
/// </summary>
public static class Weapons
{
    public class WeaponDef
    {
        public string id, name, service, rarity, effect;
        public Color color;
        public float damage = 1f, speed = 1f, reach = 0f, crit = 0f;
        public int shape;   // 0 garras, 1 espada, 2 martillo, 3 lanza, 4 daga, 5 hacha, 6 mandoble
    }

    public static readonly Color Common = new Color(0.75f, 0.75f, 0.8f), Rare = new Color(0.3f, 0.6f, 1f);
    public static readonly Color Epic = new Color(0.7f, 0.35f, 1f), Legendary = new Color(1f, 0.65f, 0.1f);

    public static readonly WeaponDef[] All =
    {
        new WeaponDef { id = "garras", name = "Garras de Cody", service = "Sin servicio", rarity = "Común", color = Common, shape = 0,
            effect = "Las garras de siempre: equilibradas y fiables." },
        new WeaponDef { id = "lambda", name = "Espada Lambda", service = "AWS Lambda", rarity = "Rara", color = Rare, shape = 1, speed = 1.25f,
            effect = "Se ejecuta al instante: ataques un 25 % más rápidos. El tercer golpe lanza un rayo al enemigo más cercano." },
        new WeaponDef { id = "kinesis", name = "Lanza Kinesis", service = "Amazon Kinesis", rarity = "Rara", color = Rare, shape = 3, reach = 1.4f, damage = 1.1f,
            effect = "Un flujo continuo de datos: alcance +1,4 m y +10 % de daño." },
        new WeaponDef { id = "iam", name = "Daga de Mínimo Privilegio", service = "AWS IAM", rarity = "Rara", color = Rare, shape = 4, speed = 1.2f, crit = 0.2f, damage = 0.9f,
            effect = "Precisa como una política bien escrita: +20 % de probabilidad de crítico." },
        new WeaponDef { id = "ec2", name = "Martillo de Instancia", service = "Amazon EC2", rarity = "Épica", color = Epic, shape = 2, damage = 1.55f, speed = 0.8f, reach = 0.5f,
            effect = "Potencia bruta de cómputo: +55 % de daño, golpes más lentos y una onda expansiva." },
        new WeaponDef { id = "autoscaling", name = "Hacha Auto Scaling", service = "EC2 Auto Scaling", rarity = "Épica", color = Epic, shape = 5, damage = 1.15f,
            effect = "Escala con la demanda: cada golpe seguido del combo hace un 20 % más de daño." },
        new WeaponDef { id = "glacier", name = "Mandoble Glacier", service = "Amazon S3 Glacier", rarity = "Legendaria", color = Legendary, shape = 6, damage = 1.7f, speed = 0.85f, reach = 0.8f,
            effect = "Almacenamiento en frío: +70 % de daño y los golpes congelan a los enemigos un instante." },
        new WeaponDef { id = "bedrock", name = "Báculo Bedrock", service = "Amazon Bedrock", rarity = "Legendaria", color = Legendary, shape = 3, damage = 1.35f, reach = 1f, speed = 1.1f, crit = 0.1f,
            effect = "IA generativa: +35 % de daño, +10 % de crítico y cada combo crea un eco que golpea de nuevo." },
    };

    public static WeaponDef Get(string id)
    {
        foreach (var w in All) if (w.id == id) return w;
        return All[0];
    }

    /// <summary>Un arma que el jugador aún no tiene (de la rareza indicada o superior), o null.</summary>
    public static WeaponDef Drop(SaveData s, System.Random rng, bool rare)
    {
        var pool = new System.Collections.Generic.List<WeaponDef>();
        foreach (var w in All)
        {
            if (w.id == "garras" || s.weapons.Contains(w.id)) continue;
            if (rare && w.rarity == "Rara") continue;
            pool.Add(w);
        }
        if (pool.Count == 0) return null;
        return pool[rng.Next(pool.Count)];
    }

    /// <summary>Construye el modelo del arma en la mano de Cody.</summary>
    public static GameObject BuildModel(Transform hand, WeaponDef w)
    {
        if (w == null || w.shape == 0) return null;
        var root = Geo.Pivot(hand, "Arma", new Vector3(0.12f, -0.68f, 0.18f));
        Material blade = Mat.Character(Color.Lerp(w.color, Color.white, 0.35f), 0.012f, w.color * 0.45f);
        Material gold = Mat.Character(new Color(0.95f, 0.75f, 0.3f), 0.01f);
        Material grip = Mat.Character(new Color(0.3f, 0.2f, 0.15f), 0.01f);
        switch (w.shape)
        {
            case 1:   // espada
                Geo.Box(root, new Vector3(0, 0, 0.75f), new Vector3(0.12f, 0.05f, 1.2f), blade);
                Geo.Box(root, new Vector3(0, 0, 0.1f), new Vector3(0.42f, 0.08f, 0.08f), gold);
                Geo.Cyl(root, new Vector3(0, 0, -0.1f), new Vector3(0.07f, 0.16f, 0.07f), grip, new Vector3(90, 0, 0));
                break;
            case 2:   // martillo
                Geo.Cyl(root, new Vector3(0, 0, 0.45f), new Vector3(0.07f, 0.55f, 0.07f), grip, new Vector3(90, 0, 0));
                Geo.Box(root, new Vector3(0, 0, 1.05f), new Vector3(0.55f, 0.32f, 0.32f), blade);
                Geo.Box(root, new Vector3(0, 0, 1.05f), new Vector3(0.6f, 0.12f, 0.12f), gold);
                break;
            case 3:   // lanza o báculo
                Geo.Cyl(root, new Vector3(0, 0, 0.6f), new Vector3(0.06f, 0.95f, 0.06f), grip, new Vector3(90, 0, 0));
                Geo.ConeObj(root, new Vector3(0, 0, 1.65f), new Vector3(0.18f, 0.35f, 0.18f), blade, new Vector3(90, 0, 0));
                Geo.Ball(root, new Vector3(0, 0, 1.4f), Vector3.one * 0.16f, gold);
                break;
            case 4:   // daga
                Geo.Box(root, new Vector3(0, 0, 0.38f), new Vector3(0.1f, 0.04f, 0.55f), blade);
                Geo.Box(root, new Vector3(0, 0, 0.08f), new Vector3(0.28f, 0.06f, 0.06f), gold);
                break;
            case 5:   // hacha
                Geo.Cyl(root, new Vector3(0, 0, 0.5f), new Vector3(0.06f, 0.6f, 0.06f), grip, new Vector3(90, 0, 0));
                Geo.Box(root, new Vector3(0.18f, 0, 1.0f), new Vector3(0.38f, 0.05f, 0.42f), blade, new Vector3(0, 0, 0));
                break;
            case 6:   // mandoble
                Geo.Box(root, new Vector3(0, 0, 1.0f), new Vector3(0.18f, 0.06f, 1.7f), blade);
                Geo.Box(root, new Vector3(0, 0, 0.12f), new Vector3(0.55f, 0.1f, 0.1f), gold);
                Geo.Cyl(root, new Vector3(0, 0, -0.15f), new Vector3(0.07f, 0.22f, 0.07f), grip, new Vector3(90, 0, 0));
                break;
        }
        VFX.Glow(root, new Color(w.color.r, w.color.g, w.color.b, 0.3f), 1.2f, new Vector3(0, 0, 0.9f));
        return root.gameObject;
    }
}
