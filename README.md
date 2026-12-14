<p align="center">
  <img src="docs/capturas/icono.png" width="140" alt="Cody">
</p>

<h1 align="center">AWS Quest: Las Crónicas de Cody</h1>

<p align="center">
  <b>RPG de acción en mundo abierto para celular donde aprendes los servicios de AWS lanzándolos como hechizos.</b><br>
  Proyecto para el hackathon de Código Facilito · Unity 6 · Android, web y mandos de Xbox y PlayStation
</p>

<p align="center">
  <a href="https://d38ml420q761te.cloudfront.net"><b>Jugar en el navegador</b></a> ·
  <a href="https://d38ml420q761te.cloudfront.net/descargas/AwsQuest.apk"><b>Descargar APK para Android</b></a>
</p>

![Pantalla de título](docs/capturas/title.png)

## La historia

En el reino flotante de **Nubaria** todos los servicios de la nube vivían en armonía, hasta que **Lord Downtime, Señor de la Gran Caída**, apagó una a una sus regiones. En la Villa Bucket despierta **Cody**, un cocodrilo capaz de canalizar el poder de los servicios de AWS.

Para restaurar la nube, Cody recorre seis regiones, aprende cada servicio con sus maestros, supera sus **Pruebas de Certificación** y derrota a los jefes que ocupan cada región. Cada jefe representa un problema real de arquitectura:

| Región | Servicio | Jefe | El problema que representa |
|---|---|---|---|
| Villa Bucket | Amazon S3 | Gólem de Datos Huérfanos | Archivos que nadie borró por no tener ciclo de vida |
| Bosque de Cómputo | Lambda y EC2 | Hidra Sobrecargada | Una sola instancia, CPU al 100 % y sin Auto Scaling |
| Lago de Datos | DynamoDB | Leviatán de la Consulta Lenta | Leer la tabla entera en vez de usar claves e índices |
| Picos del Borde | CloudFront | Dragón DDoS | Un millón de peticiones por segundo sin CDN ni WAF |
| Ciudadela IAM | IAM | Sombra Raíz | El usuario raíz sin MFA y con todos los permisos |
| Fortaleza Downtime | Todos | **Lord Downtime** (3 fases) | La caída total: sin redundancia ni copias de seguridad |

La historia tiene 20 capítulos, prólogo, epílogo y voces con IA en las escenas clave.

## Características

