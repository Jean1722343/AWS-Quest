using UnityEngine;

// =====================================================================================
//  AWS Quest: Las Crónicas de Cody — historia, mundo, misiones y contenido educativo.
// =====================================================================================

public class RegionDef
{
    public string name, subtitle;
    public Vector2 center;
    public float radius;
    public RegionDef(string n, string s, Vector2 c, float r) { name = n; subtitle = s; center = c; radius = r; }
}

public class NpcDef
{
    public string id, name, title;
    public Vector2 pos;
    public Color color;
    public int hat; // 0 sombrero, 1 capucha, 2 casco, 3 corona
    public string[] chatter;
}

public enum EnemyKind { Bug, Slime, Drone, Rockling, Wraith }

public class SpawnDef
{
    public string name;
    public EnemyKind kind;
    public Color color;
    public Vector2 center;
    public float radius;
    public int count, level;
    public SpawnDef(string n, EnemyKind k, Color c, Vector2 ctr, float r, int cnt, int lvl)
    { name = n; kind = k; color = c; center = ctr; radius = r; count = cnt; level = lvl; }
}

public class BossDef
{
    public string id, name, title;
    public Vector2 arena;
    public float arenaRadius, hp, damage;
    public Color color;
    public string[] intro, defeat;
}

public enum QuestKind { Talk, Tutorial, Chest, Kills, Learn, Boss, Visit, Gate, Done }

public class QuestDef
{
    public string title, description;
    public QuestKind kind;
    public string arg;      // id de NPC o de jefe
    public int amount;      // muertes necesarias, servicio a aprender...
    public Vector2 target;  // a dónde apunta la brújula
    public string[] start;  // lo que dice Cody / el NPC al empezar la misión
    public string[] finish; // diálogo al completarla
    public int credits, xp;
}

public enum SideKind { Collect, Kills, Visit, Chests, Quiz }

public class SideQuestDef
{
    public string id, title, giver, description, rewardText;
    public SideKind kind;
    public int amount;
    public Vector2[] points; // objetos a recoger o lugares a visitar
    public string[] offer, done;
    public int credits, xp;
    public string armor;     // id de armadura de recompensa (o null)
    public int ammo;
}

public class ArmorDef
{
    public string id, name, slot, description;
    public float defense, hp, speed;
    public Color color;
}

public class SpellDef
{
    public string id, name, service, shortName, description;
    public float cost, cooldown;
    public Color color;
}

public class ComboDef
{
    public string first, second, name, description;
    public DiagramDef diagram;
}

public class DiagramDef
{
    public string title, caption;
    public string[] nodes;      // texto de cada caja
    public Vector2[] positions; // 0..1 dentro del área
    public Color[] colors;
    public int[] edges;         // pares (desde, hasta)
    public string[] edgeLabels;
}

public static class Story
{
    public const string WorldName = "Nubaria";

    // ------------------------------------------------------------------ Colores de servicios
    public static readonly Color S3Color = new Color(0.25f, 0.62f, 0.22f);
    public static readonly Color EC2Color = new Color(0.93f, 0.47f, 0.10f);
    public static readonly Color LambdaColor = new Color(0.98f, 0.62f, 0.05f);
    public static readonly Color DynamoColor = new Color(0.22f, 0.45f, 0.9f);
    public static readonly Color CloudFrontColor = new Color(0.6f, 0.34f, 0.92f);
    public static readonly Color IAMColor = new Color(0.88f, 0.22f, 0.25f);
    public static readonly Color AwsOrange = new Color(1f, 0.6f, 0f);

    // ------------------------------------------------------------------ Regiones
    public static readonly RegionDef[] Regions =
    {
        new RegionDef("Villa Bucket", "Donde todo se almacena", new Vector2(0, -100), 38),
        new RegionDef("Bosque de Cómputo", "Instancias que nunca duermen", new Vector2(-115, -10), 72),
        new RegionDef("Lago de Datos", "Particiones bajo la superficie", new Vector2(100, 10), 72),
        new RegionDef("Picos del Borde", "Siempre cerca de cada usuario", new Vector2(-100, 115), 55),
        new RegionDef("Ciudadela IAM", "Nadie pasa sin permiso", new Vector2(100, 115), 50),
        new RegionDef("Fortaleza Downtime", "Donde la nube se apaga", new Vector2(0, 155), 38),
    };

    public static readonly Vector2 StartPos = new Vector2(0, -88);
    /// <summary>Coliseo de duelos entre jugadores, al este de Villa Bucket.</summary>
    public static readonly Vector2 Coliseum = new Vector2(58, -100);
    public const float ColiseumRadius = 14f;
    public static readonly Vector2 LakeCenter = new Vector2(112, 18);
    public const float LakeRadius = 44f;
    public static readonly Vector2 GatePos = new Vector2(0, 128);

    // Torres Route 53 (viaje rápido): índice = región
    public static readonly Vector2[] Towers =
    {
        new Vector2(10, -116), new Vector2(-100, -26), new Vector2(64, -4),
        new Vector2(-86, 88), new Vector2(84, 96), new Vector2(0, 120)
    };

    public static readonly Vector2 TutorialChest = new Vector2(14, -96);
    public static readonly Vector2 TrainingGround = new Vector2(6, -64);

    /// <summary>Pasos del entrenamiento interactivo (cada uno enseña un control y un concepto de AWS).</summary>
    public static readonly string[,] TutorialSteps =
    {
        { "Camina hasta el círculo dorado", "Usa el joystick de la izquierda.", "joystick" },
        { "Gira la cámara", "Arrastra el dedo por la mitad derecha de la pantalla.", "" },
        { "Salta", "Toca el botón de salto (la flecha blanca). Con el rayo amarillo puedes correr, aunque gasta capacidad.", "jump" },
        { "Haz un combo de 3 golpes al bug de prácticas", "Toca Atacar (la espada) tres veces seguidas: el tercer golpe es un giro de cola. Prueba también la Patada (la bota) y mézclalas: golpe, golpe, patada = ¡Ráfaga Lambda!", "attack" },
        { "Rueda para esquivar", "Con el botón azul eres invulnerable un instante. Úsalo cuando un enemigo brille.", "dodge" },
        { "Sube 3 Objetos S3 al Bucket de prácticas", "En Amazon S3 cada archivo es un objeto que se guarda en un bucket con una petición PUT. Usa el botón S3.", "spell0" },
        { "Restaura un Snapshot EBS", "El bug te quitó vida. Un Snapshot EBS es una copia de seguridad de un disco: úsalo para restaurarte.", "potion" },
    };

    /// <summary>Pista de cada paso del entrenamiento: aparece si el jugador tarda en completarlo.</summary>
    /// <summary>Los mismos pasos explicados para teclado y ratón (computadora y versión web).</summary>
    public static readonly string[] TutorialStepsPc =
    {
        "Muévete con las teclas W, A, S, D.",
        "Haz clic una vez sobre el juego y mueve el ratón: la cámara lo sigue (Esc suelta el ratón). También valen las flechas del teclado, y la rueda acerca y aleja.",
        "Pulsa la barra espaciadora. Con Shift corres, aunque gasta capacidad.",
        "Haz clic izquierdo tres veces seguidas (o déjalo pulsado; también vale la tecla J): el tercer golpe es un giro de cola. Prueba también la patada con el clic derecho (o la tecla F) y mézclalas: golpe, golpe, patada = ¡Ráfaga Lambda!",
        "Pulsa K: eres invulnerable un instante. Úsalo cuando un enemigo brille.",
        "En Amazon S3 cada archivo es un objeto que se guarda en un bucket con una petición PUT. Pulsa L mirando al bucket.",
        "El bug te quitó vida. Un Snapshot EBS es una copia de seguridad de un disco: pulsa Q para restaurarte.",
    };

