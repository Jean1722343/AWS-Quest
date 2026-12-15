<p align="center">
  <img src="docs/capturas/icono.png" width="140" alt="Cody">
</p>

<h1 align="center">AWS Quest: Las Crónicas de Cody</h1>

<p align="center">
  <b>RPG de acción en mundo abierto para celular donde aprendes los servicios de AWS lanzándolos como hechizos.</b><br>
  Proyecto para el Hackathon «AWS desde Cero» de Código Facilito y AWS · Unity 6 · Web (teclado y ratón), Android y mandos de Xbox y PlayStation
</p>

<p align="center">
  <a href="https://d38ml420q761te.cloudfront.net"><b>Jugar en el navegador</b></a> ·
  <a href="https://d38ml420q761te.cloudfront.net/descargas/AwsQuest.apk"><b>Descargar APK para Android</b></a>
</p>

![Pantalla de título](docs/capturas/title.png)

## Resumen para el jurado

| Entregable | Dónde está |
|---|---|
| **Reto elegido** | **Videojuegos**: un videojuego original y jugable de principio a fin (prólogo, 20 capítulos, seis jefes, epílogo y créditos), con lógica, gráficos y mecánicas propias |
| **Demo en línea** (página web funcional, sin instalar nada) | https://d38ml420q761te.cloudfront.net · se juega con teclado y ratón; pulsa **H** para ver los controles |
| **App para Android** | https://d38ml420q761te.cloudfront.net/descargas/AwsQuest.apk |
| **Repositorio público + README** | Este repositorio: código del juego en [`AwsQuest/`](AwsQuest) y de la nube en [`backend/`](backend) |
| **Infraestructura como código** | [`backend/template.yaml`](backend/template.yaml) (AWS CloudFormation) y [`backend/deploy.py`](backend/deploy.py) |

### El problema y la solución (impacto tecnológico)

Aprender AWS desde cero es difícil porque es abstracto: decenas de servicios con nombres parecidos, documentación larga y ninguna forma de «ver» qué hace cada uno hasta que algo se rompe en producción. Quien empieza suele memorizar definiciones para un examen sin entender **cuándo** usar cada servicio ni **qué pasa** cuando se usa mal.

**AWS Quest convierte ese temario en un juego**: cada servicio es un hechizo que se lanza, cada combinación de hechizos es una arquitectura real con su diagrama, y cada jefe es un error de arquitectura que hay que vencer (datos sin ciclo de vida, una sola instancia al 100 % de CPU, un `Scan` de tabla completa, un DDoS sin CDN, el usuario raíz sin MFA y la caída total sin redundancia).

| A quién le sirve | Cómo lo usa |
|---|---|
| **Estudiantes** que preparan AWS Cloud Practitioner | Historia de 22 capítulos con lecciones animadas sobre diagramas, 48 preguntas de certificación explicadas y una Biblioteca con 22 fichas de servicios y tarjetas de repaso |
| **Bootcamps y docentes** | Cuatro salas multijugador con chat de voz por proximidad: la clase entra a la misma sala, derrota jefes en equipo y compite en el ranking mundial |
| **Empresas** (incorporación de personal técnico y no técnico) | Media hora de juego deja claros los conceptos de almacenamiento, cómputo, bases de datos, CDN, permisos y alta disponibilidad, sin abrir una cuenta de AWS ni arriesgar una factura |
| **Comunidad** | Duelos en el Coliseo, incidente global cooperativo y enemigos y jefes compartidos en tiempo real |

Lo que el jugador se lleva aprendido: para qué sirven S3, Lambda, EC2, DynamoDB, CloudFront e IAM; ocho patrones de arquitectura (web global, API sin servidores, alta disponibilidad, perímetro seguro...); fragmentos reales de AWS CLI, boto3, políticas IAM y CloudFormation; y, en el apartado «Así se hizo este juego», la arquitectura real del propio proyecto.

### Por qué es mejor que las alternativas (innovación)

