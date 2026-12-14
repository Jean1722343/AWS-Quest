using UnityEngine;

/// <summary>
/// Fragmentos de código de AWS coleccionables: pergaminos por el mundo y libros en las casas.
/// Cada uno enseña un uso real del servicio (CLI, Python con boto3, políticas IAM, CloudFormation...).
/// </summary>
public static class CodeScrolls
{
    public class Scroll
    {
        public string title, service, icon, language, code, explanation;
        public int diagram;   // índice en Story.ServiceDiagrams (-1: arquitectura del juego)
        public Color color;
        public Vector2 pos;   // posición en el mundo (Vector2.zero: solo en las librerías de las casas)
    }

    static readonly Color S3 = new Color(0.48f, 0.63f, 0.09f), Compute = new Color(0.93f, 0.44f, 0f), Db = new Color(0.79f, 0.15f, 0.82f);
    static readonly Color Net = new Color(0.55f, 0.31f, 1f), Sec = new Color(0.87f, 0.2f, 0.3f), Int = new Color(0.91f, 0.08f, 0.48f);

    public static readonly Scroll[] All =
    {
        new Scroll { title = "Subir un archivo a S3", service = "Amazon S3", icon = "s3", color = S3, language = "AWS CLI", diagram = 0, pos = new Vector2(8, -127),
            code = "aws s3 mb s3://villa-bucket\naws s3 cp mapa.png s3://villa-bucket/mapas/\naws s3 ls s3://villa-bucket/mapas/",
            explanation = "mb crea un bucket (su nombre es único en todo el mundo). cp sube un archivo: en S3 cada archivo es un objeto con una clave (mapas/mapa.png). ls lista los objetos." },
        new Scroll { title = "Bloquear el acceso público", service = "Amazon S3", icon = "s3", color = S3, language = "AWS CLI", diagram = 0, pos = Vector2.zero,
            code = "aws s3api put-public-access-block \\\n  --bucket villa-bucket \\\n  --public-access-block-configuration \\\n  BlockPublicAcls=true,BlockPublicPolicy=true,\\\n  IgnorePublicAcls=true,RestrictPublicBuckets=true",
            explanation = "Por defecto un bucket debe ser privado. Este juego sirve su versión web con CloudFront y un Origin Access Control: el bucket sigue cerrado al público." },
        new Scroll { title = "Mi primera función Lambda", service = "AWS Lambda", icon = "lambda", color = Compute, language = "Python", diagram = 2, pos = new Vector2(-128, 8),
            code = "def lambda_handler(event, context):\n    nombre = event.get(\"nombre\", \"Cody\")\n    return {\n        \"statusCode\": 200,\n        \"body\": f\"¡Hola, {nombre}!\"\n    }",
            explanation = "Lambda ejecuta tu función cuando llega un evento (una petición HTTP, un archivo nuevo en S3...). No administras servidores y pagas por milisegundo de ejecución." },
        new Scroll { title = "Reaccionar a un archivo nuevo", service = "AWS Lambda", icon = "lambda", color = Compute, language = "Python", diagram = 2, pos = Vector2.zero,
            code = "def lambda_handler(event, context):\n    for registro in event[\"Records\"]:\n        bucket = registro[\"s3\"][\"bucket\"][\"name\"]\n        clave = registro[\"s3\"][\"object\"][\"key\"]\n        print(f\"Nuevo objeto: s3://{bucket}/{clave}\")",
            explanation = "Con una notificación de eventos, S3 invoca la función cada vez que se sube un objeto. Es la base de la combinación «Evento S3 → Lambda»." },
        new Scroll { title = "Guardar un elemento en DynamoDB", service = "Amazon DynamoDB", icon = "dynamo", color = Db, language = "Python (boto3)", diagram = 3, pos = new Vector2(62, -8),
            code = "import boto3\ntabla = boto3.resource(\"dynamodb\").Table(\"Ranking\")\ntabla.put_item(Item={\n    \"jugador\": \"cody\",\n    \"puntos\": 5670\n})",
            explanation = "DynamoDB es una base de datos NoSQL: cada elemento se identifica por su clave de partición (aquí «jugador»). El ranking mundial de este juego usa una tabla así." },
        new Scroll { title = "Consultar por clave de partición", service = "Amazon DynamoDB", icon = "dynamo", color = Db, language = "Python (boto3)", diagram = 3, pos = Vector2.zero,
            code = "from boto3.dynamodb.conditions import Key\nres = tabla.query(\n    KeyConditionExpression=Key(\"jugador\").eq(\"cody\")\n)\nprint(res[\"Items\"])",
            explanation = "Query lee solo los elementos de una partición: rápido y barato. Un Scan recorre toda la tabla, y por eso el Leviatán de la Consulta Lenta es tan temido." },
        new Scroll { title = "Lanzar una instancia EC2", service = "Amazon EC2", icon = "ec2", color = Compute, language = "AWS CLI", diagram = 1, pos = new Vector2(-90, -61),
            code = "aws ec2 run-instances \\\n  --image-id ami-0abcdef1234567890 \\\n  --instance-type t3.micro \\\n  --key-name cody-key \\\n  --security-group-ids sg-0123456789abcdef0",
            explanation = "Una instancia es un servidor virtual. Eliges la imagen (AMI), el tipo (CPU y memoria), la llave SSH y el grupo de seguridad que actúa como firewall." },
        new Scroll { title = "Configurar el servidor al arrancar", service = "Amazon EC2", icon = "ec2", color = Compute, language = "Bash (user data)", diagram = 1, pos = Vector2.zero,
            code = "#!/bin/bash\ndnf install -y nginx\necho \"<h1>Nubaria vive</h1>\" > /usr/share/nginx/html/index.html\nsystemctl enable --now nginx",
            explanation = "El user data se ejecuta la primera vez que arranca la instancia: perfecto para instalar software automáticamente, como hace Auto Scaling con cada instancia nueva." },
        new Scroll { title = "Política de mínimo privilegio", service = "AWS IAM", icon = "iam", color = Sec, language = "JSON (política IAM)", diagram = 5, pos = new Vector2(100, 112),
            code = "{\n  \"Version\": \"2012-10-17\",\n  \"Statement\": [{\n    \"Effect\": \"Allow\",\n    \"Action\": \"s3:GetObject\",\n    \"Resource\": \"arn:aws:s3:::villa-bucket/mapas/*\"\n  }]\n}",
            explanation = "Da solo el permiso necesario (leer objetos) y solo sobre los recursos necesarios (la carpeta mapas/). Cuantos menos permisos, menos daño puede hacer una credencial filtrada." },
        new Scroll { title = "Denegar sin MFA", service = "AWS IAM", icon = "iam", color = Sec, language = "JSON (política IAM)", diagram = 5, pos = Vector2.zero,
            code = "{\n  \"Effect\": \"Deny\",\n  \"Action\": \"*\",\n  \"Resource\": \"*\",\n  \"Condition\": {\n    \"BoolIfExists\": { \"aws:MultiFactorAuthPresent\": \"false\" }\n  }\n}",
            explanation = "Una denegación explícita siempre gana a cualquier Allow. Exigir MFA protege incluso si alguien roba la contraseña: así se vence a la Sombra Raíz." },
        new Scroll { title = "Invalidar la caché de CloudFront", service = "Amazon CloudFront", icon = "cloudfront", color = Net, language = "AWS CLI", diagram = 4, pos = new Vector2(-70, 71),
            code = "aws cloudfront create-invalidation \\\n  --distribution-id E1ABCDEF2GHIJK \\\n  --paths \"/*\"",
            explanation = "CloudFront guarda copias en las ubicaciones de borde. Al publicar una versión nueva del juego se invalida la caché para que todos reciban los archivos nuevos." },
        new Scroll { title = "Distribución con CloudFormation", service = "Amazon CloudFront", icon = "cloudfront", color = Net, language = "YAML (CloudFormation)", diagram = 4, pos = Vector2.zero,
            code = "WebDistribution:\n  Type: AWS::CloudFront::Distribution\n  Properties:\n    DistributionConfig:\n      Enabled: true\n      DefaultRootObject: index.html\n      Origins:\n        - Id: s3\n          DomainName: !GetAtt WebBucket.RegionalDomainName",
            explanation = "Infraestructura como código: describes los recursos en una plantilla y CloudFormation los crea. Todo el backend de este juego se despliega así." },
        new Scroll { title = "El ranking de este juego", service = "Amazon API Gateway", icon = "api", color = Int, language = "Python (Lambda)", diagram = -1, pos = new Vector2(22, -70),
            code = "def handler(event, context):\n    if event[\"requestContext\"][\"http\"][\"method\"] == \"GET\":\n        top = tabla.query(IndexName=\"byScore\", ...)\n        return respuesta(200, top[\"Items\"])\n    return guardar_puntuacion(json.loads(event[\"body\"]))",
            explanation = "API Gateway recibe la petición HTTPS del juego y la entrega a esta Lambda, que lee o guarda la puntuación en DynamoDB. Es el código real del ranking de AWS Quest, simplificado." },
        new Scroll { title = "Mensajes en tiempo real", service = "Amazon API Gateway", icon = "api", color = Int, language = "Python (boto3)", diagram = -1, pos = Vector2.zero,
            code = "api = boto3.client(\"apigatewaymanagementapi\", endpoint_url=URL)\nfor conexion in conexiones:\n    api.post_to_connection(\n        ConnectionId=conexion[\"cid\"],\n        Data=json.dumps(mensaje)\n    )",
            explanation = "Con una API WebSocket, el servidor puede enviar mensajes a cada jugador conectado. Así ves a otros Codys moverse y bailar en tiempo real." },
    };

