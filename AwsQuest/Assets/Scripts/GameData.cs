using UnityEngine;

public class Question
{
    public string text;
    public string[] options;
    public int correct;
    public string explain;
}

public class ServiceInfo
{
    public string serviceName;
    public string npcName;
    public string enemyName;
    public Color color;
    public string[] teach;
    public string tip;
    public Question[] questions;
}

/// <summary>Contenido educativo del juego: servicios de AWS, diálogos y preguntas.</summary>
public static class GameData
{
    // La primera opción siempre es la correcta; el combate las baraja al mostrarlas.
    static Question Q(string text, string explain, string right, string wrong1, string wrong2, string wrong3)
    {
        return new Question { text = text, explain = explain, correct = 0, options = new[] { right, wrong1, wrong2, wrong3 } };
    }

    public const string BossName = "La Gran Caída";

    public static readonly string[] Intro =
    {
        "¡Bienvenido al Reino de la Nube! Soy Dino, aprendiz de arquitecto cloud.",
        "Seis guardianes protegen los servicios de AWS: S3, EC2, Lambda, DynamoDB, CloudFront e IAM.",
        "Habla con cada guardián para aprender su servicio. Después, un bug aparecerá cerca de su templo.",
        "Los combates se ganan respondiendo preguntas. ¡Usa el joystick para moverte y vamos a ello!"
    };

