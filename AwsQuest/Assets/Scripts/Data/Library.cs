using UnityEngine;

/// <summary>
/// Biblioteca de Nubaria: fichas de estudio de los servicios más importantes de AWS, con conceptos clave,
/// un ejemplo, cómo se cobra, un consejo de examen y tarjetas de repaso de verdadero o falso.
/// </summary>
public static class Library
{
    public class Card { public string text; public bool answer; public string why; public Card(string t, bool a, string w) { text = t; answer = a; why = w; } }

    public class Entry
    {
        public string name, icon, category, what, use, example, billing, exam;
        public string[] keys;
        public Card[] cards;
        public Color color;
        public int lesson = -1;   // índice de la lección animada (solo los seis servicios de la historia)
    }

    static readonly Color Compute = new Color(0.93f, 0.44f, 0f), Storage = new Color(0.48f, 0.63f, 0.09f), Database = new Color(0.79f, 0.15f, 0.82f);
    static readonly Color Network = new Color(0.55f, 0.31f, 1f), Security = new Color(0.87f, 0.2f, 0.3f), Integration = new Color(0.91f, 0.08f, 0.48f);
    static readonly Color Basics = new Color(0.14f, 0.5f, 0.75f), Ai = new Color(0.05f, 0.6f, 0.55f);