    public static readonly string[] TutorialHintsPc =
    {
        "Mantén pulsada la tecla W para avanzar; A y D van hacia los lados y S hacia atrás. El rayo de luz dorado marca el sitio.",
        "Haz clic una vez sobre el juego y mueve el ratón hacia un lado. Si lo prefieres, usa las flechas izquierda y derecha del teclado.",
        "Es la barra espaciadora del teclado.",
        "Acércate al muñeco de prácticas y haz clic tres veces seguidas (o deja pulsado el botón izquierdo del ratón).",
        "Es la tecla K (también vale la C).",
        "Colócate mirando al cubo azul y pulsa la tecla L tres veces.",
        "Es la tecla Q.",
    };

    public static readonly string[] TutorialHints =
    {
        "Pon el dedo en el círculo de abajo a la izquierda y arrástralo hacia donde quieras ir. El rayo de luz dorado marca el sitio.",
        "Pon un dedo en la parte derecha de la pantalla, donde no hay botones, y deslízalo hacia un lado.",
        "Es el botón redondo con una flecha hacia arriba, abajo a la derecha (está resaltado con un aro).",
        "Acércate al muñeco de prácticas y toca la espada tres veces seguidas, sin pausas largas entre golpes.",
        "Es el botón azul con dos flechas, junto a la espada (está resaltado con un aro).",
        "Mira hacia el cubo azul y toca tres veces el botón del cubo con el número (está resaltado con un aro).",
        "Toca el botón verde del frasco con la cruz, a la izquierda de los botones de acción (está resaltado con un aro).",
    };

    // ------------------------------------------------------------------ Personajes
    public static readonly NpcDef[] Npcs =
    {
        new NpcDef { id = "ada", name = "Maestra Ada", title = "Guardiana de S3", pos = new Vector2(4, -92), color = S3Color, hat = 0,
            chatter = new[] { "Un bucket bien nombrado es un bucket feliz.", "¿Sabías que S3 guarda tus objetos en varias zonas a la vez?" } },
        new NpcDef { id = "billing", name = "Don Billing", title = "Mercader", pos = new Vector2(-12, -104), color = new Color(0.9f, 0.75f, 0.2f), hat = 0,
            chatter = new[] { "¡Paga solo por lo que usas! Bueno... en mi tienda pagas por lo que compras." } },
        new NpcDef { id = "tess", name = "Tess", title = "Exploradora", pos = new Vector2(16, -112), color = new Color(0.2f, 0.7f, 0.7f), hat = 1,
            chatter = new[] { "Dicen que en el Lago de Datos hay registros de hace mil peticiones." } },
        new NpcDef { id = "well", name = "Arquitecta Well", title = "Arquitecta de soluciones", pos = new Vector2(9f, -100f), color = new Color(0.95f, 0.45f, 0.6f), hat = 2,
            chatter = new[] { "Seis pilares: excelencia operativa, seguridad, fiabilidad, eficiencia, costos y sostenibilidad." } },
        new NpcDef { id = "lamby", name = "Lamby", title = "Maga Serverless", pos = new Vector2(-94, -38), color = LambdaColor, hat = 1,
            chatter = new[] { "¿Servidores? ¿Qué servidores? Yo solo escribo funciones." } },
        new NpcDef { id = "elastica", name = "Herrera Elástica", title = "Forjadora de EC2", pos = new Vector2(-110, -46), color = EC2Color, hat = 2,
            chatter = new[] { "Una instancia t3.micro para empezar, y si crece la demanda, Auto Scaling." } },
        new NpcDef { id = "spot", name = "Guardabosques Spot", title = "Cazador de procesos zombi", pos = new Vector2(-88, -54), color = new Color(0.35f, 0.5f, 0.25f), hat = 0,
            chatter = new[] { "Las instancias de spot son baratas, pero pueden irse con dos minutos de aviso. Como yo cuando veo un bug." } },
        new NpcDef { id = "dynamo", name = "Capitán Dynamo", title = "Navegante de particiones", pos = new Vector2(56, -18), color = DynamoColor, hat = 3,
            chatter = new[] { "¡Una buena clave de partición reparte la carga como un buen viento reparte las velas!" } },
        new NpcDef { id = "kinesis", name = "Pescadora Kinesis", title = "Pescadora de flujos", pos = new Vector2(46, -30), color = new Color(0.3f, 0.6f, 0.85f), hat = 0,
            chatter = new[] { "Los datos fluyen como el río: en tiempo real." } },
        new NpcDef { id = "edge", name = "Mensajera Edge", title = "Guardiana de CloudFront", pos = new Vector2(-78, 78), color = CloudFrontColor, hat = 1,
            chatter = new[] { "Entrego cada paquete desde el punto más cercano. ¡Latencia mínima!" } },
        new NpcDef { id = "route", name = "Cartógrafo Route", title = "Maestro del DNS", pos = new Vector2(-70, 70), color = new Color(0.55f, 0.3f, 0.75f), hat = 0,
            chatter = new[] { "Route 53 traduce nombres en direcciones. Sin mí, nadie encontraría nada." } },
        new NpcDef { id = "centinela", name = "Centinela Policy", title = "Guardián de IAM", pos = new Vector2(96, 98), color = IAMColor, hat = 2,
            chatter = new[] { "Denegación explícita. Siempre gana. Siempre." } },
        new NpcDef { id = "gremio", name = "Maestra Certa", title = "Salón de Gremios", pos = new Vector2(9, -109), color = new Color(0.3f, 0.35f, 0.6f), hat = 3,
            chatter = new[] { "Cloud Practitioner, Associate, Professional, Specialty... ¡cada rango es un logro!" } },
    };

    // ------------------------------------------------------------------ Clases de personaje
    public class ClassDef
    {
        public string id, name, role, description, perks;
        public Color color;
        public int[] stats; // Vida, Ataque, Defensa, Velocidad, Capacidad (1-5)
        public float hp, defense, speed, power, crit, cooldown, regen, cap;
    }

    public static readonly string[] StatNames = { "Vida", "Ataque", "Defensa", "Velocidad", "Capacidad" };

