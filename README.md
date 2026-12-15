<p align="center">
  <img src="docs/capturas/icono.png" width="120" alt="Cody">
</p>

<h1 align="center">AWS Quest: Las Crónicas de Cody</h1>

<p align="center">
  <b>Un RPG de mundo abierto donde aprendes AWS jugando: cada servicio es un hechizo.</b><br>
  Hackathon «AWS desde Cero» de Código Facilito · Reto: Videojuegos
</p>

<p align="center">
  <a href="https://d38ml420q761te.cloudfront.net"><b>Jugar en el navegador</b></a> ·
  <a href="https://d38ml420q761te.cloudfront.net/descargas/AwsQuest.apk"><b>Descargar APK para Android</b></a> ·
  <a href="https://drive.google.com/file/d/1FGGLsqUYPsIqojrmLQuvEQ26hB-tEokG/view?usp=sharing"><b>Ver el vídeo de presentación (4:59)</b></a>
</p>

![Cinemática inicial: Nubaria, Lord Downtime y el despertar de Cody](docs/capturas/inicio.gif)

<sub>La cinemática que abre la primera partida.</sub>

## Qué es

Aprender AWS desde cero es difícil porque es abstracto: muchos servicios, mucha documentación y nada que se pueda «ver». AWS Quest convierte ese temario en un juego: los servicios son hechizos, las arquitecturas son combinaciones y los errores típicos de la nube son los jefes.

## La historia

En el reino flotante de **Nubaria**, cinco Núcleos de Servicio mantenían la nube en línea. Hasta que **Lord Downtime, Señor de la Gran Caída**, los apagó uno a uno y la disponibilidad del reino se desplomó al 12 %.

En la Villa Bucket despierta **Cody**, un cocodrilo capaz de canalizar el poder de los servicios de AWS. Su misión es recorrer las seis regiones, recuperar los Núcleos y devolver la disponibilidad al 99,99 %.

| | |
|---|---|
| ![Nubaria, el reino sobre las nubes](docs/capturas/cinematica.png) | ![Lord Downtime apaga los Núcleos](docs/capturas/lord.png) |

Cada región está dedicada a un servicio, y su jefe es el error que se comete al usarlo mal:

| Región | Servicio | Jefe | El error que representa |
|---|---|---|---|
| Villa Bucket | Amazon S3 | Gólem de Datos Huérfanos | Archivos que nadie borró por no tener ciclo de vida |
| Bosque de Cómputo | AWS Lambda y Amazon EC2 | Hidra Sobrecargada | Una sola instancia al 100 % de CPU, sin Auto Scaling |
| Lago de Datos | Amazon DynamoDB | Leviatán de la Consulta Lenta | Leer la tabla entera en vez de usar claves e índices |
| Picos del Borde | Amazon CloudFront | Dragón DDoS | Un millón de peticiones por segundo sin CDN |
| Ciudadela IAM | AWS IAM | Sombra Raíz | El usuario raíz sin MFA y con todos los permisos |
| Fortaleza Downtime | Todos | Lord Downtime (3 fases) | La caída total: sin redundancia ni copias de seguridad |

![El reino completo: seis regiones y la fortaleza al fondo](docs/capturas/mundo.gif)

## Qué tienes que hacer

La partida empieza con un entrenamiento de siete pasos con la Maestra Ada (moverte, girar la cámara, saltar, golpear, rodar y usar tus primeros objetos). Después, en cada región se repite el mismo ciclo:

1. **Viaja a la región** siguiendo la flecha de la misión y el mapa.
2. **Habla con su maestro**, que te da la lección del servicio.
3. **Supera la Prueba de Certificación** (hay que acertar 2 de 3 preguntas).
4. **Recibe el hechizo** de ese servicio y úsalo contra los enemigos de la zona.
5. **Derrota al jefe** de la región.
6. **Recupera el Núcleo**: la disponibilidad de Nubaria sube y se abre la región siguiente.