- **Historia de origen cinemática**: el reino flotante visto desde lejos, los cinco Núcleos de Servicio, Lord Downtime surgiendo del abismo y sus generales, narrada con voz.
- **Reino flotante**: Nubaria cuelga del cielo sobre un mar de nubes, rodeada de islotes que se mecen.
- **Entrenamiento interactivo** de 7 pasos con la Maestra Ada: caminar, girar la cámara, saltar, combo, rodar, subir Objetos S3 a un bucket (PUT) y restaurar un Snapshot EBS, con el botón resaltado en pantalla.
- **Casas con interior**: entra en las casas de cada pueblo, descansa en la cama (Auto Scaling te restaura), lee la guía de arquitectura y habla con sus habitantes.
- **Aldeanos que conversan**: todos tienen diálogo; las líneas sin grabación usan una voz sintetizada propia, con un tono por personaje.
- **Taller de Arquitectura** (crafteo): 12 cartas de servicios que se combinan en 8 arquitecturas reales (sitio web global, API sin servidores, alta disponibilidad, perímetro seguro...) con mejoras permanentes y su diagrama.
- **Diagramas al estilo de AWS**: grupos AWS Cloud y Región, iconos por categoría, pasos numerados y datos animados recorriendo las flechas.
- **Carteles holográficos** con el icono de cada servicio sobre su pueblo.
- **Golpes, patadas y combos**: mezcla golpes (G) y patadas (P) para desatar Ráfaga Lambda (G G P), Uppercut de Instancia (P P G), Golpe Serverless (G P G) y Patada Auto Scaling (P P P). Salta y patea para una **patada voladora**.
- **Saltar, correr, nadar y bucear**: en el Lago de Datos Cody nada y bucea con aire limitado; en el fondo vive el **Calamar del Cold Start**, que solo puede derrotarse buceando.
- **Armaduras visibles**: casco IAM, cinturón VPC, escudo WAF, botas CloudFront, capa Auto Scaling y amuleto Multi-AZ aparecen sobre Cody.
- **Selección de clase con diagrama de habilidades**: radar de estadísticas y árbol de habilidades de cada clase.
- **Armas de AWS** con rareza (rara, épica, legendaria) y un efecto de su servicio: Espada Lambda, Lanza Kinesis, Daga de Mínimo Privilegio, Martillo de Instancia, Hacha Auto Scaling, Mandoble Glacier y Báculo Bedrock. Se ven en la mano de Cody.
- **Fragmentos de código**: 14 pergaminos y libros con código real (AWS CLI, Python con boto3, políticas IAM y CloudFormation), su explicación y el diagrama del servicio; quedan guardados en el Códex.
- **Salas multijugador**: cuatro salas; cuantos más jugadores hay en la tuya, más fuertes son los enemigos (+35 % por jugador).
- **Ciclo de día y noche** con amanecer, atardecer y luna.
- **Mapa ilustrado** con relieve, iconos de servicios, torres, jefes, mazmorras y cofres.
- **Naturaleza viva**: árboles, arbustos, rocas con musgo y césped que se mecen con el viento; montañas con crestas y nieve.
- **Mundo abierto** de 400 × 400 m: montañas nevadas, un lago con olas, bosques que se mecen con el viento, seis pueblos, cristales de datos y una fortaleza final.
- **Cody en 3D**, inspirado en la mascota de Código Facilito, con animación procedural: correr, combo de 3 golpes (zarpazo, mordisco y giro de cola), rodar con invulnerabilidad, lanzar hechizos, recibir golpes y caer.
- **6 emotes y bailes**: Hola, Sígueme, Baile del Deploy, ¡Idea! (con su foco, como en el logo), Celebrar y Floss en la nube. Los demás jugadores los ven en tiempo real.
- **Hechizos de servicios de AWS**:

  | Hechizo | Servicio | Efecto |
  |---|---|---|
  | Lanzador de Objetos | S3 | Dispara Objetos S3 (la munición del juego) |
  | Rayo Lambda | Lambda | Rayo instantáneo al enemigo más cercano |
  | Martillo de Instancia | EC2 | Una instancia gigante cae y golpea en área |
  | Tormenta de Particiones | DynamoDB | Seis particiones orbitan y golpean a su paso |
  | Salto al Borde | CloudFront | Teletransporte con daño al llegar |
  | Política de Denegación | IAM | Escudo que absorbe el daño ("Deny") |

- **Combinaciones de servicios**, cada una con su **diagrama de arquitectura**:

  | Combinación | Secuencia | Qué enseña |
  |---|---|---|
  | Evento S3 → Lambda | S3 y luego λ | Arquitecturas dirigidas por eventos |
  | DynamoDB Streams | DDB y luego λ | Procesar los cambios de una tabla |
  | Distribución global | CF y luego S3 | Sitio estático con CDN (como la web de este juego) |
  | Rol de instancia | IAM y luego EC2 | Credenciales temporales en vez de claves |
  | Auto Scaling | EC2 y luego DDB | Balanceador y escalado automático |

- **Armaduras de AWS**: Armadura VPC, Casco IAM, Escudo WAF, Botas CloudFront, Capa Auto Scaling y Amuleto Multi-AZ (te levanta si caes).
- **Cofres del tesoro** por todo el mapa con créditos AWS, munición y Snapshots EBS (curación).
- **6 misiones secundarias**, **3 mazmorras** con oleadas y guardián, **tienda** de Don Billing y **viaje rápido** con las torres Route 53.
- **Gremios** (Arquitectos de Soluciones, DevOps y Seguridad) con contratos repetibles y rangos que siguen las certificaciones de AWS: Cloud Practitioner, Associate, Professional, Specialty y Hero de la Comunidad.
- **Prueba de Certificación** con cada maestro: 48 preguntas sobre los servicios, con la explicación de cada respuesta.
- **Códex**: todos los diagramas desbloqueados, más el de la arquitectura del propio juego.
- **Minimapa** que gira con la cámara y **mapa del reino** con regiones, torres, jefes y mazmorras.
- **Tutorial guiado**: consejos que aparecen en el momento justo (primer cofre, primer combate, primer jefe, poca vida...).
- **Controles táctiles, teclado y mandos de Xbox y PlayStation**.
- **Multijugador en tiempo real**: ves a otros Codys con su pañuelo de color, sus emotes y sus hazañas.
- **Ranking mundial** servido por AWS.
- **Estilo anime**: shaders propios de cel shading con contorno, cielo con nubes animadas, agua, niebla atmosférica y efectos de partículas.
- **Música** de exploración, de pueblo, de jefe y de jefe final, y efectos de sonido; todo sintetizado por código.