    public static readonly ClassDef[] Classes =
    {
        new ClassDef { id = "seguridad", name = "Guardián de Seguridad", role = "Tanque", color = new Color(0.9f, 0.25f, 0.3f),
            description = "Vive por el mínimo privilegio. Aguanta lo que le echen y protege a su equipo.",
            perks = "+40 de vida · -15 % de daño recibido · Escudo IAM el doble de fuerte",
            stats = new[] { 5, 3, 5, 2, 3 }, hp = 40, defense = 0.15f, speed = -0.06f, power = 0f, crit = 0f, cooldown = 0f, regen = 0f, cap = 0 },
        new ClassDef { id = "backend", name = "Desarrollador Backend", role = "Equilibrado", color = new Color(0.25f, 0.55f, 1f),
            description = "Domina APIs, colas y bases de datos. Bueno en todo, sin puntos débiles.",
            perks = "+10 % de poder · +15 de capacidad · Lambda encadena un objetivo más",
            stats = new[] { 4, 4, 3, 3, 4 }, hp = 15, defense = 0.05f, speed = 0f, power = 0.1f, crit = 0.03f, cooldown = 0f, regen = 0f, cap = 15 },
        new ClassDef { id = "vibecoder", name = "Vibecoder", role = "Ataque veloz", color = new Color(0.7f, 0.35f, 1f),
            description = "Programa con música, IA y mucho ritmo. Rápido y letal, pero frágil.",
            perks = "+15 % de velocidad · +20 % de críticos · +20 % de daño cuerpo a cuerpo · -15 de vida",
            stats = new[] { 2, 5, 2, 5, 3 }, hp = -15, defense = 0f, speed = 0.15f, power = 0.2f, crit = 0.2f, cooldown = 0f, regen = 0f, cap = 0 },
        new ClassDef { id = "devops", name = "DevOps / SRE", role = "Hechicero", color = new Color(1f, 0.6f, 0.1f),
            description = "Automatiza todo y nunca deja caer un servicio. Lanza hechizos sin parar.",
            perks = "-25 % de enfriamiento de hechizos · +40 % de regeneración de capacidad · +25 de capacidad",
            stats = new[] { 3, 3, 3, 4, 5 }, hp = 5, defense = 0.03f, speed = 0.05f, power = 0.05f, crit = 0f, cooldown = 0.25f, regen = 0.4f, cap = 25 },
    };

    public static ClassDef Class(string id)
    {
        foreach (var c in Classes) if (c.id == id) return c;
        return Classes[1];
    }

    // ------------------------------------------------------------------ Gremios (rangos inspirados en las certificaciones de AWS)
    public class GuildDef { public string id, name, motto, bonus; public Color color; }

    public static readonly GuildDef[] Guilds =
    {
        new GuildDef { id = "arquitectos", name = "Gremio de Arquitectos de Soluciones", motto = "Diseñamos para fallar... y nunca fallamos.",
            bonus = "+12 % de poder y capacidad que se regenera más rápido", color = new Color(0.25f, 0.5f, 0.95f) },
        new GuildDef { id = "devops", name = "Gremio DevOps", motto = "Si duele, hazlo más a menudo. Y automatízalo.",
            bonus = "+30 de vida máxima", color = new Color(0.95f, 0.55f, 0.1f) },
        new GuildDef { id = "seguridad", name = "Gremio de Seguridad", motto = "Mínimo privilegio, máxima tranquilidad.",
            bonus = "+10 % de defensa", color = new Color(0.85f, 0.2f, 0.25f) },
    };

    public static readonly string[] GuildRanks = { "Cloud Practitioner", "Associate", "Professional", "Specialty", "Hero de la Comunidad" };

    // ------------------------------------------------------------------ Mazmorras
    public class DungeonDef { public string id, name, description; public Vector2 pos; public int level; public Color color; public string[] enemies; }

    public static readonly DungeonDef[] Dungeons =
    {
        new DungeonDef { id = "datacenter", name = "Data Center Abandonado", pos = new Vector2(-52, -64), level = 3, color = new Color(0.4f, 0.8f, 1f),
            description = "Servidores olvidados que nadie apagó. Tres oleadas y un guardián.", enemies = new[] { "Proceso Zombi", "Slime de Latencia" } },
        new DungeonDef { id = "glacier", name = "Bóveda de Glacier", pos = new Vector2(150, 78), level = 7, color = new Color(0.6f, 0.9f, 1f),
            description = "Datos congelados desde hace años. Recuperarlos tarda... y duele.", enemies = new[] { "Consulta Perdida", "Dron de Spam" } },
        new DungeonDef { id = "logs", name = "Cripta de los Logs Perdidos", pos = new Vector2(-40, 128), level = 11, color = new Color(1f, 0.4f, 0.4f),
            description = "Nadie activó CloudWatch aquí. Los errores vagan sin rastro.", enemies = new[] { "Error 503", "Bug Crítico" } },
    };

    public static NpcDef Npc(string id)
    {
        foreach (var n in Npcs) if (n.id == id) return n;
        return null;
    }

    // ------------------------------------------------------------------ Enemigos
    public static readonly SpawnDef[] Spawns =
    {
        new SpawnDef("Objeto Corrupto", EnemyKind.Bug, new Color(0.45f, 0.55f, 0.3f), new Vector2(20, -62), 16, 5, 1),
        new SpawnDef("Objeto Corrupto", EnemyKind.Bug, new Color(0.45f, 0.55f, 0.3f), new Vector2(-34, -128), 14, 5, 1),
        new SpawnDef("Slime de Latencia", EnemyKind.Slime, new Color(0.5f, 0.8f, 0.4f), new Vector2(40, -150), 14, 5, 2),
        new SpawnDef("Proceso Zombi", EnemyKind.Bug, new Color(0.55f, 0.3f, 0.2f), new Vector2(-70, -20), 18, 6, 3),
        new SpawnDef("Slime de Latencia", EnemyKind.Slime, new Color(0.7f, 0.65f, 0.2f), new Vector2(-130, -60), 18, 6, 4),
        new SpawnDef("Proceso Zombi", EnemyKind.Bug, new Color(0.55f, 0.3f, 0.2f), new Vector2(-140, 0), 18, 6, 4),
        new SpawnDef("Consulta Perdida", EnemyKind.Slime, new Color(0.25f, 0.5f, 0.85f), new Vector2(60, 40), 16, 6, 5),
        new SpawnDef("Dron de Spam", EnemyKind.Drone, new Color(0.65f, 0.65f, 0.75f), new Vector2(150, -20), 16, 6, 6),
        new SpawnDef("Dron de Spam", EnemyKind.Drone, new Color(0.65f, 0.65f, 0.75f), new Vector2(80, -60), 14, 5, 6),
        new SpawnDef("Paquete Malformado", EnemyKind.Drone, new Color(0.7f, 0.4f, 0.8f), new Vector2(-60, 100), 16, 6, 7),
        new SpawnDef("Rocabot", EnemyKind.Rockling, new Color(0.55f, 0.5f, 0.6f), new Vector2(-130, 95), 16, 6, 8),
        new SpawnDef("Credencial Filtrada", EnemyKind.Wraith, new Color(0.6f, 0.2f, 0.3f), new Vector2(70, 120), 16, 6, 9),
        new SpawnDef("Credencial Filtrada", EnemyKind.Wraith, new Color(0.6f, 0.2f, 0.3f), new Vector2(130, 90), 14, 5, 10),
        new SpawnDef("Error 503", EnemyKind.Wraith, new Color(0.35f, 0.1f, 0.4f), new Vector2(-30, 110), 14, 6, 11),
        new SpawnDef("Bug Crítico", EnemyKind.Bug, new Color(0.7f, 0.1f, 0.15f), new Vector2(30, 112), 14, 6, 12),
    };

