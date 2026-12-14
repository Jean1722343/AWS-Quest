using UnityEngine;

/// <summary>
/// Taller de Arquitectura: cartas de servicios de AWS que se combinan en arquitecturas reales.
/// Cada arquitectura desplegada da una mejora permanente y muestra su diagrama.
/// </summary>
public static class Crafting
{
    public class CardDef { public string id, name, icon, category; public Color color; }

    public class RecipeDef
    {
        public string id, name, description, reward;
        public string[] cards;
        public int hp, cap, potions, ammo;
        public float power, defense;
        public DiagramDef diagram;
    }

    static readonly Color Storage = new Color(0.48f, 0.63f, 0.09f), Compute = new Color(0.93f, 0.44f, 0f);
    static readonly Color Database = new Color(0.79f, 0.15f, 0.82f), Network = new Color(0.55f, 0.31f, 1f);
    static readonly Color Security = new Color(0.87f, 0.2f, 0.3f), Integration = new Color(0.91f, 0.08f, 0.48f);
    static readonly Color Analytics = new Color(0.55f, 0.31f, 1f);

    public static readonly CardDef[] Cards =
    {
        new CardDef { id = "s3", name = "Amazon S3", icon = "s3", category = "Almacenamiento", color = Storage },
        new CardDef { id = "ec2", name = "Amazon EC2", icon = "ec2", category = "Cómputo", color = Compute },
        new CardDef { id = "lambda", name = "AWS Lambda", icon = "lambda", category = "Cómputo", color = Compute },
        new CardDef { id = "dynamo", name = "Amazon DynamoDB", icon = "dynamo", category = "Base de datos", color = Database },
        new CardDef { id = "cloudfront", name = "Amazon CloudFront", icon = "cloudfront", category = "Redes", color = Network },
        new CardDef { id = "iam", name = "AWS IAM", icon = "iam", category = "Seguridad", color = Security },
        new CardDef { id = "apigw", name = "Amazon API Gateway", icon = "api", category = "Integración", color = Integration },
        new CardDef { id = "elb", name = "Elastic Load Balancing", icon = "lb", category = "Redes", color = Network },
        new CardDef { id = "cloudwatch", name = "Amazon CloudWatch", icon = "logs", category = "Gestión", color = Integration },
        new CardDef { id = "ebs", name = "Amazon EBS", icon = "disk", category = "Almacenamiento", color = Storage },
        new CardDef { id = "waf", name = "AWS WAF", icon = "shield", category = "Seguridad", color = Security },
        new CardDef { id = "kinesis", name = "Amazon Kinesis", icon = "stream", category = "Analítica", color = Analytics },
    };

    public static int CardIndex(string id)
    {
        for (int i = 0; i < Cards.Length; i++) if (Cards[i].id == id) return i;
        return -1;
    }

    static DiagramDef D(string title, string caption, string[] nodes, float[] pos, int[] edges, string[] labels)
    {
        var p = new Vector2[nodes.Length];
        for (int i = 0; i < nodes.Length; i++) p[i] = new Vector2(pos[i * 2], pos[i * 2 + 1]);
        var colors = new Color[nodes.Length];
        for (int i = 0; i < colors.Length; i++) colors[i] = Color.gray;
        return new DiagramDef { title = title, caption = caption, nodes = nodes, positions = p, colors = colors, edges = edges, edgeLabels = labels };
    }

