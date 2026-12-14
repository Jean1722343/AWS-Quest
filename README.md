# AWS-proyecto

Proyecto del hackathon de Código Facilito.

## AWS Quest: la aventura de Dino

RPG 3D para celular hecho en Unity. Dino, un dinosaurio aprendiz de arquitecto cloud, recorre el Reino de la Nube para aprender los servicios de AWS.

- **Seis guardianes**, uno por servicio: S3, EC2, Lambda, DynamoDB, CloudFront e IAM. Cada uno enseña su servicio en un diálogo.
- **Combates por turnos con preguntas**: acertar golpea al bug, fallar hace que el bug golpee a Dino. Dos aciertos seguidos dan golpe crítico. Hay 48 preguntas, 8 por servicio.
- **Progresión**: experiencia, niveles, vida e insignias. Con las seis insignias aparece el jefe final, La Gran Caída.
- **Ranking mundial en AWS**: al ganar un combate se suman 10 puntos por acierto, 100 por insignia (500 por el jefe) y 50 extra si no hubo fallos. Se envían a un backend con API Gateway, Lambda y DynamoDB.
- El progreso se guarda solo en el dispositivo.

El proyecto está en la carpeta `AwsQuest/`. Todo (mundo, personajes e interfaz) se genera por código, así que no hay escenas ni modelos que montar a mano.

### Cómo abrirlo

Hecho y probado con **Unity 6000.7.0f1**.

1. En Unity Hub: **Add > Add project from disk** y elige la carpeta `AwsQuest`.
2. Abre la escena `Assets/Scenes/Main.unity` y pulsa **Play**. En el editor se mueve con flechas o WASD, o arrastrando el joystick con el ratón.

Si la escena no existe, créala con el menú **AWS Quest > 1. Preparar proyecto (escena + Android)**.

### Cómo pasarlo al celular (Android)

Hace falta el módulo **Android Build Support** de Unity (con SDK, NDK y OpenJDK).

- Menú **AWS Quest > 2. Compilar APK para Android**: genera `AwsQuest/Builds/AwsQuest.apk`, que se copia al celular y se instala.
- O bien **File > Build Profiles > Android > Switch Platform > Build And Run** con el celular conectado por USB y la depuración USB activada.

### Ranking en AWS

La carpeta `backend/` contiene el ranking mundial:

| Archivo | Contenido |
|---|---|
| `template.yaml` | Plantilla de CloudFormation: tabla de DynamoDB, función Lambda y API HTTP de API Gateway. |
| `leaderboard.py` | Código de la función Lambda (`GET /scores` y `POST /scores`). |
| `deploy.py` | Despliega o elimina todo y escribe la URL del API en el proyecto de Unity. |

Para desplegarlo hacen falta credenciales de AWS válidas (`aws configure`) y `pip install boto3`:

```
python backend/deploy.py            # crea o actualiza
python backend/deploy.py --delete   # elimina todo
```

El script guarda la URL en `AwsQuest/Assets/Resources/aws_api_url.txt`. Mientras ese archivo esté vacío, el juego funciona igual y el ranking avisa de que no está configurado.

El API es público y sin autenticación (limitado a 5 peticiones por segundo): sirve para el hackathon, pero cualquiera podría enviar puntuaciones falsas.

### Dónde cambiar cosas

| Archivo (`AwsQuest/Assets/Scripts/`) | Contenido |
|---|---|
| `GameData.cs` | Servicios, diálogos y preguntas. Aquí se añaden servicios o preguntas nuevas. |
| `GameManager.cs` | Mundo, misiones, niveles y guardado. |
| `BattleUI.cs` | Combate por preguntas. |
| `DialogueUI.cs` | Caja de diálogo. |
| `WorldBuilder.cs` | Dino, guardianes, bugs, templos y árboles hechos con figuras primitivas. |
| `Actors.cs` | Joystick, movimiento de Dino, cámara y enemigos. |
| `LeaderboardUI.cs` | Pantalla del ranking y comunicación con AWS. |
| `TitleUI.cs` | Pantalla de título (jugar, nueva partida, ranking). |
| `AudioFx.cs` | Efectos de sonido sintetizados por código. |
| `UIFactory.cs` | Utilidades para crear la interfaz. |

Para empezar de cero: botón **Nueva partida** en la pantalla de título, o menú **AWS Quest > 3. Borrar progreso guardado** en el editor.