    // ------------------------------------------------------------------ Jefes
    public static readonly BossDef[] Bosses =
    {
        new BossDef { id = "golem", name = "Gólem de Datos Huérfanos", title = "Guardián de la Cantera", arena = new Vector2(60, -140), arenaRadius = 18, hp = 520, damage = 14,
            color = new Color(0.55f, 0.5f, 0.45f),
            intro = new[] { "¡GRRR! Soy la suma de todos los archivos que nadie borró... ¡nadie configuró mi ciclo de vida!", "¡Ahora ocupo TODO el almacenamiento de la villa!" },
            defeat = new[] { "Mis objetos... por fin... pasan a S3 Glacier Deep Archive... qué paz..." } },
        new BossDef { id = "hidra", name = "Hidra Sobrecargada", title = "CPU al 100 %", arena = new Vector2(-150, 30), arenaRadius = 20, hp = 760, damage = 18,
            color = new Color(0.85f, 0.25f, 0.15f),
            intro = new[] { "¡Tres cabezas, una sola instancia, CERO Auto Scaling! ¡SSSS!", "¡Cada petición que llega me hace más fuerte... y más lenta!" },
            defeat = new[] { "Debí... repartir la carga... entre varias instancias..." } },
        new BossDef { id = "leviatan", name = "Leviatán de la Consulta Lenta", title = "Señor del Scan completo", arena = new Vector2(112, -52), arenaRadius = 20, hp = 940, damage = 21,
            color = new Color(0.12f, 0.35f, 0.55f),
            intro = new[] { "Yo no uso índices, pequeño cocodrilo. Yo LEO. TODA. LA. TABLA.", "¡Y cada lectura cuesta capacidad que tú no tienes!" },
            defeat = new[] { "Una clave de partición... un índice secundario... ¿por qué nadie me lo dijo...?" } },
        new BossDef { id = "dragon", name = "Dragón DDoS", title = "Tormenta de un millón de peticiones", arena = new Vector2(-122, 124), arenaRadius = 20, hp = 1120, damage = 24,
            color = new Color(0.75f, 0.12f, 0.2f),
            intro = new[] { "¡ROOOAR! ¡Un millón de peticiones por segundo! ¡Ningún servidor resiste!", "¿Ubicaciones de borde? ¿WAF? ¿Shield? ¡JA! ¡Nunca he visto eso funcionar!" },
            defeat = new[] { "Mis peticiones... absorbidas por el borde... filtradas por el WAF... imposible..." } },
        new BossDef { id = "sombra", name = "Sombra Raíz", title = "El usuario raíz sin MFA", arena = new Vector2(118, 136), arenaRadius = 18, hp = 1260, damage = 27,
            color = new Color(0.25f, 0.12f, 0.35f),
            intro = new[] { "Yo tengo TODOS los permisos. AdministratorAccess. Sin MFA. Sin límites.", "Cada clave que alguien subió a un repositorio público... me hizo más fuerte." },
            defeat = new[] { "Mínimo... privilegio... MFA activado... me desvanezco..." } },
        new BossDef { id = "lord", name = "Lord Downtime", title = "Señor de la Gran Caída", arena = new Vector2(0, 158), arenaRadius = 26, hp = 3000, damage = 30,
            color = new Color(0.2f, 0.18f, 0.26f),
            intro = new[] { "Así que tú eres el cocodrilo que ha restaurado mis regiones caídas.",
                            "Yo soy el silencio de cada página 503. El minuto en que el sistema no responde.",
                            "Sin redundancia. Sin copias de seguridad. Sin Multi-AZ. ¡Arrodíllate ante LORD DOWNTIME!" },
            defeat = new[] { "No... puede ser... Cinco servicios trabajando juntos... una arquitectura... bien diseñada...",
                             "Volveré... cada vez que alguien despliegue un viernes por la tarde..." } },
    };

    public static int BossIndex(string id)
    {
        for (int i = 0; i < Bosses.Length; i++) if (Bosses[i].id == id) return i;
        return -1;
    }

    public static readonly string[] LordPhase2 =
    {
        "¿Crees que me has hecho daño? ¡Solo has tumbado una zona de disponibilidad!",
        "¡CORTE DE REGIÓN! ¡Que se apaguen las luces!"
    };

    public static readonly string[] LordPhase3 =
    {
        "¡BASTA! ¡Liberaré la CAÍDA TOTAL!",
        "¡Sin DNS! ¡Sin balanceador! ¡Sin NADA!"
    };

    // ------------------------------------------------------------------ Hechizos de servicios
    public static readonly SpellDef[] Spells =
    {
        new SpellDef { id = "s3", name = "Lanzador de Objetos", service = "Amazon S3", shortName = "S3", cost = 0, cooldown = 0.35f, color = S3Color,
            description = "Dispara objetos S3 como proyectiles. Gasta munición: Objetos S3." },
        new SpellDef { id = "lambda", name = "Rayo Lambda", service = "AWS Lambda", shortName = "λ", cost = 14, cooldown = 1.4f, color = LambdaColor,
            description = "Un rayo que se ejecuta al instante sobre el enemigo más cercano. Pagas solo por lo que usas." },
        new SpellDef { id = "ec2", name = "Martillo de Instancia", service = "Amazon EC2", shortName = "EC2", cost = 28, cooldown = 6f, color = EC2Color,
            description = "Invocas una instancia gigante que golpea el suelo y daña a todo lo que hay alrededor." },
        new SpellDef { id = "dynamo", name = "Tormenta de Particiones", service = "Amazon DynamoDB", shortName = "DDB", cost = 32, cooldown = 10f, color = DynamoColor,
            description = "Seis particiones giran a tu alrededor y golpean a los enemigos a velocidad de milisegundos." },
        new SpellDef { id = "cloudfront", name = "Salto al Borde", service = "Amazon CloudFront", shortName = "CF", cost = 18, cooldown = 3.5f, color = CloudFrontColor,
            description = "Te teletransportas a la ubicación de borde más cercana hacia delante y dañas al llegar." },
        new SpellDef { id = "iam", name = "Política de Denegación", service = "AWS IAM", shortName = "IAM", cost = 24, cooldown = 12f, color = IAMColor,
            description = "Un escudo con una política Deny explícita: absorbe el daño durante unos segundos." },
    };

    public static int SpellIndex(string id)
    {
        for (int i = 0; i < Spells.Length; i++) if (Spells[i].id == id) return i;
        return -1;
    }