| Frente a... | Ventaja técnica de AWS Quest |
|---|---|
| Cursos en vídeo y documentación | Se aprende haciendo: la pregunta de cada lección se responde tocando el propio diagrama de arquitectura, y el error se ve (un jefe) en vez de leerse |
| Juegos multijugador con servidores dedicados | **No hay ningún servidor encendido.** El tiempo real funciona con API Gateway WebSocket + Lambda + DynamoDB: cuesta prácticamente cero sin jugadores y escala solo. Los enemigos y los jefes compartidos se resuelven sin servidor de juego: un jugador los simula (el dueño) y los demás ven marionetas sincronizadas, con herencia automática si el dueño se va |
| Chats de voz con servicios aparte | La voz por proximidad viaja comprimida por el mismo WebSocket del juego y se oye en 3D: no hay otro servicio que desplegar ni mantener |
| Juegos 3D de cientos de megas | El mundo, los personajes, la interfaz, la música y los efectos se generan por código: la versión web pesa unos 45 MB comprimida y el APK 49 MB, y se sirven desde el borde con CloudFront y Brotli |
| Proyectos difíciles de reproducir | Toda la nube está en una plantilla de CloudFormation y se despliega con un comando desde AWS CloudShell; borrarla es otro comando |

Rendimiento y consumo: 10 posiciones por segundo por jugador solo cuando hay compañía (un latido cada 3 s a solas), movimiento remoto suavizado por interpolación con marcas de tiempo, lista de conexiones en caché en la Lambda para no leer DynamoDB en cada mensaje, y TTL en las conexiones para que la tabla se limpie sola.

### Servicios de AWS utilizados