    public static bool Found(SaveData s, int i) { return (s.scrolls & (1 << i)) != 0; }

    public static int CountFound(SaveData s)
    {
        int n = 0;
        for (int i = 0; i < All.Length; i++) if (Found(s, i)) n++;
        return n;
    }

    /// <summary>Un fragmento que todavía no se ha encontrado y que vive en las librerías (o -1).</summary>
    public static int NextBookScroll(SaveData s, int seed)
    {
        for (int k = 0; k < All.Length; k++)
        {
            int i = (k + seed) % All.Length;
            if (All[i].pos == Vector2.zero && !Found(s, i)) return i;
        }
        return -1;
    }

    /// <summary>Resalta palabras clave para que el fragmento se lea como en un editor.</summary>
    public static string Highlight(string code)
    {
        string[] keys = { "def ", "return", "for ", "in ", "import ", "from ", "if ", "aws ", "Type:", "Properties:", "\"Effect\"", "\"Action\"", "\"Resource\"", "#!/bin/bash" };
        string t = code.Replace("<", "&lt;").Replace(">", "&gt;");
        foreach (var k in keys) t = t.Replace(k, "<color=#FF9E3D>" + k + "</color>");
        return t.Replace("&lt;", "<").Replace("&gt;", ">");
    }
}

/// <summary>Pergamino brillante con un fragmento de código de AWS.</summary>
public class ScrollPickup : Interactable
{
    public int index;
    public override string Label { get { return "Leer fragmento de código"; } }
    public override bool Available { get { return !CodeScrolls.Found(Game.I.save, index); } }
    public override void Use() { Game.I.ReadScroll(index); gameObject.SetActive(false); }