    // ------------------------------------------------------------------ Combinaciones (diagramas incluidos)
    public static readonly ComboDef[] Combos =
    {
        new ComboDef { first = "s3", second = "lambda", name = "Evento S3 → Lambda",
            description = "Cada objeto que impacta dispara una función: el rayo salta entre varios enemigos con el doble de daño.",
            diagram = Diagram("Arquitectura dirigida por eventos", "Subir un objeto a S3 genera un evento que ejecuta una función Lambda.",
                new[] { "Usuario", "Bucket S3", "Lambda", "DynamoDB" }, new[] { 0.1f, 0.5f, 0.37f, 0.5f, 0.63f, 0.5f, 0.9f, 0.5f },
                new[] { Color.gray, S3Color, LambdaColor, DynamoColor }, new[] { 0, 1, 1, 2, 2, 3 }, new[] { "PUT", "evento", "guarda" }) },
        new ComboDef { first = "dynamo", second = "lambda", name = "DynamoDB Streams",
            description = "Los cambios de tus particiones fluyen a Lambda: rayos en cadena contra todos los enemigos cercanos.",
            diagram = Diagram("DynamoDB Streams", "Cada cambio en la tabla queda en un flujo que Lambda procesa.",
                new[] { "App", "Tabla DynamoDB", "Stream", "Lambda" }, new[] { 0.1f, 0.5f, 0.37f, 0.5f, 0.63f, 0.5f, 0.9f, 0.5f },
                new[] { Color.gray, DynamoColor, DynamoColor, LambdaColor }, new[] { 0, 1, 1, 2, 2, 3 }, new[] { "escribe", "cambio", "dispara" }) },
        new ComboDef { first = "cloudfront", second = "s3", name = "Distribución global",
            description = "Con CloudFront delante de S3, tus disparos salen en abanico desde el borde durante 6 segundos.",
            diagram = Diagram("Sitio estático global", "CloudFront entrega desde el borde lo que guarda S3. ¡Así se aloja la versión web de este juego!",
                new[] { "Jugador", "CloudFront (borde)", "Bucket S3" }, new[] { 0.12f, 0.5f, 0.5f, 0.5f, 0.88f, 0.5f },
                new[] { Color.gray, CloudFrontColor, S3Color }, new[] { 0, 1, 1, 2 }, new[] { "HTTPS", "origen" }) },
        new ComboDef { first = "iam", second = "ec2", name = "Rol de instancia",
            description = "La instancia asume un rol de IAM: el martillo hace el triple de daño y te cura.",
            diagram = Diagram("Roles de IAM para EC2", "Sin guardar claves: la instancia obtiene credenciales temporales de un rol.",
                new[] { "Instancia EC2", "Rol IAM", "Credenciales temporales", "Bucket S3" }, new[] { 0.12f, 0.5f, 0.38f, 0.75f, 0.62f, 0.75f, 0.88f, 0.5f },
                new[] { EC2Color, IAMColor, IAMColor, S3Color }, new[] { 0, 1, 1, 2, 0, 3 }, new[] { "asume", "STS", "accede" }) },
        new ComboDef { first = "ec2", second = "dynamo", name = "Auto Scaling",
            description = "La demanda sube y las particiones se duplican: doce orbes en lugar de seis.",
            diagram = Diagram("Escalado automático", "El balanceador reparte el tráfico y Auto Scaling añade instancias cuando sube la demanda.",
                new[] { "Usuarios", "Load Balancer", "EC2 #1", "EC2 #2", "EC2 #3" }, new[] { 0.1f, 0.5f, 0.38f, 0.5f, 0.75f, 0.9f, 0.75f, 0.5f, 0.75f, 0.1f },
                new[] { Color.gray, new Color(0.5f, 0.35f, 0.8f), EC2Color, EC2Color, EC2Color }, new[] { 0, 1, 1, 2, 1, 3, 1, 4 }, new[] { "", "", "", "" }) },
    };

    // ------------------------------------------------------------------ Diagramas por servicio (Códex)
    public static readonly DiagramDef[] ServiceDiagrams =
    {
        Diagram("Amazon S3", "Almacenamiento de objetos: guardas archivos en buckets y defines su ciclo de vida.",
            new[] { "App", "Bucket S3", "Versiones", "S3 Glacier" }, new[] { 0.1f, 0.5f, 0.4f, 0.5f, 0.75f, 0.8f, 0.75f, 0.2f },
            new[] { Color.gray, S3Color, S3Color, new Color(0.3f, 0.55f, 0.75f) }, new[] { 0, 1, 1, 2, 1, 3 }, new[] { "PUT / GET", "versioning", "ciclo de vida" }),
        Diagram("Amazon EC2", "Servidores virtuales: eliges tipo de instancia, imagen (AMI), red y seguridad.",
            new[] { "AMI", "Instancia EC2", "Volumen EBS", "Grupo de seguridad" }, new[] { 0.12f, 0.5f, 0.5f, 0.5f, 0.85f, 0.75f, 0.85f, 0.25f },
            new[] { new Color(0.6f, 0.6f, 0.6f), EC2Color, new Color(0.3f, 0.5f, 0.3f), IAMColor }, new[] { 0, 1, 1, 2, 3, 1 }, new[] { "lanza", "disco", "firewall" }),
        Diagram("AWS Lambda", "Funciones sin servidores: se ejecutan cuando ocurre un evento y pagas por milisegundo.",
            new[] { "API Gateway", "Lambda", "DynamoDB", "CloudWatch Logs" }, new[] { 0.12f, 0.5f, 0.45f, 0.5f, 0.85f, 0.75f, 0.85f, 0.25f },
            new[] { new Color(0.75f, 0.3f, 0.6f), LambdaColor, DynamoColor, new Color(0.85f, 0.35f, 0.5f) }, new[] { 0, 1, 1, 2, 1, 3 }, new[] { "evento", "guarda", "registros" }),
        Diagram("Amazon DynamoDB", "Base de datos NoSQL: tablas con clave de partición, índices y latencia de milisegundos.",
            new[] { "App", "Tabla", "Partición A", "Partición B", "Índice GSI" }, new[] { 0.1f, 0.5f, 0.4f, 0.5f, 0.75f, 0.85f, 0.75f, 0.5f, 0.75f, 0.15f },
            new[] { Color.gray, DynamoColor, DynamoColor, DynamoColor, new Color(0.4f, 0.6f, 1f) }, new[] { 0, 1, 1, 2, 1, 3, 1, 4 }, new[] { "PutItem", "hash", "hash", "consulta" }),
        Diagram("Amazon CloudFront", "CDN: copias en caché en ubicaciones de borde de todo el mundo para reducir la latencia.",
            new[] { "Usuario", "Ubicación de borde", "AWS WAF", "Origen (S3)" }, new[] { 0.1f, 0.5f, 0.42f, 0.5f, 0.42f, 0.15f, 0.85f, 0.5f },
            new[] { Color.gray, CloudFrontColor, IAMColor, S3Color }, new[] { 0, 1, 2, 1, 1, 3 }, new[] { "HTTPS", "filtra", "si no está en caché" }),
        Diagram("AWS IAM", "Identidades y permisos: usuarios, grupos y roles con políticas JSON. Una denegación explícita siempre gana.",
            new[] { "Usuario / Rol", "Política JSON", "Allow / Deny", "Recurso" }, new[] { 0.1f, 0.5f, 0.37f, 0.5f, 0.63f, 0.5f, 0.9f, 0.5f },
            new[] { Color.gray, IAMColor, IAMColor, S3Color }, new[] { 0, 1, 1, 2, 2, 3 }, new[] { "adjunta", "evalúa", "acceso" }),
    };

    public static readonly DiagramDef GameArchitecture = Diagram("Arquitectura de AWS Quest",
        "Así funciona este juego en AWS: la versión web se sirve con CloudFront y S3; el multijugador y el ranking usan API Gateway, Lambda y DynamoDB.",
        new[] { "Celular / Navegador", "CloudFront", "S3 (juego web)", "API Gateway\nWebSocket", "Lambda", "DynamoDB" },
        new[] { 0.1f, 0.5f, 0.38f, 0.8f, 0.68f, 0.8f, 0.38f, 0.25f, 0.62f, 0.25f, 0.88f, 0.25f },
        new[] { Color.gray, CloudFrontColor, S3Color, new Color(0.75f, 0.3f, 0.6f), LambdaColor, DynamoColor },
        new[] { 0, 1, 1, 2, 0, 3, 3, 4, 4, 5 }, new[] { "HTTPS", "origen", "WSS", "evento", "jugadores" });

    public static readonly DiagramDef MultiplayerFlow = Diagram("Multijugador en tiempo real",
        "Cada movimiento viaja por WebSocket; la Lambda lo reenvía solo a los jugadores de tu sala.",
        new[] { "Jugador A", "API Gateway\nWebSocket", "Lambda", "DynamoDB", "Jugador B" },
        new[] { 0.06f, 0.85f, 0.36f, 0.5f, 0.66f, 0.5f, 0.94f, 0.5f, 0.06f, 0.15f },
        new[] { Color.gray, new Color(0.75f, 0.3f, 0.6f), LambdaColor, DynamoColor, Color.gray },
        new[] { 0, 1, 1, 2, 2, 3, 1, 4 }, new[] { "move", "invoca", "sala", "reenvía" });