Siete servicios, todos sin servidores: **Amazon S3**, **Amazon CloudFront**, **Amazon API Gateway** (HTTP y WebSocket), **AWS Lambda**, **Amazon DynamoDB**, **AWS IAM** y **AWS CloudFormation**. El diagrama, los flujos y el costo están en [Arquitectura en AWS](#arquitectura-en-aws). Además, el propio juego enseña otros 15 servicios en su Biblioteca (EBS, Route 53, VPC, WAF, Kinesis, Glacier, Bedrock, Auto Scaling, Multi-AZ...).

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
- **Lecciones animadas**: cada servicio se explica flecha a flecha sobre su diagrama y termina con una pregunta que se responde tocando el nodo correcto; un rótulo lo indica, las cajas laten y al segundo fallo aparece una pista.
- **«¿Qué hago ahora?»**: al tocar el panel de misión se abre una guía con los pasos concretos de la misión que sigues, y si pasas un rato sin acercarte al objetivo, un aviso te recuerda hacia dónde ir.
- **Aspectos de Cody**: ocho colores para elegir en Ajustes; los demás jugadores te ven con el tuyo.
- **Diálogos con retrato en vivo**: junto al texto se ve la cara de quien habla, tomada del propio personaje del mundo.
- **Biblioteca de AWS**: 22 fichas de servicios para estudiar, con tarjetas de repaso que dan experiencia y créditos, y «Así se hizo este juego», que explica la arquitectura real del proyecto.
- **Chat de voz por proximidad**: habla con los Codys que tengas cerca; al alejarte, la voz se va perdiendo. El micrófono puede ir «Seguido» (audio continuo) o «Por voz» (solo se envía cuando hablas), y sobre la cabeza de quien habla aparece un micrófono (y su nombre en pantalla).
- **Coliseo de duelos**: reta a otro jugador de tu sala y apuesta créditos; quien pierde le paga al ganador.
- **Jefes en equipo**: si alguien de tu sala pelea con un jefe, lo ves en su arena y puedes unirte, tengas el nivel que tengas y aunque ya lo hubieras derrotado. Cada refuerzo sube la dificultad (+80 % de vida y +25 % de daño), los ataques del jefe caen en el mismo sitio para todos y, al derrotarlo, quien lo empezó avanza su historia y los refuerzos cobran su recompensa.
- **Teclado y ratón**: en computadora y en la versión web cada botón muestra su tecla, el joystick táctil se oculta, el clic izquierdo ataca, el botón derecho gira la cámara y la tecla H enseña todos los controles; el entrenamiento se explica con teclas.
- **Chat rápido y señales**: seis frases que ven los jugadores de tu sala; «¡Vengan aquí!» y «¡Necesito ayuda!» marcan tu posición en su mapa.
- **Lord Downtime, un jefe final que no se queda quieto**: persigue a Cody a zancadas con pisadas que hacen temblar la cámara, lo rodea, encadena tajos de espada, embiste y cae encima de un salto aplastante.
- **Cinemática final**: la tormenta se disipa sobre el castillo, los Núcleos de Servicio se reencienden uno a uno, la disponibilidad vuelve al 99,99 %, la Villa Bucket lo celebra con fuegos artificiales y Cody regresa a la plaza del pueblo.
- **Castillo de Lord Downtime**: una fortaleza con torre del homenaje de 60 m, portón de lava, cristal de corrupción con un haz al cielo y una tormenta roja que crece al acercarse.
- **Cofres por rareza** (madera, plata y épico) que saltan para llamar la atención y se abren con una explosión de botín.
- **Barra de vida** con insignia de nivel y anillo de experiencia, marcas cada 10 %, rastro de daño y aviso de vida baja.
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
- **Partidas en el menú de inicio**: Cody te saluda y ves las cuatro partidas en línea con sus jugadores; un toque en «Unirse» y entras.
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
- **Misiones claras**: porcentaje de progreso, historia principal y secundarias separadas, y un botón «Seguir» para elegir la misión que marcan el panel, la flecha y el mapa.
- **6 misiones secundarias**, **3 mazmorras** con oleadas y guardián, **tienda** de Don Billing y **viaje rápido** con las torres Route 53.
- **Gremios** (Arquitectos de Soluciones, DevOps y Seguridad) con contratos repetibles y rangos que siguen las certificaciones de AWS: Cloud Practitioner, Associate, Professional, Specialty y Hero de la Comunidad.
- **Prueba de Certificación** con cada maestro: 48 preguntas sobre los servicios, con la explicación de cada respuesta.
- **Códex**: todos los diagramas desbloqueados, más el de la arquitectura del propio juego.
- **Minimapa** que gira con la cámara y **mapa del reino** interactivo: toca cualquier icono para ver qué es y a qué distancia está, y viaja a las torres activadas desde el propio mapa.
- **Cámara en tercera persona pulida**: choca con el terreno sin atravesarlo (se acerca al instante y se aleja despacio), encuadra a Cody y al jefe a la vez, tiene zoom con dos dedos y **se queda quieta mientras actúas**: pegar, saltar, rodar o lanzar un hechizo no la sacude, no la hace girar sola ni la sube con el salto, y un toque corto junto a un botón no cuenta como giro.
- **Tutorial guiado**: consejos que aparecen en el momento justo (primer cofre, primer combate, primer jefe, poca vida...). En el entrenamiento, el botón que toca pulsar lleva un aro y el rótulo «TOCA AQUÍ»; si un paso se resiste sale una pista y después «Saltar paso».
- **Ajustes por secciones**: aspecto, sonido y voz, cámara, gráficos y fluidez (30, 60 o máxima) y juego, cada opción con su explicación.
- **Controles táctiles, teclado y mandos de Xbox y PlayStation**.
- **Multijugador en tiempo real**: ves a otros Codys con su pañuelo de color, sus emotes y sus hazañas, con movimiento suavizado por interpolación y la misma hora del día para toda la sala.
- **Enemigos compartidos**: los jugadores de una sala ven a los mismos enemigos en el mismo sitio, con la misma vida, atacando y muriendo a la vez; se pueden derrotar entre varios y todos los que están cerca cobran la experiencia.
- **Ranking mundial** servido por AWS.
- **Estilo anime**: shaders propios de cel shading con contorno, cielo con nubes animadas, agua, niebla atmosférica y efectos de partículas.
- **Música por regiones**: cada zona del mapa (villa, bosque, lago, picos, ciudadela y fortaleza) tiene su tema, que cambia a uno de batalla cuando te atacan y a los de jefe y jefe final; con los efectos de sonido, todo sintetizado por código.

| | |
|---|---|
| ![Villa Bucket y controles](docs/capturas/village.png) | ![Cody](docs/capturas/cody.png) |
| ![Cinemática: el reino flotante](docs/capturas/cinematica.png) | ![Lord Downtime surge del abismo](docs/capturas/lord.png) |
| ![Combate con monstruos](docs/capturas/combate.png) | ![Interior de una casa](docs/capturas/interior.png) |
| ![Selección de clase con radar de estadísticas](docs/capturas/clases.png) | ![Misiones](docs/capturas/misiones.png) |
| ![Hechizos y combinaciones](docs/capturas/hechizos.png) | ![Códex de servicios](docs/capturas/codex.png) |
| ![Inventario, armaduras y armas](docs/capturas/equipo.png) | ![Mapa del reino](docs/capturas/mapa.png) |
| ![Diagrama de arquitectura](docs/capturas/diagram.png) | ![Fragmento de código](docs/capturas/codigo.png) |
| ![Taller de Arquitectura](docs/capturas/taller.png) | ![Biblioteca de AWS](docs/capturas/biblioteca.png) |
| ![Castillo de Lord Downtime](docs/capturas/castillo.png) | ![Lord Downtime persigue a Cody](docs/capturas/jefe-final.png) |
| ![Bailes y chat rápido](docs/capturas/chat.png) | ![Salas multijugador y jugadores de tu sala](docs/capturas/salas.png) |
| ![Duelo en el Coliseo con marcador y apuesta](docs/capturas/coliseo.png) | ![Coliseo: a quién retar y por cuánto](docs/capturas/coliseo-retos.png) |
| ![Cinemática final: Nubaria vuelve a estar en línea](docs/capturas/final.png) | |

## Mecánicas

| Mecánica | Cómo funciona | Qué enseña de AWS |
|---|---|---|
| **Historia y certificaciones** | 22 capítulos; cada maestro da una lección animada paso a paso sobre el diagrama, con una pregunta que se responde tocando el propio diagrama, y una Prueba de Certificación (2 de 3) | Los conceptos de S3, EC2, Lambda, DynamoDB, CloudFront e IAM |
| **Disponibilidad de Nubaria** | Sube del 12 % al 99,99 % al recuperar los cinco Núcleos de Servicio | Qué significa la disponibilidad de un sistema |
| **Hechizos** | Seis hechizos que gastan capacidad y tienen enfriamiento | Para qué sirve cada servicio |
| **Combinaciones** | Dos hechizos seguidos en menos de 3 s desatan un efecto y su diagrama | Arquitecturas reales: eventos S3 → Lambda, DynamoDB Streams, CDN, roles, Auto Scaling |
| **Combate cuerpo a cuerpo** | Golpes y patadas encadenados (G G P, P P G, G P G, P P P), patada voladora en el aire, rodar con invulnerabilidad | — |
| **Jefes** | Seis jefes que persiguen a Cody con patrones de ataque telegrafiados, dos fases de furia y refuerzos; Lord Downtime añade combo de espada y salto aplastante | Cada jefe es un error de arquitectura: datos huérfanos, CPU al 100 %, Scan completo, DDoS, usuario raíz sin MFA y caída total |
| **Armas y armaduras** | Botín con rarezas; se ven sobre Cody | Lambda, Kinesis, IAM, EC2, Auto Scaling, Glacier, Bedrock, VPC, WAF, CloudFront, Multi-AZ |
| **Taller de Arquitectura** | Cartas de servicios que se combinan en ocho arquitecturas con mejoras permanentes | Patrones: web global, API sin servidores, alta disponibilidad, perímetro seguro, observabilidad... |
| **Fragmentos de código** | Pergaminos y libros coleccionables | AWS CLI, boto3, políticas IAM y CloudFormation reales |
| **Exploración** | Mapa con niebla, torres Route 53 de viaje rápido, casas con interior, nado y buceo, día y noche | DNS como «guía» para llegar a donde quieres |
| **Multijugador** | Cuatro salas; ves a otros jugadores con su arma y su armadura, sus bailes y sus hazañas; chat rápido con señales en el mapa, lista de jugadores con «Ir con…», botín de jefe y curación compartidos; la dificultad sube con los jugadores de la sala; incidente global cooperativo. Los enemigos del mundo son compartidos: cada uno lo simula un jugador y los demás lo ven moverse, atacar y morir igual; los golpes de todos le restan vida y la recompensa es para todos los cercanos. El movimiento de los demás se dibuja con interpolación de instantáneas (cada posición lleva su marca de tiempo y se reproduce con un pequeño colchón que se adapta a la red) y la hora del día sale del reloj mundial, así que es la misma para todos | WebSockets con API Gateway, Lambda y DynamoDB |
| **Coliseo** | Al este de Villa Bucket. Dos jugadores de la misma sala acuerdan una apuesta de 25, 50 o 100 créditos; cada uno la pone al empezar y el ganador se lleva las dos. Los dos luchan con 100 puntos de vida y cada golpe quita lo mismo sea cual sea el nivel; rodar esquiva. Gana quien deja al rival sin vida o quien tenga más a los 2 minutos; salir de la arena o desconectarse es rendirse | Eventos con código sobre la misma WebSocket API, sin servidor de juego dedicado |
| **Chat de voz por proximidad** | Pulsa el micrófono y habla: los jugadores cercanos te oyen en 3D y la voz se apaga con la distancia (nítida a menos de 6 m, inaudible a partir de 45 m). En la versión web se escucha; para hablar hace falta la app de Android | Audio en tiempo real sobre la WebSocket API: 16 kHz, ley μ, trozos de 250 ms que se programan uno tras otro con un colchón de 0,3 s contra los cortes; puerta de ruido, ganancia automática y protección contra el eco |
| **Biblioteca de AWS** | 22 fichas de estudio (qué es, cuándo usarlo, claves, ejemplo, facturación y pista de examen) con repaso de verdadero o falso, y el apartado «Así se hizo este juego» con cinco diagramas | Cómputo, almacenamiento, bases de datos, redes, seguridad, integración, operación e IA |
| **Niveles de amenaza** | Normal, Incidente y Caos: enemigos más fuertes a cambio de más botín | — |
| **Voces** | Todos los diálogos tienen voz y Cody dice una frase en cada baile: 136 clips con 18 voces distintas | — |

## Controles

| Acción | Celular | Mando Xbox / PlayStation | Teclado y ratón |
|---|---|---|---|
| Moverse | Joystick izquierdo | Stick izquierdo | WASD o flechas |
| Cámara | Arrastrar en la mitad derecha; pellizcar con dos dedos para acercar o alejar | Stick derecho | Clic derecho + ratón; rueda para el zoom |
| Saltar (en el agua: bucear / subir) | Flecha blanca | A / ✕ | Espacio |
| Correr | Rayo amarillo (gasta capacidad) | Mantener B / ○ | Shift |
| Atacar (combo) | Atacar (espada) | X / □ | J o clic izquierdo |
| Patada (en el aire: patada voladora) | Patada (bota) | Y / △ (si no hay nada con qué interactuar) | F |
| Rodar | Rodar | B / ○ | K o C |
| Definitiva | Estrella morada | Pulsar un stick | R |
| Disparar Objetos S3 | S3 | Cruceta derecha | L |
| Interactuar y pasar diálogos | Botón naranja contextual; tocar el diálogo | Y / △ | E (diálogos: también Espacio o Enter) |
| Hechizos λ, EC2, DDB, CF, IAM | Botones de colores | RB, RT, LB, LT y cruceta arriba (R1, R2, L1, L2 en PlayStation) | 1 a 5 |
| Curarse (Snapshot EBS) | EBS | Cruceta abajo | Q |
| Emotes y chat rápido | Emotes | Cruceta izquierda, Select | T |
| Micrófono | Micrófono | — | V |
| Mapa · Equipo | Menú | Menú | M · I |
| Menú y cerrar ventanas | Menú | Start / Options | Tab o Esc |
| Ver todos los controles | Ajustes > Teclado y ratón | — | H o F1 |

Al usar un mando, los controles táctiles se ocultan y los menús se navegan con la cruceta. Con teclado y ratón, cada botón de la pantalla muestra su tecla y también se puede pulsar con el ratón.

## Arquitectura en AWS

El juego usa siete servicios de AWS, todos sin servidores y definidos en una sola plantilla de CloudFormation ([`backend/template.yaml`](backend/template.yaml)), en la región `us-east-1`.

```mermaid
flowchart LR
    subgraph Jugador
        J[Celular Android<br/>o navegador]
    end
    subgraph AWS["AWS Cloud · us-east-1"]
        subgraph Entrega["Entrega del juego"]
            CF[Amazon CloudFront<br/>HTTPS · HTTP/3 · Brotli]
            S3[(Amazon S3<br/>bucket privado:<br/>juego web y APK)]
        end
        subgraph Ranking["Ranking mundial"]
            HTTP[API Gateway<br/>HTTP API]
            LR[AWS Lambda<br/>leaderboard.py]
            DR[(DynamoDB<br/>puntuaciones + GSI byScore)]
        end
        subgraph Multi["Multijugador en tiempo real"]
            WS[API Gateway<br/>WebSocket API]
            LM[AWS Lambda<br/>multiplayer.py]
            DC[(DynamoDB<br/>conexiones, salas y<br/>contador global · TTL)]
        end
        IAM[AWS IAM<br/>roles de mínimo privilegio]
        CFN[AWS CloudFormation<br/>pila aws-quest]
    end
    J -- "1. descarga el juego (HTTPS)" --> CF
    CF -- "2. Origin Access Control" --> S3
    J -- "3. GET/POST /scores" --> HTTP
    HTTP --> LR
    LR --> DR
    J -- "4. WSS: move, join, kill, event" --> WS
    WS --> LM
    LM --> DC
    LM -- "5. postToConnection<br/>a los jugadores de la sala" --> WS
    IAM -.-> LR
    IAM -.-> LM
    CFN -.-> Entrega
    CFN -.-> Ranking
    CFN -.-> Multi
```

| Servicio | Para qué se usa en el juego |
|---|---|
| **Amazon S3** | Guarda la versión web (WebGL) y el APK en un bucket privado, cifrado y sin acceso público |
| **Amazon CloudFront** | Sirve el juego por HTTPS desde el borde con caché y compresión Brotli; accede al bucket con Origin Access Control |
| **Amazon API Gateway** | Una HTTP API para el ranking (con límite de peticiones) y una WebSocket API para el multijugador |
| **AWS Lambda** | `leaderboard.py` valida y guarda puntuaciones; `multiplayer.py` gestiona conexiones, salas, movimientos, equipo visible, eventos, chat rápido, voz por proximidad y el incidente global |
| **Amazon DynamoDB** | Tabla de puntuaciones con índice secundario global para ordenar; tabla de conexiones con TTL, sala de cada jugador y contador atómico de la misión cooperativa |
| **AWS IAM** | Cada Lambda tiene un rol que solo puede tocar su tabla y su API |
| **AWS CloudFormation** | Toda la infraestructura se crea y actualiza desde una plantilla |

Flujos principales:

1. **Jugar en la web**: el navegador pide el juego a CloudFront, que lo toma del bucket S3 y lo guarda en caché.
2. **Ranking**: al avanzar, el juego envía `POST /scores`; la Lambda solo guarda la puntuación si mejora la anterior. `GET /scores` devuelve los diez mejores usando el índice `byScore`.
3. **Multijugador por salas**: al conectarse, el jugador entra en una de cuatro salas (`join`). Cada movimiento (`move`) lleva la marca de tiempo del remitente (`ts`) y se reenvía solo a los jugadores de su sala; la Lambda guarda un segundo la lista de conexiones para no leer DynamoDB en cada mensaje. Cuando alguien entra o sale, la sala recibe `roomcount` y el juego ajusta la dificultad (+35 % por jugador extra). Los enemigos compartidos viajan como eventos (`event`) de hasta 400 caracteres: el jugador que simula un enemigo envía su posición, vida y estado (5 veces por segundo en combate, 1 si solo pasea) y los demás le devuelven el daño que le hacen. No hay servidor de juego: si dos jugadores simulan el mismo enemigo manda el de rango más bajo (un número al azar por partida), y si el dueño se aleja, pausa o se desconecta, lo hereda quien siga cerca.
4. **Incidente global**: cada enemigo derrotado suma uno a un contador atómico de DynamoDB (`ADD kills :one`); al llegar a 150 todos los conectados reciben `worldwin`.

### Costo de mantenerlo

No hay servidores encendidos: todo es bajo demanda y solo se paga cuando alguien juega. Estimación con los precios públicos de AWS en us-east-1:

| Concepto | Costo aproximado |
| --- | --- |
| Juego publicado sin jugadores (S3) | menos de 0,01 USD al mes |
| Visitas a la web y descargas del APK (CloudFront) | sin costo hasta unas 20 000 al mes; después, unos 0,004 USD por visita |
| Jugar a solas (un latido cada 3 s) | prácticamente 0 |
| Sala con 4 jugadores en movimiento (API Gateway WebSocket + Lambda) | entre 0,25 y 0,50 USD por hora |
| Ranking (HTTP API + Lambda + DynamoDB) | céntimos al mes |

El multijugador es lo único que escala con el uso: API Gateway cobra cada mensaje y cada posición se reenvía a toda la sala. Por eso el juego envía como mucho 10 posiciones por segundo cuando hay compañía y solo un latido cada 3 segundos cuando no hay nadie más, la voz solo se transmite si hay alguien al alcance y el estado de los enemigos solo se envía cuando hay otro jugador a menos de 80 m de ellos.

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
│   ├── Net/Duel.cs          Duelos del Coliseo entre jugadores, con apuesta de créditos
│   ├── Net/EnemySync.cs     Enemigos compartidos entre los jugadores de una sala
│   ├── Net/BossSync.cs      Jefes en equipo: el dueño simula al jefe y los refuerzos lo ven y lo golpean
│   ├── Net/VoiceChat.cs     Chat de voz por proximidad (captura, filtrado y compresión)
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

- **Partida completa automatizada** en Unity: recorre los 21 capítulos (incluidos los 7 pasos del entrenamiento), derrota a los 6 jefes, completa las 6 misiones secundarias, una mazmorra y un contrato de gremio, y prueba la tienda, las combinaciones, el Taller de Arquitectura, entrar y salir de las casas, el Amuleto Multi-AZ, la caída y reaparición de Cody y el guardado y el calamar que solo se derrota buceando (54 comprobaciones). Las salas del multijugador tienen su propia prueba local y una prueba real contra AWS con dos clientes WebSocket.
- **Capturas automáticas** de título, pueblo, combate, jefe, lago, montañas, emotes, menús, diagramas, examen y gremio.
- **Enemigos compartidos y cámara**: un jugador simulado (Node, contra el servidor real) toma el control de un enemigo, lo mueve, ataca a Cody, recibe sus golpes y lo declara muerto, mientras la prueba mide que la cámara no gira ni se desplaza al pegar y saltar.
- **Jefes en equipo**: un jugador simulado hace primero de dueño de un jefe (el juego lo ve, se une, recibe sus ataques, lo golpea y cobra al caer) y después de refuerzo del jefe del juego (sube su vida y le llega el daño).
- **Duelos**: un rival simulado acepta un reto y pierde, y después reta él con el menú del juego abierto.
- **Backend**: pruebas locales de las dos Lambdas (validación de datos, mejor puntuación, difusión y conexiones caídas), plantilla validada con `cfn-lint` y prueba real contra AWS con dos clientes WebSocket.

## Créditos

- Cody es la mascota de Código Facilito; aparece aquí como homenaje para su hackathon.
- Voces de todos los diálogos y de los bailes de Cody (136 clips, 18 voces distintas) generadas con ElevenLabs.
- Modelos 3D CC0: [Quaternius](https://quaternius.com) (Ultimate Animated Character Pack, Medieval Village Pack, Ultimate Nature Pack, Animated Monster Pack y Cute Animated Monsters) y [Kenney](https://kenney.nl) (Nature Kit, Fantasy Town Kit y Castle Kit).
- Iconos de servicios dibujados por código al estilo de los iconos de arquitectura de AWS (no son los archivos oficiales).
- Mundo, Cody, shaders (cel shading, agua, cielo, holograma y posprocesado), música y efectos de sonido creados por código para este proyecto.
