# Diseño de AWS Quest: referencias y adaptación

Este documento resume qué mecánicas de dos géneros de referencia se estudiaron y cómo se adaptaron a un juego para aprender AWS. Se toman **ideas de diseño del género**; los personajes, el mundo, el arte, la historia y los nombres de AWS Quest son propios.

## 1. RPG de acción de mundo abierto (estilo Genshin Impact)

| Mecánica del género | Por qué funciona | Adaptación en AWS Quest |
|---|---|---|
| Reacciones entre elementos | Combinar habilidades es más interesante que repetir una sola | **Combinaciones de servicios**: S3 → Lambda, DynamoDB Streams, CloudFront + S3, rol de IAM para EC2, Auto Scaling. Cada una enseña una arquitectura real y muestra su diagrama |
| Habilidad definitiva que se carga peleando | Premia el combate activo | **Despliegue Multi-Región**, que se carga con golpes, hechizos y derrotas |
| Resistencia para correr y nadar | Da ritmo a la exploración | Correr gasta **capacidad**; bucear gasta **aire** |
| Puntos de teletransporte que se activan al descubrirlos | Reducen los paseos sin quitar la exploración | **Torres Route 53** (el DNS te lleva a donde quieres ir) |
| Mapa que se revela al explorar | Curiosidad constante | **Niebla de exploración** y porcentaje de mapa descubierto |
| Encargos diarios y rango de aventura | Motivos para volver | **Contratos de gremio** y rangos que siguen las certificaciones (Practitioner, Associate, Professional...) |
| Controles táctiles translúcidos y configurables | Imprescindible en móvil | Botones translúcidos que se pueden mover, escalar y cambiar de opacidad |
| Historia contada con cinemáticas y voz | Da sentido al mundo | **Cinemática de origen** narrada y diálogos con voz |
| Cocina y fabricación | Bucle de recoger y combinar | **Taller de Arquitectura**: cartas de servicios que se combinan en arquitecturas con mejoras permanentes |
| Ciclo de día y noche | El mundo se siente vivo | Sol, luna, amanecer y atardecer |

## 2. Mazmorras cooperativas con botín (estilo Minecraft Dungeons)

| Mecánica del género | Por qué funciona | Adaptación en AWS Quest |
|---|---|---|
| Botín con rarezas | Cada cofre puede ser una sorpresa | **Armas de AWS** raras, épicas y legendarias, cada una con el efecto de su servicio |
| Artefactos con enfriamiento | Decisiones tácticas simples | Los **hechizos de servicios** (cada uno con su enfriamiento y coste) |
| La dificultad sube con el número de jugadores | El cooperativo no se vuelve trivial | Enemigos y jefes escalan **+35 % por jugador en la sala** |
| Elegir dificultad a cambio de mejor botín | Rejugabilidad | **Niveles de amenaza**: Normal, Incidente y Caos (más daño y vida, más créditos y experiencia) |
| Salas con oleadas y un jefe final | Sesiones cortas, ideales para móvil | **Mazmorras** con oleadas y guardián |
| Campamento como centro con tienda | Punto de descanso entre misiones | **Villa Bucket**: tienda de Don Billing, gremio, casas con cama y librería |
| Misiones lineales con una flecha clara | Nadie se pierde | **Baliza de misión**, flecha en el borde de la pantalla y rastro de flechas en el suelo |

## 3. Lo que es propio de AWS Quest

- **Aprender es la progresión**: para avanzar hay que superar una Prueba de Certificación con cada maestro, y los jefes representan errores reales de arquitectura (datos huérfanos, CPU al 100 %, consultas con Scan, DDoS, usuario raíz sin MFA).
- **Disponibilidad de Nubaria**: la barra del reino sube del 12 % al 99,99 % conforme recuperas los Núcleos de Servicio.
- **Fragmentos de código real** (AWS CLI, boto3, políticas IAM, CloudFormation) repartidos por el mundo y por las librerías de las casas.
- **El juego explica su propia arquitectura**: su web se sirve con CloudFront y S3, y el multijugador y el ranking usan API Gateway, Lambda y DynamoDB.

## 4. Siguientes pasos sugeridos

1. Encantamientos para las armas (por ejemplo, «Multi-AZ»: segunda oportunidad; «Reserved»: menos coste de capacidad).
2. Eventos semanales compartidos entre salas, sobre el incidente global que ya existe.
3. Más regiones con servicios nuevos: SQS y SNS (mensajería), RDS (bases de datos relacionales) y Bedrock (IA generativa).
4. Planeador o montura para cruzar entre los islotes flotantes.