    public static readonly DiagramDef RankingFlow = Diagram("Ranking mundial",
        "La puntuación solo se guarda si mejora la anterior; el índice devuelve los diez mejores sin recorrer la tabla.",
        new[] { "Jugador", "API Gateway", "Lambda", "DynamoDB", "Índice byScore" },
        new[] { 0.06f, 0.5f, 0.34f, 0.5f, 0.62f, 0.5f, 0.92f, 0.85f, 0.92f, 0.15f },
        new[] { Color.gray, new Color(0.75f, 0.3f, 0.6f), LambdaColor, DynamoColor, DynamoColor },
        new[] { 0, 1, 1, 2, 2, 3, 2, 4 }, new[] { "POST", "invoca", "guarda", "top 10" });

    public static DiagramDef Diagram(string title, string caption, string[] nodes, float[] pos, Color[] colors, int[] edges, string[] labels)
    {
        var p = new Vector2[nodes.Length];
        for (int i = 0; i < nodes.Length; i++) p[i] = new Vector2(pos[i * 2], pos[i * 2 + 1]);
        return new DiagramDef { title = title, caption = caption, nodes = nodes, positions = p, colors = colors, edges = edges, edgeLabels = labels };
    }

    // ------------------------------------------------------------------ Armaduras de AWS
    public static readonly ArmorDef[] Armors =
    {
        new ArmorDef { id = "vpc", name = "Armadura VPC", slot = "Pecho", defense = 0.25f, color = new Color(0.4f, 0.55f, 0.95f),
            description = "Tu propia red privada virtual: subredes, tablas de rutas y -25 % de daño recibido." },
        new ArmorDef { id = "iam", name = "Casco IAM", slot = "Cabeza", defense = 0.12f, color = IAMColor,
            description = "Mínimo privilegio para tu cabeza: -12 % de daño." },
        new ArmorDef { id = "waf", name = "Escudo WAF", slot = "Brazo", defense = 0.15f, color = new Color(0.85f, 0.3f, 0.3f),
            description = "Filtra ataques comunes como inyección SQL y XSS: -15 % de daño." },
        new ArmorDef { id = "cloudfront", name = "Botas CloudFront", slot = "Pies", speed = 0.2f, color = CloudFrontColor,
            description = "Entregas a tu cuerpo desde la ubicación más cercana: +20 % de velocidad." },
        new ArmorDef { id = "autoscaling", name = "Capa Auto Scaling", slot = "Espalda", hp = 50, color = EC2Color,
            description = "Tu vida escala con la demanda: +50 de vida máxima." },
        new ArmorDef { id = "multiaz", name = "Amuleto Multi-AZ", slot = "Cuello", color = new Color(0.95f, 0.85f, 0.3f),
            description = "Si caes, otra zona de disponibilidad te levanta con la mitad de vida (una vez por carga)." },
    };

    public static ArmorDef Armor(string id)
    {
        foreach (var a in Armors) if (a.id == id) return a;
        return null;
    }

    // ------------------------------------------------------------------ Historia principal
    public static readonly string[] Prologue =
    {
        "Muy por encima de las nubes flota Nubaria, un reino suspendido en el cielo y sostenido por cinco Núcleos de Servicio.",
        "S3 guardaba los recuerdos del mundo. EC2 y Lambda hacían latir su corazón. DynamoDB recordaba cada detalle, y CloudFront llevaba la luz a cada rincón.",
        "Su gente vivía en paz, porque todo estaba disponible: siempre, y en todas partes.",
        "Hasta que, desde el abismo bajo las islas, surgió LORD DOWNTIME, el Señor de la Gran Caída, nacido de cada servidor olvidado y de cada copia de seguridad que nunca se hizo.",
        "Con un solo rugido apagó los Núcleos. Las islas comenzaron a caer, y la disponibilidad del reino se desplomó hasta el 12 %.",
        "Sus generales tomaron cada región: el Gólem de Datos Huérfanos, la Hidra Sobrecargada, el Leviatán de la Consulta Lenta, el Dragón DDoS y la Sombra Raíz.",
        "Pero en la Villa Bucket, un pequeño cocodrilo despertó con una chispa en la mano: el poder de canalizar la nube. Su nombre... era Cody.",
    };

    /// <summary>Objetivo que se le explica al jugador tras la cinemática.</summary>
    public static readonly string[] Purpose =
    {
        "La disponibilidad de Nubaria ha caído al 12 %. Si llega a cero, la nube se apagará para siempre.",
        "Cinco Núcleos de Servicio (Almacenamiento, Cómputo, Datos, Red y Seguridad) mantienen sellada la Fortaleza Downtime.",
        "Aprende cada servicio, supera su Prueba de Certificación, derrota al jefe de cada región y recupera su núcleo.",
        "Con los cinco núcleos podrás enfrentarte a Lord Downtime y devolver a Nubaria su 99,99 % de disponibilidad.",
        "Pero antes... ¿qué clase de arquitecto o arquitecta de la nube eres?"
    };