    public static ScrollPickup Create(int index)
    {
        var s = CodeScrolls.All[index];
        var go = new GameObject("Pergamino " + s.title);
        go.transform.position = World.Ground(s.pos);
        var p = go.AddComponent<ScrollPickup>();
        p.index = index;
        p.range = 3f;
        Geo.Cyl(go.transform, new Vector3(0, 0.45f, 0), new Vector3(0.9f, 0.45f, 0.9f), Mat.Toon(new Color(0.7f, 0.66f, 0.62f)));
        var holder = Geo.Pivot(go.transform, "Rollo", new Vector3(0, 1.6f, 0));
        Geo.Cyl(holder, Vector3.zero, new Vector3(0.28f, 0.45f, 0.28f), Mat.Toon(new Color(0.98f, 0.92f, 0.75f)), new Vector3(0, 0, 90));
        Geo.Cyl(holder, new Vector3(0.48f, 0, 0), new Vector3(0.12f, 0.06f, 0.12f), Mat.Toon(s.color, 0, s.color * 0.5f), new Vector3(0, 0, 90));
        Geo.Cyl(holder, new Vector3(-0.48f, 0, 0), new Vector3(0.12f, 0.06f, 0.12f), Mat.Toon(s.color, 0, s.color * 0.5f), new Vector3(0, 0, 90));
        holder.gameObject.AddComponent<Bobber>();
        holder.gameObject.AddComponent<Spinner>().speed = new Vector3(0, 50f, 0);
        VFX.Glow(go.transform, new Color(s.color.r, s.color.g, s.color.b, 0.45f), 3f, new Vector3(0, 1.6f, 0));
        if (CodeScrolls.Found(Game.I.save, index)) go.SetActive(false);
        return p;
    }
}