Con los cinco Núcleos recuperados se abre la Fortaleza Downtime y el combate final. Si te pierdes, el panel de misión tiene un botón «¿Qué hago?» con los pasos concretos.

| | |
|---|---|
| ![La Maestra Ada recibe a Cody](docs/capturas/maestra.png) | ![Misiones: historia principal y secundarias](docs/capturas/misiones.png) |
| ![Combate contra el Dragón DDoS](docs/capturas/jefe.gif) | ![Final: Nubaria vuelve a estar en línea](docs/capturas/final.png) |

## Cómo se aprende jugando

Nada se aprende leyendo un muro de texto: cada concepto aparece primero explicado, después preguntado y por último usado en combate.

| En el juego | Qué aprendes |
|---|---|
| **Lecciones animadas**: el maestro explica el servicio paso a paso sobre su diagrama, con los datos recorriendo las flechas | Cómo funciona el servicio por dentro y cómo se conecta con los demás |
| **Pruebas de Certificación**: 48 preguntas de opción múltiple, cada una con su explicación | El tipo de pregunta del examen AWS Cloud Practitioner |
| **Hechizos**: seis, uno por servicio (por ejemplo, el Rayo Lambda es instantáneo y la Política de Denegación de IAM es un escudo) | Para qué sirve cada servicio, porque el efecto del hechizo imita lo que hace |
| **Combinaciones**: dos hechizos seguidos desatan un efecto y muestran su diagrama (S3 → Lambda, DynamoDB Streams, CloudFront + S3, rol de IAM para EC2, Auto Scaling) | Arquitecturas reales y cuándo conviene cada una |
| **Jefes**: cada uno es un error de arquitectura con patrones de ataque propios | Qué pasa cuando un servicio se usa mal y cómo se evita |
| **Pergaminos de código**: 14 fragmentos coleccionables con su explicación | AWS CLI, Python con boto3, políticas IAM y CloudFormation de verdad |
| **Biblioteca y Códex**: 22 fichas de servicios con repaso de verdadero o falso, y todos los diagramas desbloqueados | Repasar a tu ritmo: qué es, cuándo usarlo, cómo se cobra y pistas de examen |
| **«Así se hizo este juego»**: la arquitectura del propio proyecto, explicada dentro del juego | Un caso real de aplicación sin servidores, de principio a fin |

| | |
|---|---|
| ![Lección animada de Amazon S3](docs/capturas/leccion.gif) | ![Prueba de Certificación](docs/capturas/examen.png) |
| ![Hechizos en combate: una combinación sube a Cody de nivel](docs/capturas/hechizos-juego.gif) | ![Pergamino con código real de Lambda](docs/capturas/codigo.png) |
| ![Biblioteca: ficha de estudio de Amazon S3](docs/capturas/biblioteca.png) | ![Diagrama de la arquitectura del propio juego](docs/capturas/diagram.png) |

## Multijugador

Hay cuatro salas en línea. En la tuya ves a los demás Codys moverse en tiempo real, con su nombre, su nivel y su aspecto, y puedes:

- **Hablar por voz** con quien tengas cerca: la voz se apaga con la distancia.
- **Pelear jefes en equipo**: si alguien de tu sala lucha contra un jefe, puedes unirte; cada refuerzo lo hace más fuerte.
- **Compartir enemigos**: todos ven a los mismos enemigos y cobran la recompensa si están cerca.
- **Retar a duelo** en el Coliseo, apostando créditos, y competir en el **ranking mundial**.

| | |
|---|---|
| ![Varios jugadores en la plaza de Villa Bucket](docs/capturas/multijugador.gif) | ![Jefe en equipo: varios jugadores contra el Dragón DDoS](docs/capturas/jefes-equipo.gif) |
| ![Combate con combos contra los enemigos de la zona](docs/capturas/combate.gif) | ![Salas multijugador](docs/capturas/salas.png) |