| | |
|---|---|
| ![Villa Bucket](docs/capturas/village.png) | ![Lord Downtime](docs/capturas/boss.png) |
| ![Lago de Datos](docs/capturas/lake.png) | ![Emote ¡Idea!](docs/capturas/emote.png) |
| ![Diagrama de combinación](docs/capturas/diagram.png) | ![Salón de Gremios](docs/capturas/guild.png) |
| ![Taller de Arquitectura](docs/capturas/taller.png) | ![Cinemática de origen](docs/capturas/cinematica.png) |
| ![Mapa del reino](docs/capturas/mapa.png) | ![Fragmento de código](docs/capturas/codigo.png) |
| ![Inventario y armas](docs/capturas/equipo.png) | ![Lord Downtime surge del abismo](docs/capturas/lord.png) |

## Controles

| Acción | Celular | Mando Xbox / PlayStation | Teclado |
|---|---|---|---|
| Moverse | Joystick izquierdo | Stick izquierdo | WASD |
| Cámara | Arrastrar en la mitad derecha | Stick derecho | Clic derecho + ratón |
| Saltar (en el agua: bucear / subir) | Flecha blanca | A / ✕ | Espacio |
| Correr | Rayo amarillo (gasta capacidad) | Mantener B / ○ | Shift |
| Atacar (combo) | Atacar (espada) | X / □ | J o clic |
| Patada (en el aire: patada voladora) | Patada (bota) | Y / △ (si no hay nada con qué interactuar) | F |
| Rodar | Rodar | B / ○ | K |
| Disparar Objetos S3 | S3 | Cruceta derecha | L |
| Interactuar | Botón naranja contextual | Y / △ | E |
| Hechizos λ, EC2, DDB, CF, IAM | Botones de colores | RB, RT, LB, LT y cruceta arriba (R1, R2, L1, L2 en PlayStation) | 1 a 5 |
| Curarse (Snapshot EBS) | EBS | Cruceta abajo | Q |
| Emotes | Emotes | Cruceta izquierda, Select | — |
| Menú | Menú | Start / Options | Tab |

Al usar un mando, los controles táctiles se ocultan y los menús se navegan con la cruceta.

## Arquitectura en AWS

```mermaid
flowchart LR
    J[Celular / navegador] -- HTTPS --> CF[Amazon CloudFront]
    CF -- OAC --> S3[(S3: juego web y APK)]
    J -- HTTPS --> HTTP[API Gateway HTTP]
    HTTP --> LR[Lambda: ranking]
    LR --> DR[(DynamoDB: puntuaciones + GSI)]
    J -- WSS --> WS[API Gateway WebSocket]
    WS --> LM[Lambda: multijugador]
    LM --> DC[(DynamoDB: conexiones con TTL)]
    LM -- postToConnection --> WS
```

Todo se define en una sola plantilla de CloudFormation ([`backend/template.yaml`](backend/template.yaml)):

- **Web**: bucket S3 privado (cifrado y sin acceso público) servido solo por CloudFront mediante Origin Access Control, con HTTPS, HTTP/3 y compresión Brotli.
- **Ranking**: API HTTP de API Gateway con límite de peticiones, Lambda en Python y DynamoDB bajo demanda con un índice secundario global para ordenar por puntuación. Solo guarda una puntuación si mejora la anterior y valida todos los datos.
- **Multijugador**: API WebSocket de API Gateway, una Lambda que difunde posiciones, emotes y eventos, y DynamoDB con TTL para las conexiones. Las conexiones caídas se limpian solas.
- **Seguridad**: roles de IAM con mínimo privilegio (cada Lambda solo puede tocar su tabla y su API).
- **Costo**: todo es serverless y bajo demanda; con el tráfico de un hackathon cabe en la capa gratuita o cuesta céntimos.

## Despliegue

Solo hace falta una cuenta de AWS. Lo más fácil es usar **AWS CloudShell**, que ya trae Python, boto3 y credenciales.

