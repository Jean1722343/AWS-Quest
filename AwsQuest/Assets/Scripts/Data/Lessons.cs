using UnityEngine;

/// <summary>
/// Lecciones interactivas: cada servicio se explica paso a paso sobre su diagrama animado
/// (un paso por flecha) y termina con una pregunta que se responde tocando el diagrama.
/// </summary>
public static class Lessons
{
    public class LessonDef
    {
        public string intro;       // visión general, antes del primer paso
        public string[] steps;     // un texto por cada flecha del diagrama del servicio, en orden
        public string question;    // se responde tocando un elemento del diagrama
        public int answer;         // índice del elemento correcto
        public string why;         // explicación de la respuesta
    }

    /// <summary>En el mismo orden que Story.ServiceDiagrams: S3, EC2, Lambda, DynamoDB, CloudFront, IAM.</summary>
    public static readonly LessonDef[] All =
    {
        new LessonDef
        {
            intro = "Amazon S3 guarda archivos como objetos dentro de buckets. No hay discos que administrar ni límite de espacio: pagas solo por lo que guardas.",
            steps = new[]
            {
                "Tu aplicación sube un archivo con una petición PUT y lo descarga con GET. Cada objeto tiene una clave única, como fotos/cody.png.",
                "Con el versionado activado, S3 conserva las versiones anteriores de cada objeto: si alguien lo borra o lo sobrescribe, puedes recuperarlo.",
                "Una regla de ciclo de vida mueve sola los objetos antiguos a S3 Glacier, un almacenamiento mucho más barato para archivar.",
            },
            question = "Toca en el diagrama: ¿dónde acaban los archivos viejos para ahorrar dinero?",
            answer = 3,
            why = "S3 Glacier es la clase de almacenamiento de archivo: muy barata, a cambio de tardar más en recuperar los datos.",
        },
        new LessonDef
        {
            intro = "Amazon EC2 te da servidores virtuales, llamados instancias, que enciendes en minutos y apagas cuando ya no los necesitas.",
            steps = new[]
            {
                "Una AMI es la imagen con el sistema operativo y el software. De una misma AMI puedes lanzar todas las instancias idénticas que quieras.",
                "El disco de la instancia es un volumen EBS. Sus datos se conservan aunque apagues la instancia, y puedes hacerle snapshots.",
                "El grupo de seguridad es el firewall de la instancia: solo deja pasar el tráfico que tú permites, por ejemplo el puerto 443 para HTTPS.",
            },
            question = "Toca en el diagrama: ¿qué protege a la instancia del tráfico no deseado?",
            answer = 3,
            why = "El grupo de seguridad filtra el tráfico de entrada y de salida de cada instancia.",
        },
        new LessonDef
        {
            intro = "AWS Lambda ejecuta tu código sin que administres servidores. Se activa con eventos y pagas solo por los milisegundos que tarda.",
            steps = new[]
            {
                "Un evento dispara la función: aquí, una petición HTTP que llega por API Gateway. También puede ser un archivo nuevo en S3 o un mensaje en una cola.",
                "La función hace su trabajo y guarda el resultado, por ejemplo en una tabla de DynamoDB. Si llegan mil peticiones a la vez, Lambda ejecuta mil copias.",
                "Todo lo que la función escribe queda en CloudWatch Logs, donde puedes revisar errores y tiempos de ejecución.",
            },
            question = "Toca en el diagrama: ¿dónde mirarías si la función falla?",
            answer = 3,
            why = "CloudWatch Logs guarda los registros de cada ejecución de la función.",
        },
        new LessonDef
        {
            intro = "Amazon DynamoDB es una base de datos NoSQL administrada: responde en milisegundos aunque la tabla tenga millones de elementos.",
            steps = new[]
            {
                "La aplicación guarda un elemento con PutItem. Cada elemento lleva una clave de partición, por ejemplo el identificador del jugador.",
                "DynamoDB aplica una función hash a la clave para decidir en qué partición guarda el elemento.",
                "Así los datos quedan repartidos entre particiones y la tabla escala sin que tú hagas nada. Una buena clave reparte bien la carga.",
                "Para consultar por otro atributo, como la puntuación, se crea un índice secundario global (GSI). Es lo que usa el ranking de este juego.",
            },
            question = "Toca en el diagrama: ¿qué usarías para buscar por un atributo que no es la clave?",
            answer = 4,
            why = "Un índice secundario global permite consultar con otra clave sin recorrer toda la tabla con un Scan.",
        },
        new LessonDef
        {
            intro = "Amazon CloudFront es una red de entrega de contenido: guarda copias de tu sitio en ubicaciones de borde repartidas por el mundo.",
            steps = new[]
            {
                "El usuario se conecta por HTTPS a la ubicación de borde más cercana, no a tu servidor: por eso la respuesta llega tan rápido.",
                "AWS WAF revisa cada petición en el borde y bloquea ataques comunes, como la inyección SQL, antes de que lleguen a tu aplicación.",
                "Si el archivo no está en la caché del borde, CloudFront lo pide al origen (aquí, un bucket S3) y guarda una copia para los siguientes usuarios.",
            },
            question = "Toca en el diagrama: ¿quién responde primero cuando un usuario abre tu sitio?",
            answer = 1,
            why = "La ubicación de borde más cercana responde desde su caché; solo consulta al origen cuando le falta el archivo.",
        },
        new LessonDef
        {
            intro = "AWS IAM controla quién puede hacer qué en tu cuenta. La regla de oro es el mínimo privilegio: dar solo los permisos necesarios.",
            steps = new[]
            {
                "A un usuario o a un rol se le adjuntan políticas. Los roles dan credenciales temporales: mejor que guardar claves en el código.",
                "Una política es un documento JSON con un efecto (Allow o Deny), acciones y recursos. En cada petición, IAM evalúa todas las políticas que aplican.",
                "Si nada lo permite, se deniega. Y una denegación explícita siempre gana a cualquier permiso. Solo entonces se accede al recurso.",
            },
            question = "Toca en el diagrama: ¿dónde se escriben los permisos?",
            answer = 1,
            why = "Los permisos se definen en políticas JSON que se adjuntan a usuarios, grupos o roles.",
        },
    };
}