## Qué más tiene

- **Un RPG completo**: niveles, clases, armas y armaduras con nombre de servicio, misiones secundarias, mazmorras, tienda y viaje rápido.
- **Se juega en todas partes**: navegador (teclado y ratón), Android (táctil) y mandos de Xbox y PlayStation.

## Arquitectura en AWS

Siete servicios, sin ningún servidor encendido: si nadie juega, cuesta prácticamente cero. Todo está definido en una sola plantilla, [`backend/template.yaml`](backend/template.yaml), en `us-east-1`.

![Arquitectura de AWS Quest](docs/arquitectura/arquitectura-aws.png)

| Servicio | Para qué se usa |
|---|---|
| **Amazon S3** | Guarda el juego web y el APK en un bucket privado |
| **Amazon CloudFront** | Entrega el juego por HTTPS desde el borde, con caché y compresión |
| **Amazon API Gateway** | Una WebSocket API para el multijugador y una HTTP API para el ranking |
| **AWS Lambda** | [`multiplayer.py`](backend/multiplayer.py) reparte movimientos, chat y voz a la sala; [`leaderboard.py`](backend/leaderboard.py) guarda las puntuaciones |
| **Amazon DynamoDB** | Conexiones y salas (con TTL) y ranking (con índice por puntuación) |
| **AWS IAM** | Cada Lambda tiene un rol que solo alcanza su tabla y su API |
| **AWS CloudFormation** | Crea, actualiza y borra toda la infraestructura |

Cómo viaja un movimiento: el juego lo envía por WebSocket a API Gateway, que invoca la Lambda; esta consulta en DynamoDB quién está en la sala y lo reenvía a cada jugador. No hay servidor de juego.

## Controles (teclado y ratón)

| Acción | Tecla |
|---|---|
| Moverse · Cámara | W A S D · ratón (un clic lo captura, Esc lo suelta) |
| Golpe · Patada | Clic izquierdo · clic derecho |
| Saltar · Correr · Rodar | Espacio · Shift · C |
| Hechizos · Curarse | 1 a 5 · Q |
| Interactuar · Menú | E · Tab |
| Ver todos los controles | H |

En Android los botones están en pantalla; con mando, los menús se navegan con la cruceta.

## Desplegarlo en tu cuenta

Desde **AWS CloudShell** (ya trae Python, boto3 y credenciales):

```bash
git clone https://github.com/Jean1722343/AWS-Quest.git
cd AWS-Quest
python3 backend/deploy.py                                            # crea la infraestructura
python3 backend/deploy.py --web RUTA/WebGL --apk RUTA/AwsQuest.apk   # sube el juego
python3 backend/deploy.py --delete                                   # lo borra todo
```

## Compilar el juego

Con **Unity 6000.7.0f1** y los módulos de Android y WebGL: abre la carpeta `AwsQuest` en Unity Hub y usa el menú **AWS Quest** para compilar el APK o la versión web. El mundo, la interfaz, la música y los efectos se generan por código.

## Estructura

```
AwsQuest/    Juego en Unity (C#): Assets/Scripts con mundo, combate, interfaz y red
backend/     Nube: plantilla de CloudFormation, las dos Lambdas y el script de despliegue
docs/        Capturas y diagrama de arquitectura
```

## Equipo

AWS Quest fue creado para el Hackathon «AWS desde Cero» por:

- Jean Paul Gallegos Cruz
- Adiel Salvatierra Jiménez
- Cristian Antonio López Nolasco
- Braulio Felipe Diaz

## Créditos

- Cody es la mascota de Código Facilito; aparece aquí como homenaje para su hackathon.
- Voces de los diálogos generadas con ElevenLabs.
- Modelos 3D CC0 de [Quaternius](https://quaternius.com) y [Kenney](https://kenney.nl).
- Los iconos de servicios están dibujados por código; no son los archivos oficiales de AWS.