    public static readonly ServiceInfo[] Services =
    {
        new ServiceInfo
        {
            serviceName = "Amazon S3",
            npcName = "Guardiana del Almacén",
            enemyName = "Fuga de Datos",
            color = new Color(0.25f, 0.62f, 0.22f),
            teach = new[]
            {
                "Soy la guardiana de Amazon S3, el almacén infinito de la nube.",
                "S3 guarda objetos (archivos) dentro de contenedores llamados buckets.",
                "Está diseñado para una durabilidad de 11 nueves: 99.999999999 %.",
                "También puede alojar sitios web estáticos, ¡como un juego web!"
            },
            tip = "Recuerda: en S3 los archivos son objetos y viven en buckets.",
            questions = new[]
            {
                Q("¿Qué tipo de almacenamiento ofrece Amazon S3?",
                  "S3 es almacenamiento de objetos: cada archivo se guarda como un objeto con su clave.",
                  "Almacenamiento de objetos", "Discos de bloques", "Base de datos relacional", "Memoria caché"),
                Q("¿Cómo se llama el contenedor donde se guardan los objetos en S3?",
                  "Los objetos de S3 viven dentro de buckets, cuyo nombre es único a nivel global.",
                  "Bucket", "Instancia", "Tabla", "Clúster"),
                Q("¿Para qué durabilidad está diseñado S3 Standard?",
                  "S3 Standard está diseñado para 99.999999999 % de durabilidad (11 nueves).",
                  "99.999999999 % (11 nueves)", "90 %", "99 %", "50 %"),
                Q("¿Qué puedes alojar directamente en un bucket de S3?",
                  "S3 puede servir HTML, CSS, JS e imágenes como un sitio web estático.",
                  "Un sitio web estático", "Un servidor Windows", "Una base de datos SQL", "Una red privada"),
                Q("¿Qué clase de almacenamiento de S3 es la más barata para archivar datos durante años?",
                  "S3 Glacier Deep Archive es la clase más económica, pensada para datos que casi nunca se leen.",
                  "S3 Glacier Deep Archive", "S3 Standard", "S3 Express One Zone", "Un disco EBS"),
                Q("¿Qué función de S3 conserva las versiones anteriores de un objeto?",
                  "Con el control de versiones (versioning) puedes recuperar un objeto borrado o sobrescrito.",
                  "El control de versiones", "Auto Scaling", "Las réplicas de lectura", "El balanceador de carga"),
                Q("¿Quién puede acceder a un bucket nuevo de S3 por defecto?",
                  "Los buckets nuevos son privados y tienen activado el bloqueo de acceso público.",
                  "Solo su propietario: es privado", "Cualquiera en internet", "Todos los clientes de AWS", "Cualquier usuario de la misma región"),
                Q("¿Qué mueve objetos a clases más baratas o los borra automáticamente con el tiempo?",
                  "Las reglas de ciclo de vida (lifecycle) automatizan transiciones y expiraciones de objetos.",
                  "Las reglas de ciclo de vida", "Las políticas de IAM", "Las alarmas de CloudWatch", "Los grupos de seguridad")
            }
        },
        new ServiceInfo
        {
            serviceName = "Amazon EC2",
            npcName = "Herrero de Servidores",
            enemyName = "Servidor Caído",
            color = new Color(0.93f, 0.47f, 0.10f),
            teach = new[]
            {
                "Soy el herrero de Amazon EC2. Aquí forjamos servidores virtuales.",
                "Cada servidor virtual se llama instancia, y eliges su CPU, memoria y disco.",
                "Las instancias se lanzan a partir de una plantilla llamada AMI.",
                "Con Auto Scaling puedes agregar o quitar instancias según la demanda."
            },
            tip = "Recuerda: EC2 son servidores virtuales (instancias) que tú administras.",
            questions = new[]
            {
                Q("¿Qué es Amazon EC2?",
                  "EC2 (Elastic Compute Cloud) ofrece servidores virtuales en la nube.",
                  "Servidores virtuales en la nube", "Un servicio de correo", "Una base de datos NoSQL", "Una red de entrega de contenido"),
                Q("¿Cómo se llama un servidor virtual de EC2?",
                  "A cada servidor virtual de EC2 se le llama instancia.",
                  "Instancia", "Bucket", "Función", "Política"),
                Q("¿Qué es una AMI?",
                  "Una AMI (Amazon Machine Image) es la plantilla con el sistema operativo y software para lanzar instancias.",
                  "Una imagen o plantilla para lanzar instancias", "Un tipo de factura", "Un usuario administrador", "Un disco de respaldo físico"),
                Q("¿Qué agrega o quita instancias automáticamente según la demanda?",
                  "Auto Scaling ajusta el número de instancias para seguir la demanda.",
                  "Auto Scaling", "Amazon S3", "AWS IAM", "Amazon Route 53"),
                Q("¿Qué controla el tráfico de red que entra y sale de una instancia EC2?",
                  "Un grupo de seguridad (security group) es un firewall virtual con reglas de entrada y salida.",
                  "Un grupo de seguridad", "Un bucket de S3", "Una tabla de DynamoDB", "Una función Lambda"),
                Q("¿Qué opción de EC2 usa capacidad sobrante con grandes descuentos, pero puede interrumpirse?",
                  "Las instancias de spot cuestan mucho menos, pero AWS puede recuperarlas con un aviso de dos minutos.",
                  "Instancias de spot", "Instancias bajo demanda", "Hosts dedicados", "Instancias reservadas"),
                Q("¿Qué servicio ofrece discos de bloques para las instancias EC2?",
                  "Amazon EBS (Elastic Block Store) ofrece volúmenes de bloques que se conectan a las instancias.",
                  "Amazon EBS", "Amazon S3 Glacier", "Amazon SQS", "Amazon Route 53"),
                Q("¿Qué reparte el tráfico entrante entre varias instancias?",
                  "Elastic Load Balancing distribuye las peticiones entre instancias sanas.",
                  "Elastic Load Balancing", "AWS IAM", "Amazon EBS", "Amazon DynamoDB")
            }
        },
        new ServiceInfo
        {
            serviceName = "AWS Lambda",
            npcName = "Maga Serverless",
            enemyName = "Tiempo Agotado",
            color = new Color(0.98f, 0.62f, 0.05f),
            teach = new[]
            {
                "Soy la maga de AWS Lambda. Mi magia es serverless: ¡sin servidores que administrar!",
                "Tú escribes una función y Lambda la ejecuta cuando ocurre un evento.",
                "Pagas solo por las invocaciones y el tiempo que tu código se ejecuta.",
                "Ojo: una función Lambda puede durar como máximo 15 minutos."
            },
            tip = "Recuerda: Lambda ejecuta funciones por eventos y cobra solo por uso.",
            questions = new[]
            {
                Q("¿Qué significa que Lambda sea serverless?",
                  "Los servidores existen, pero AWS los administra por ti: tú solo subes el código.",
                  "No administras servidores", "No existe ningún servidor", "Funciona sin internet", "Solo sirve para sitios estáticos"),
                Q("¿Cómo se cobra AWS Lambda?",
                  "Lambda cobra por número de invocaciones y por la duración de la ejecución.",
                  "Por invocaciones y tiempo de ejecución", "Una cuota fija mensual por servidor", "Por gigabyte almacenado", "Por número de usuarios"),
                Q("¿Cuál es el tiempo máximo de ejecución de una función Lambda?",
                  "El límite de tiempo (timeout) de Lambda es de 15 minutos.",
                  "15 minutos", "15 segundos", "24 horas", "No tiene límite"),
                Q("¿Qué hace que una función Lambda se ejecute?",
                  "Lambda reacciona a eventos: una petición HTTP, un archivo subido a S3, un mensaje, etc.",
                  "Un evento, como subir un archivo a S3", "Encender una instancia a mano", "Reiniciar la base de datos", "Comprar un dominio"),
                Q("¿En qué lenguajes puedes escribir funciones Lambda?",
                  "Lambda admite Python, Node.js, Java, .NET, Ruby y otros mediante runtimes personalizados.",
                  "Python, Node.js, Java y otros", "Solo JavaScript", "Solo C++", "Solo SQL"),
                Q("¿Qué servicio se usa para publicar una función Lambda como API HTTP?",
                  "Amazon API Gateway recibe las peticiones HTTP y llama a la función. ¡El ranking de este juego funciona así!",
                  "Amazon API Gateway", "Amazon EBS", "Amazon S3 Glacier", "AWS Snowball"),
                Q("¿Qué es un arranque en frío (cold start) en Lambda?",
                  "Es el retraso extra cuando Lambda crea un entorno nuevo para ejecutar la función.",
                  "El retraso al crear un entorno nuevo para la función", "Un error de falta de memoria", "Apagar la cuenta de AWS", "Un tipo de base de datos"),
                Q("¿Dónde quedan los registros (logs) de una función Lambda?",
                  "Lambda envía automáticamente sus registros a Amazon CloudWatch Logs.",
                  "En Amazon CloudWatch Logs", "En S3 Glacier", "En la factura de AWS", "En AWS IAM")
            }
        },
        new ServiceInfo
        {
            serviceName = "Amazon DynamoDB",
            npcName = "Bibliotecario Veloz",
            enemyName = "Consulta Lenta",
            color = new Color(0.20f, 0.42f, 0.85f),
            teach = new[]
            {
                "Soy el bibliotecario de Amazon DynamoDB, la base de datos NoSQL de AWS.",
                "Guardo datos como elementos de clave-valor y documentos dentro de tablas.",
                "Cada elemento se identifica de forma única con su clave primaria.",
                "Es totalmente administrada y responde en milisegundos a cualquier escala."
            },
            tip = "Recuerda: DynamoDB es NoSQL, administrada y muy rápida.",
            questions = new[]
            {
                Q("¿Qué tipo de base de datos es DynamoDB?",
                  "DynamoDB es una base de datos NoSQL de clave-valor y documentos.",
                  "NoSQL de clave-valor y documentos", "Relacional con SQL", "De grafos únicamente", "Una hoja de cálculo"),
                Q("¿Qué identifica de forma única a cada elemento de una tabla?",
                  "La clave primaria (clave de partición, con o sin clave de ordenación) identifica cada elemento.",
                  "La clave primaria", "El nombre del bucket", "La dirección IP", "El tamaño del elemento"),
                Q("¿Quién administra los servidores de DynamoDB?",
                  "DynamoDB es totalmente administrada: AWS se encarga de servidores, parches y réplicas.",
                  "AWS, es totalmente administrada", "Tú, instalando parches", "Un proveedor externo", "Nadie, no usa servidores físicos"),
                Q("¿Qué rendimiento ofrece DynamoDB?",
                  "DynamoDB ofrece latencias de milisegundos de un solo dígito a cualquier escala.",
                  "Milisegundos de un solo dígito a cualquier escala", "Varios segundos por consulta", "Solo es rápida con pocos datos", "Depende de la hora del día"),
                Q("¿Qué modo de capacidad de DynamoDB cobra por cada lectura y escritura sin planificar nada?",
                  "En modo bajo demanda (on-demand) pagas por petición y la tabla escala sola.",
                  "Bajo demanda (on-demand)", "Capacidad aprovisionada", "Instancias de spot", "Hosts dedicados"),
                Q("¿Qué permite consultar una tabla por un atributo distinto de la clave primaria?",
                  "Un índice secundario global (GSI) define otra clave de consulta. El ranking de este juego usa uno.",
                  "Un índice secundario global (GSI)", "Un bucket de S3", "Un grupo de seguridad", "Una AMI"),
                Q("¿Para qué sirve el TTL (Time to Live) en DynamoDB?",
                  "El TTL borra automáticamente los elementos cuando llega su fecha de expiración.",
                  "Borrar elementos automáticamente cuando expiran", "Cifrar la tabla", "Cambiar la clave primaria", "Acelerar las escrituras"),
                Q("¿Qué función de DynamoDB replica una tabla en varias regiones?",
                  "Las tablas globales (global tables) mantienen réplicas activas en varias regiones.",
                  "Las tablas globales", "Los índices locales", "Las reglas de ciclo de vida", "Las AMI")
            }
        },
        new ServiceInfo
        {
            serviceName = "Amazon CloudFront",
            npcName = "Mensajero del Borde",
            enemyName = "Latencia",
            color = new Color(0.55f, 0.31f, 0.85f),
            teach = new[]
            {
                "Soy el mensajero de Amazon CloudFront, la red de entrega de contenido (CDN) de AWS.",
                "Guardo copias de tu contenido en ubicaciones de borde repartidas por el mundo.",
                "Así cada jugador recibe el contenido desde el punto más cercano: menos latencia.",
                "Mi origen puede ser un bucket de S3 o cualquier servidor web."
            },
            tip = "Recuerda: CloudFront es una CDN que acerca el contenido al usuario.",
            questions = new[]
            {
                Q("¿Qué es Amazon CloudFront?",
                  "CloudFront es la CDN (red de entrega de contenido) de AWS.",
                  "Una red de entrega de contenido (CDN)", "Una base de datos", "Un servicio de servidores virtuales", "Un gestor de usuarios"),
                Q("¿Dónde guarda CloudFront copias del contenido?",
                  "CloudFront almacena en caché el contenido en ubicaciones de borde (edge locations).",
                  "En ubicaciones de borde (edge locations)", "En el teléfono del usuario", "En una sola región", "En tablas de DynamoDB"),
                Q("¿Cuál es el principal beneficio de CloudFront?",
                  "Al servir desde el punto más cercano al usuario, se reduce la latencia.",
                  "Menor latencia para los usuarios", "Más espacio en disco", "Código sin errores", "Contraseñas más seguras"),
                Q("¿Cuál de estos puede ser el origen de una distribución de CloudFront?",
                  "CloudFront puede tomar el contenido de un bucket de S3 o de un servidor HTTP.",
                  "Un bucket de S3", "Una política de IAM", "Una factura de AWS", "Un usuario raíz"),
                Q("¿Qué protocolo seguro puede servir CloudFront con certificados gratuitos de ACM?",
                  "CloudFront sirve contenido por HTTPS usando certificados de AWS Certificate Manager.",
                  "HTTPS", "FTP", "Telnet", "SMTP"),
                Q("¿Cuánto tiempo guarda CloudFront un archivo en caché?",
                  "El TTL de la caché (y las cabeceras del origen) deciden cuánto dura cada copia.",
                  "El tiempo que indique el TTL de la caché", "Para siempre", "Nunca guarda copias", "Exactamente un año"),
                Q("¿Qué haces para que CloudFront deje de servir una versión vieja de un archivo?",
                  "Una invalidación elimina el archivo de la caché de las ubicaciones de borde.",
                  "Crear una invalidación", "Borrar la cuenta de AWS", "Reiniciar una instancia EC2", "Cambiar de región"),
                Q("¿Qué servicio protege a CloudFront de ataques web como la inyección SQL?",
                  "AWS WAF filtra peticiones maliciosas antes de que lleguen a tu aplicación.",
                  "AWS WAF", "Amazon SQS", "Amazon EBS", "AWS Batch")
            }
        },
        new ServiceInfo
        {
            serviceName = "AWS IAM",
            npcName = "Centinela de Accesos",
            enemyName = "Intruso sin Permisos",
            color = new Color(0.86f, 0.20f, 0.22f),
            teach = new[]
            {
                "Soy el centinela de AWS IAM. Decido quién puede hacer qué en tu cuenta.",
                "Los permisos se escriben en políticas, que son documentos JSON.",
                "Sigue el principio de mínimo privilegio: da solo los permisos necesarios.",
                "Para que un servicio como EC2 acceda a otro, usa un rol con credenciales temporales."
            },
            tip = "Recuerda: mínimo privilegio, políticas en JSON y roles para los servicios.",
            questions = new[]
            {
                Q("¿Para qué sirve AWS IAM?",
                  "IAM (Identity and Access Management) controla la identidad y el acceso a los recursos.",
                  "Para controlar quién accede a qué recursos", "Para almacenar archivos", "Para ejecutar código", "Para acelerar sitios web"),
                Q("¿Qué dice el principio de mínimo privilegio?",
                  "Cada identidad debe tener únicamente los permisos que necesita para su tarea.",
                  "Dar solo los permisos necesarios", "Dar permisos de administrador a todos", "No usar contraseñas", "Compartir el usuario raíz"),
                Q("¿En qué formato se escriben las políticas de IAM?",
                  "Las políticas de IAM son documentos JSON con acciones, recursos y efecto.",
                  "JSON", "HTML", "CSV", "Imágenes PNG"),
                Q("¿Qué usas para dar permisos temporales a una instancia EC2?",
                  "Un rol de IAM entrega credenciales temporales, sin guardar claves en el servidor.",
                  "Un rol de IAM", "Las claves del usuario raíz", "Un bucket público", "Una contraseña en el código"),
                Q("¿Qué deberías activar para proteger el usuario raíz de tu cuenta?",
                  "La autenticación multifactor (MFA) pide un segundo factor además de la contraseña.",
                  "La autenticación multifactor (MFA)", "Compartir la contraseña con el equipo", "Desactivar los registros", "Publicar sus claves de acceso"),
                Q("Si una política permite una acción y otra la deniega explícitamente, ¿qué ocurre?",
                  "En IAM, una denegación explícita siempre gana sobre cualquier permiso.",
                  "Gana la denegación explícita", "Gana el permiso", "Gana la política más nueva", "Gana la política más larga"),
                Q("¿Qué es un grupo de IAM?",
                  "Un grupo reúne usuarios para darles los mismos permisos de una sola vez.",
                  "Un conjunto de usuarios que comparten permisos", "Un grupo de servidores", "Un conjunto de buckets", "Una región de AWS"),
                Q("¿IAM es un servicio global o regional?",
                  "IAM es global: usuarios, grupos, roles y políticas valen en todas las regiones.",
                  "Global", "Regional", "Depende de la zona de disponibilidad", "Solo existe en us-east-1")
            }
        }
    };
}