    public static readonly RecipeDef[] Recipes =
    {
        new RecipeDef { id = "web", name = "Sitio web global", cards = new[] { "s3", "cloudfront" },
            description = "Contenido estático en S3 servido desde el borde con CloudFront.", reward = "+6 % de poder", power = 0.06f,
            diagram = D("Sitio web global", "S3 guarda los archivos y CloudFront los entrega en caché desde la ubicación más cercana al usuario.",
                new[] { "Usuario", "CloudFront", "Bucket S3" }, new[] { 0.1f, 0.5f, 0.5f, 0.5f, 0.88f, 0.5f }, new[] { 0, 1, 1, 2 }, new[] { "HTTPS", "origen" }) },
        new RecipeDef { id = "serverless", name = "API sin servidores", cards = new[] { "apigw", "lambda", "dynamo" },
            description = "API Gateway recibe la petición, Lambda la procesa y DynamoDB guarda los datos.", reward = "+20 de capacidad", cap = 20,
            diagram = D("API sin servidores", "Sin servidores que administrar: escala sola y pagas solo por petición.",
                new[] { "App", "API Gateway", "Lambda", "DynamoDB" }, new[] { 0.08f, 0.5f, 0.36f, 0.5f, 0.62f, 0.5f, 0.9f, 0.5f }, new[] { 0, 1, 1, 2, 2, 3 }, new[] { "REST", "invoca", "PutItem" }) },
        new RecipeDef { id = "ha", name = "Alta disponibilidad", cards = new[] { "elb", "ec2", "ebs" },
            description = "Un balanceador reparte el tráfico entre instancias con discos EBS.", reward = "+40 de vida", hp = 40,
            diagram = D("Alta disponibilidad", "Si una instancia falla, el balanceador envía el tráfico a las que siguen sanas.",
                new[] { "Usuarios", "Load Balancer", "Instancia EC2", "Volumen EBS" }, new[] { 0.08f, 0.5f, 0.36f, 0.5f, 0.64f, 0.5f, 0.9f, 0.5f }, new[] { 0, 1, 1, 2, 2, 3 }, new[] { "tráfico", "reparte", "disco" }) },
        new RecipeDef { id = "secure", name = "Perímetro seguro", cards = new[] { "waf", "cloudfront", "iam" },
            description = "WAF filtra ataques en el borde e IAM aplica el mínimo privilegio.", reward = "+8 % de defensa", defense = 0.08f,
            diagram = D("Perímetro seguro", "AWS WAF bloquea inyección SQL y XSS antes de que lleguen a tu aplicación.",
                new[] { "Usuario", "AWS WAF", "CloudFront", "Rol IAM" }, new[] { 0.08f, 0.5f, 0.36f, 0.5f, 0.64f, 0.5f, 0.9f, 0.5f }, new[] { 0, 1, 1, 2, 2, 3 }, new[] { "petición", "filtra", "permisos" }) },
        new RecipeDef { id = "events", name = "Procesamiento de eventos", cards = new[] { "s3", "lambda", "dynamo" },
            description = "Cada objeto subido a S3 dispara una función que guarda sus metadatos.", reward = "+5 % de poder y +15 Objetos S3", power = 0.05f, ammo = 15,
            diagram = D("Procesamiento de eventos", "Arquitectura dirigida por eventos: nadie espera, todo reacciona.",
                new[] { "Usuario", "Bucket S3", "Lambda", "DynamoDB" }, new[] { 0.08f, 0.5f, 0.36f, 0.5f, 0.62f, 0.5f, 0.9f, 0.5f }, new[] { 0, 1, 1, 2, 2, 3 }, new[] { "PUT", "evento", "guarda" }) },
        new RecipeDef { id = "observ", name = "Observabilidad", cards = new[] { "cloudwatch", "lambda", "ec2" },
            description = "CloudWatch recoge métricas y registros y avisa cuando algo va mal.", reward = "+15 de capacidad y +20 de vida", cap = 15, hp = 20,
            diagram = D("Observabilidad", "Métricas, registros y alarmas: si no lo mides, no lo puedes mejorar.",
                new[] { "Instancia EC2", "Lambda", "CloudWatch Logs" }, new[] { 0.15f, 0.75f, 0.15f, 0.25f, 0.75f, 0.5f }, new[] { 0, 2, 1, 2 }, new[] { "métricas", "registros" }) },
        new RecipeDef { id = "realtime", name = "Analítica en tiempo real", cards = new[] { "kinesis", "lambda", "s3" },
            description = "Kinesis recibe un flujo continuo de datos que Lambda procesa y S3 archiva.", reward = "+6 % de poder", power = 0.06f,
            diagram = D("Analítica en tiempo real", "Millones de eventos por segundo procesados al vuelo.",
                new[] { "Jugadores", "Kinesis Stream", "Lambda", "Bucket S3" }, new[] { 0.08f, 0.5f, 0.36f, 0.5f, 0.62f, 0.5f, 0.9f, 0.5f }, new[] { 0, 1, 1, 2, 2, 3 }, new[] { "eventos", "lote", "archiva" }) },
        new RecipeDef { id = "backup", name = "Copias de seguridad", cards = new[] { "ebs", "s3", "iam" },
            description = "Snapshots de EBS guardados en S3 con permisos controlados por IAM.", reward = "+3 Snapshots EBS y +25 de vida", potions = 3, hp = 25,
            diagram = D("Copias de seguridad", "Un buen arquitecto siempre tiene un plan de recuperación ante desastres.",
                new[] { "Volumen EBS", "Snapshot en S3", "Rol IAM" }, new[] { 0.12f, 0.5f, 0.5f, 0.5f, 0.88f, 0.5f }, new[] { 0, 1, 2, 1 }, new[] { "snapshot", "acceso" }) },
    };

    public static bool Crafted(SaveData s, int recipe) { return (s.crafted & (1 << recipe)) != 0; }

    public static bool CanCraft(SaveData s, int recipe)
    {
        if (Crafted(s, recipe)) return false;
        foreach (var c in Recipes[recipe].cards) if (s.cards[CardIndex(c)] <= 0) return false;
        return true;
    }

    public static float BonusPower(SaveData s) { float v = 0; for (int i = 0; i < Recipes.Length; i++) if (Crafted(s, i)) v += Recipes[i].power; return v; }
    public static float BonusDefense(SaveData s) { float v = 0; for (int i = 0; i < Recipes.Length; i++) if (Crafted(s, i)) v += Recipes[i].defense; return v; }
    public static int BonusHp(SaveData s) { int v = 0; for (int i = 0; i < Recipes.Length; i++) if (Crafted(s, i)) v += Recipes[i].hp; return v; }
    public static int BonusCap(SaveData s) { int v = 0; for (int i = 0; i < Recipes.Length; i++) if (Crafted(s, i)) v += Recipes[i].cap; return v; }

    /// <summary>Da cartas al azar (prefiriendo las que faltan para alguna receta) y devuelve sus nombres.</summary>
    public static string GiveCards(SaveData s, int count, System.Random rng)
    {
        var names = new System.Collections.Generic.List<string>();
        for (int k = 0; k < count; k++)
        {
            int idx = rng.Next(Cards.Length);
            // La mitad de las veces, una carta que te falta para una receta pendiente
            if (rng.NextDouble() < 0.5)
                for (int r = 0; r < Recipes.Length; r++)
                {
                    if (Crafted(s, r)) continue;
                    foreach (var c in Recipes[r].cards)
                        if (s.cards[CardIndex(c)] == 0) { idx = CardIndex(c); r = Recipes.Length; break; }
                }
            s.cards[idx]++;
            names.Add(Cards[idx].name);
        }
        return string.Join(", ", names.ToArray());
    }
}
