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
  <a href="https://d38ml420q761te.cloudfront.net/descargas/AwsQuest.apk"><b>Descargar APK para Android</b></a>
</p>

![Pantalla de título](docs/capturas/title.png)

## Qué es

Aprender AWS desde cero es difícil porque es abstracto: muchos servicios, mucha documentación y nada que se pueda «ver». AWS Quest convierte ese temario en un juego.

Cody, el cocodrilo de Código Facilito, recorre el reino de Nubaria para volver a ponerlo en línea. Cada región enseña un servicio real y cada jefe es un error clásico de arquitectura:

| Región | Servicio | Jefe: el error que representa |
|---|---|---|
| Villa Bucket | Amazon S3 | Datos que nadie borró por no tener ciclo de vida |
| Bosque de Cómputo | AWS Lambda y Amazon EC2 | Una sola instancia al 100 % de CPU, sin Auto Scaling |
| Lago de Datos | Amazon DynamoDB | Leer la tabla entera en vez de usar claves e índices |
| Picos del Borde | Amazon CloudFront | Un ataque DDoS sin CDN que lo absorba |
| Ciudadela IAM | AWS IAM | El usuario raíz sin MFA y con todos los permisos |
| Fortaleza Downtime | Todos | La caída total: sin redundancia ni copias de seguridad |

## Qué tiene

- **Historia completa**: prólogo, 20 capítulos, seis jefes y final.
- **Lecciones animadas** sobre diagramas de arquitectura y 48 preguntas tipo certificación, con su explicación.
- **Hechizos y combinaciones**: lanzar dos servicios seguidos forma una arquitectura real (por ejemplo, evento de S3 → Lambda) y muestra su diagrama.
- **Código real**: 14 pergaminos con AWS CLI, boto3, políticas IAM y CloudFormation.
- **Multijugador en línea**: cuatro salas, chat de voz por proximidad, duelos, jefes en equipo y ranking mundial.
- **Se juega en todas partes**: navegador (teclado y ratón), Android (táctil) y mandos de Xbox y PlayStation.

| | |
|---|---|
| ![Villa Bucket](docs/capturas/village.png) | ![Combate](docs/capturas/combate.png) |
| ![Diagrama de arquitectura](docs/capturas/diagram.png) | ![Salas multijugador](docs/capturas/salas.png) |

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

## Créditos

- Cody es la mascota de Código Facilito; aparece aquí como homenaje para su hackathon.
- Voces de los diálogos generadas con ElevenLabs.
- Modelos 3D CC0 de [Quaternius](https://quaternius.com) y [Kenney](https://kenney.nl).
- Los iconos de servicios están dibujados por código; no son los archivos oficiales de AWS.