    public static readonly Entry[] All =
    {
        new Entry { name = "Fundamentos de la nube", icon = "cloud", category = "Fundamentos", color = Basics,
            what = "AWS ofrece cómputo, almacenamiento y bases de datos bajo demanda por internet: pagas por lo que usas en lugar de comprar servidores.",
            use = "Empezar rápido, escalar cuando crece la demanda y pagar menos cuando baja.",
            keys = new[] { "Una región es una zona geográfica con varias zonas de disponibilidad (AZ): centros de datos separados.", "Responsabilidad compartida: AWS protege la infraestructura de la nube; tú, lo que pones en ella (datos, permisos, configuración).", "El marco Well-Architected tiene seis pilares: excelencia operativa, seguridad, fiabilidad, eficiencia, optimización de costos y sostenibilidad.", "La capa gratuita permite practicar; conviene crear un presupuesto con alertas." },
            example = "Una tienda en línea reparte sus servidores en dos zonas de disponibilidad para seguir funcionando si una falla.",
            billing = "Pago por uso, sin contratos obligatorios. Los descuentos llegan al comprometer uso (Savings Plans, instancias reservadas).",
            exam = "Si la pregunta habla de sobrevivir a la caída de un centro de datos, la respuesta suele ser «varias zonas de disponibilidad».",
            cards = new[] { new Card("Una región de AWS contiene varias zonas de disponibilidad.", true, "Cada región tiene al menos tres zonas de disponibilidad aisladas entre sí."), new Card("En el modelo de responsabilidad compartida, AWS configura por ti los permisos de tus buckets.", false, "Los permisos y los datos son responsabilidad del cliente.") } },

        new Entry { name = "Amazon EC2", icon = "ec2", category = "Cómputo", color = Compute, lesson = 1,
            what = "Servidores virtuales, llamados instancias, que puedes encender y apagar en minutos.",
            use = "Alojar aplicaciones, servidores web o de juego, o cualquier programa que necesite un sistema operativo completo.",
            keys = new[] { "El tipo de instancia define CPU y memoria (familias t, m, c, r...).", "Una AMI es la imagen con el sistema y el software desde la que se lanza la instancia.", "El grupo de seguridad es su firewall.", "Modelos de compra: bajo demanda, Savings Plans o reservadas, y Spot (mucho más baratas, pero AWS puede interrumpirlas)." },
            example = "Un servidor web en una instancia t3.micro detrás de un balanceador.",
            billing = "Por segundo mientras la instancia está encendida, más el disco EBS.",
            exam = "Cargas tolerantes a interrupciones y baratas: Spot. Uso constante durante uno o tres años: Savings Plans o reservadas.",
            cards = new[] { new Card("AWS puede interrumpir una instancia Spot cuando necesita la capacidad.", true, "Por eso son baratas: sirven para cargas que toleran interrupciones."), new Card("Al detener una instancia se pierden los datos de su volumen EBS.", false, "El volumen EBS conserva los datos aunque la instancia se detenga.") } },

        new Entry { name = "AWS Lambda", icon = "lambda", category = "Cómputo", color = Compute, lesson = 2,
            what = "Ejecuta tu código sin administrar servidores, como respuesta a eventos.",
            use = "APIs, procesamiento de archivos, automatizaciones y tareas que se ejecutan de vez en cuando.",
            keys = new[] { "Se activa con eventos: una petición HTTP, un archivo nuevo en S3, un mensaje en una cola...", "Escala sola: cada evento puede ejecutar una copia de la función.", "Tiempo máximo de ejecución: 15 minutos.", "Las funciones no guardan estado entre ejecuciones." },
            example = "Al subir una foto a S3, una función crea su miniatura.",
            billing = "Por número de peticiones y por el tiempo de ejecución en milisegundos según la memoria asignada.",
            exam = "«Sin servidores», «basado en eventos» y «pagar solo cuando se ejecuta» apuntan a Lambda.",
            cards = new[] { new Card("Lambda cobra aunque la función no se ejecute.", false, "Solo pagas por las peticiones y el tiempo de ejecución."), new Card("Una función Lambda puede ejecutarse como máximo 15 minutos.", true, "Para trabajos más largos se usan contenedores o AWS Batch.") } },

        new Entry { name = "Amazon ECS y Fargate", icon = "ec2", category = "Cómputo", color = Compute,
            what = "ECS ejecuta contenedores Docker; con Fargate no administras los servidores donde corren.",
            use = "Aplicaciones empaquetadas en contenedores y microservicios.",
            keys = new[] { "Una definición de tarea describe el contenedor: imagen, CPU, memoria y puertos.", "Un servicio mantiene el número deseado de tareas en marcha.", "Fargate es el modo sin servidores; con EC2 administras tú las instancias del clúster.", "Las imágenes se guardan en Amazon ECR." },
            example = "Una API en contenedores que escala de 2 a 20 tareas según el tráfico.",
            billing = "Con Fargate, por la CPU y la memoria de cada tarea mientras se ejecuta.",
            exam = "Contenedores sin administrar servidores: Fargate.",
            cards = new[] { new Card("Con Fargate tienes que administrar las instancias EC2 del clúster.", false, "Fargate ejecuta los contenedores sin que administres servidores."), new Card("Amazon ECR es un registro para guardar imágenes de contenedores.", true, "ECS y Fargate descargan las imágenes desde ECR.") } },

        new Entry { name = "EC2 Auto Scaling", icon = "ec2", category = "Cómputo", color = Compute,
            what = "Añade o quita instancias automáticamente según la demanda.",
            use = "Mantener el rendimiento en las horas punta sin pagar de más el resto del día.",
            keys = new[] { "Un grupo define el mínimo, el máximo y la capacidad deseada.", "Las políticas escalan según métricas como el uso de CPU.", "Sustituye las instancias que fallan las comprobaciones de estado.", "Suele combinarse con un balanceador de carga." },
            example = "Una web pasa de 2 a 10 instancias durante una oferta y vuelve a 2 por la noche.",
            billing = "El servicio no tiene costo: pagas las instancias que lanza.",
            exam = "«Elasticidad» y «ajustar la capacidad a la demanda» apuntan a Auto Scaling.",
            cards = new[] { new Card("Auto Scaling puede reducir el número de instancias cuando baja la demanda.", true, "Así evitas pagar por capacidad que no usas."), new Card("Auto Scaling tiene un costo fijo mensual por grupo.", false, "No tiene costo propio; pagas solo los recursos que crea.") } },

        new Entry { name = "Amazon S3", icon = "s3", category = "Almacenamiento", color = Storage, lesson = 0,
            what = "Almacenamiento de objetos: guardas archivos en buckets, sin límite de espacio.",
            use = "Copias de seguridad, sitios web estáticos, fotos, vídeos, registros y lagos de datos.",
            keys = new[] { "Durabilidad del 99,999999999 % (once nueves).", "Clases de almacenamiento: Standard, Standard-IA (acceso poco frecuente) y Glacier (archivo).", "El versionado conserva las versiones anteriores de cada objeto.", "Las reglas de ciclo de vida mueven o borran objetos solas.", "Por defecto todo es privado: el bloqueo de acceso público debe seguir activado." },
            example = "La versión web de este juego vive en un bucket privado servido por CloudFront.",
            billing = "Por GB almacenado, por número de peticiones y por los datos que salen a internet.",
            exam = "Datos que casi no se leen pero deben conservarse años: S3 Glacier. Recuperar un archivo borrado por error: versionado.",
            cards = new[] { new Card("El nombre de un bucket debe ser único en todo el mundo.", true, "Los nombres de bucket comparten un espacio global."), new Card("S3 es almacenamiento de bloques para los discos de las instancias.", false, "Eso es EBS; S3 es almacenamiento de objetos.") } },

        new Entry { name = "Amazon EBS", icon = "disk", category = "Almacenamiento", color = Storage,
            what = "Discos de bloque para las instancias EC2.",
            use = "El disco del sistema y de los datos de un servidor o de una base de datos.",
            keys = new[] { "Un volumen vive en una sola zona de disponibilidad.", "Los snapshots son copias de seguridad incrementales que se guardan en S3.", "Tipos: gp3 (uso general) e io2 (alto rendimiento).", "Se puede cifrar con claves de KMS." },
            example = "En el juego, un Snapshot EBS restaura la vida de Cody: es una copia de seguridad.",
            billing = "Por GB aprovisionado al mes, se use o no, y por los snapshots.",
            exam = "Copia de seguridad de un disco: snapshot de EBS.",
            cards = new[] { new Card("Un volumen EBS vive en una sola zona de disponibilidad.", true, "Para usarlo en otra zona se crea un volumen nuevo desde un snapshot."), new Card("Los snapshots de EBS copian siempre el disco completo.", false, "Son incrementales: solo guardan los bloques que cambiaron.") } },

        new Entry { name = "Amazon DynamoDB", icon = "dynamo", category = "Bases de datos", color = Database, lesson = 3,
            what = "Base de datos NoSQL administrada, con respuesta en milisegundos a cualquier escala.",
            use = "Perfiles de usuario, carritos de compra, rankings, sesiones y datos de juegos.",
            keys = new[] { "Cada elemento se identifica por su clave de partición (y, opcionalmente, una clave de ordenación).", "Query lee una partición; Scan recorre toda la tabla.", "Los índices secundarios globales permiten consultar por otros atributos.", "Modo bajo demanda o capacidad aprovisionada.", "Streams y TTL: reaccionar a los cambios y caducar elementos." },
            example = "El ranking mundial y las salas multijugador de este juego usan tablas de DynamoDB.",
            billing = "Por lecturas y escrituras (o por capacidad aprovisionada) y por GB almacenado.",
            exam = "Clave-valor, milisegundos y escala enorme sin administrar servidores: DynamoDB.",
            cards = new[] { new Card("Un Scan lee toda la tabla y suele costar más que un Query.", true, "Por eso conviene diseñar las claves y los índices para usar Query."), new Card("DynamoDB es una base de datos relacional con tablas unidas por JOIN.", false, "Es NoSQL; para SQL relacional se usa RDS o Aurora.") } },

        new Entry { name = "Amazon RDS", icon = "dynamo", category = "Bases de datos", color = Database,
            what = "Bases de datos relacionales administradas: MySQL, PostgreSQL, MariaDB, Oracle, SQL Server y Aurora.",
            use = "Aplicaciones que necesitan SQL, transacciones y relaciones entre tablas.",
            keys = new[] { "AWS se ocupa de parches, copias de seguridad y recuperación.", "Multi-AZ mantiene una copia en otra zona para alta disponibilidad.", "Las réplicas de lectura reparten las consultas.", "Aurora es el motor propio de AWS, compatible con MySQL y PostgreSQL." },
            example = "La base de datos de pedidos de una tienda, con Multi-AZ activado.",
            billing = "Por hora de instancia, por almacenamiento y por copias de seguridad adicionales.",
            exam = "Alta disponibilidad: Multi-AZ. Escalar lecturas: réplicas de lectura.",
            cards = new[] { new Card("Multi-AZ sirve sobre todo para alta disponibilidad, no para repartir lecturas.", true, "Para repartir lecturas se usan réplicas de lectura."), new Card("En RDS tú instalas los parches del sistema operativo.", false, "RDS es administrado: AWS aplica los parches.") } },

        new Entry { name = "Amazon VPC", icon = "cloud", category = "Redes", color = Network,
            what = "Tu red privada dentro de AWS, aislada de las demás.",
            use = "Decidir qué recursos son accesibles desde internet y cuáles quedan protegidos.",
            keys = new[] { "Las subredes públicas tienen ruta a un Internet Gateway; las privadas, no.", "Un NAT Gateway deja salir a internet a las subredes privadas, sin dejar entrar.", "Grupos de seguridad (por instancia, con estado) y ACL de red (por subred, sin estado).", "Las tablas de rutas deciden a dónde va el tráfico." },
            example = "Servidores web en subredes públicas y la base de datos en subredes privadas.",
            billing = "La VPC no cuesta; el NAT Gateway y el tráfico entre zonas, sí.",
            exam = "Una instancia privada que debe descargar actualizaciones: NAT Gateway.",
            cards = new[] { new Card("Una subred privada tiene ruta directa a un Internet Gateway.", false, "Eso la haría pública; las privadas salen por un NAT Gateway."), new Card("Los grupos de seguridad guardan estado: si permites la entrada, la respuesta sale sola.", true, "Las ACL de red, en cambio, no guardan estado.") } },

        new Entry { name = "Amazon CloudFront", icon = "cloudfront", category = "Redes", color = Network, lesson = 4,
            what = "Red de entrega de contenido: copia tu sitio en ubicaciones de borde de todo el mundo.",
            use = "Entregar webs, vídeos y descargas con poca latencia y por HTTPS.",
            keys = new[] { "Responde desde la ubicación de borde más cercana al usuario.", "El origen puede ser un bucket S3, un balanceador o cualquier servidor.", "Origin Access Control mantiene privado el bucket.", "Una invalidación obliga a refrescar la caché.", "Se integra con AWS WAF y AWS Shield." },
            example = "Este juego se descarga desde CloudFront; por eso carga rápido en cualquier país.",
            billing = "Por los datos entregados y por el número de peticiones.",
            exam = "Reducir la latencia para usuarios de todo el mundo: CloudFront.",
            cards = new[] { new Card("CloudFront guarda copias en caché cerca de los usuarios.", true, "Así evita ir al origen en cada petición."), new Card("Para usar CloudFront con S3 el bucket tiene que ser público.", false, "Con Origin Access Control el bucket sigue siendo privado.") } },

        new Entry { name = "Amazon Route 53", icon = "map", category = "Redes", color = Network,
            what = "Servicio de DNS: traduce nombres de dominio en direcciones y dirige el tráfico.",
            use = "Registrar dominios y enviar a los usuarios al servidor o a la región adecuados.",
            keys = new[] { "Registros A, AAAA, CNAME y alias hacia recursos de AWS.", "Políticas de enrutamiento: simple, ponderada, por latencia, geolocalización y conmutación por error.", "Las comprobaciones de estado detectan si un destino ha caído." },
            example = "En el juego, las torres Route 53 te llevan al instante a donde quieres ir.",
            billing = "Por zona alojada al mes y por millón de consultas.",
            exam = "Enviar el tráfico a otra región cuando la principal falla: enrutamiento de conmutación por error.",
            cards = new[] { new Card("Route 53 puede desviar el tráfico a otra región si la principal deja de responder.", true, "Con comprobaciones de estado y conmutación por error."), new Card("Route 53 es un servicio de almacenamiento de archivos.", false, "Es el servicio de DNS de AWS.") } },

        new Entry { name = "Elastic Load Balancing", icon = "lb", category = "Redes", color = Network,
            what = "Reparte el tráfico entre varios servidores.",
            use = "Que una aplicación siga respondiendo aunque un servidor falle o haya mucho tráfico.",
            keys = new[] { "Application Load Balancer: HTTP y HTTPS (capa 7), enruta por ruta o por dominio.", "Network Load Balancer: TCP y UDP (capa 4), para muchísimo tráfico.", "Solo envía tráfico a los destinos que pasan las comprobaciones de estado.", "Reparte entre varias zonas de disponibilidad." },
            example = "Un balanceador delante de cuatro instancias repartidas en dos zonas.",
            billing = "Por hora de balanceador y por la capacidad usada.",
            exam = "Enrutar por la ruta de la URL: Application Load Balancer.",
            cards = new[] { new Card("Un Application Load Balancer puede enrutar según la ruta de la URL.", true, "Trabaja en la capa 7 (HTTP)."), new Card("Un balanceador sigue enviando tráfico a una instancia que no pasa las comprobaciones de estado.", false, "Deja de enviarle tráfico hasta que se recupera.") } },

        new Entry { name = "Amazon API Gateway", icon = "api", category = "Integración", color = Integration,
            what = "Crea, publica y protege APIs REST, HTTP y WebSocket.",
            use = "La puerta de entrada de una aplicación sin servidores.",
            keys = new[] { "Se integra directamente con Lambda.", "Limita el número de peticiones por segundo.", "Admite autorización con IAM, tokens o Cognito.", "Las APIs WebSocket mantienen conexiones abiertas para tiempo real." },
            example = "El ranking de este juego usa una API HTTP y el multijugador, una API WebSocket.",
            billing = "Por millón de peticiones o de mensajes y por minutos de conexión.",
            exam = "API sin servidores: API Gateway + Lambda + DynamoDB.",
            cards = new[] { new Card("API Gateway puede mantener conexiones WebSocket.", true, "Así funciona el multijugador de este juego."), new Card("API Gateway necesita que administres servidores para recibir las peticiones.", false, "Es un servicio totalmente administrado.") } },

        new Entry { name = "AWS IAM", icon = "iam", category = "Seguridad", color = Security, lesson = 5,
            what = "Controla quién puede hacer qué en tu cuenta de AWS.",
            use = "Dar a cada persona y a cada servicio solo los permisos que necesita.",
            keys = new[] { "Usuarios, grupos y roles.", "Los permisos se escriben en políticas JSON.", "Mínimo privilegio y autenticación multifactor (MFA).", "Una denegación explícita siempre gana.", "Los roles dan credenciales temporales: nada de claves en el código." },
            example = "Las funciones Lambda de este juego usan roles que solo pueden tocar su propia tabla.",
            billing = "IAM no tiene costo.",
            exam = "Una aplicación en EC2 que necesita leer S3: un rol de IAM, nunca claves de acceso guardadas.",
            cards = new[] { new Card("Una denegación explícita gana a cualquier permiso.", true, "Es la primera regla que evalúa IAM."), new Card("IAM cobra una cuota por cada usuario creado.", false, "IAM es gratuito.") } },

        new Entry { name = "AWS WAF y AWS Shield", icon = "shield", category = "Seguridad", color = Security,
            what = "WAF filtra las peticiones web maliciosas; Shield protege contra ataques de denegación de servicio (DDoS).",
            use = "Proteger sitios y APIs expuestos a internet.",
            keys = new[] { "WAF bloquea inyección SQL, XSS y peticiones por IP o por frecuencia.", "Se coloca delante de CloudFront, de un balanceador o de API Gateway.", "Shield Standard está activo para todos, sin costo adicional.", "Shield Advanced añade protección y soporte de pago." },
            example = "El Dragón DDoS del juego se vence con ubicaciones de borde y un WAF.",
            billing = "WAF: por lista de reglas, por regla y por millón de peticiones. Shield Standard: sin costo.",
            exam = "Inyección SQL o XSS: WAF. Ataques DDoS: Shield.",
            cards = new[] { new Card("Shield Standard protege a todos los clientes sin costo adicional.", true, "Se aplica automáticamente."), new Card("AWS WAF sirve para cifrar los discos de las instancias.", false, "WAF filtra peticiones web; el cifrado de discos usa KMS.") } },

        new Entry { name = "AWS KMS", icon = "iam", category = "Seguridad", color = Security,
            what = "Crea y administra las claves con las que se cifran tus datos.",
            use = "Cifrar datos en reposo en S3, EBS, RDS, DynamoDB y otros servicios.",
            keys = new[] { "Las claves no salen de KMS sin cifrar.", "Las políticas de clave deciden quién puede usarlas.", "Rotación automática de claves.", "Cada uso queda registrado en CloudTrail." },
            example = "Un bucket con datos de clientes cifrado con una clave de KMS.",
            billing = "Por clave al mes y por número de peticiones.",
            exam = "«Cifrado en reposo» y «control de las claves» apuntan a KMS.",
            cards = new[] { new Card("KMS permite cifrar volúmenes EBS y objetos de S3.", true, "Muchos servicios se integran con KMS."), new Card("Cualquier usuario de la cuenta puede usar cualquier clave de KMS.", false, "El acceso se controla con políticas de clave y de IAM.") } },

        new Entry { name = "Amazon SQS", icon = "stream", category = "Integración", color = Integration,
            what = "Colas de mensajes para conectar partes de una aplicación sin que dependan una de otra.",
            use = "Absorber picos de trabajo y evitar que se pierdan tareas si un servicio se cae.",
            keys = new[] { "Cola estándar: capacidad casi ilimitada, entrega al menos una vez.", "Cola FIFO: respeta el orden y evita duplicados.", "Tiempo de visibilidad: mientras se procesa, el mensaje se oculta a los demás.", "Cola de mensajes fallidos para los que no se pueden procesar." },
            example = "Los pedidos entran en una cola y varios procesos los atienden a su ritmo.",
            billing = "Por millón de peticiones.",
            exam = "«Desacoplar» componentes: SQS.",
            cards = new[] { new Card("Una cola FIFO respeta el orden de los mensajes.", true, "Y además evita duplicados."), new Card("Si el consumidor se cae, los mensajes de la cola se pierden al instante.", false, "Los mensajes esperan en la cola hasta que se procesan o caducan.") } },

        new Entry { name = "Amazon SNS", icon = "stream", category = "Integración", color = Integration,
            what = "Mensajería de publicación y suscripción: un mensaje llega a muchos destinos a la vez.",
            use = "Avisos, alertas y repartir un evento entre varios sistemas.",
            keys = new[] { "Se publica en un tema y lo reciben todos sus suscriptores.", "Destinos: colas SQS, funciones Lambda, correo, SMS y HTTP.", "El patrón de abanico combina un tema SNS con varias colas SQS." },
            example = "Una alarma de CloudWatch publica en un tema que avisa al equipo por correo.",
            billing = "Por millón de publicaciones y por entrega según el destino.",
            exam = "Enviar el mismo mensaje a varios suscriptores: SNS.",
            cards = new[] { new Card("SNS entrega cada mensaje a todos los suscriptores del tema.", true, "Es el modelo de publicación y suscripción."), new Card("SNS guarda los mensajes en una cola hasta que alguien los recoge.", false, "Eso lo hace SQS; SNS los envía en el momento.") } },

        new Entry { name = "Amazon CloudWatch", icon = "logs", category = "Gestión", color = Integration,
            what = "Observa tus recursos: métricas, registros, alarmas y paneles.",
            use = "Saber qué está pasando y enterarte de los problemas antes que tus usuarios.",
            keys = new[] { "Métricas como el uso de CPU o los errores de una función.", "CloudWatch Logs guarda los registros de aplicaciones y de Lambda.", "Las alarmas disparan avisos o acciones de Auto Scaling.", "Los paneles reúnen las gráficas importantes." },
            example = "Una alarma avisa cuando la CPU supera el 80 % durante cinco minutos.",
            billing = "Por métricas personalizadas, por alarmas y por GB de registros.",
            exam = "Métricas, alarmas y registros: CloudWatch. Quién hizo qué en la cuenta: CloudTrail.",
            cards = new[] { new Card("Una alarma de CloudWatch puede disparar una acción de Auto Scaling.", true, "Es la forma habitual de escalar según la carga."), new Card("CloudWatch registra qué usuario borró un recurso.", false, "Las acciones sobre la cuenta las registra CloudTrail.") } },

        new Entry { name = "AWS CloudFormation", icon = "logs", category = "Gestión", color = Integration,
            what = "Infraestructura como código: describes tus recursos en una plantilla y AWS los crea.",
            use = "Crear entornos idénticos, repetibles y versionados.",
            keys = new[] { "Plantillas en YAML o JSON.", "Una pila es el conjunto de recursos creados desde una plantilla.", "Si algo falla al crear o actualizar, revierte los cambios.", "Los conjuntos de cambios muestran qué va a pasar antes de aplicarlo." },
            example = "Todo el backend de este juego es una sola pila llamada aws-quest.",
            billing = "Sin costo propio: pagas los recursos que crea.",
            exam = "«Infraestructura como código» y «entornos repetibles» apuntan a CloudFormation.",
            cards = new[] { new Card("Si la creación de una pila falla, CloudFormation revierte los cambios por defecto.", true, "Así no quedan recursos a medias."), new Card("CloudFormation solo se puede usar desde la consola web.", false, "También desde la CLI, los SDK y otras herramientas.") } },

        new Entry { name = "Amazon Bedrock", icon = "cloud", category = "Inteligencia artificial", color = Ai,
            what = "Acceso por API a modelos fundacionales de IA generativa, sin administrar infraestructura.",
            use = "Asistentes, resúmenes, generación de texto e imágenes y búsqueda sobre tus documentos.",
            keys = new[] { "Varios proveedores de modelos desde una misma API.", "Las bases de conocimiento conectan el modelo con tus datos (RAG).", "Las barreras de seguridad filtran contenido no deseado.", "Tus datos no se usan para entrenar los modelos base." },
            example = "Un asistente que responde preguntas sobre los manuales de una empresa.",
            billing = "Por tokens de entrada y de salida, o por capacidad reservada.",
            exam = "IA generativa administrada con modelos de varios proveedores: Bedrock.",
            cards = new[] { new Card("Con Bedrock debes entrenar tu propio modelo desde cero antes de usarlo.", false, "Usas modelos fundacionales ya entrenados por API."), new Card("Una base de conocimiento permite que el modelo responda usando tus documentos.", true, "Es la técnica de generación aumentada por recuperación (RAG).") } },
    };