```bash
git clone -b aws-quest https://github.com/Jean1722343/AWS-proyecto.git
cd AWS-proyecto
python3 backend/deploy.py                                            # infraestructura
python3 backend/deploy.py --web RUTA/WebGL --apk RUTA/AwsQuest.apk   # también sube el juego
python3 backend/deploy.py --delete                                   # borrarlo todo
```

El script crea la pila `aws-quest`, escribe las URLs en `AwsQuest/Assets/Resources/aws_config.json` y muestra las direcciones del juego web y del APK.

## Compilar el juego

Hecho con **Unity 6000.7.0f1** y los módulos **Android Build Support** y **WebGL Build Support**.

1. En Unity Hub, **Add > Add project from disk** y elige la carpeta `AwsQuest`.
2. Abre `Assets/Scenes/Main.unity` y pulsa **Play**.
3. Menú **AWS Quest**:
   - **2. Compilar APK para Android**: genera `AwsQuest/Builds/AwsQuest.apk` (IL2CPP, ARM64).
   - **3. Compilar versión web (WebGL)**: genera `AwsQuest/Builds/WebGL`.

El mundo, los personajes, la interfaz, la música y los efectos se generan por código, así que no hay modelos ni escenas que montar a mano.

## Estructura del proyecto

```
AwsQuest/Assets/
├── Scripts/
│   ├── Game.cs              Orquestador: historia, misiones, cofres, jefes, mazmorras, gremios y guardado
│   ├── Data/Story.cs        Historia, regiones, NPC, jefes, hechizos, combinaciones, diagramas y armaduras
│   ├── GameData.cs          Las 48 preguntas de certificación con sus explicaciones
│   ├── World/               Terreno, lago, pueblos, torres, arenas, cofres y objetos interactivos
│   ├── Actors/              Cody (modelo y animación), jugador y cámara
│   ├── Combat/              Enemigos con IA, jefes con fases, proyectiles y efectos visuales
│   ├── UI/                  Interfaz táctil, menús, diálogos, exámenes y diagramas
│   ├── Net/Net.cs           Multijugador (WebSocket nativo en celular y puente JavaScript en la web)
│   ├── LeaderboardUI.cs     Ranking mundial
│   └── AudioFx.cs           Música y efectos sintetizados, y voces
├── Resources/Shaders/       Cel shading con contorno, cielo, agua, partículas y áreas de ataque
├── Resources/Voice/         Voces de la historia generadas con IA
└── Plugins/WebGL/           Puente WebSocket para el navegador
backend/
├── template.yaml            Infraestructura completa (CloudFormation)
├── leaderboard.py           Lambda del ranking
├── multiplayer.py           Lambda del multijugador
└── deploy.py                Despliegue y subida del juego web y del APK
```

## Pruebas

- **Partida completa automatizada** en Unity: recorre los 21 capítulos (incluidos los 7 pasos del entrenamiento), derrota a los 6 jefes, completa las 6 misiones secundarias, una mazmorra y un contrato de gremio, y prueba la tienda, las combinaciones, el Taller de Arquitectura, entrar y salir de las casas, el Amuleto Multi-AZ, la caída y reaparición de Cody y el guardado y el calamar que solo se derrota buceando (54 comprobaciones). Las salas del multijugador tienen además su propia prueba local.
- **Capturas automáticas** de título, pueblo, combate, jefe, lago, montañas, emotes, menús, diagramas, examen y gremio.
- **Backend**: pruebas locales de las dos Lambdas (validación de datos, mejor puntuación, difusión y conexiones caídas), plantilla validada con `cfn-lint` y prueba real contra AWS con dos clientes WebSocket.

## Créditos

- Cody es la mascota de Código Facilito; aparece aquí como homenaje para su hackathon.
- Voces del narrador, de la Maestra Ada, de los jefes y de Lord Downtime generadas con ElevenLabs.
- Modelos 3D CC0: [Quaternius](https://quaternius.com) (Ultimate Animated Character Pack, Medieval Village Pack, Ultimate Nature Pack y Animated Monster Pack) y [Kenney](https://kenney.nl) (Nature Kit, Fantasy Town Kit y Castle Kit).
- Iconos de servicios dibujados por código al estilo de los iconos de arquitectura de AWS (no son los archivos oficiales).
- Mundo, Cody, shaders (cel shading, agua, cielo, holograma y posprocesado), música y efectos de sonido creados por código para este proyecto.