    public static readonly QuestDef[] Main =
    {
        new QuestDef { title = "Prólogo: El despertar", description = "Habla con la Maestra Ada en el centro de la Villa Bucket.",
            kind = QuestKind.Talk, arg = "ada", target = new Vector2(4, -92),
            start = new[] { "¿Dónde estoy...? ¡Uf, qué siesta! Esa luz naranja en el cielo... algo no va bien." },
            finish = new[] { "¡Cody! Por fin despiertas. Lord Downtime ha tumbado las regiones de Nubaria.",
                             "Tú tienes algo especial: puedes canalizar el poder de los servicios de la nube. Te enseñaré.",
                             "Primero, lo básico: muévete con el joystick, ataca con el botón grande y esquiva rodando.",
                             "Toma este Lanzador de Objetos. Dispara Objetos S3: cuídalos, son tu munición.",
                             "Junto a mi casa hay un cofre. Ábrelo: los cofres de Nubaria guardan créditos, munición y armaduras." },
            credits = 50, xp = 20 },
        new QuestDef { title = "Entrenamiento con la Maestra Ada", description = "Completa los pasos del entrenamiento en el campo al norte de la plaza.",
            kind = QuestKind.Tutorial, target = TrainingGround,
            start = new[] { "Antes del cofre, ¡a entrenar! Ve al campo de entrenamiento al norte de la plaza: allí te espera un bug de prácticas." },
            finish = new[] { "¡Excelente! Ya sabes moverte, combatir, esquivar, subir objetos a S3 y restaurar un Snapshot EBS.",
                             "Ahora sí: abre el cofre junto a mi casa. Y recuerda: puedes entrar en las casas del pueblo y hablar con todo el mundo." },
            credits = 60, xp = 60 },
        new QuestDef { title = "Tu primer cofre", description = "Abre el cofre que está junto a la casa de Ada.",
            kind = QuestKind.Chest, target = TutorialChest,
            finish = new[] { "¡Créditos AWS y Snapshots EBS! Los Snapshots restauran tu vida: úsalos con el botón de la poción." },
            credits = 0, xp = 20 },
        new QuestDef { title = "Bugs en la villa", description = "Derrota a 3 Objetos Corruptos al norte de la villa.",
            kind = QuestKind.Kills, amount = 3, target = new Vector2(20, -62),
            start = new[] { "¡Mira! Objetos corruptos rondando el camino del norte. ¡A por ellos!" },
            finish = new[] { "¡Bien hecho! Combina ataques: tres golpes seguidos hacen un giro de cola. Y esquivar te hace invulnerable un instante." },
            credits = 60, xp = 50 },
        new QuestDef { title = "La lección de S3", description = "Vuelve con la Maestra Ada para tu primera lección.",
            kind = QuestKind.Learn, arg = "ada", amount = 0, target = new Vector2(4, -92),
            start = new[] { "Vuelve conmigo, Cody. Es hora de que entiendas de dónde viene tu poder." },
            finish = new[] { "¡Has superado la Prueba de Certificación de S3!",
                             "Al sureste, en la Cantera de Buckets, se ha formado un Gólem con todos los datos que nadie borró. ¡Detenlo!" },
            credits = 80, xp = 80 },
        new QuestDef { title = "El Gólem de la Cantera", description = "Derrota al Gólem de Datos Huérfanos en la Cantera de Buckets.",
            kind = QuestKind.Boss, arg = "golem", target = new Vector2(60, -140),
            finish = new[] { "¡El Núcleo de Almacenamiento! Uno de los cinco núcleos que mantienen sellada la Fortaleza Downtime.",
                             "[Transmisión de Lord Downtime] Je, je... un gólem menos. Aún me quedan cuatro regiones, lagartija.",
                             "¡Soy un COCODRILO! ...Bueno. Al oeste está el Bosque de Cómputo. Busca a Lamby y a la Herrera Elástica." },
            credits = 200, xp = 150 },
        new QuestDef { title = "Rumbo al Bosque de Cómputo", description = "Viaja a la Aldea Instancia, en el Bosque de Cómputo (oeste).",
            kind = QuestKind.Visit, target = new Vector2(-100, -40), amount = 18,
            finish = new[] { "La Aldea Instancia... huele a servidores recién encendidos. Activa la torre Route 53 para viajar rápido." },
            credits = 40, xp = 40 },
        new QuestDef { title = "La magia sin servidores", description = "Aprende AWS Lambda con Lamby, la Maga Serverless.",
            kind = QuestKind.Learn, arg = "lamby", amount = 2, target = new Vector2(-94, -38),
            finish = new[] { "¡Ya dominas el Rayo Lambda! Prueba a disparar un Objeto S3 y lanzar el rayo justo después: ¡un combo de eventos!" },
            credits = 100, xp = 100 },
        new QuestDef { title = "La forja de instancias", description = "Aprende Amazon EC2 con la Herrera Elástica.",
            kind = QuestKind.Learn, arg = "elastica", amount = 1, target = new Vector2(-110, -46),
            finish = new[] { "¡El Martillo de Instancia es tuyo! La Hidra Sobrecargada está en el claro del noroeste. Una sola instancia, toda la carga... ¡acaba con ella!" },
            credits = 100, xp = 100 },
        new QuestDef { title = "La Hidra Sobrecargada", description = "Derrota a la Hidra Sobrecargada en el claro del Bosque.",
            kind = QuestKind.Boss, arg = "hidra", target = new Vector2(-150, 30),
            finish = new[] { "¡El Núcleo de Cómputo! Dos de cinco.",
                             "[Transmisión de Lord Downtime] El Lago de Datos es mío. Mi Leviatán lee tablas enteras... ¡sin índices!",
                             "El Lago de Datos está al este. El Capitán Dynamo vive en el Puerto Partición." },
            credits = 260, xp = 200 },
        new QuestDef { title = "El Lago de Datos", description = "Viaja al Puerto Partición, a orillas del Lago de Datos (este).",
            kind = QuestKind.Visit, target = new Vector2(56, -18), amount = 16,
            finish = new[] { "¡Qué lago tan enorme! Cada gota es un dato. Ojo: Cody no nada en datos profundos." },
            credits = 40, xp = 60 },
        new QuestDef { title = "El navegante de particiones", description = "Aprende DynamoDB con el Capitán Dynamo.",
            kind = QuestKind.Learn, arg = "dynamo", amount = 3, target = new Vector2(56, -18),
            finish = new[] { "¡Tormenta de Particiones aprendida! El Leviatán emerge en la orilla sur. ¡Que no haga un Scan completo de ti!" },
            credits = 120, xp = 140 },
        new QuestDef { title = "El Leviatán de la Consulta Lenta", description = "Derrota al Leviatán en la orilla sur del lago.",
            kind = QuestKind.Boss, arg = "leviatan", target = new Vector2(112, -52),
            finish = new[] { "¡El Núcleo de Datos! Tres de cinco.",
                             "[Transmisión de Lord Downtime] Mi Dragón DDoS te espera en los Picos del Borde. Un millón de peticiones por segundo, cocodrilo.",
                             "Los Picos del Borde están al noroeste. La Mensajera Edge sabrá qué hacer." },
            credits = 300, xp = 260 },
        new QuestDef { title = "Picos del Borde", description = "Sube al Refugio del Borde, en las montañas del noroeste.",
            kind = QuestKind.Visit, target = new Vector2(-80, 78), amount = 16,
            finish = new[] { "Qué vista... desde aquí se ve toda Nubaria. Y el humo rojo del Dragón en la cima." },
            credits = 40, xp = 80 },
        new QuestDef { title = "La entrega más cercana", description = "Aprende CloudFront con la Mensajera Edge.",
            kind = QuestKind.Learn, arg = "edge", amount = 4, target = new Vector2(-78, 78),
            finish = new[] { "¡Salto al Borde aprendido! Úsalo para esquivar la tormenta del Dragón. Y lánzalo antes de un disparo S3: ¡distribución global!" },
            credits = 140, xp = 180 },
        new QuestDef { title = "El Dragón DDoS", description = "Derrota al Dragón DDoS en la cima de los Picos.",
            kind = QuestKind.Boss, arg = "dragon", target = new Vector2(-122, 124),
            finish = new[] { "¡El Núcleo de Red! Cuatro de cinco.",
                             "[Transmisión de Lord Downtime] La Ciudadela IAM ya es mía. La Sombra Raíz tiene TODOS los permisos...",
                             "La Ciudadela IAM está al noreste. El Centinela Policy resiste allí." },
            credits = 340, xp = 320 },
        new QuestDef { title = "La Ciudadela IAM", description = "Llega a la Ciudadela IAM, al noreste.",
            kind = QuestKind.Visit, target = new Vector2(96, 98), amount = 16,
            finish = new[] { "Murallas rojas, puertas cerradas... aquí nadie entra sin una política que lo permita." },
            credits = 40, xp = 100 },
        new QuestDef { title = "El guardián de los permisos", description = "Aprende IAM con el Centinela Policy.",
            kind = QuestKind.Learn, arg = "centinela", amount = 5, target = new Vector2(96, 98),
            finish = new[] { "¡Política de Denegación aprendida! La Sombra Raíz está en el patio interior. Sin MFA... será su perdición." },
            credits = 160, xp = 220 },
        new QuestDef { title = "La Sombra Raíz", description = "Derrota a la Sombra Raíz en el patio de la Ciudadela.",
            kind = QuestKind.Boss, arg = "sombra", target = new Vector2(118, 136),
            finish = new[] { "¡El Núcleo de Seguridad! ¡Los cinco núcleos!",
                             "[Transmisión de Lord Downtime] ...Ven, entonces. Te espero en mi Fortaleza. Será tu último despliegue.",
                             "La Fortaleza Downtime está al norte. Con los cinco núcleos, la barrera caerá." },
            credits = 380, xp = 400 },
        new QuestDef { title = "La Fortaleza Downtime", description = "Lleva los cinco núcleos a la puerta de la Fortaleza (norte).",
            kind = QuestKind.Gate, target = GatePos,
            finish = new[] { "Los cinco núcleos brillan... ¡S3, Cómputo, Datos, Red y Seguridad! La barrera se rompe." },
            credits = 0, xp = 120 },
        new QuestDef { title = "La Gran Caída", description = "Derrota a Lord Downtime en el trono de la Fortaleza.",
            kind = QuestKind.Boss, arg = "lord", target = new Vector2(0, 158),
            finish = new[] { "Lo has conseguido, Cody. Nubaria vuelve a estar disponible: 99,99 % de tiempo de actividad.",
                             "Has aprendido que ningún servicio vence solo: la fuerza está en una arquitectura bien diseñada.",
                             "Pero aún quedan bugs, cofres y secretos por todo el reino... ¡y otros arquitectos con los que explorar!" },
            credits = 1000, xp = 800 },
        new QuestDef { title = "Arquitecto de Nubaria", description = "¡Historia completada! Termina las misiones secundarias y abre todos los cofres.",
            kind = QuestKind.Done, target = new Vector2(0, -100) },
    };