    public class Topic { public string name, text; public DiagramDef diagram; }

    /// <summary>«Así se hizo este juego»: cómo está construido AWS Quest, por dentro.</summary>
    public static readonly Topic[] Making =
    {
        new Topic { name = "En AWS", diagram = Story.GameArchitecture,
            text = "Todo el backend es una sola pila de CloudFormation llamada aws-quest, en la región us-east-1. El juego web y el APK viven en un bucket S3 privado que solo CloudFront puede leer, gracias a Origin Access Control. El ranking usa una HTTP API de API Gateway, una Lambda en Python y DynamoDB; el multijugador, una WebSocket API con otra Lambda y otra tabla. No hay ningún servidor encendido: todo es bajo demanda y cabe en la capa gratuita. Un solo comando (deploy.py) crea la pila, sube el juego a S3 e invalida la caché de CloudFront." },
        new Topic { name = "Multijugador", diagram = Story.MultiplayerFlow,
            text = "Cada jugador abre una conexión WebSocket con API Gateway. Al moverte, el juego envía un mensaje «move» con tu posición, animación, arma y armadura. La Lambda consulta en DynamoDB quién está en tu sala y reenvía el mensaje con postToConnection. Las conexiones caducan solas con TTL. La dificultad sube un 35 % por cada jugador extra de la sala, y las derrotas de toda la comunidad se suman en un contador atómico (ADD) para resolver el incidente global." },
        new Topic { name = "Ranking", diagram = Story.RankingFlow,
            text = "Al avanzar, el juego envía POST /scores. La Lambda valida los datos y usa una escritura condicional: solo guarda la puntuación si es mejor que la anterior. Para leer los diez mejores no recorre la tabla con un Scan: consulta el índice secundario global byScore, que ya está ordenado por puntuación. API Gateway limita el número de peticiones por segundo." },
        new Topic { name = "El motor",
            text = "AWS Quest está hecho con Unity 6 y C#. Casi nada está colocado a mano: el terreno, las islas flotantes, los pueblos, los árboles y el césped se generan por código al empezar la partida, igual que toda la interfaz.\n\nCody está modelado con campos de distancia (SDF) que se convierten en malla, y se anima por código.\n\nLos sombreadores son propios: estilo toon con contorno, agua, cielo con día y noche, hologramas, resplandor y la transparencia de lo que tapa la cámara.\n\nLa partida se guarda en tu dispositivo. Antes de cada versión, una prueba automática juega la historia completa de principio a fin." },
        new Topic { name = "Arte y voces",
            text = "Los modelos 3D son de uso libre (CC0): casas, árboles, aldeanos y monstruos animados de Kenney y Quaternius.\n\nTodos los diálogos tienen voz: 124 clips con 18 voces distintas generados con ElevenLabs.\n\nLa música y los efectos de sonido se sintetizan por código, y los iconos de los servicios y los diagramas de arquitectura también se dibujan por código.\n\nLos nombres de los pueblos, los hechizos, las armas y los jefes salen de servicios y errores reales de AWS: cada jefe es un fallo de arquitectura que se vence con la buena práctica correspondiente." },
    };

    public static bool Studied(SaveData s, int i) { return (s.library & (1 << i)) != 0; }

    public static int CountStudied(SaveData s)
    {
        int n = 0;
        for (int i = 0; i < All.Length; i++) if (Studied(s, i)) n++;
        return n;
    }
}