    public static readonly string[] Epilogue =
    {
        "Y así, el cocodrilo Cody restauró la nube de Nubaria.",
        "S3 volvió a guardar los recuerdos. EC2 y Lambda volvieron a latir. DynamoDB recordó cada detalle.",
        "CloudFront llevó la luz a cada rincón, e IAM cerró las puertas a quien no debía entrar.",
        "Lord Downtime fue derrotado... por ahora. Porque siempre habrá un despliegue un viernes por la tarde.",
        "FIN. Gracias por jugar AWS Quest: Las Crónicas de Cody."
    };

    // ------------------------------------------------------------------ Misiones secundarias
    public static readonly SideQuestDef[] Sides =
    {
        new SideQuestDef { id = "lost", title = "Objetos perdidos", giver = "tess", kind = SideKind.Collect, amount = 3,
            description = "Encuentra los 3 objetos brillantes que Tess perdió alrededor de la villa.",
            points = new[] { new Vector2(30, -72), new Vector2(-36, -116), new Vector2(38, -124) },
            offer = new[] { "¡Cody! Se me cayeron tres objetos del bucket mientras huía de los bugs.", "Brillan en azul. ¿Me ayudas a encontrarlos? Sin versionado, no puedo recuperarlos..." },
            done = new[] { "¡Mis objetos! Activaré el versionado en mi bucket ahora mismo. Toma, te lo has ganado." },
            credits = 120, xp = 80, ammo = 25, rewardText = "120 créditos y 25 Objetos S3" },
        new SideQuestDef { id = "zombies", title = "Plaga de procesos zombi", giver = "spot", kind = SideKind.Kills, amount = 8,
            description = "Derrota a 8 enemigos en el Bosque de Cómputo.",
            offer = new[] { "Procesos zombi por todo el bosque: consumen CPU sin hacer nada.", "Acaba con ocho y te daré algo que escala contigo." },
            done = new[] { "¡El bosque respira de nuevo! Esta capa se adapta a la demanda: más vida cuando más la necesitas." },
            credits = 150, xp = 150, armor = "autoscaling", rewardText = "Capa Auto Scaling (+50 de vida)" },
        new SideQuestDef { id = "records", title = "Pesca de registros", giver = "kinesis", kind = SideKind.Collect, amount = 4,
            description = "Recoge los 4 registros que flotan en las orillas del Lago de Datos.",
            offer = new[] { "La corriente arrastró mis registros a las orillas del lago.", "Son cuatro. Sin ellos no puedo reconstruir el flujo de datos..." },
            done = new[] { "¡Todos los registros, en orden! Toma este escudo: filtra lo malo antes de que llegue." },
            credits = 180, xp = 180, armor = "waf", rewardText = "Escudo WAF (-15 % de daño)" },
        new SideQuestDef { id = "edges", title = "Ubicaciones de borde", giver = "route", kind = SideKind.Visit, amount = 3,
            description = "Activa los 3 pilares de borde repartidos por los Picos.",
            points = new[] { new Vector2(-134, 84), new Vector2(-66, 126), new Vector2(-104, 146) },
            offer = new[] { "Tres pilares de borde se apagaron en los Picos. Sin ellos, el contenido viaja lejísimos.", "Tócalos para reactivarlos y te daré unas botas muy rápidas." },
            done = new[] { "¡La red de borde vuelve a brillar! Con estas botas llegarás a todas partes con menos latencia." },
            credits = 200, xp = 220, armor = "cloudfront", rewardText = "Botas CloudFront (+20 % de velocidad)" },
        new SideQuestDef { id = "privilege", title = "Mínimo privilegio", giver = "centinela", kind = SideKind.Quiz, amount = 5,
            description = "Supera el examen avanzado de IAM del Centinela (5 preguntas).",
            offer = new[] { "¿Crees que entiendes los permisos? Demuéstralo con mi examen avanzado." },
            done = new[] { "Impecable. Este casco solo concede lo necesario... y protege todo lo demás." },
            credits = 220, xp = 260, armor = "iam", rewardText = "Casco IAM (-12 % de daño)" },
        new SideQuestDef { id = "wellarch", title = "Arquitectura bien diseñada", giver = "well", kind = SideKind.Chests, amount = 12,
            description = "Abre 12 cofres por todo Nubaria.",
            offer = new[] { "Un buen arquitecto conoce todo el terreno. Abre doce cofres repartidos por Nubaria.", "Te daré la mejor armadura de red del reino." },
            done = new[] { "Has recorrido todo el reino. Esta Armadura VPC es tu red privada: subredes, rutas y una defensa enorme." },
            credits = 300, xp = 300, armor = "vpc", rewardText = "Armadura VPC (-25 % de daño)" },
    };

    // ------------------------------------------------------------------ Tienda de Don Billing
    public class ShopItem { public string id, name, description; public int price; }

    public static readonly ShopItem[] Shop =
    {
        new ShopItem { id = "snapshot", name = "Snapshot EBS", price = 30, description = "Restaura 60 de vida." },
        new ShopItem { id = "ammo", name = "15 Objetos S3", price = 25, description = "Munición para el Lanzador de Objetos." },
        new ShopItem { id = "capacity", name = "Capacidad reservada", price = 250, description = "+20 de capacidad máxima (permanente)." },
        new ShopItem { id = "multiaz", name = "Amuleto Multi-AZ", price = 450, description = "Te levanta una vez si caes en combate." },
        new ShopItem { id = "charge", name = "Recarga Multi-AZ", price = 120, description = "Recarga el amuleto si ya lo tienes." },
    };

    // ------------------------------------------------------------------ Diálogos de la tienda y frases sueltas
    public static readonly string[] Tips =
    {
        "Consejo: tres golpes seguidos terminan en un giro de cola con más daño.",
        "Consejo: esquivar te hace invulnerable durante un instante.",
        "Consejo: lanza dos hechizos seguidos para descubrir combinaciones. ¡El Códex guarda sus diagramas!",
        "Consejo: las torres Route 53 te permiten viajar rápido entre regiones.",
        "Consejo: los Snapshots EBS restauran tu vida. Don Billing los vende en la Villa Bucket.",
        "Consejo: los cofres guardan créditos, munición y Snapshots. ¡Explora!",
    };
}
