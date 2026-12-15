using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Toda la interfaz de AWS Quest, construida por código y pensada para pantallas táctiles.</summary>
public class GameUI : MonoBehaviour
{
    Game game;
    Canvas hud, overlay, dialogCanvas, modalCanvas;
    GameObject hudRoot, controls;

    // HUD
    Text padHint, hintTitle, hintText;
    Image sprintButton;
    GameObject hintPanel;
    float hintUntil;
    Text hpText, capText, creditsText, questTitle, questDesc, questDist, ammoText, potionText, dungeonText;
    RectTransform xpFill, compass;
    Image xpRing, micButton;
    Outline hpFrame;
    Joystick joystick;
    Button interactBtn;
    Text interactLabel;
    public Interactable CurrentInteract { get; private set; }
    readonly Image[] spellBg = new Image[6];
    readonly Image[] spellCd = new Image[6];
    readonly GameObject[] spellBtn = new GameObject[6];
    GameObject bossPanel;
    Text bossName;
    RectTransform bossFill;
    Image hurtVignette;
    float hurtAlpha;
    Boss trackedBoss;
    RectTransform toastStack;
    GameObject emotePanel;

    // Diálogo
    GameObject dialogRoot;
    Text dialogName, dialogText;
    Image dialogTag;
    string[] lines;
    int lineIndex;
    float typeT;
    Action dialogDone;
    string speaker, voiceKey;
    Color speakerColor;

    // Modales
    GameObject modalRoot;
    RectTransform modalPanel;
    readonly Stack<Action> modalStackDummy = new Stack<Action>();

    /// <summary>Solo para pruebas automáticas: diálogos, diagramas, confirmaciones y exámenes se resuelven al instante.</summary>
    public static bool Autopilot;

    public bool DialogueActive { get { return dialogRoot != null && dialogRoot.activeSelf; } }
    public bool ModalOpen { get { return modalRoot != null && modalRoot.activeSelf; } }
    public bool JoystickActive { get { return joystick != null && joystick.Held; } }
    public Vector2 JoystickValue { get { return JoystickActive ? joystick.Value : Vector2.zero; } }

    static readonly Color Panel = new Color(0.06f, 0.08f, 0.14f, 0.78f);
    static readonly Color PanelSolid = new Color(0.08f, 0.1f, 0.17f, 0.97f);
    static readonly Color Gold = new Color(1f, 0.78f, 0.3f);

    // ================================================================== Construcción

    public void Build(Game g)
    {
        game = g;
        UIFactory.EnsureEventSystem();
        hud = UIFactory.CreateCanvas("HUD", 0, transform);
        overlay = UIFactory.CreateCanvas("Overlay", 10, transform);
        dialogCanvas = UIFactory.CreateCanvas("Dialogue", 20, transform);
        modalCanvas = UIFactory.CreateCanvas("Modal", 30, transform);
        BuildHud();
        BuildHintPanel();
        BuildOverlay();
        BuildDialogue();
        BuildModal();
        ShowHud(false);
    }

    public void ShowHud(bool show) { hudRoot.SetActive(show); }

    Text Txt(Transform parent, string text, int size, TextAnchor a, Color c, float x0, float y0, float x1, float y1, bool bold = false)
    {
        var r = UIFactory.Rect(parent, "T");
        UIFactory.SetAnchors(r, x0, y0, x1, y1);
        var t = UIFactory.Label(r, text, size, a, c);
        if (bold) t.fontStyle = FontStyle.Bold;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = Mathf.Max(12, size / 2);
        t.resizeTextMaxSize = size;
        return t;
    }

    Image Circle(Transform parent, string name, Color c, Vector2 anchor, Vector2 pos, float size)
    {
        var img = UIFactory.Box(parent, name, c);
        img.sprite = UIFactory.Circle;
        UIFactory.Place(img.rectTransform, anchor, pos, new Vector2(size, size));
        return img;
    }

    void BuildHud()
    {
        hudRoot = UIFactory.Rect(hud.transform, "HudRoot").gameObject;
        UIFactory.Stretch((RectTransform)hudRoot.transform);

        // Zona para girar la cámara (mitad derecha), debajo de los botones
        var drag = UIFactory.Box(hudRoot.transform, "CameraDrag", new Color(0, 0, 0, 0));
        UIFactory.SetAnchors(drag.rectTransform, 0.38f, 0f, 1f, 0.82f);
        drag.gameObject.AddComponent<CameraDrag>();

        // Minimapa (arriba a la izquierda, como en los RPG de mundo abierto)
        MapUI.Mini.Build(hudRoot.transform, new Vector2(0, 1), new Vector2(30, -30), 250);

        // Misión actual bajo el minimapa
        var quest = UIFactory.Rect(hudRoot.transform, "Quest");
        UIFactory.Place(quest, new Vector2(0, 1), new Vector2(24, -312), new Vector2(560, 150));
        var qbg = UIFactory.Box(quest, "Bg", new Color(0.02f, 0.03f, 0.06f, 0.62f));
        qbg.sprite = Icons.Rounded;
        qbg.type = Image.Type.Sliced;
        UIFactory.Stretch(qbg.rectTransform);
        var gem = UIFactory.Box(quest, "Gem", Gold);
        gem.sprite = Icons.Get("diamond");
        UIFactory.Place(gem.rectTransform, new Vector2(0, 1), new Vector2(16, -16), new Vector2(30, 30));
        var guideBtn = quest.gameObject.AddComponent<Button>();
        guideBtn.transition = Selectable.Transition.None;
        guideBtn.onClick.AddListener(() => { AudioFx.Click(); ShowGuide(); });
        var ask = UIFactory.Box(quest, "Ayuda", new Color(1f, 0.75f, 0.3f, 0.95f));
        ask.sprite = UIFactory.Circle;
        ask.raycastTarget = false;
        UIFactory.Place(ask.rectTransform, new Vector2(1, 0), new Vector2(-44, 10), new Vector2(34, 34));
        var askText = UIFactory.Label(ask.transform, "?", 26, TextAnchor.MiddleCenter, new Color(0.1f, 0.08f, 0.02f));
        askText.fontStyle = FontStyle.Bold;
        askText.raycastTarget = false;
        var askHint = Txt(quest, "¿Qué hago?", 19, TextAnchor.MiddleRight, new Color(1f, 0.88f, 0.55f), 0.55f, 0.02f, 0.91f, 0.25f, true);
        askHint.raycastTarget = false;
        questTitle = Txt(quest, "", 27, TextAnchor.MiddleLeft, Gold, 0.1f, 0.72f, 0.98f, 0.97f, true);
        questDesc = Txt(quest, "", 23, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.92f), 0.1f, 0.25f, 0.98f, 0.7f);
        compass = UIFactory.Rect(quest, "Arrow");
        UIFactory.Place(compass, new Vector2(0, 0), new Vector2(30, 20), new Vector2(34, 34));
        compass.pivot = new Vector2(0.5f, 0.5f);
        var arrowImg = UIFactory.Box(compass, "Tri", Gold);
        arrowImg.sprite = Icons.Get("diamond");
        UIFactory.Stretch(arrowImg.rectTransform);
        arrowImg.rectTransform.localScale = new Vector3(0.6f, 1f, 1f);
        // Distancia a la misión: dentro del panel, junto a la brújula
        questDist = Txt(quest, "", 21, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.55f), 0.1f, 0.02f, 0.6f, 0.25f, true);

        // Propósito: disponibilidad de la nube de Nubaria
        var avail = UIFactory.Rect(hudRoot.transform, "Disponibilidad");
        UIFactory.Place(avail, new Vector2(0, 1), new Vector2(24, -470), new Vector2(560, 54));
        var abg = UIFactory.Box(avail, "Fondo", new Color(0.02f, 0.03f, 0.06f, 0.62f));
        abg.sprite = Icons.Rounded;
        abg.type = Image.Type.Sliced;
        UIFactory.Stretch(abg.rectTransform);
        availText = Txt(avail, "", 21, TextAnchor.MiddleLeft, new Color(0.65f, 1f, 0.75f), 0.05f, 0.42f, 0.98f, 0.98f, true);
        RectTransform availBar;
        availFill = UIFactory.Bar(avail, new Color(0, 0, 0, 0.5f), new Color(0.35f, 1f, 0.55f), out availBar);
        UIFactory.SetAnchors(availBar, 0.05f, 0.14f, 0.95f, 0.34f);

        dungeonText = Txt(hudRoot.transform, "", 30, TextAnchor.MiddleCenter, new Color(1f, 0.6f, 0.5f), 0.3f, 0.8f, 0.7f, 0.86f, true);
        dungeonText.gameObject.AddComponent<Outline>().effectColor = Color.black;

        // Botones redondos translúcidos arriba a la derecha + créditos
        string[] topIcons = { "menu", "map", "emote", "ranking" };
        Action[] topActions = { () => OpenMenu(0), () => OpenMenu(1), ToggleEmotes, () => OpenMenu(5) };
        for (int i = 0; i < topIcons.Length; i++)
        {
            var b = IconButton(hudRoot.transform, topIcons[i], new Vector2(1, 1), new Vector2(-30 - i * 104, -30), 86, new Color(0.05f, 0.07f, 0.12f, 0.45f), topActions[i]);
            b.GetComponent<Image>().raycastTarget = true;
        }
        // Micrófono: chat de voz por proximidad con los jugadores cercanos
        micButton = IconButton(hudRoot.transform, "mic", new Vector2(1, 1), new Vector2(-30 - topIcons.Length * 104, -30), 86, new Color(0.05f, 0.07f, 0.12f, 0.45f),
                               () => { if (VoiceChat.I != null) VoiceChat.I.Toggle(); }).GetComponent<Image>();
        micButton.raycastTarget = true;
        // Quién está hablando ahora (además del micrófono que le sale encima de la cabeza)
        speakRoot = UIFactory.Box(hudRoot.transform, "Hablando", new Color(0.03f, 0.05f, 0.1f, 0.62f));
        speakRoot.sprite = Icons.Rounded;
        speakRoot.type = Image.Type.Sliced;
        speakRoot.raycastTarget = false;
        UIFactory.Place(speakRoot.rectTransform, new Vector2(1, 1), new Vector2(-24, -204), new Vector2(470, 50));
        var speakIcon = UIFactory.Box(speakRoot.transform, "Micro", new Color(1f, 0.85f, 0.3f));
        speakIcon.sprite = Icons.Get("mic");
        speakIcon.raycastTarget = false;
        UIFactory.Place(speakIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(38, 38));
        speakIcon.gameObject.AddComponent<TapPulse>().amount = 0.12f;
        speakText = Txt(speakRoot.transform, "", 24, TextAnchor.MiddleLeft, Color.white, 0.13f, 0f, 0.98f, 1f, true);
        speakText.raycastTarget = false;
        speakText.resizeTextForBestFit = true; speakText.resizeTextMinSize = 15; speakText.resizeTextMaxSize = 24;
        speakRoot.gameObject.SetActive(false);
        // Chuleta de teclado y ratón: ocupa el hueco del joystick táctil cuando se juega en computadora
        var keyCard = UIFactory.Box(hudRoot.transform, "Chuleta", new Color(0.03f, 0.05f, 0.1f, 0.58f));
        keyCard.sprite = Icons.Rounded;
        keyCard.type = Image.Type.Sliced;
        keyCard.raycastTarget = false;
        UIFactory.Place(keyCard.rectTransform, new Vector2(0, 0), new Vector2(22, 22), new Vector2(440, 292));
        pcHelpTitle = Txt(keyCard.transform, "Teclado y ratón", 21, TextAnchor.MiddleLeft, Gold, 0.055f, 0.855f, 0.97f, 0.985f, true);
        pcHelpTitle.raycastTarget = false;
        pcHelpTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
        var keyLines = Txt(keyCard.transform,
            "<color=#FFD24A><b>W A S D</b></color>  moverte\n" +
            "<color=#FFD24A><b>Ratón</b></color>  mueve la cámara\n" +
            "<color=#FFD24A><b>Clic izq.</b></color>  golpe    <color=#FFD24A><b>Clic der.</b></color>  patada\n" +
            "<color=#FFD24A><b>Espacio</b></color>  saltar    <color=#FFD24A><b>Shift</b></color>  correr\n" +
            "<color=#FFD24A><b>E</b></color>  hablar    <color=#FFD24A><b>K</b></color>  rodar    <color=#FFD24A><b>Q</b></color>  curarte\n" +
            "<color=#FFD24A><b>1-5</b></color>  hechizos    <color=#FFD24A><b>Esc</b></color>  soltar ratón\n" +
            "<color=#FFD24A><b>H</b></color>  todos los controles",
            22, TextAnchor.UpperLeft, Color.white, 0.055f, 0.03f, 0.985f, 0.85f);
        keyLines.raycastTarget = false;
        keyLines.lineSpacing = 1.12f;
        keyLines.horizontalOverflow = HorizontalWrapMode.Overflow;
        pcHelp = keyCard.gameObject;
        pcHelp.SetActive(false);
        creditsText = Txt(hudRoot.transform, "", 30, TextAnchor.MiddleRight, Gold, 0.62f, 0.8f, 0.985f, 0.855f, true);
        creditsText.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
        BuildEmotePanel();

        // Vida, capacidad y experiencia: placa con insignia de nivel, barra con marcas y rastro de daño
        var vitals = UIFactory.Rect(hudRoot.transform, "Vitals");
        UIFactory.Place(vitals, new Vector2(0.5f, 0), new Vector2(-76, 26), new Vector2(640, 112));
        vitals.pivot = new Vector2(0.5f, 0);
        var plate = UIFactory.Area(vitals, "Placa", new Color(0.03f, 0.05f, 0.1f, 0.6f), -0.035f, -0.07f, 1.012f, 1.07f);
        plate.sprite = Icons.Rounded;
        plate.type = Image.Type.Sliced;
        plate.raycastTarget = false;
        plate.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.8f, 0.4f, 0.25f);

        // Insignia de nivel: el anillo dorado se va llenando con la experiencia
        var badge = UIFactory.Box(vitals, "Nivel", new Color(0.02f, 0.03f, 0.07f, 0.96f));
        badge.sprite = UIFactory.Circle;
        badge.raycastTarget = false;
        UIFactory.Place(badge.rectTransform, new Vector2(0, 0.5f), new Vector2(-12, 0), new Vector2(108, 108));
        badge.rectTransform.pivot = new Vector2(1f, 0.5f);
        badge.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.8f, 0.35f, 0.55f);
        var xpTrack = UIFactory.Box(badge.transform, "Pista", new Color(1f, 1f, 1f, 0.1f));
        xpTrack.sprite = UIFactory.Circle;
        xpTrack.raycastTarget = false;
        UIFactory.Stretch(xpTrack.rectTransform, 4f);
        xpRing = UIFactory.Box(badge.transform, "XP", new Color(1f, 0.78f, 0.3f));
        xpRing.sprite = UIFactory.Circle;
        xpRing.type = Image.Type.Filled;
        xpRing.fillMethod = Image.FillMethod.Radial360;
        xpRing.fillOrigin = (int)Image.Origin360.Top;
        xpRing.fillClockwise = true;
        xpRing.raycastTarget = false;
        UIFactory.Stretch(xpRing.rectTransform, 4f);
        var core = UIFactory.Box(badge.transform, "Centro", new Color(0.07f, 0.1f, 0.19f, 1f));
        core.sprite = UIFactory.Circle;
        core.raycastTarget = false;
        UIFactory.Stretch(core.rectTransform, 13f);
        Txt(core.transform, "NIVEL", 13, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f), 0.1f, 0.66f, 0.9f, 0.88f, true);
        levelText = Txt(core.transform, "", 42, TextAnchor.MiddleCenter, Gold, 0.05f, 0.1f, 0.95f, 0.72f, true);

        // Barra de vida
        RectTransform bar;
        hpTrail = UIFactory.Bar(vitals, new Color(0.02f, 0.02f, 0.05f, 0.88f), new Color(1f, 0.42f, 0.3f, 0.95f), out bar);
        UIFactory.SetAnchors(bar, 0f, 0.45f, 1f, 0.82f);
        bar.GetComponent<Image>().sprite = Icons.RoundedSmall;
        bar.GetComponent<Image>().type = Image.Type.Sliced;
        hpFrame = bar.gameObject.AddComponent<Outline>();
        hpFrame.effectColor = new Color(1f, 0.85f, 0.5f, 0.6f);
        hpFrame.effectDistance = new Vector2(2, -2);
        hpTrail.GetComponent<Image>().sprite = Icons.RoundedSmall;
        hpTrail.GetComponent<Image>().type = Image.Type.Sliced;
        hpFillBar = UIFactory.Box(bar, "Vida", new Color(0.45f, 0.95f, 0.45f)).rectTransform;
        hpFillBar.GetComponent<Image>().sprite = Icons.RoundedSmall;
        hpFillBar.GetComponent<Image>().type = Image.Type.Sliced;
        UIFactory.Stretch(hpFillBar);
        var shine = UIFactory.Box(hpFillBar, "Brillo", new Color(1f, 1f, 1f, 0.3f));
        UIFactory.SetAnchors(shine.rectTransform, 0f, 0.56f, 1f, 0.9f);
        shine.raycastTarget = false;
        var shade = UIFactory.Box(hpFillBar, "Sombra", new Color(0f, 0f, 0f, 0.2f));
        UIFactory.SetAnchors(shade.rectTransform, 0f, 0.06f, 1f, 0.3f);
        shade.raycastTarget = false;
        for (int i = 1; i < 10; i++)
        {
            var tick = UIFactory.Area(bar, "Marca", new Color(0f, 0f, 0f, i == 5 ? 0.55f : 0.32f), i * 0.1f - 0.0018f, 0.08f, i * 0.1f + 0.0018f, 0.92f);
            tick.raycastTarget = false;
        }
        var hpLabel = Txt(bar, "VIDA", 15, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.92f), 0.02f, 0f, 0.2f, 1f, true);
        hpLabel.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.7f);
        hpText = Txt(bar, "", 25, TextAnchor.MiddleRight, Color.white, 0.5f, -0.06f, 0.98f, 1.06f, true);
        hpText.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);

        // Capacidad (para los hechizos)
        capFill = UIFactory.Bar(vitals, new Color(0.02f, 0.02f, 0.05f, 0.88f), new Color(0.3f, 0.68f, 1f), out bar);
        UIFactory.SetAnchors(bar, 0f, 0.15f, 0.74f, 0.37f);
        bar.GetComponent<Image>().sprite = Icons.RoundedSmall;
        bar.GetComponent<Image>().type = Image.Type.Sliced;
        bar.gameObject.AddComponent<Outline>().effectColor = new Color(0.5f, 0.8f, 1f, 0.4f);
        capFill.GetComponent<Image>().sprite = Icons.RoundedSmall;
        capFill.GetComponent<Image>().type = Image.Type.Sliced;
        var capShine = UIFactory.Box(capFill, "Brillo", new Color(1f, 1f, 1f, 0.25f));
        UIFactory.SetAnchors(capShine.rectTransform, 0f, 0.55f, 1f, 0.9f);
        capShine.raycastTarget = false;
        var capLabel = Txt(bar, "CAPACIDAD", 12, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.9f), 0.025f, 0f, 0.45f, 1f, true);
        capLabel.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.7f);
        capText = Txt(vitals, "", 20, TextAnchor.MiddleLeft, new Color(0.7f, 0.88f, 1f), 0.76f, 0.13f, 1f, 0.39f, true);
        capText.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.7f);
        xpFill = UIFactory.Bar(vitals, new Color(0f, 0f, 0f, 0.5f), new Color(1f, 0.78f, 0.3f), out bar);
        UIFactory.SetAnchors(bar, 0f, 0.0f, 1f, 0.06f);
        // Medidor de habilidad definitiva
        ultFill = UIFactory.Bar(vitals, new Color(0f, 0f, 0f, 0.5f), new Color(0.85f, 0.45f, 1f), out bar);
        UIFactory.SetAnchors(bar, 0f, 0.9f, 1f, 0.98f);

        // Controles táctiles (se pueden mover, escalar y cambiar de opacidad)
        controls = UIFactory.Rect(hudRoot.transform, "Controls").gameObject;
        UIFactory.Stretch((RectTransform)controls.transform);
        controlsGroup = controls.AddComponent<CanvasGroup>();
        var stick = Circle(controls.transform, "Joystick", new Color(1, 1, 1, 0.14f), new Vector2(0, 0), new Vector2(80, 70), 320);
        stick.gameObject.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.25f);
        var knob = Circle(stick.transform, "Knob", new Color(1, 1, 1, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, 130);
        knob.raycastTarget = false;
        joystick = stick.gameObject.AddComponent<Joystick>();
        joystick.knob = knob.rectTransform;
        ControlLayout.Register(stick.rectTransform, "joystick");

        var br = new Vector2(1, 0);
        // Distribución en arcos alrededor del botón de ataque (pulgar derecho):
        //   arco interior: rodar, saltar y patada; arco exterior: los seis hechizos; abajo: correr y curar; arriba: definitiva.
        var attack = ActionButton("attack", Story.AwsOrange, br, At(-190, 190, 200), 200, () => game.player.Attack());
        ControlLayout.Register(attack.GetComponent<RectTransform>(), "attack");
        var dodge = ActionButton("dodge", new Color(0.35f, 0.7f, 1f), br, At(-404, 171, 120), 120, () => game.player.Dodge());
        Caption(dodge, "Rodar");
        ControlLayout.Register(dodge.GetComponent<RectTransform>(), "dodge");
        var jump = ActionButton("jump", new Color(0.95f, 0.95f, 1f), br, At(-355, 328, 120), 120, () => game.player.Jump());
        Caption(jump, "Saltar");
        ControlLayout.Register(jump.GetComponent<RectTransform>(), "jump");
        var kick = ActionButton("kick", new Color(1f, 0.55f, 0.3f), br, At(-227, 402, 120), 120, () => game.player.Kick());
        Caption(kick, "Patada");
        ControlLayout.Register(kick.GetComponent<RectTransform>(), "kick");
        var sprint = ActionButton("bolt", new Color(1f, 0.85f, 0.3f), br, At(-535, 112, 96), 96, () => game.player.ToggleSprint());
        sprintButton = sprint.GetComponent<Image>();
        Caption(sprint, "Correr");
        ControlLayout.Register(sprint.GetComponent<RectTransform>(), "sprint");
        var potion = ActionButton("potion", new Color(0.35f, 0.85f, 0.5f), br, At(-662, 104, 100), 100, () => game.player.UsePotion());
        potionText = SmallBadge(potion.transform);
        ControlLayout.Register(potion.GetComponent<RectTransform>(), "potion");
        var ult = ActionButton("burst", new Color(0.85f, 0.45f, 1f), br, At(-82, 468, 120), 120, () => game.player.Ultimate());
        ultButton = ult.GetComponent<Image>();
        Caption(ult, "Definitiva");
        ControlLayout.Register(ult.GetComponent<RectTransform>(), "ultimate");

        // Hechizos en el arco exterior (radio 370 desde el centro del ataque)
        Vector2[] spellPos =
        {
            At(-556, 241, 96), At(-528, 340, 96), At(-473, 428, 96), At(-397, 497, 96), At(-304, 542, 96), At(-203, 560, 96)
        };
        string[] spellIcons = { "s3", "lambda", "ec2", "dynamo", "cloudfront", "iam" };
        for (int i = 0; i < 6; i++)
        {
            int idx = i;
            var def = Story.Spells[i];
            float size = 96;
            var b = ActionButton(spellIcons[i], def.color, br, spellPos[i], size, () => game.player.Cast(idx));
            spellBg[i] = b.GetComponent<Image>();
            spellIcon[i] = b.transform.Find("Icon").GetComponent<Image>();
            var cd = UIFactory.Box(b.transform, "Cooldown", new Color(0, 0, 0, 0.62f));
            cd.sprite = UIFactory.Circle;
            cd.type = Image.Type.Filled;
            cd.fillMethod = Image.FillMethod.Radial360;
            cd.fillOrigin = 2;
            cd.raycastTarget = false;
            UIFactory.Stretch(cd.rectTransform);
            spellCd[i] = cd;
            spellBtn[i] = b;
            ControlLayout.Register(b.GetComponent<RectTransform>(), "spell" + i);
        }
        ammoText = SmallBadge(spellBtn[0].transform);

        interactBtn = UIFactory.Btn(controls.transform, "", 30, new Color(1f, 0.6f, 0f, 0.88f), () => { if (CurrentInteract != null) CurrentInteract.Use(); }, out interactLabel);
        UIFactory.Place(interactBtn.image.rectTransform, new Vector2(1, 0), new Vector2(-580, 330), new Vector2(440, 92));
        interactBtn.gameObject.SetActive(false);
        ControlLayout.Register(interactBtn.image.rectTransform, "interact");
        ControlLayout.ApplyOpacity(controlsGroup);
        // Teclado y ratón: cada botón enseña su tecla y el joystick táctil se oculta
        stickGroup = stick.gameObject.AddComponent<CanvasGroup>();
        foreach (var kv in ControlKeys)
        {
            var target = ControlLayout.Find(kv.Key);
            if (target != null && kv.Key != "interact") keyBadges.Add(KeyBadge(target, kv.Value));
        }

        // Ayuda de controles con mando
        padHint = Txt(hudRoot.transform, "Mando: A saltar · X atacar · B rodar (mantén: correr) · Y interactuar · RB RT LB LT y cruceta arriba/derecha: hechizos · abajo: curar · izquierda: saludar · Start: menú",
                      22, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.85f), 0.1f, 0.15f, 0.9f, 0.19f);
        padHint.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);

        // Barra de jefe (arriba, centrada)
        bossPanel = UIFactory.Rect(hudRoot.transform, "Boss").gameObject;
        var bp = (RectTransform)bossPanel.transform;
        UIFactory.Place(bp, new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(960, 90));
        bossName = Txt(bp, "", 30, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.85f), 0, 0.45f, 1, 1, true);
        bossName.gameObject.AddComponent<Outline>().effectColor = Color.black;
        bossFill = UIFactory.Bar(bp, new Color(0, 0, 0, 0.7f), new Color(0.9f, 0.18f, 0.22f), out bar);
        UIFactory.SetAnchors(bar, 0f, 0f, 1f, 0.38f);
        bar.GetComponent<Image>().sprite = Icons.RoundedSmall;
        bar.GetComponent<Image>().type = Image.Type.Sliced;
        bar.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.8f, 0.4f, 0.8f);
        bossPanel.SetActive(false);

        // Flecha en el borde de la pantalla que apunta al objetivo cuando no se ve
        edgeArrow = UIFactory.Box(hudRoot.transform, "Indicador", Gold);
        edgeArrow.sprite = Icons.Get("arrow");
        edgeArrow.raycastTarget = false;
        UIFactory.Place(edgeArrow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
        edgeArrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        edgeArrow.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.7f);
        edgeDist = Txt(edgeArrow.transform, "", 22, TextAnchor.MiddleCenter, Color.white, -0.5f, -0.7f, 1.5f, -0.1f, true);
        edgeDist.gameObject.AddComponent<Outline>().effectColor = Color.black;

        // Viñeta roja al recibir daño
        hurtVignette = UIFactory.Box(hudRoot.transform, "Hurt", new Color(1, 0, 0, 0));
        hurtVignette.sprite = Sprite.Create(Vignette(), new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
        hurtVignette.raycastTarget = false;
        UIFactory.Stretch(hurtVignette.rectTransform);
    }

    RectTransform hpFillBar, hpTrail, capFill, ultFill, availFill;
    Text availText;
    Image edgeArrow;
    Text edgeDist;
    Image ultButton;
    float trailValue = 1f;
    readonly Image[] spellIcon = new Image[6];
    Text levelText;
    CanvasGroup controlsGroup;

    Text SmallBadge(Transform parent)
    {
        var bg = UIFactory.Box(parent, "Badge", new Color(0.05f, 0.07f, 0.12f, 0.85f));
        bg.sprite = Icons.RoundedSmall;
        bg.type = Image.Type.Sliced;
        bg.raycastTarget = false;
        UIFactory.Place(bg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, -14), new Vector2(64, 34));
        bg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        var t = UIFactory.Label(bg.transform, "", 22, TextAnchor.MiddleCenter, Color.white);
        t.fontStyle = FontStyle.Bold;
        return t;
    }

    static Texture2D Vignette()
    {
        var tex = new Texture2D(64, 64);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 45f;
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((d - 0.55f) * 2.2f)));
            }
        tex.Apply();
        return tex;
    }

    /// <summary>Botón circular translúcido con icono, borde de color y brillo superior.</summary>
    /// <summary>Posición (esquina inferior derecha del botón) a partir de su centro y tamaño.</summary>
    static Vector2 At(float cx, float cy, float size) { return new Vector2(cx + size / 2f, cy - size / 2f); }

    /// <summary>Rótulo pequeño bajo un botón de acción.</summary>
    void Caption(GameObject button, string text)
    {
        var r = UIFactory.Rect(button.transform, "Rotulo");
        r.anchorMin = new Vector2(-0.3f, -0.2f);
        r.anchorMax = new Vector2(1.3f, 0.06f);
        r.offsetMin = r.offsetMax = Vector2.zero;
        var t = UIFactory.Label(r, text, 19, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.92f));
        t.fontStyle = FontStyle.Bold;
        t.raycastTarget = false;
        t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
    }

    /// <summary>Tecla de cada botón de la pantalla, para jugar con teclado.</summary>
    public static readonly Dictionary<string, string> ControlKeys = new Dictionary<string, string>
    {
        { "attack", "J" }, { "dodge", "K" }, { "jump", "Espacio" }, { "kick", "F" }, { "sprint", "Shift" }, { "potion", "Q" }, { "ultimate", "R" },
        { "spell0", "L" }, { "spell1", "1" }, { "spell2", "2" }, { "spell3", "3" }, { "spell4", "4" }, { "spell5", "5" }, { "interact", "E" }, { "joystick", "W A S D" },
    };
    readonly List<GameObject> keyBadges = new List<GameObject>();
    CanvasGroup stickGroup;
    GameObject pcHelp;
    Text pcHelpTitle;
    bool pcHelpLook;
    bool keysShown;

    GameObject KeyBadge(Transform parent, string key)
    {
        var bg = UIFactory.Box(parent, "Tecla", new Color(0.02f, 0.03f, 0.06f, 0.92f));
        bg.sprite = Icons.RoundedSmall;
        bg.type = Image.Type.Sliced;
        bg.raycastTarget = false;
        var rt = bg.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0, -4);
        rt.sizeDelta = new Vector2(key.Length > 1 ? 24 + key.Length * 13 : 38, 34);
        bg.gameObject.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.55f);
        var t = UIFactory.Label(bg.transform, key, 22, TextAnchor.MiddleCenter, Color.white);
        t.fontStyle = FontStyle.Bold;
        t.raycastTarget = false;
        bg.gameObject.SetActive(false);
        return bg.gameObject;
    }

    /// <summary>Ventana con todos los controles de teclado y ratón (tecla H o F1).</summary>
    public void ShowControls()
    {
        var c = OpenModal("Controles de teclado y ratón", 1500, 880);
        string[,] rows =
        {
            { "W  A  S  D", "Moverse" }, { "Mover el ratón  (o flechas)", "Girar la cámara: un clic en el juego captura el ratón" },
            { "Rueda del ratón", "Acercar o alejar la cámara" }, { "Clic izquierdo  o  J", "Atacar: cada clic un golpe; mantenlo para encadenar" },
            { "Clic derecho  o  F", "Patada (se combina con los golpes)" }, { "Espacio", "Saltar" },
            { "K  o  C", "Rodar: invulnerable un instante" }, { "Shift (mantener)", "Correr" },
            { "L", "Lanzar Objetos S3" }, { "1  2  3  4  5", "Hechizos: Lambda, EC2, DynamoDB, CloudFront, IAM" },
            { "R", "Definitiva (cuando está cargada)" }, { "Q", "Curarse con un Snapshot EBS" },
            { "E", "Hablar, abrir, interactuar" }, { "Espacio  ·  Enter  ·  E", "Pasar los diálogos" },
            { "Tab   ·   Esc", "Menú   ·   Soltar el ratón y cerrar ventanas" }, { "M   ·   I", "Mapa   ·   Equipo" },
            { "V   ·   T", "Micrófono   ·   Emotes y chat rápido" }, { "H  o  F1", "Esta ayuda" },
        };
        int n = rows.GetLength(0), half = (n + 1) / 2;
        for (int i = 0; i < n; i++)
        {
            int col = i / half, row = i % half;
            float x0 = col * 0.5f + 0.005f, y1 = 1f - row * (0.88f / half), y0 = y1 - 0.88f / half + 0.012f;
            var bg = UIFactory.Area(c, "Fila", new Color(1f, 1f, 1f, 0.06f), x0, y0, x0 + 0.49f, y1);
            bg.sprite = Icons.Rounded;
            bg.type = Image.Type.Sliced;
            var key = Txt(bg.transform, rows[i, 0], 25, TextAnchor.MiddleCenter, Gold, 0.01f, 0f, 0.44f, 1f, true);
            key.resizeTextForBestFit = true; key.resizeTextMinSize = 14; key.resizeTextMaxSize = 25;
            var what = Txt(bg.transform, rows[i, 1], 24, TextAnchor.MiddleLeft, Color.white, 0.46f, 0f, 0.99f, 1f);
            what.resizeTextForBestFit = true; what.resizeTextMinSize = 14; what.resizeTextMaxSize = 24;
        }
        Txt(c, "También puedes hacer clic en cualquier botón de la pantalla, y conectar un mando de Xbox o PlayStation.", 23, TextAnchor.MiddleCenter,
            new Color(0.8f, 0.86f, 1f), 0.01f, 0f, 0.99f, 0.1f);
    }


    GameObject ActionButton(string icon, Color c, Vector2 anchor, Vector2 pos, float size, Action onPress)
    {
        var img = Circle(controls.transform, icon, new Color(0.04f, 0.06f, 0.1f, 0.5f), anchor, pos, size);
        img.raycastPadding = new Vector4(-16f, -16f, -16f, -16f);
        var b = img.gameObject.AddComponent<PressButton>();
        b.onPress = onPress;
        var ring = Circle(img.transform, "Ring", new Color(c.r, c.g, c.b, 0.95f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        ring.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        ring.sprite = Icons.Get("ring");
        ring.raycastTarget = false;
        var glow = Circle(img.transform, "Glow", new Color(c.r, c.g, c.b, 0.28f), new Vector2(0.5f, 0.5f), Vector2.zero, size * 0.86f);
        glow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        glow.raycastTarget = false;
        var ic = UIFactory.Box(img.transform, "Icon", Color.white);
        ic.sprite = Icons.Get(icon);
        ic.raycastTarget = false;
        UIFactory.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.56f, size * 0.56f));
        ic.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        ic.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.6f);
        return img.gameObject;
    }

    GameObject IconButton(Transform parent, string icon, Vector2 anchor, Vector2 pos, float size, Color bg, Action onClick)
    {
        var img = Circle(parent, icon, bg, anchor, pos, size);
        img.gameObject.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.3f);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(AudioFx.Click);
        btn.onClick.AddListener(() => onClick());
        var ic = UIFactory.Box(img.transform, "Icon", Color.white);
        ic.sprite = Icons.Get(icon);
        ic.raycastTarget = false;
        UIFactory.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.55f, size * 0.55f));
        ic.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        return img.gameObject;
    }

    void BuildEmotePanel()
    {
        var p = UIFactory.Box(hudRoot.transform, "Emotes", new Color(0.05f, 0.07f, 0.12f, 0.96f));
        p.sprite = Icons.Rounded;
        p.type = Image.Type.Sliced;
        UIFactory.Place(p.rectTransform, new Vector2(1, 1), new Vector2(-30, -130), new Vector2(560, 640));
        emotePanel = p.gameObject;
        Txt(p.transform, "Bailes y gestos", 22, TextAnchor.MiddleLeft, Gold, 0.04f, 0.93f, 0.96f, 0.99f, true);
        for (int i = 0; i < Cody.EmoteNames.Length; i++)
        {
            int idx = i;
            Text l;
            var b = UIFactory.Btn(p.transform, Cody.EmoteNames[i], 24, new Color(0.25f, 0.32f, 0.55f, 0.9f), () => { game.player.Emote(idx); emotePanel.SetActive(false); }, out l);
            float x = (i % 2) * 0.5f, y = 0.93f - (i / 2 + 1) * 0.14f;
            UIFactory.SetAnchors(b.image.rectTransform, x + 0.03f, y + 0.012f, x + 0.47f, y + 0.128f);
        }
        // Chat rápido para el multijugador
        Txt(p.transform, "Chat rápido (lo ven los de tu sala)", 22, TextAnchor.MiddleLeft, Gold, 0.04f, 0.435f, 0.96f, 0.495f, true);
        for (int i = 0; i < Game.ChatLines.Length; i++)
        {
            int idx = i;
            Text l;
            Color col = i == 1 ? new Color(0.7f, 0.5f, 0.1f, 0.95f) : i == 2 ? new Color(0.7f, 0.22f, 0.22f, 0.95f) : new Color(0.16f, 0.45f, 0.4f, 0.95f);
            var b = UIFactory.Btn(p.transform, Game.ChatLines[i], 23, col, () => { game.QuickChat(idx); emotePanel.SetActive(false); }, out l);
            float x = (i % 2) * 0.5f, y = 0.435f - (i / 2 + 1) * 0.14f;
            UIFactory.SetAnchors(b.image.rectTransform, x + 0.03f, y + 0.012f, x + 0.47f, y + 0.128f);
        }
        emotePanel.SetActive(false);
    }

    public void ToggleEmotes()
    {
        emotePanel.SetActive(!emotePanel.activeSelf);
        // Por encima de los botones de acción, que se crean después
        if (emotePanel.activeSelf) emotePanel.transform.SetAsLastSibling();
    }

    public void AdvanceDialogue() { if (DialogueActive) NextLine(); }

    void BuildOverlay()
    {
        toastStack = UIFactory.Rect(overlay.transform, "Toasts");
        UIFactory.Place(toastStack, new Vector2(0.5f, 0.24f), Vector2.zero, new Vector2(1000, 330));
        var layout = toastStack.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.LowerCenter;
        layout.spacing = 6;
        layout.childControlHeight = false;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
    }

    // ================================================================== Actualización del HUD

    void Update()
    {
        // Game.I queda vacío un instante al volver al título (se recarga la escena)
        if (game == null || game.player == null || Game.I == null) return;
        if (showingTitle) UpdateTitleRooms();
        var s = game.save;
        var p = game.player;
        float hp01 = Mathf.Clamp01(p.hp / p.MaxHp);
        trailValue = Mathf.MoveTowards(Mathf.Max(trailValue, hp01), hp01, Time.unscaledDeltaTime * 0.35f);
        UIFactory.SetBar(hpFillBar, hp01);
        UIFactory.SetBar(hpTrail, trailValue);
        // Verde con vida alta, ámbar a media vida y rojo con el marco latiendo cuando queda poca
        Color hpColor = hp01 > 0.6f ? new Color(0.42f, 0.93f, 0.45f)
                      : hp01 > 0.3f ? Color.Lerp(new Color(1f, 0.78f, 0.25f), new Color(0.42f, 0.93f, 0.45f), (hp01 - 0.3f) / 0.3f)
                      : Color.Lerp(new Color(1f, 0.28f, 0.25f), new Color(1f, 0.78f, 0.25f), hp01 / 0.3f);
        hpFillBar.GetComponent<Image>().color = hpColor;
        hpFrame.effectColor = hp01 < 0.3f ? Color.Lerp(new Color(1f, 0.2f, 0.15f, 1f), new Color(1f, 0.85f, 0.5f, 0.6f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f))
                                         : new Color(1f, 0.85f, 0.5f, 0.6f);
        xpRing.fillAmount = Mathf.Clamp01((float)s.xp / SaveData.XpToNext(s.level));
        if (speakRoot != null && Time.unscaledTime >= speakCheck)
        {
            speakCheck = Time.unscaledTime + 0.2f;
            string names = "";
            if (VoiceChat.I != null && VoiceChat.I.Talking && VoiceChat.I.Level > 0.12f) names = "Tú";
            if (Net.I != null)
                foreach (var rp in Net.I.Players)
                    if (rp != null && rp.Speaking) names += (names.Length > 0 ? ", " : "") + rp.PlayerName;
            if (speakRoot.gameObject.activeSelf != (names.Length > 0)) speakRoot.gameObject.SetActive(names.Length > 0);
            if (names.Length > 0) speakText.text = "Hablando: " + names;
        }
        if (micButton != null && VoiceChat.I != null)
        {
            bool talk = VoiceChat.I.Talking;
            micButton.color = talk ? new Color(0.9f, 0.2f, 0.2f, 0.9f) : new Color(0.05f, 0.07f, 0.12f, 0.45f);
            micButton.transform.localScale = Vector3.one * (talk ? 1f + Mathf.Clamp01(VoiceChat.I.Level) * 0.25f : 1f);
        }
        UIFactory.SetBar(capFill, Mathf.Clamp01(p.cap / p.MaxCap));
        UIFactory.SetBar(ultFill, p.Ultimate01);
        availText.text = "Disponibilidad de Nubaria: " + s.Availability.ToString("0.##") + " %   ·   Núcleos " + s.Count(s.bosses & 31) + "/5";
        UIFactory.SetBar(availFill, s.Availability / 100f);
        ultButton.transform.Find("Icon").GetComponent<Image>().color = p.UltimateReady ? Color.white : new Color(1, 1, 1, 0.3f);
        ultButton.transform.localScale = p.UltimateReady ? Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.06f) : Vector3.one;
        levelText.text = s.level.ToString();
        hpText.text = Mathf.CeilToInt(p.hp) + "/" + Mathf.RoundToInt(p.MaxHp);
        capText.text = Mathf.FloorToInt(p.cap) + "/" + Mathf.RoundToInt(p.MaxCap);
        UIFactory.SetBar(xpFill, (float)s.xp / SaveData.XpToNext(s.level));
        creditsText.text = (string.IsNullOrEmpty(game.Teammate) ? "" : "En equipo con " + game.Teammate + " (+25 % XP)   ·   ") + "¢ " + s.credits + (s.guild.Length > 0 ? "   ·   " + Story.GuildRanks[s.GuildRank] : "");
        ammoText.text = s.ammo.ToString();
        potionText.text = s.potions.ToString();

        for (int i = 0; i < 6; i++)
        {
            bool unlocked = p.SpellUnlocked(i);
            spellBtn[i].SetActive(unlocked || ControlLayout.Editing);
            if (!unlocked) continue;
            spellCd[i].fillAmount = p.Cooldown01(i);
            bool affordable = p.cap >= Story.Spells[i].cost && (i != 0 || s.ammo > 0);
            spellIcon[i].color = affordable ? Color.white : new Color(1f, 1f, 1f, 0.35f);
        }

        // Misión y brújula
        // Misión que sigue el jugador (la historia o la secundaria que haya elegido)
        bool sideTracked = game.Tracked >= 0;
        questTitle.text = game.TrackTitle;
        questTitle.color = sideTracked ? new Color(0.55f, 0.85f, 1f) : Gold;
        questDesc.text = game.TrackDesc;
        Vector3 target = game.TrackTarget;
        Vector3 to = target - p.transform.position;
        to.y = 0;
        questDist.text = game.TrackDone ? "" : (sideTracked ? "Secundaria  ·  " : "") + "a " + Mathf.RoundToInt(to.magnitude) + " m";
        var cam = CameraRig.Cam;
        if (cam != null)
        {
            float camYaw = cam.transform.eulerAngles.y;
            float targetYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            compass.localRotation = Quaternion.Euler(0, 0, -(targetYaw - camYaw));
        }

        UpdateEdgeArrow(target, p.transform.position);

        if (trackedBoss != null)
        {
            UIFactory.SetBar(bossFill, trackedBoss.hp / trackedBoss.maxHp);
            bossName.text = trackedBoss.def.name + (trackedBoss.def.id == "lord" ? "   ·   Fase " + trackedBoss.phase + "/3" : "") + "   ·   " + trackedBoss.def.title;
        }

        if (hurtAlpha > 0f)
        {
            hurtAlpha = Mathf.Max(0f, hurtAlpha - Time.unscaledDeltaTime * 1.8f);
            hurtVignette.color = new Color(0.9f, 0.05f, 0.05f, hurtAlpha);
        }
        float lowHp = p.Alive && p.hp / p.MaxHp < 0.3f ? 0.25f + Mathf.Sin(Time.unscaledTime * 5f) * 0.1f : 0f;
        if (hurtAlpha < lowHp) hurtVignette.color = new Color(0.9f, 0.05f, 0.05f, lowHp);

        if (DialogueActive) UpdateDialogue();
        UpdatePortrait();
        if (hintPanel.activeSelf && Time.unscaledTime > hintUntil) hintPanel.SetActive(false);
        UpdateTutorialHighlight();
        controls.SetActive((!game.Paused || ControlLayout.Editing) && !game.PadActive);
        bool desk = Game.Desktop && !ControlLayout.Editing;
        if (desk != keysShown)
        {
            keysShown = desk;
            foreach (var k in keyBadges) if (k != null) k.SetActive(desk);
            if (stickGroup != null) { stickGroup.alpha = desk ? 0f : 1f; stickGroup.blocksRaycasts = !desk; }
        }
        if (pcHelp != null)
        {
            bool card = desk && !game.Paused && !game.PadActive && !DialogueActive;
            if (pcHelp.activeSelf != card) pcHelp.SetActive(card);
            // El título avisa de cómo capturar o soltar el ratón
            bool look = Game.MouseLook;
            if (card && (look != pcHelpLook || pcHelpTitle.text.Length < 16))
            {
                pcHelpLook = look;
                pcHelpTitle.text = look ? "Ratón capturado · Esc lo suelta" : "Haz clic: el ratón mueve la cámara";
            }
        }
        padHint.gameObject.SetActive(game.PadActive && !game.Paused);
        if (sprintButton != null) sprintButton.transform.localScale = Vector3.one * (game.player.sprinting ? 1.12f + Mathf.Sin(Time.unscaledTime * 10f) * 0.04f : 1f);
        SelectForGamepad();
    }

    void UpdateEdgeArrow(Vector3 target, Vector3 player)
    {
        var cam = CameraRig.Cam;
        bool show = cam != null && !game.TrackDone && !game.Paused && Vector3.Distance(target, player) > 12f;
        Vector3 sp = show ? cam.WorldToViewportPoint(target + Vector3.up * 3f) : Vector3.zero;
        bool onScreen = sp.z > 0 && sp.x > 0.08f && sp.x < 0.92f && sp.y > 0.1f && sp.y < 0.9f;
        edgeArrow.gameObject.SetActive(show && !onScreen);
        if (!show || onScreen) return;
        Vector2 dir = new Vector2(sp.x - 0.5f, sp.y - 0.5f);
        if (sp.z < 0) dir = -dir;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
        dir.Normalize();
        var canvas = (RectTransform)hud.transform;
        Vector2 half = canvas.rect.size / 2f - new Vector2(90, 90);
        float k = Mathf.Min(half.x / Mathf.Max(0.001f, Mathf.Abs(dir.x)), half.y / Mathf.Max(0.001f, Mathf.Abs(dir.y)));
        Vector2 pos = dir * k;
        pos.y = Mathf.Max(pos.y, -half.y + 200f);   // nunca encima de las barras de vida
        edgeArrow.rectTransform.anchoredPosition = pos;
        edgeArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
        edgeDist.text = Mathf.RoundToInt(Vector3.Distance(target, player)) + " m";
        edgeDist.transform.rotation = Quaternion.identity;
        float pulse = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.1f;
        edgeArrow.rectTransform.localScale = Vector3.one * pulse;
    }

    /// <summary>Con mando, en los menús siempre hay un botón seleccionado para navegar con la cruceta.</summary>
    void SelectForGamepad()
    {
        if (!game.PadActive || !ModalOpen || modalPanel == null) return;
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es == null) return;
        var sel = es.currentSelectedGameObject;
        if (sel != null && sel.activeInHierarchy && sel.transform.IsChildOf(modalPanel)) return;
        foreach (var b in modalPanel.GetComponentsInChildren<Button>())
        {
            if (!b.interactable) continue;
            es.SetSelectedGameObject(b.gameObject);
            return;
        }
    }

    /// <summary>Modo de edición de controles: arrastrar, cambiar tamaño y opacidad.</summary>
    public void EditControls()
    {
        CloseModal();
        ControlLayout.Editing = true;
        var bar = UIFactory.Box(overlay.transform, "EditBar", new Color(0.05f, 0.07f, 0.12f, 0.92f));
        bar.sprite = Icons.Rounded;
        bar.type = Image.Type.Sliced;
        UIFactory.Place(bar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(1500, 150));
        bar.rectTransform.pivot = new Vector2(0.5f, 1f);
        Txt(bar.transform, "Arrastra los botones a donde quieras. Toca uno para elegirlo y cambia su tamaño.", 26, TextAnchor.MiddleCenter, Color.white, 0.02f, 0.58f, 0.98f, 0.95f);
        var r = bar.rectTransform;
        AddButton(r, "Tamaño −", new Color(0.25f, 0.32f, 0.55f), 0.02f, 0.08f, 0.16f, 0.52f, () => ControlLayout.ScaleSelected(-0.1f), 24);
        AddButton(r, "Tamaño +", new Color(0.25f, 0.32f, 0.55f), 0.17f, 0.08f, 0.31f, 0.52f, () => ControlLayout.ScaleSelected(0.1f), 24);
        AddButton(r, "Opacidad −", new Color(0.25f, 0.32f, 0.55f), 0.33f, 0.08f, 0.47f, 0.52f, () => ControlLayout.ChangeOpacity(-0.1f, controlsGroup), 24);
        AddButton(r, "Opacidad +", new Color(0.25f, 0.32f, 0.55f), 0.48f, 0.08f, 0.62f, 0.52f, () => ControlLayout.ChangeOpacity(0.1f, controlsGroup), 24);
        AddButton(r, "Restablecer", new Color(0.5f, 0.3f, 0.3f), 0.64f, 0.08f, 0.8f, 0.52f, ControlLayout.ResetAll, 24);
        AddButton(r, "Guardar", Story.AwsOrange, 0.82f, 0.08f, 0.98f, 0.52f, () => { ControlLayout.Editing = false; ControlLayout.SaveAll(); Destroy(bar.gameObject); Toast("Controles guardados"); }, 24);
    }

    public void SetInteract(Interactable it)
    {
        CurrentInteract = it;
        bool show = it != null;
        if (interactBtn.gameObject.activeSelf != show) interactBtn.gameObject.SetActive(show);
        if (show) interactLabel.text = Game.Desktop ? "[E]  " + it.Label : it.Label;
    }

    public void HurtFlash() { hurtAlpha = 0.55f; }

    // ------------------------------------------------------------------ Cinemática de introducción
    GameObject cinematicRoot;

    public void Cinematic(string[] lines, float[] durations, Action onSkip)
    {
        cinematicRoot = UIFactory.Rect(overlay.transform, "Cinematica").gameObject;
        UIFactory.Stretch((RectTransform)cinematicRoot.transform);
        UIFactory.Area(cinematicRoot.transform, "Franja", Color.black, 0f, 0.88f, 1f, 1f);
        UIFactory.Area(cinematicRoot.transform, "Franja", Color.black, 0f, 0f, 1f, 0.15f);
        var sub = Txt(cinematicRoot.transform, "", 38, TextAnchor.MiddleCenter, Color.white, 0.1f, 0.015f, 0.9f, 0.135f);
        sub.gameObject.AddComponent<Shadow>().effectColor = Color.black;
        var title = Txt(cinematicRoot.transform, "NUBARIA", 30, TextAnchor.MiddleLeft, new Color(1f, 0.8f, 0.4f), 0.04f, 0.895f, 0.5f, 0.985f, true);
        title.gameObject.AddComponent<Shadow>();
        var skip = AddButton((RectTransform)cinematicRoot.transform, "Saltar  >>", new Color(1f, 1f, 1f, 0.18f), 0.84f, 0.9f, 0.98f, 0.975f, () => onSkip(), 26);
        StartCoroutine(Subtitles(sub, lines, durations));
    }

    /// <summary>Rótulo grande de la cinemática: entra creciendo, se queda y se desvanece.</summary>
    public void CinematicCard(string title, string subtitle, Color color, float seconds)
    {
        if (cinematicRoot == null) return;
        var holder = UIFactory.Rect(cinematicRoot.transform, "Rótulo");
        UIFactory.SetAnchors(holder, 0.1f, 0.4f, 0.9f, 0.78f);
        var cg = holder.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        var t = Txt(holder, title, 120, TextAnchor.MiddleCenter, color, 0f, 0.36f, 1f, 1f, true);
        t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
        t.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(5, -5);
        UIFactory.Area(holder, "Línea", new Color(color.r, color.g, color.b, 0.9f), 0.3f, 0.33f, 0.7f, 0.345f);
        var s = Txt(holder, subtitle, 40, TextAnchor.MiddleCenter, Color.white, 0f, 0.02f, 1f, 0.3f);
        s.fontStyle = FontStyle.Italic;
        s.gameObject.AddComponent<Shadow>().effectColor = Color.black;
        StartCoroutine(CardAnim(holder, cg, seconds));
    }

    System.Collections.IEnumerator CardAnim(RectTransform holder, CanvasGroup cg, float seconds)
    {
        float t = 0f;
        while (t < seconds && holder != null)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(Mathf.Min(t / 0.5f, (seconds - t) / 0.7f));
            cg.alpha = a;
            float grow = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.6f), 3f);
            holder.localScale = Vector3.one * (1.25f - 0.25f * grow + 0.04f * t / seconds);
            yield return null;
        }
        if (holder != null) Destroy(holder.gameObject);
    }

    System.Collections.IEnumerator Subtitles(Text sub, string[] lines, float[] durations)
    {
        for (int i = 0; i < lines.Length; i++)
        {
            if (sub == null) yield break;
            sub.text = lines[i];
            float perLine = durations[i];
            float t = 0f;
            var cg = sub.GetComponent<CanvasGroup>();
            if (cg == null) cg = sub.gameObject.AddComponent<CanvasGroup>();
            while (t < perLine && sub != null)
            {
                t += Time.unscaledDeltaTime;
                cg.alpha = Mathf.Clamp01(Mathf.Min(t / 0.5f, (perLine - t) / 0.5f));
                yield return null;
            }
        }
    }

    public void EndCinematic()
    {
        if (cinematicRoot != null) Destroy(cinematicRoot);
    }

    // ------------------------------------------------------------------ Vista previa 3D de Cody (inventario)
    static Camera previewCam;
    static RenderTexture previewRT;
    static readonly Vector3 Stage = new Vector3(0, -400f, 0);

    Texture CodyPreview()
    {
        if (previewCam == null)
        {
            previewRT = new RenderTexture(512, 640, 16);
            var stage = new GameObject("Escenario inventario");
            stage.transform.position = Stage;
            var model = new GameObject("Cody vista previa");
            model.transform.position = Stage;
            model.transform.rotation = Quaternion.Euler(0, 0f, 0);
            var rig = Cody.Build(model.transform, Story.Class(game.save.playerClass).color);
            rig.PlayEmote(2);
            model.AddComponent<Sway>();
            Geo.Cyl(stage.transform, new Vector3(0, -0.05f, 0), new Vector3(3f, 0.05f, 3f), Mat.Toon(new Color(0.3f, 0.32f, 0.42f)));
            foreach (var t in stage.GetComponentsInChildren<Transform>()) t.gameObject.layer = 29;
            foreach (var t in model.GetComponentsInChildren<Transform>()) t.gameObject.layer = 29;
            var go = new GameObject("Camara inventario");
            previewCam = go.AddComponent<Camera>();
            previewCam.clearFlags = CameraClearFlags.SolidColor;
            previewCam.backgroundColor = new Color(0.1f, 0.12f, 0.2f, 1f);
            previewCam.cullingMask = 1 << 29;
            previewCam.fieldOfView = 34f;
            previewCam.targetTexture = previewRT;
            go.transform.position = Stage + new Vector3(0, 1.7f, 5.6f);
            go.transform.LookAt(Stage + new Vector3(0, 1.2f, 0));
            if (CameraRig.Cam != null) CameraRig.Cam.cullingMask &= ~(1 << 29);
        }
        previewCam.enabled = true;
        return previewRT;
    }

    /// <summary>Icono de cada objeto del equipo e inventario.</summary>
    static string SlotIcon(string label)
    {
        string l = label.ToLowerInvariant();
        if (l.Contains("vpc")) return "cloud";
        if (l.Contains("iam")) return "iam";
        if (l.Contains("waf")) return "shield";
        if (l.Contains("cloudfront")) return "cloudfront";
        if (l.Contains("auto scaling")) return "ec2";
        if (l.Contains("multi-az")) return "diamond";
        if (l.Contains("s3")) return "s3";
        if (l.Contains("ebs")) return "disk";
        if (l.Contains("crédito")) return "ranking";
        return "ring";
    }

    void Slot(RectTransform parent, float x0, float y0, float x1, float y1, string label, string count, Color color, bool owned)
    {
        var bg = UIFactory.Area(parent, "Casilla", new Color(0.16f, 0.17f, 0.22f, 0.95f), x0, y0, x1, y1);
        bg.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        var inner = UIFactory.Area(bg.transform, "Borde", new Color(1f, 1f, 1f, 0.06f), 0.05f, 0.05f, 0.95f, 0.95f);
        if (owned)
        {
            var item = UIFactory.Area(bg.transform, "Objeto", color, 0.18f, 0.3f, 0.82f, 0.9f);
            item.sprite = Icons.Rounded;
            item.type = Image.Type.Sliced;
            item.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.6f);
            var sym = UIFactory.Box(item.transform, "Simbolo", Color.white);
            sym.sprite = Icons.Get(SlotIcon(label));
            sym.preserveAspect = true;
            sym.raycastTarget = false;
            UIFactory.SetAnchors(sym.rectTransform, 0.16f, 0.16f, 0.84f, 0.84f);
        }
        Txt(bg.transform, label, 17, TextAnchor.LowerCenter, owned ? Color.white : new Color(1, 1, 1, 0.35f), 0.03f, 0.02f, 0.97f, 0.3f);
        if (!string.IsNullOrEmpty(count))
            Txt(bg.transform, count, 24, TextAnchor.UpperRight, Gold, 0.4f, 0.7f, 0.95f, 0.98f, true).gameObject.AddComponent<Outline>().effectColor = Color.black;
    }

    void BuildHintPanel()
    {
        var hint = UIFactory.Box(hudRoot.transform, "Consejo", new Color(0.04f, 0.06f, 0.1f, 0.86f));
        hint.sprite = Icons.Rounded;
        hint.type = Image.Type.Sliced;
        UIFactory.Place(hint.rectTransform, new Vector2(0, 0.5f), new Vector2(24, -70), new Vector2(600, 180));
        hint.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.6f, 0f, 0.9f);
        hintTitle = Txt(hint.transform, "", 30, TextAnchor.MiddleLeft, Gold, 0.05f, 0.72f, 0.95f, 0.95f, true);
        hintText = Txt(hint.transform, "", 25, TextAnchor.UpperLeft, Color.white, 0.05f, 0.06f, 0.95f, 0.72f);
        var close = hint.gameObject.AddComponent<Button>();
        close.transition = Selectable.Transition.None;
        close.onClick.AddListener(() => hintPanel.SetActive(false));
        hintPanel = hint.gameObject;
        hintPanel.SetActive(false);
    }

    /// <summary>Consejo del tutorial (solo se muestra una vez por partida).</summary>
    public void Hint(int id, string title, string text)
    {
        if (Autopilot || (game.save.tutorial & (1 << id)) != 0) return;
        game.save.tutorial |= 1 << id;
        hintTitle.text = "Tutorial · " + title;
        hintText.text = text;
        hintPanel.SetActive(true);
        hintUntil = Time.unscaledTime + 9f;
        AudioFx.Play("idea", 0.4f);
    }

    // ------------------------------------------------------------------ Entrenamiento interactivo

    GameObject tutPanel, tutSkip;
    Text tutTitle, tutText, tutCount, tutHand;
    bool tutHinted;

    /// <summary>Si el jugador tarda en un paso: primero una pista concreta y después el botón «Saltar paso».</summary>
    public void TutorialHelp(float seconds, string hint)
    {
        if (tutPanel == null || !tutPanel.activeSelf) return;
        if (!tutHinted && seconds > 11f && !string.IsNullOrEmpty(hint))
        {
            tutHinted = true;
            tutText.text = "<color=#FFD866>Pista:</color> " + hint;
            tutPanel.transform.localScale = Vector3.one * 1.08f;
            AudioFx.Play("idea", 0.4f);
        }
        if (tutSkip != null && tutSkip.activeSelf != seconds > 22f) tutSkip.SetActive(seconds > 22f);
    }
    RectTransform tutHighlight;
    string tutButton;

    /// <summary>Panel del paso actual del entrenamiento y aro pulsante sobre el botón que hay que usar.</summary>
    public void TutorialPanel(string title, string text, string button, int step, int total)
    {
        if (title == null)
        {
            if (tutPanel != null) tutPanel.SetActive(false);
            if (tutHighlight != null) tutHighlight.gameObject.SetActive(false);
            tutButton = null;
            return;
        }
        if (tutPanel == null)
        {
            var bg = UIFactory.Box(hud.transform, "Entrenamiento", new Color(0.04f, 0.06f, 0.12f, 0.82f));
            bg.sprite = Icons.Rounded;
            bg.type = Image.Type.Sliced;
            UIFactory.Place(bg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -24), new Vector2(980, 170));
            bg.rectTransform.pivot = new Vector2(0.5f, 1f);
            bg.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.75f, 0.3f, 0.7f);
            bg.raycastTarget = false;
            tutCount = Txt(bg.transform, "", 22, TextAnchor.UpperLeft, new Color(1f, 0.75f, 0.3f), 0.03f, 0.68f, 0.6f, 0.94f, true);
            tutTitle = Txt(bg.transform, "", 34, TextAnchor.MiddleLeft, Color.white, 0.03f, 0.4f, 0.97f, 0.72f, true);
            tutText = Txt(bg.transform, "", 24, TextAnchor.UpperLeft, new Color(0.85f, 0.9f, 1f), 0.03f, 0.04f, 0.97f, 0.42f);
            tutText.supportRichText = true;
            tutPanel = bg.gameObject;
            var skip = AddButton(bg.rectTransform, "Saltar paso", new Color(0.3f, 0.33f, 0.45f), 0.76f, 0.66f, 0.975f, 0.94f, () => game.TutorialSkipStep(), 22);
            tutSkip = skip.gameObject;
            tutSkip.SetActive(false);
            var ring = UIFactory.Box(overlay.transform, "Resaltado", new Color(1f, 0.8f, 0.25f, 0.95f));
            ring.sprite = Icons.Get("ring");
            ring.raycastTarget = false;
            tutHighlight = ring.rectTransform;
            // Rótulo sobre el botón que hay que tocar
            tutHand = UIFactory.Label(ring.transform, "TOCA AQUÍ", 26, TextAnchor.MiddleCenter, new Color(1f, 0.87f, 0.35f));
            tutHand.fontStyle = FontStyle.Bold;
            tutHand.raycastTarget = false;
            tutHand.horizontalOverflow = HorizontalWrapMode.Overflow;
            tutHand.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
            var hr = tutHand.rectTransform;
            hr.anchorMin = new Vector2(0.5f, 1f); hr.anchorMax = new Vector2(0.5f, 1f);
            hr.pivot = new Vector2(0.5f, 0f);
            hr.anchoredPosition = new Vector2(0, 6);
            hr.sizeDelta = new Vector2(260, 40);
        }
        tutPanel.SetActive(true);
        tutCount.text = "ENTRENAMIENTO  ·  PASO " + (step + 1) + " DE " + total;
        tutTitle.text = title;
        tutText.text = text;
        tutHinted = false;
        if (tutSkip != null) tutSkip.SetActive(false);
        tutButton = string.IsNullOrEmpty(button) ? null : button;
        tutHighlight.gameObject.SetActive(tutButton != null);
        string tutKey;
        tutHand.text = Game.Desktop && tutButton != null && ControlKeys.TryGetValue(tutButton, out tutKey) ? "PULSA  " + tutKey.ToUpperInvariant() : "TOCA AQUÍ";
        var f = tutPanel.GetComponent<Fader>();
        tutPanel.transform.localScale = Vector3.one * 1.08f;
    }

    void UpdateTutorialHighlight()
    {
        if (tutPanel != null && tutPanel.activeSelf)
            tutPanel.transform.localScale = Vector3.Lerp(tutPanel.transform.localScale, Vector3.one, Time.unscaledDeltaTime * 8f);
        if (tutButton == null || tutHighlight == null) return;
        var target = ControlLayout.Find(tutButton);
        if (target == null || !target.gameObject.activeInHierarchy || (Game.Desktop && tutButton == "joystick")) { tutHighlight.gameObject.SetActive(false); return; }
        tutHighlight.gameObject.SetActive(true);
        tutHighlight.position = target.TransformPoint(target.rect.center);   // centro real del botón (los botones tienen el pivote en una esquina)
        float size = Mathf.Max(target.rect.width, target.rect.height) * target.lossyScale.x / tutHighlight.parent.lossyScale.x;
        float pulse = 1.15f + Mathf.Sin(Time.unscaledTime * 6f) * 0.12f;
        tutHighlight.sizeDelta = Vector2.one * size * pulse;
    }

    public void ShowBoss(Boss b) { trackedBoss = b; bossPanel.SetActive(true); }
    public void HideBoss() { trackedBoss = null; bossPanel.SetActive(false); }

    public void DungeonStatus(string text)
    {
        dungeonText.text = text ?? "";
    }

    public void QuestUpdated(string title)
    {
        Toast("Misión: " + title);
    }

    // ================================================================== Avisos

    public void Toast(string msg)
    {
        if (toastStack.childCount > 4) Destroy(toastStack.GetChild(0).gameObject);
        var bg = UIFactory.Box(toastStack, "Toast", new Color(0.05f, 0.07f, 0.12f, 0.82f));
        bg.rectTransform.sizeDelta = new Vector2(1000, 56);
        var t = UIFactory.Label(bg.transform, msg, 26, TextAnchor.MiddleCenter, Color.white, 10f);
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 18;
        t.resizeTextMaxSize = 28;
        var f = bg.gameObject.AddComponent<Fader>();
        f.life = 3.6f;
    }

    /// <summary>Gran texto central (subida de nivel, jefe, cofre...).</summary>
    public void BigText(string title, string subtitle)
    {
        var root = UIFactory.Rect(overlay.transform, "Big");
        UIFactory.Place(root, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(1500, 240));
        var band = UIFactory.Box(root, "Band", new Color(0, 0, 0, 0.45f));
        UIFactory.SetAnchors(band.rectTransform, 0.05f, 0.05f, 0.95f, 0.95f);
        var t = Txt(root, title, 84, TextAnchor.MiddleCenter, Gold, 0, 0.42f, 1, 1, true);
        t.gameObject.AddComponent<Outline>().effectColor = new Color(0.3f, 0.15f, 0f);
        Txt(root, subtitle, 34, TextAnchor.MiddleCenter, Color.white, 0.05f, 0.05f, 0.95f, 0.42f);
        var f = root.gameObject.AddComponent<Fader>();
        f.life = 2.8f;
    }

    /// <summary>Cartel elegante al entrar en una región.</summary>
    public void RegionBanner(string name, string subtitle)
    {
        var root = UIFactory.Rect(overlay.transform, "Region");
        UIFactory.Place(root, new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(1200, 200));
        var t = Txt(root, name, 72, TextAnchor.MiddleCenter, Color.white, 0, 0.4f, 1, 1, true);
        t.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.7f);
        var line = UIFactory.Box(root, "Line", new Color(1f, 0.85f, 0.5f, 0.9f));
        UIFactory.SetAnchors(line.rectTransform, 0.3f, 0.36f, 0.7f, 0.38f);
        var s = Txt(root, subtitle, 32, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.7f), 0, 0, 1, 0.34f);
        s.fontStyle = FontStyle.Italic;
        s.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.7f);
        var f = root.gameObject.AddComponent<Fader>();
        f.life = 3.5f;
        f.fadeIn = 0.8f;
        f.fadeOut = 1f;
        AudioFx.Play("quest", 0.4f);
    }

    /// <summary>Aviso de combinación con su diagrama de arquitectura.</summary>
    public void ShowCombo(ComboDef c, bool first)
    {
        // Antes era un panel de 760 × 420 con el diagrama, en mitad de la pantalla y varios segundos: tapaba el combate.
        // Ahora es una tira pequeña arriba a la derecha; el diagrama se consulta con calma en Menú > Hechizos.
        var old = overlay.transform.Find("Combo");
        if (old != null) Destroy(old.gameObject);
        var root = UIFactory.Box(overlay.transform, "Combo", new Color(0.03f, 0.05f, 0.1f, 0.7f));
        root.sprite = Icons.Rounded;
        root.type = Image.Type.Sliced;
        root.raycastTarget = false;
        UIFactory.Place(root.rectTransform, new Vector2(1, 1), new Vector2(-24, -262), new Vector2(first ? 560 : 470, first ? 86 : 52));
        var title = Txt(root.transform, "¡Combo!  " + c.name, 25, TextAnchor.MiddleCenter, Gold, 0.02f, first ? 0.46f : 0f, 0.98f, 1f, true);
        title.raycastTarget = false;
        title.resizeTextForBestFit = true; title.resizeTextMinSize = 16; title.resizeTextMaxSize = 25;
        if (first) Txt(root.transform, "Diagrama nuevo en Menú > Hechizos", 20, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.85f), 0.02f, 0.04f, 0.98f, 0.5f).raycastTarget = false;
        var f = root.gameObject.AddComponent<Fader>();
        f.life = first ? 2.8f : 1.5f;
    }

    static DiagramDef Shrink(DiagramDef d) { return d; }

    // ================================================================== Diálogos

    RectTransform dialogPanel, dialogArrow, dialogRingRect;
    Image dialogRing, dialogTop;
    Text dialogInitial, dialogProgress;
    readonly RectTransform[] dialogBars = new RectTransform[5];
    float dialogOpenT;

    void BuildDialogue()
    {
        var catcher = UIFactory.Box(dialogCanvas.transform, "Dialogue", new Color(0, 0, 0, 0.2f));
        UIFactory.Stretch(catcher.rectTransform);
        var btn = catcher.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(NextLine);
        dialogRoot = catcher.gameObject;

        // Sombra y panel
        var shadow = UIFactory.Area(dialogRoot.transform, "Sombra", new Color(0, 0, 0, 0.35f), 0.093f, 0.022f, 0.917f, 0.3f);
        shadow.sprite = Icons.Rounded;
        shadow.type = Image.Type.Sliced;
        shadow.raycastTarget = false;
        var panel = UIFactory.Area(dialogRoot.transform, "Panel", new Color(0.035f, 0.05f, 0.1f, 0.95f), 0.09f, 0.035f, 0.91f, 0.31f);
        panel.sprite = Icons.Rounded;
        panel.type = Image.Type.Sliced;
        dialogPanel = panel.rectTransform;
        dialogPanel.pivot = new Vector2(0.5f, 0f);
        var border = panel.gameObject.AddComponent<Outline>();
        border.effectColor = new Color(1f, 1f, 1f, 0.14f);
        border.effectDistance = new Vector2(2, -2);
        var sheen = UIFactory.Area(panel.transform, "Brillo", new Color(1f, 1f, 1f, 0.04f), 0.006f, 0.52f, 0.994f, 0.96f);
        sheen.sprite = Icons.Rounded;
        sheen.type = Image.Type.Sliced;
        sheen.raycastTarget = false;
        dialogTop = UIFactory.Area(panel.transform, "Acento", Gold, 0.012f, 0.968f, 0.988f, 0.99f);
        dialogTop.raycastTarget = false;

        // Retrato: anillo del color de quien habla con su inicial
        dialogRing = UIFactory.Box(panel.transform, "Retrato", Gold);
        dialogRing.sprite = UIFactory.Circle;
        dialogRing.raycastTarget = false;
        UIFactory.Place(dialogRing.rectTransform, new Vector2(0f, 0.5f), new Vector2(148, 4), new Vector2(210, 210));
        dialogRing.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        dialogRingRect = dialogRing.rectTransform;
        var inner = UIFactory.Box(dialogRing.transform, "Fondo", new Color(0.06f, 0.09f, 0.17f, 1f));
        inner.sprite = UIFactory.Circle;
        inner.raycastTarget = false;
        UIFactory.Place(inner.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(186, 186));
        inner.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        dialogInitial = UIFactory.Label(inner.transform, "", 112, TextAnchor.MiddleCenter, Color.white);
        dialogInitial.fontStyle = FontStyle.Bold;
        // Retrato en vivo de quien habla (una cámara pequeña lo enfoca); si no está a la vista, queda su inicial
        inner.gameObject.AddComponent<Mask>();
        var face = new GameObject("Cara", typeof(RectTransform)).AddComponent<RawImage>();
        face.transform.SetParent(inner.transform, false);
        UIFactory.Stretch(face.rectTransform);
        face.raycastTarget = false;
        face.enabled = false;
        portraitImg = face;

        // Etiqueta con el nombre, montada sobre el borde, con barras de voz
        dialogTag = UIFactory.Box(panel.transform, "NameTag", Story.AwsOrange);
        dialogTag.sprite = Icons.Rounded;
        dialogTag.type = Image.Type.Sliced;
        dialogTag.raycastTarget = false;
        UIFactory.Place(dialogTag.rectTransform, new Vector2(0f, 1f), new Vector2(278, 2), new Vector2(580, 68));
        dialogTag.rectTransform.pivot = new Vector2(0f, 0.5f);
        dialogTag.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -4);
        dialogName = Txt(dialogTag.transform, "", 32, TextAnchor.MiddleLeft, Color.white, 0.05f, 0, 0.82f, 1, true);
        for (int i = 0; i < dialogBars.Length; i++)
        {
            var bar = UIFactory.Box(dialogTag.transform, "Voz", new Color(1f, 1f, 1f, 0.92f));
            bar.raycastTarget = false;
            UIFactory.Place(bar.rectTransform, new Vector2(1f, 0.5f), new Vector2(-26 - i * 13, 0), new Vector2(7, 10));
            bar.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dialogBars[i] = bar.rectTransform;
        }

        dialogText = Txt(panel.transform, "", 36, TextAnchor.UpperLeft, Color.white, 0.168f, 0.2f, 0.975f, 0.8f);
        dialogText.resizeTextMinSize = 22;
        dialogText.lineSpacing = 1.08f;
        dialogProgress = Txt(panel.transform, "", 20, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.5f), 0.168f, 0.04f, 0.4f, 0.17f, true);
        Txt(panel.transform, "Toca para continuar", 21, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.55f), 0.6f, 0.04f, 0.945f, 0.17f);
        var arrow = UIFactory.Box(panel.transform, "Flecha", Gold);
        arrow.sprite = Icons.Get("arrow");
        arrow.raycastTarget = false;
        UIFactory.Place(arrow.rectTransform, new Vector2(1f, 0f), new Vector2(-40, 32), new Vector2(28, 28));
        arrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 180f);
        dialogArrow = arrow.rectTransform;

        var skip = UIFactory.Btn(dialogRoot.transform, "Saltar", 24, new Color(0.2f, 0.23f, 0.33f, 0.92f), SkipDialogue, out dialogName2);
        UIFactory.Place(skip.image.rectTransform, new Vector2(0.91f, 0.31f), new Vector2(0, 14), new Vector2(150, 52));
        skip.image.rectTransform.pivot = new Vector2(1, 0);
        dialogRoot.SetActive(false);
    }

    Text dialogName2;

    // ------------------------------------------------------------------ Retrato de quien habla

    RawImage portraitImg;
    Camera portraitCam;
    RenderTexture portraitTex;
    Transform portraitTarget, portraitHead;
    float portraitHeight;

    /// <summary>Hueso o pivote de la cabeza de un personaje (el primero cuyo nombre contenga «head»), o null.</summary>
    static Transform FindHead(Transform root)
    {
        var queue = new Queue<Transform>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var t = queue.Dequeue();
            if (t != root && t.name.ToLowerInvariant().Contains("head")) return t;
            for (int i = 0; i < t.childCount; i++) queue.Enqueue(t.GetChild(i));
        }
        return null;
    }

    /// <summary>Busca en el mundo al personaje que habla: Cody, un personaje con nombre, un aldeano o el jefe.</summary>
    Transform FindSpeaker(string who)
    {
        if (string.IsNullOrEmpty(who)) return null;
        if (who == "Cody") return Player.I != null ? Player.I.transform : null;
        if (game.boss != null && game.boss.def != null && who.StartsWith(game.boss.def.name)) return game.boss.transform;
        foreach (var n in FindObjectsByType<Npc>(FindObjectsSortMode.None)) if (n.def != null && n.def.name == who) return n.transform;
        foreach (var v in FindObjectsByType<Villager>(FindObjectsSortMode.None)) if (v.name == who || v.Label == "Hablar con " + who) return v.transform;
        return null;
    }

    void SetPortrait(string who)
    {
        portraitTarget = FindSpeaker(who);
        if (portraitTarget == null) return;
        portraitHead = FindHead(portraitTarget);
        // Altura del personaje (sin contar rótulos ni efectos), para encuadrarle la cara
        float top = portraitTarget.position.y;
        foreach (var r in portraitTarget.GetComponentsInChildren<Renderer>())
        {
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
            if (r.GetComponent<TextMesh>() != null || r.bounds.size.sqrMagnitude > 300f) continue;
            top = Mathf.Max(top, r.bounds.max.y);
        }
        portraitHeight = Mathf.Clamp(top - portraitTarget.position.y, 1.4f, 9f);
        if (portraitCam == null)
        {
            portraitTex = new RenderTexture(256, 256, 16);
            portraitTex.antiAliasing = 2;
            var go = new GameObject("Cámara de retrato");
            portraitCam = go.AddComponent<Camera>();
            portraitCam.clearFlags = CameraClearFlags.SolidColor;
            portraitCam.backgroundColor = new Color(0.1f, 0.14f, 0.24f, 1f);
            portraitCam.cullingMask = ~(1 << 5);
            portraitCam.fieldOfView = 30f;
            portraitCam.nearClipPlane = 0.2f;
            portraitCam.farClipPlane = 40f;
            portraitCam.targetTexture = portraitTex;
            portraitCam.enabled = false;
            portraitImg.texture = portraitTex;
        }
    }

    void UpdatePortrait()
    {
        bool show = DialogueActive && portraitTarget != null && portraitCam != null;
        if (portraitImg != null && portraitImg.enabled != show) portraitImg.enabled = show;
        if (dialogInitial != null && dialogInitial.enabled == show) dialogInitial.enabled = !show;
        if (portraitCam == null) return;
        if (portraitCam.enabled != show) portraitCam.enabled = show;
        if (!show) return;
        // De frente y un poco de lado, a la altura de la cara
        float h = portraitHeight;
        Vector3 focus = portraitTarget.position + Vector3.up * h * 0.78f;
        float dist = h * 1.25f + 0.7f;
        if (portraitHead != null)
        {
            // Con la cabeza localizada, el encuadre es de cara y hombros
            h = Mathf.Clamp(portraitHead.position.y - portraitTarget.position.y, 1f, 8f);
            focus = portraitHead.position + Vector3.up * h * 0.1f;
            dist = h * 0.85f + 0.9f;
        }
        Vector3 fwd = portraitTarget.forward, side = portraitTarget.right;
        portraitCam.transform.position = focus + (fwd * 0.92f + side * 0.38f).normalized * dist + Vector3.up * h * 0.05f;
        portraitCam.transform.LookAt(focus);
    }

    /// <summary>Diálogo con voz grabada: la clave va primero (cómodo cuando el final es una función larga).</summary>
    public void DialogueV(string voice, string who, Color color, string[] text, Action done) { Dialogue(who, color, text, done, voice); }

    public void Dialogue(string who, Color color, string[] text, Action done, string voice = null)
    {
        if (text == null || text.Length == 0 || Autopilot) { if (done != null) done(); return; }
        if (DialogueActive)
        {
            // Encadenar después del diálogo actual
            var prevDone = dialogDone;
            dialogDone = () => { if (prevDone != null) prevDone(); Dialogue(who, color, text, done, voice); };
            return;
        }
        speaker = who;
        speakerColor = color;
        lines = text;
        lineIndex = 0;
        dialogDone = done;
        voiceKey = voice;
        dialogRoot.SetActive(true);
        if (emotePanel != null) emotePanel.SetActive(false);
        ShowLine();
    }

    void ShowLine()
    {
        string line = lines[lineIndex];
        string who = speaker;
        Color c = speakerColor;
        const string lordTag = "[Transmisión de Lord Downtime] ";
        if (line.StartsWith(lordTag))
        {
            line = line.Substring(lordTag.Length);
            who = "Lord Downtime (transmisión)";
            c = new Color(0.6f, 0.1f, 0.2f);
        }
        else if (speaker != "Cody" && speaker != "Nubaria" && (line.StartsWith("¡Soy un COCODRILO") || line.StartsWith("¿Dónde estoy")))
        {
            who = "Cody";
            c = Cody.Skin;
        }
        dialogName.text = who;
        // Color de quien habla: ni tan oscuro que no se vea ni tan claro que tape el texto blanco
        float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
        Color tone = lum < 0.25f ? Color.Lerp(c, Color.white, 0.3f) : lum > 0.7f ? c * 0.7f : c * 0.9f;
        tone.a = 1f;
        dialogTag.color = tone;
        dialogTop.color = Color.Lerp(tone, Color.white, 0.25f);
        dialogRing.color = Color.Lerp(tone, Color.white, 0.2f);
        dialogInitial.text = string.IsNullOrEmpty(who) ? "" : who.Substring(0, 1).ToUpper();
        SetPortrait(who);
        dialogProgress.text = (lineIndex + 1) + " / " + lines.Length;
        if (lineIndex == 0) dialogOpenT = 0f;
        typeT = 0f;
        currentLine = line;
        dialogText.text = "";
        // La narración de la escena es un solo audio: cada línea empieza en su parte proporcional.
        if (lineIndex == 0 && AudioFx.Voice(voiceKey != null ? voiceKey + "_0" : null))
        {
            voiced = true;
            lineStarts = new float[lines.Length + 1];
            int total = 0;
            foreach (var l in lines) total += l.Length;
            int acc = 0;
            for (int k = 0; k < lines.Length; k++) { lineStarts[k] = AudioFx.VoiceLength * acc / Mathf.Max(1, total); acc += lines[k].Length; }
            lineStarts[lines.Length] = AudioFx.VoiceLength;
        }
        else if (lineIndex == 0) voiced = false;
        if (voiced && lineIndex > 0 && AudioFx.VoicePlaying && Mathf.Abs(AudioFx.VoiceTime - lineStarts[lineIndex]) > 0.6f) AudioFx.VoiceTime = lineStarts[lineIndex];
        babblePitch = BabblePitch(who);
    }

    float babblePitch = 1f;
    int babbleChars;

    static float BabblePitch(string who)
    {
        if (who.StartsWith("Lord")) return 0.55f;
        if (who == "Cody") return 1.35f;
        int h = 0;
        foreach (char ch in who) h = h * 31 + ch;
        return 0.8f + (Mathf.Abs(h) % 50) / 100f;
    }

    string currentLine = "";
    bool voiced;
    float[] lineStarts;

    void UpdateDialogue()
    {
        // Con voz, el texto se escribe al ritmo de la narración y la voz se detiene al final de cada línea hasta que el jugador toque.
        if (voiced && lineStarts != null && AudioFx.VoicePlaying && lineIndex + 1 < lineStarts.Length)
        {
            float end = lineStarts[lineIndex + 1];
            if (AudioFx.VoiceTime >= end - 0.05f && lineIndex + 1 < lines.Length) AudioFx.PauseVoice(true);
        }
        // Entrada con rebote, barras de voz al hablar y flecha que invita a continuar
        dialogOpenT = Mathf.Min(1f, dialogOpenT + Time.unscaledDeltaTime * 5f);
        float eo = 1f - Mathf.Pow(1f - dialogOpenT, 3f);
        dialogPanel.localScale = new Vector3(0.95f + 0.05f * eo, 0.7f + 0.3f * eo, 1f);
        bool typing = dialogText.text.Length < currentLine.Length;
        bool talking = typing || (voiced && AudioFx.VoicePlaying && !AudioFx.VoicePaused);
        float ut = Time.unscaledTime;
        for (int i = 0; i < dialogBars.Length; i++)
        {
            float hBar = talking ? 12f + 34f * Mathf.Abs(Mathf.Sin(ut * (7f + i * 1.3f) + i * 1.7f)) : 8f;
            var sd = dialogBars[i].sizeDelta;
            dialogBars[i].sizeDelta = new Vector2(7f, Mathf.Lerp(sd.y, hBar, Time.unscaledDeltaTime * 18f));
        }
        dialogRingRect.localScale = Vector3.one * (talking ? 1f + 0.025f * Mathf.Sin(ut * 9f) : 1f);
        dialogArrow.gameObject.SetActive(!typing);
        dialogArrow.anchoredPosition = new Vector2(-40f, 32f + Mathf.Sin(ut * 6f) * 6f);
        if (dialogText.text.Length >= currentLine.Length) return;
        typeT += Time.unscaledDeltaTime * 55f;
        int n = Mathf.Min(currentLine.Length, Mathf.FloorToInt(typeT));
        int prev = dialogText.text.Length;
        dialogText.text = currentLine.Substring(0, n);
        // Sin voz grabada: balbuceo al ritmo del texto
        if (!voiced)
            for (int k = prev; k < n; k++)
                if (char.IsLetter(currentLine[k]) && ++babbleChars % 3 == 0) AudioFx.Babble(babblePitch);
    }

    void NextLine()
    {
        if (dialogText.text.Length < currentLine.Length)
        {
            dialogText.text = currentLine;
            return;
        }
        lineIndex++;
        if (lineIndex < lines.Length)
        {
            if (voiced) { AudioFx.PauseVoice(false); AudioFx.VoiceTime = lineStarts[lineIndex]; }
            ShowLine();
            return;
        }
        EndDialogue();
    }

    void SkipDialogue()
    {
        if (!DialogueActive || lines == null) return;
        lineIndex = lines.Length;
        EndDialogue();
    }

    void EndDialogue()
    {
        AudioFx.StopVoice();
        dialogRoot.SetActive(false);
        var d = dialogDone;
        dialogDone = null;
        if (d != null) d();
    }

    // ================================================================== Modales

    void BuildModal()
    {
        var dim = UIFactory.Box(modalCanvas.transform, "Modal", new Color(0, 0, 0, 0.6f));
        UIFactory.Stretch(dim.rectTransform);
        modalRoot = dim.gameObject;
        modalRoot.SetActive(false);
    }

    /// <summary>La ventana abierta es un menú que se puede cerrar sin perder nada (no un examen ni una confirmación).</summary>
    public bool ModalClosable { get; private set; }

    RectTransform OpenModal(string title, float w = 1500, float h = 900, bool closable = true)
    {
        ModalClosable = closable;
        showingTitle = false;
        if (modalPanel != null) Destroy(modalPanel.gameObject);
        modalRoot.SetActive(true);
        if (emotePanel != null) emotePanel.SetActive(false);
        modalRoot.GetComponent<Image>().color = new Color(0, 0, 0, 0.6f);
        var panel = UIFactory.Box(modalRoot.transform, "Panel", PanelSolid);
        panel.sprite = Icons.Rounded;
        panel.type = Image.Type.Sliced;
        UIFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
        panel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        modalPanel = panel.rectTransform;
        var border = panel.gameObject.AddComponent<Outline>();
        border.effectColor = new Color(1f, 0.75f, 0.3f, 0.6f);
        border.effectDistance = new Vector2(3, -3);
        var t = Txt(panel.transform, title, 44, TextAnchor.MiddleLeft, Gold, 0.03f, 1f - 90f / h, 0.8f, 1f - 10f / h, true);
        t.gameObject.AddComponent<Outline>().effectColor = new Color(0.3f, 0.15f, 0f);
        if (closable)
        {
            Text l;
            var close = UIFactory.Btn(panel.transform, "Cerrar", 28, new Color(0.35f, 0.35f, 0.42f), CloseModal, out l);
            UIFactory.Place(close.image.rectTransform, new Vector2(1, 1), new Vector2(-20, -18), new Vector2(170, 64));
        }
        var content = UIFactory.Rect(panel.transform, "Content");
        content.anchorMin = new Vector2(0, 0);
        content.anchorMax = new Vector2(1, 1);
        content.offsetMin = new Vector2(30, 24);
        content.offsetMax = new Vector2(-30, -100);
        return content;
    }

    public void CloseModal()
    {
        if (previewCam != null) previewCam.enabled = false;
        if (modalPanel != null) Destroy(modalPanel.gameObject);
        modalPanel = null;
        modalRoot.SetActive(false);
        // Si la ventana se abrió desde la pantalla de título (ranking, ajustes, inventario...), volver al título
        if (titleReopen != null && !showingTitle) titleReopen();
    }

    Action titleReopen;
    bool showingTitle;

    /// <summary>La partida empezó: el título ya no debe volver a aparecer al cerrar ventanas.</summary>
    public void ForgetTitle()
    {
        bool wasShowing = showingTitle && titleReopen != null;
        titleReopen = null;
        showingTitle = false;
        if (wasShowing && ModalOpen) CloseModal();
    }

    Button AddButton(RectTransform parent, string label, Color c, float x0, float y0, float x1, float y1, Action a, int size = 30)
    {
        Text l;
        var b = UIFactory.Btn(parent, label, size, c, () => a(), out l);
        UIFactory.SetAnchors(b.image.rectTransform, x0, y0, x1, y1);
        return b;
    }

    /// <summary>Lista desplazable con filas de altura fija. Devuelve el contenedor de filas.</summary>
    RectTransform ScrollList(RectTransform parent, float x0, float y0, float x1, float y1, int rows, float rowHeight)
    {
        var view = UIFactory.Box(parent, "Scroll", new Color(1, 1, 1, 0.03f));
        UIFactory.SetAnchors(view.rectTransform, x0, y0, x1, y1);
        view.gameObject.AddComponent<RectMask2D>();
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;
        var content = UIFactory.Rect(view.transform, "Rows");
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.sizeDelta = new Vector2(0, rows * rowHeight);
        scroll.content = content;
        scroll.viewport = view.rectTransform;
        return content;
    }

    RectTransform Row(RectTransform rows, int i, float h, Color bg)
    {
        var r = UIFactory.Box(rows, "Row", new Color(bg.r, bg.g, bg.b, Mathf.Max(bg.a, 0.1f) + 0.08f));
        r.sprite = Icons.Rounded;
        r.type = Image.Type.Sliced;
        r.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 1f, 1f, 0.08f);
        var rt = r.rectTransform;
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.anchoredPosition = new Vector2(0, -i * h);
        rt.sizeDelta = new Vector2(0, h - 8);
        return rt;
    }

    public void Notice(string title, string body, Action done)
    {
        if (Autopilot) { if (done != null) done(); return; }
        var c = OpenModal(title, 1200, 640, false);
        Txt(c, body, 32, TextAnchor.MiddleCenter, Color.white, 0.03f, 0.25f, 0.97f, 0.98f);
        AddButton(c, "Continuar", Story.AwsOrange, 0.35f, 0f, 0.65f, 0.18f, () => { CloseModal(); if (done != null) done(); });
    }

    public void Confirm(string title, string body, string yes, string no, Action onYes, Action onNo = null)
    {
        if (Autopilot) { onYes(); return; }
        var c = OpenModal(title, 1200, 640, false);
        Txt(c, body, 30, TextAnchor.MiddleCenter, Color.white, 0.03f, 0.25f, 0.97f, 0.98f);
        AddButton(c, yes, Story.AwsOrange, 0.18f, 0f, 0.48f, 0.18f, () => { CloseModal(); onYes(); });
        AddButton(c, no, new Color(0.35f, 0.35f, 0.42f), 0.52f, 0f, 0.82f, 0.18f, () => { CloseModal(); if (onNo != null) onNo(); });
    }

    // ------------------------------------------------------------------ Guía: qué hay que hacer ahora

    /// <summary>Ventana «¿Qué hago ahora?»: la misión que sigues explicada paso a paso, con accesos al mapa y a las misiones.</summary>
    public void ShowGuide()
    {
        if (game.Paused || game.CinematicActive) return;
        var c = OpenModal("¿Qué hago ahora?", 1400, 800);
        bool side = game.Tracked >= 0;
        Vector3 to = game.TrackTarget - game.player.transform.position;
        to.y = 0f;
        var card = UIFactory.Area(c, "Misión", new Color(1f, 1f, 1f, 0.07f), 0f, 0.72f, 1f, 1f);
        card.sprite = Icons.Rounded;
        card.type = Image.Type.Sliced;
        IconTile(card.transform, "diamond", side ? new Color(0.3f, 0.6f, 0.95f) : Story.AwsOrange, 0.012f, 0.16f, 0.085f, 0.84f);
        Txt(card.transform, (side ? "MISIÓN SECUNDARIA" : "HISTORIA PRINCIPAL") + (game.TrackDone ? "" : "  ·  a " + Mathf.RoundToInt(to.magnitude) + " m"), 21, TextAnchor.MiddleLeft,
            side ? new Color(0.55f, 0.85f, 1f) : Gold, 0.1f, 0.66f, 0.98f, 0.94f, true);
        Txt(card.transform, game.TrackTitle, 34, TextAnchor.MiddleLeft, Color.white, 0.1f, 0.34f, 0.98f, 0.7f, true);
        var desc = Txt(card.transform, game.TrackDesc, 23, TextAnchor.MiddleLeft, new Color(0.85f, 0.9f, 1f), 0.1f, 0.04f, 0.98f, 0.36f);
        desc.resizeTextForBestFit = true; desc.resizeTextMinSize = 15; desc.resizeTextMaxSize = 23;
        Txt(c, "PASO A PASO", 22, TextAnchor.MiddleLeft, Gold, 0.01f, 0.63f, 0.5f, 0.7f, true);
        var steps = Txt(c, game.TrackSteps, 28, TextAnchor.UpperLeft, Color.white, 0.01f, 0.2f, 0.99f, 0.63f);
        steps.lineSpacing = 1.15f;
        steps.resizeTextForBestFit = true; steps.resizeTextMinSize = 18; steps.resizeTextMaxSize = 28;
        AddButton(c, "Ver en el mapa", new Color(0.25f, 0.45f, 0.85f), 0.02f, 0f, 0.32f, 0.14f, () => OpenMenu(1), 28);
        AddButton(c, "Mis misiones", new Color(0.3f, 0.32f, 0.42f), 0.35f, 0f, 0.65f, 0.14f, () => OpenMenu(0), 28);
        AddButton(c, "Entendido", Story.AwsOrange, 0.68f, 0f, 0.98f, 0.14f, CloseModal, 28);
    }

    // ------------------------------------------------------------------ Coliseo

    /// <summary>Ventana del Coliseo: a quién puedes retar y por cuántos créditos.</summary>
    public void OpenColiseum()
    {
        var s = game.save;
        var c = OpenModal("Coliseo de Nubaria", 1500, 900);
        var how = Txt(c, "<color=#FFC860><b>Cómo retar:</b></color>  1) Los dos jugadores entran al coliseo, en la misma sala.  2) Toca la apuesta (25, 50 o 100 ¢) junto al nombre de tu rival.  " +
               "3) A tu rival le sale el aviso y toca Aceptar: empieza la cuenta atrás.\n" +
               "<color=#FFC860><b>Reglas:</b></color>  cada uno pone la apuesta y el ganador se lleva las dos. Los dos luchan con 100 puntos de vida y cada golpe quita lo mismo sea cual sea el nivel. " +
               "Gana quien deja al rival sin vida, o quien tenga más al acabar los 2 minutos. Rodar esquiva los golpes. Salir de la arena o desconectarse es rendirse.",
            24, TextAnchor.UpperLeft, new Color(0.9f, 0.93f, 1f), 0f, 0.74f, 1f, 1f);
        how.supportRichText = true;
        how.resizeTextForBestFit = true; how.resizeTextMinSize = 16; how.resizeTextMaxSize = 24;
        var rec = UIFactory.Area(c, "Marcador", new Color(1f, 1f, 1f, 0.07f), 0f, 0.62f, 1f, 0.72f);
        rec.sprite = Icons.Rounded;
        rec.type = Image.Type.Sliced;
        Txt(rec.transform, "Tus duelos:  " + s.duelWins + " ganados  ·  " + s.duelLosses + " perdidos", 26, TextAnchor.MiddleLeft, Gold, 0.02f, 0f, 0.6f, 1f, true);
        Txt(rec.transform, "Tienes " + s.credits + " créditos", 26, TextAnchor.MiddleRight, Color.white, 0.6f, 0f, 0.98f, 1f);

        var players = new List<RemotePlayer>();
        if (Net.I != null) foreach (var rp in Net.I.Players) if (rp != null) players.Add(rp);
        if (players.Count == 0)
        {
            Txt(c, "No hay más jugadores en tu sala" + (Net.I != null && Net.I.IsConnected ? " (" + Net.I.Room + ")" : "") + ".\n\nPara un duelo hacen falta dos jugadores en la misma sala y dentro del coliseo. " +
                   "Invita a alguien o cambia de sala desde el menú de salas.", 28, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.8f), 0.08f, 0.1f, 0.92f, 0.58f);
            return;
        }
        Vector3 me = game.player.transform.position;
        players.Sort((a, b) => (a.transform.position - me).sqrMagnitude.CompareTo((b.transform.position - me).sqrMagnitude));
        var rows = ScrollList(c, 0, 0, 1, 0.6f, players.Count, 122);
        for (int i = 0; i < players.Count; i++)
        {
            var rp = players[i];
            bool inside = Duel.InArena(rp.transform.position, 3f);
            var r = Row(rows, i, 122, inside ? new Color(0.3f, 0.9f, 0.4f, 0.12f) : new Color(1, 1, 1, 0.05f));
            IconTile(r, "user", inside ? new Color(0.2f, 0.65f, 0.45f) : new Color(0.35f, 0.38f, 0.45f), 0.012f, 0.14f, 0.08f, 0.86f);
            Txt(r, rp.PlayerName + "  ·  nivel " + rp.Level, 30, TextAnchor.MiddleLeft, Color.white, 0.1f, 0.5f, 0.55f, 0.95f, true);
            Txt(r, inside ? "Dentro del coliseo: puedes retarle" : "A " + Mathf.RoundToInt(Vector3.Distance(rp.transform.position, me)) + " m: tiene que entrar al coliseo",
                22, TextAnchor.MiddleLeft, inside ? new Color(0.6f, 1f, 0.7f) : new Color(1f, 0.8f, 0.6f), 0.1f, 0.08f, 0.55f, 0.5f);
            for (int k = 0; k < Duel.Stakes.Length; k++)
            {
                int stake = Duel.Stakes[k];
                bool can = inside && s.credits >= stake;
                var target = rp;
                AddButton(r, stake + " ¢", can ? Story.AwsOrange : new Color(0.3f, 0.3f, 0.36f), 0.56f + k * 0.145f, 0.16f, 0.69f + k * 0.145f, 0.84f,
                    () => { if (Duel.I.WhyNot(target, stake) == null) CloseModal(); Duel.I.Ask(target, stake); }, 28);
            }
        }
    }

    RectTransform duelHud, duelMine, duelTheirs;
    Text duelMe, duelRival, duelCenter;

    /// <summary>Marcador del duelo, arriba en el centro: tu vida, la del rival, el tiempo y la apuesta.</summary>
    public void DuelHud(bool show, string me, string rival, float mine, float theirs, string center)
    {
        if (duelHud == null)
        {
            if (!show) return;
            var bg = UIFactory.Box(hudRoot.transform, "Duelo", new Color(0.05f, 0.06f, 0.12f, 0.78f));
            bg.sprite = Icons.Rounded;
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = false;
            UIFactory.Place(bg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -22), new Vector2(860, 118));
            bg.rectTransform.pivot = new Vector2(0.5f, 1f);
            duelHud = bg.rectTransform;
            duelMe = Txt(duelHud, "", 24, TextAnchor.MiddleLeft, new Color(0.6f, 1f, 0.75f), 0.03f, 0.52f, 0.4f, 0.95f, true);
            duelRival = Txt(duelHud, "", 24, TextAnchor.MiddleRight, new Color(1f, 0.6f, 0.55f), 0.6f, 0.52f, 0.97f, 0.95f, true);
            duelCenter = Txt(duelHud, "", 26, TextAnchor.MiddleCenter, Gold, 0.4f, 0.04f, 0.6f, 0.96f, true);
            UIFactory.Area(duelHud, "FondoA", new Color(0, 0, 0, 0.55f), 0.03f, 0.16f, 0.4f, 0.42f);
            UIFactory.Area(duelHud, "FondoB", new Color(0, 0, 0, 0.55f), 0.6f, 0.16f, 0.97f, 0.42f);
            duelMine = UIFactory.Area(duelHud, "VidaA", new Color(0.3f, 0.9f, 0.5f), 0.03f, 0.16f, 0.4f, 0.42f).rectTransform;
            duelTheirs = UIFactory.Area(duelHud, "VidaB", new Color(0.95f, 0.35f, 0.3f), 0.6f, 0.16f, 0.97f, 0.42f).rectTransform;
        }
        duelHud.gameObject.SetActive(show);
        if (!show) return;
        duelMe.text = me + "  " + Mathf.CeilToInt(mine * 100f);
        duelRival.text = Mathf.CeilToInt(theirs * 100f) + "  " + rival;
        duelCenter.text = center;
        duelMine.anchorMax = new Vector2(0.03f + 0.37f * Mathf.Clamp01(mine), 0.42f);
        duelTheirs.anchorMin = new Vector2(0.97f - 0.37f * Mathf.Clamp01(theirs), 0.16f);
    }

    public void ShowDeath(Action respawn)
    {
        var c = OpenModal("Instancia terminada", 1100, 560, false);
        Txt(c, "Cody ha caído... pero ningún dato se pierde si tienes copias de seguridad.\n\nRestaurando desde el último Snapshot en la torre Route 53 más cercana.", 30,
            TextAnchor.MiddleCenter, Color.white, 0.03f, 0.25f, 0.97f, 0.98f);
        AddButton(c, "Restaurar desde Snapshot", new Color(0.3f, 0.6f, 0.95f), 0.25f, 0f, 0.75f, 0.2f, () => { CloseModal(); respawn(); });
    }

    // ------------------------------------------------------------------ Diagrama

    /// <summary>Ventana de un fragmento de código: servicio, código resaltado, explicación y su diagrama.</summary>
    public void ShowScroll(CodeScrolls.Scroll sc, Action done)
    {
        if (Autopilot) { if (done != null) done(); return; }
        var c = OpenModal(sc.title, 1600, 920, false);
        var tile = UIFactory.Box(c, "Servicio", sc.color);
        tile.sprite = Icons.RoundedSmall;
        tile.type = Image.Type.Sliced;
        UIFactory.SetAnchors(tile.rectTransform, 0.02f, 0.86f, 0.07f, 0.98f);
        tile.preserveAspect = true;
        var ic = UIFactory.Box(tile.transform, "Icono", Color.white);
        ic.sprite = Icons.Get(sc.icon);
        ic.preserveAspect = true;
        UIFactory.SetAnchors(ic.rectTransform, 0.15f, 0.15f, 0.85f, 0.85f);
        Txt(c, sc.service + "  ·  " + sc.language, 28, TextAnchor.MiddleLeft, Gold, 0.09f, 0.86f, 0.9f, 0.98f, true);
        var code = UIFactory.Box(c, "Codigo", new Color(0.06f, 0.08f, 0.12f, 1f));
        code.sprite = Icons.RoundedSmall;
        code.type = Image.Type.Sliced;
        UIFactory.SetAnchors(code.rectTransform, 0.02f, 0.36f, 0.98f, 0.84f);
        code.gameObject.AddComponent<Outline>().effectColor = new Color(sc.color.r, sc.color.g, sc.color.b, 0.6f);
        var ct = Txt(code.transform, CodeScrolls.Highlight(sc.code), 26, TextAnchor.UpperLeft, new Color(0.78f, 0.92f, 1f), 0.03f, 0.04f, 0.97f, 0.96f);
        ct.supportRichText = true;
        ct.lineSpacing = 1.1f;
        Txt(c, sc.explanation, 26, TextAnchor.UpperLeft, Color.white, 0.02f, 0.13f, 0.98f, 0.34f);
        var diagram = sc.diagram >= 0 ? Story.ServiceDiagrams[sc.diagram] : Story.GameArchitecture;
        AddButton(c, "Ver diagrama del servicio", new Color(0.25f, 0.45f, 0.85f), 0.2f, 0f, 0.48f, 0.11f, () => ShowDiagram(diagram, done));
        AddButton(c, "Continuar", Story.AwsOrange, 0.52f, 0f, 0.8f, 0.11f, () => { CloseModal(); if (done != null) done(); });
    }

    /// <summary>
    /// Lección interactiva de un servicio: el diagrama se revela flecha a flecha con los datos en movimiento
    /// y una explicación por paso; al final hay una pregunta que se responde tocando el diagrama.
    /// </summary>
    public void ShowLesson(int service, Action done, string endLabel = "Ir a la Prueba de Certificación")
    {
        if (Autopilot) { if (done != null) done(); return; }
        var lesson = Lessons.All[service];
        var d = Story.ServiceDiagrams[service];
        var c = OpenModal("Cómo funciona " + d.title, 1700, 980, false);
        var area = UIFactory.Box(c, "Area", new Color(0.03f, 0.05f, 0.09f, 0.9f));
        area.rectTransform.anchorMin = area.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        area.rectTransform.pivot = new Vector2(0.5f, 1f);
        area.rectTransform.anchoredPosition = Vector2.zero;
        area.rectTransform.sizeDelta = new Vector2(1580, 600);
        DiagramUI.Draw(area.rectTransform, d, 1580, 600);
        var parts = area.GetComponent<DiagramParts>();
        var flow = area.GetComponent<DiagramFlow>();

        var stepLabel = Txt(c, "", 22, TextAnchor.MiddleLeft, Gold, 0.03f, 0.25f, 0.6f, 0.3f, true);
        var text = Txt(c, "", 28, TextAnchor.UpperLeft, Color.white, 0.03f, 0.12f, 0.97f, 0.25f);
        text.resizeTextForBestFit = true; text.resizeTextMinSize = 18; text.resizeTextMaxSize = 28;
        int total = parts.edges.Count + 2;   // visión general + un paso por flecha + pregunta
        int step = 0, wrong = 0;
        bool solved = false;
        // En la pregunta final se responde tocando el diagrama: un rótulo lo dice y las cajas laten para que se vea que se tocan
        var tapHint = Txt(area.transform, "TOCA EN EL DIAGRAMA LA CAJA CORRECTA", 30, TextAnchor.MiddleCenter, new Color(1f, 0.87f, 0.35f), 0.15f, 0.89f, 0.85f, 0.995f, true);
        tapHint.raycastTarget = false;
        tapHint.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
        tapHint.gameObject.AddComponent<TapPulse>().amount = 0.035f;
        tapHint.gameObject.SetActive(false);
        GameObject clue = null;
        Button prev = null, next = null;
        Action refresh = null;
        refresh = () =>
        {
            bool question = step == total - 1;
            parts.Reveal(question ? parts.edges.Count - 1 : step - 1);
            flow.Focus = question ? -1 : step == 0 ? -2 : step - 1;
            stepLabel.text = question ? "PONTE A PRUEBA  ·  RESPONDE TOCANDO UNA CAJA DEL DIAGRAMA" : step == 0 ? "VISIÓN GENERAL  ·  TOCA «SIGUIENTE PASO»" : "PASO " + step + " DE " + parts.edges.Count;
            tapHint.gameObject.SetActive(question && !solved);
            if (clue != null && (!question || solved)) { Destroy(clue); clue = null; }
            foreach (var node in parts.nodes)
            {
                var beat = node.GetComponent<TapPulse>();
                if (beat == null) beat = node.gameObject.AddComponent<TapPulse>();
                beat.enabled = question && !solved;
            }
            if (!question) text.text = step == 0 ? lesson.intro : lesson.steps[Mathf.Min(step - 1, lesson.steps.Length - 1)];
            else if (!solved) text.text = lesson.question;
            prev.gameObject.SetActive(step > 0 && !solved);
            next.gameObject.SetActive(!question || solved);
            next.GetComponentInChildren<Text>().text = solved ? endLabel : step == total - 2 ? "Ponte a prueba" : "Siguiente paso";
            parts.onNode = !question || solved ? null : (Action<int>)(i =>
            {
                if (i == lesson.answer)
                {
                    solved = true;
                    AudioFx.Correct();
                    text.text = "<color=#7CFFA0>¡Correcto!</color> " + lesson.why;
                    var ok = UIFactory.Box(area.transform, "Acierto", new Color(0.3f, 1f, 0.5f, 0.9f));
                    ok.sprite = Icons.Get("ring");
                    ok.raycastTarget = false;
                    ok.rectTransform.anchorMin = ok.rectTransform.anchorMax = Vector2.zero;
                    ok.rectTransform.anchoredPosition = parts.positions[i] + new Vector2(0, 12f);
                    ok.rectTransform.sizeDelta = new Vector2(150, 150);
                    ok.gameObject.AddComponent<MapPulse>();
                    refresh();
                }
                else
                {
                    AudioFx.Wrong();
                    wrong++;
                    text.text = "<color=#FF9A7A>Casi.</color> Ese es «" + d.nodes[i].Replace("\n", " ") + "». " + lesson.question;
                    if (wrong >= 2)
                    {
                        // A la segunda, una pista: un aro amarillo sobre la caja correcta
                        text.text += "  <color=#FFD866>Pista: es la caja marcada con el aro amarillo.</color>";
                        if (clue == null)
                        {
                            var ring = UIFactory.Box(area.transform, "Pista", new Color(1f, 0.85f, 0.3f, 0.95f));
                            ring.sprite = Icons.Get("ring");
                            ring.raycastTarget = false;
                            ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = Vector2.zero;
                            ring.rectTransform.anchoredPosition = parts.positions[lesson.answer] + new Vector2(0, 12f);
                            ring.rectTransform.sizeDelta = new Vector2(170, 170);
                            ring.gameObject.AddComponent<MapPulse>();
                            clue = ring.gameObject;
                        }
                    }
                }
            });
        };
        text.supportRichText = true;
        prev = AddButton(c, "Paso anterior", new Color(0.3f, 0.32f, 0.42f), 0.1f, 0f, 0.36f, 0.11f, () => { step = Mathf.Max(0, step - 1); AudioFx.Click(); refresh(); }, 28);
        next = AddButton(c, "Siguiente paso", Story.AwsOrange, 0.5f, 0f, 0.9f, 0.11f, () =>
        {
            if (solved) { CloseModal(); if (done != null) done(); return; }
            step = Mathf.Min(total - 1, step + 1);
            AudioFx.Play("idea", 0.4f);
            refresh();
        }, 28);
        refresh();
    }

    public void ShowDiagram(DiagramDef d, Action done)
    {
        if (Autopilot) { if (done != null) done(); return; }
        var c = OpenModal(d.title, 1700, 980, false);
        var area = UIFactory.Box(c, "Area", new Color(0.03f, 0.05f, 0.09f, 0.9f));
        area.rectTransform.anchorMin = area.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        area.rectTransform.pivot = new Vector2(0.5f, 1f);
        area.rectTransform.anchoredPosition = Vector2.zero;
        area.rectTransform.sizeDelta = new Vector2(1580, 620);
        DiagramUI.Draw(area.rectTransform, d, 1580, 620);
        var cap = Txt(c, d.caption, 28, TextAnchor.MiddleCenter, Color.white, 0.03f, 0.12f, 0.97f, 0.25f);
        cap.resizeTextForBestFit = true; cap.resizeTextMinSize = 18; cap.resizeTextMaxSize = 28;
        AddButton(c, "Continuar", Story.AwsOrange, 0.38f, 0f, 0.62f, 0.1f, () => { CloseModal(); if (done != null) done(); });
    }

    // ------------------------------------------------------------------ Examen

    public void Quiz(string title, List<Question> questions, int needed, Action<bool, int> done)
    {
        if (Autopilot) { done(true, questions.Count); return; }
        int index = 0, score = 0;
        Action show = null;
        show = () =>
        {
            var q = questions[index];
            var c = OpenModal(title + "   (" + (index + 1) + "/" + questions.Count + ")", 1600, 920, false);
            Txt(c, q.text, 40, TextAnchor.MiddleCenter, Color.white, 0.03f, 0.7f, 0.97f, 0.98f, true);
            var order = new List<int> { 0, 1, 2, 3 };
            for (int i = 3; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); int t = order[i]; order[i] = order[j]; order[j] = t; }
            for (int i = 0; i < 4; i++)
            {
                int opt = order[i];
                float x = (i % 2) * 0.5f, y = i < 2 ? 0.36f : 0.02f;
                AddButton(c, q.options[opt], new Color(0.18f, 0.32f, 0.6f), x + 0.01f, y, x + 0.49f, y + 0.31f, () =>
                {
                    bool right = opt == q.correct;
                    if (right) { score++; AudioFx.Correct(); } else AudioFx.Wrong();
                    var f = OpenModal(right ? "¡Correcto!" : "Incorrecto", 1400, 700, false);
                    Txt(f, (right ? "" : "La respuesta era: " + q.options[q.correct] + "\n\n") + q.explain, 34, TextAnchor.MiddleCenter,
                        right ? new Color(0.6f, 1f, 0.65f) : new Color(1f, 0.75f, 0.7f), 0.03f, 0.22f, 0.97f, 0.98f);
                    AddButton(f, "Siguiente", Story.AwsOrange, 0.35f, 0f, 0.65f, 0.17f, () =>
                    {
                        index++;
                        if (index < questions.Count) show();
                        else
                        {
                            bool passed = score >= needed;
                            var r = OpenModal(passed ? "¡Certificación superada!" : "No superada", 1200, 620, false);
                            Txt(r, score + " de " + questions.Count + " respuestas correctas.\n" + (passed ? "¡Excelente trabajo, Cody!" : "Necesitabas " + needed + ". ¡Repasa e inténtalo otra vez!"),
                                36, TextAnchor.MiddleCenter, Color.white, 0.03f, 0.25f, 0.97f, 0.98f);
                            if (passed) AudioFx.Victory(); else AudioFx.Defeat();
                            AddButton(r, "Continuar", Story.AwsOrange, 0.35f, 0f, 0.65f, 0.2f, () => { CloseModal(); done(passed, score); });
                        }
                    });
                }, 30);
            }
        };
        show();
    }

    // ------------------------------------------------------------------ Tienda, viaje y gremio

    public void OpenShop() { OpenShop(null, true); }

    /// <summary>Tienda: cada botón dice si se puede comprar y, si no, por qué; y abajo queda escrito lo último que pasó.</summary>
    void OpenShop(string note, bool good)
    {
        var s = game.save;
        var c = OpenModal("Tienda de Don Billing   ·   ¢ " + s.credits);
        var rows = ScrollList(c, 0f, 0.1f, 1f, 1f, Story.Shop.Length, 130);
        for (int i = 0; i < Story.Shop.Length; i++)
        {
            var item = Story.Shop[i];
            var r = Row(rows, i, 130, new Color(1, 1, 1, 0.06f));
            string have = item.id == "snapshot" ? "  ·  tienes " + s.potions : item.id == "ammo" ? "  ·  tienes " + s.ammo : "";
            Txt(r, item.name, 34, TextAnchor.MiddleLeft, Color.white, 0.02f, 0.5f, 0.7f, 0.95f, true);
            Txt(r, item.description + have, 26, TextAnchor.MiddleLeft, new Color(0.8f, 0.85f, 0.95f), 0.02f, 0.05f, 0.7f, 0.5f);
            string block = game.BuyBlock(item);
            if (block == null)
                AddButton(r, "Comprar  ¢" + item.price, Story.AwsOrange, 0.72f, 0.15f, 0.98f, 0.85f, () =>
                {
                    bool ok = game.Buy(item);
                    OpenShop(ok ? "Comprado: " + item.name + ". Te quedan ¢" + game.save.credits + "." : "No se pudo comprar " + item.name + ".", ok);
                });
            else
                AddButton(r, block + "\n¢" + item.price, new Color(0.27f, 0.29f, 0.36f), 0.72f, 0.15f, 0.98f, 0.85f, () =>
                {
                    AudioFx.Play("error");
                    OpenShop(item.name + ": " + block.ToLowerInvariant() + ".", false);
                }, 24);
        }
        Txt(c, note ?? "Toca «Comprar». Los créditos se ganan derrotando enemigos, abriendo cofres y con las misiones.", 26, TextAnchor.MiddleCenter,
            note == null ? new Color(0.8f, 0.85f, 0.95f) : good ? new Color(0.55f, 1f, 0.6f) : new Color(1f, 0.6f, 0.45f), 0.01f, 0f, 0.99f, 0.09f, note != null);
    }

    public void OpenTravel()
    {
        var c = OpenModal("Torres Route 53: viaje rápido");
        var rows = ScrollList(c, 0f, 0f, 1f, 1f, Story.Towers.Length, 120);
        for (int i = 0; i < Story.Towers.Length; i++)
        {
            int idx = i;
            bool on = (game.save.towers & (1 << i)) != 0;
            var r = Row(rows, i, 120, new Color(1, 1, 1, 0.06f));
            Txt(r, Story.Regions[i].name, 34, TextAnchor.MiddleLeft, on ? Color.white : new Color(1, 1, 1, 0.4f), 0.02f, 0.1f, 0.65f, 0.9f, true);
            if (on) AddButton(r, "Viajar", new Color(0.55f, 0.35f, 0.85f), 0.72f, 0.15f, 0.98f, 0.85f, () => { CloseModal(); game.TravelTo(idx); });
            else Txt(r, "Sin descubrir", 26, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.4f), 0.6f, 0.1f, 0.97f, 0.9f);
        }
    }

    public void OpenGuild()
    {
        var s = game.save;
        if (s.guild.Length == 0)
        {
            var c = OpenModal("Salón de Gremios");
            Txt(c, "Elige un gremio. Cada uno da un bono permanente y contratos con recompensas. Los rangos siguen las certificaciones de AWS.", 28,
                TextAnchor.MiddleCenter, Color.white, 0.02f, 0.82f, 0.98f, 1f);
            for (int i = 0; i < Story.Guilds.Length; i++)
            {
                var g = Story.Guilds[i];
                float x0 = i / 3f + 0.01f, x1 = (i + 1) / 3f - 0.01f;
                var card = UIFactory.Area(c, "Card", new Color(g.color.r * 0.3f, g.color.g * 0.3f, g.color.b * 0.3f, 0.95f), x0, 0.02f, x1, 0.8f);
                Txt(card.transform, g.name, 32, TextAnchor.MiddleCenter, g.color + new Color(0.3f, 0.3f, 0.3f), 0.05f, 0.72f, 0.95f, 0.97f, true);
                Txt(card.transform, "«" + g.motto + "»", 24, TextAnchor.MiddleCenter, new Color(0.9f, 0.9f, 0.95f), 0.05f, 0.45f, 0.95f, 0.7f).fontStyle = FontStyle.Italic;
                Txt(card.transform, g.bonus, 26, TextAnchor.MiddleCenter, Gold, 0.05f, 0.22f, 0.95f, 0.45f);
                string id = g.id;
                AddButton((RectTransform)card.transform, "Unirme", g.color, 0.15f, 0.03f, 0.85f, 0.18f, () => { game.JoinGuild(id); OpenGuild(); });
            }
            return;
        }
        Story.GuildDef guild = Story.Guilds[0];
        foreach (var g in Story.Guilds) if (g.id == s.guild) guild = g;
        var p = OpenModal(guild.name);
        int rank = s.GuildRank;
        string next = rank + 1 < Story.GuildRanks.Length ? "Siguiente rango: " + Story.GuildRanks[rank + 1] : "¡Rango máximo!";
        Txt(p, "Rango: " + Story.GuildRanks[rank] + "   ·   Reputación: " + s.guildXp + "\n" + next + "\nBono: " + guild.bonus, 32,
            TextAnchor.MiddleLeft, Color.white, 0.02f, 0.62f, 0.98f, 1f);
        Txt(p, "Contrato: " + game.ContractText(), 32, TextAnchor.MiddleLeft, Gold, 0.02f, 0.38f, 0.98f, 0.6f, true);
        if (s.contractKind < 0)
            AddButton(p, "Aceptar contrato", Story.AwsOrange, 0.02f, 0.05f, 0.4f, 0.25f, () => { game.TakeContract(); if (!ModalOpen || game.save.contractKind != 3) OpenGuild(); });
        else if (s.contractProgress >= s.contractGoal)
            AddButton(p, "Cobrar recompensa", new Color(0.3f, 0.75f, 0.4f), 0.02f, 0.05f, 0.4f, 0.25f, () => { game.ClaimContract(); OpenGuild(); });
        else
            AddButton(p, "Abandonar contrato", new Color(0.45f, 0.3f, 0.3f), 0.02f, 0.05f, 0.4f, 0.25f, () => { s.contractKind = -1; OpenGuild(); });
    }

    // ------------------------------------------------------------------ Menú principal

    static readonly string[] Tabs = { "Misiones", "Mapa", "Equipo", "Hechizos", "Códex", "Ranking", "Ajustes", "Taller", "Biblioteca" };

    static readonly string[] TabIcons = { "diamond", "map", "attack", "lambda", "dynamo", "ranking", "ec2", "api", "logs" };

    /// <summary>Menú principal a pantalla completa: barra lateral con iconos y contenido en tarjetas.</summary>
    public void OpenMenu(int tab)
    {
        ModalClosable = true;
        if (tab != 6) settingsScroll = 0f;
        showingTitle = false;
        if (modalPanel != null) Destroy(modalPanel.gameObject);
        modalRoot.SetActive(true);
        if (emotePanel != null) emotePanel.SetActive(false);
        modalRoot.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.07f, 0.88f);
        var panel = UIFactory.Box(modalRoot.transform, "Menu", new Color(0, 0, 0, 0));
        UIFactory.Stretch(panel.rectTransform);
        modalPanel = panel.rectTransform;

        // Barra lateral
        var side = UIFactory.Area(panel.transform, "Lateral", new Color(0f, 0f, 0f, 0.38f), 0f, 0f, 0.105f, 1f);
        var line = UIFactory.Area(side.transform, "Borde", new Color(1f, 0.78f, 0.35f, 0.35f), 0.985f, 0f, 1f, 1f);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            bool on = i == tab;
            float y = 0.94f - i * 0.104f;
            var holder = UIFactory.Rect(side.transform, "Pestaña");
            UIFactory.SetAnchors(holder, 0.08f, y - 0.094f, 0.92f, y + 0.008f);
            var circle = IconButton(holder, TabIcons[i], new Vector2(0.5f, 0.62f), new Vector2(0, 0), 68,
                                    on ? new Color(1f, 0.62f, 0.1f, 0.95f) : new Color(1f, 1f, 1f, 0.1f), () => OpenMenu(idx));
            circle.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            if (on) circle.AddComponent<Outline>().effectColor = new Color(1f, 0.9f, 0.6f, 0.9f);
            Txt(holder, Tabs[i], 19, TextAnchor.MiddleCenter, on ? Gold : new Color(1, 1, 1, 0.75f), -0.2f, -0.05f, 1.2f, 0.22f, on);
        }

        // Cabecera
        var title = Txt(panel.transform, Tabs[tab], 56, TextAnchor.MiddleLeft, Color.white, 0.13f, 0.88f, 0.7f, 0.97f, true);
        title.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3, -3);
        UIFactory.Area(panel.transform, "Linea", new Color(1f, 0.78f, 0.35f, 0.9f), 0.13f, 0.875f, 0.3f, 0.879f);
        Txt(panel.transform, "Nubaria  ·  Disponibilidad " + game.save.Availability.ToString("0.##") + " %  ·  ¢ " + game.save.credits, 24,
            TextAnchor.MiddleRight, new Color(1f, 1f, 1f, 0.7f), 0.5f, 0.9f, 0.9f, 0.96f);
        var close = IconButton(panel.transform, "menu", new Vector2(1, 1), new Vector2(-30, -30), 80, new Color(1f, 1f, 1f, 0.12f), CloseModal);
        var x = UIFactory.Label(close.transform, "X", 40, TextAnchor.MiddleCenter, Color.white);
        x.fontStyle = FontStyle.Bold;
        close.transform.Find("Icon").gameObject.SetActive(false);

        var body = UIFactory.Rect(panel.transform, "Contenido");
        UIFactory.SetAnchors(body, 0.13f, 0.04f, 0.97f, 0.85f);
        switch (tab)
        {
            case 0: QuestsTab(body); break;
            case 1: MapUI.BuildFull(body); break;
            case 2: GearTab(body); break;
            case 3: SpellsTab(body); break;
            case 4: CodexTab(body); break;
            case 5:
                RoomsPanel(body);
                var lb = UIFactory.Rect(body, "Ranking");
                UIFactory.SetAnchors(lb, 0f, 0f, 0.6f, 0.72f);
                LeaderboardUI.Build(lb, this);
                RoomPlayers(body);
                break;
            case 7: WorkshopTab(body); break;
            case 8: LibraryTab(body); break;
            default: SettingsTab(body); break;
        }
    }

    // ------------------------------------------------------------------ Biblioteca de Nubaria

    int libSel = -1;      // −1: «Así se hizo este juego»
    int libTopic;

    const string LibHead = "<b><color=#FFC766>", LibEnd = "</color></b>\n";

    /// <summary>Biblioteca: fichas de estudio de cada servicio, con animación, repaso y cómo está hecho el juego.</summary>
    void LibraryTab(RectTransform body)
    {
        var s = game.save;
        int studied = Library.CountStudied(s);
        Txt(body, "Fichas estudiadas  " + studied + "/" + Library.All.Length, 22, TextAnchor.MiddleLeft, Gold, 0f, 0.955f, 0.3f, 1f, true);
        UIFactory.Area(body, "Progreso", new Color(1, 1, 1, 0.12f), 0f, 0.935f, 0.3f, 0.947f);
        UIFactory.Area(body, "Avance", new Color(0.35f, 0.9f, 0.5f), 0f, 0.935f, 0.3f * studied / Library.All.Length, 0.947f);

        var rows = ScrollList(body, 0f, 0f, 0.3f, 0.925f, Library.All.Length + 1, 92);
        for (int i = -1; i < Library.All.Length; i++)
        {
            int idx = i;
            bool on = i == libSel;
            Color col = i < 0 ? Story.AwsOrange : Library.All[i].color;
            var r = Row(rows, i + 1, 92, on ? new Color(col.r, col.g, col.b, 0.35f) : new Color(1, 1, 1, 0.03f));
            if (on) r.GetComponent<Outline>().effectColor = new Color(1f, 0.85f, 0.5f, 0.9f);
            r.GetComponent<Image>().raycastTarget = true;
            var b = r.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { libSel = idx; AudioFx.Click(); OpenMenu(8); });
            IconTile(r, i < 0 ? "api" : Library.All[i].icon, col, 0.03f, 0.12f, 0.24f, 0.88f);
            Txt(r, i < 0 ? "Así se hizo este juego" : Library.All[i].name, 23, TextAnchor.MiddleLeft, Color.white, 0.27f, 0.45f, 0.9f, 0.92f, true);
            Txt(r, i < 0 ? "Arquitectura real en AWS" : Library.All[i].category, 17, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.65f), 0.27f, 0.1f, 0.9f, 0.45f);
            if (i >= 0 && Library.Studied(s, i))
            {
                var ok = UIFactory.Box(r, "Hecho", new Color(0.35f, 0.9f, 0.5f));
                ok.sprite = UIFactory.Circle;
                ok.raycastTarget = false;
                UIFactory.Place(ok.rectTransform, new Vector2(1f, 0.5f), new Vector2(-16, 0), new Vector2(20, 20));
            }
        }
        // Mantener a la vista la ficha elegida
        float overflow = (Library.All.Length + 1) * 92f - 0.925f * 875f;
        if (overflow > 0f) rows.anchoredPosition = new Vector2(0, Mathf.Clamp((libSel + 1) * 92f - 280f, 0f, overflow));

        var panel = UIFactory.Area(body, "Ficha", new Color(1, 1, 1, 0.05f), 0.32f, 0f, 1f, 1f);
        panel.sprite = Icons.Rounded;
        panel.type = Image.Type.Sliced;
        var p = panel.rectTransform;
        if (libSel < 0) { MakingOf(p); return; }

        var e = Library.All[libSel];
        IconTile(p, e.icon, e.color, 0.02f, 0.85f, 0.12f, 0.98f);
        Txt(p, e.name, 42, TextAnchor.MiddleLeft, Color.white, 0.14f, 0.905f, 0.98f, 0.99f, true);
        Chip(p, e.category, new Color(e.color.r * 0.75f, e.color.g * 0.75f, e.color.b * 0.75f), 0.14f, 0.85f, 0.38f, 0.9f);
        if (Library.Studied(s, libSel)) Chip(p, "Estudiada", new Color(0.2f, 0.55f, 0.32f), 0.4f, 0.85f, 0.56f, 0.9f);

        string left = LibHead + "Qué es" + LibEnd + e.what + "\n\n" + LibHead + "Para qué sirve" + LibEnd + e.use + "\n\n" +
                      LibHead + "Ejemplo" + LibEnd + e.example + "\n\n" + LibHead + "Cómo se cobra" + LibEnd + e.billing;
        string right = LibHead + "Conceptos clave" + LibEnd;
        foreach (var k in e.keys) right += "•  " + k + "\n";
        right += "\n" + LibHead + "Consejo de examen" + LibEnd + e.exam;
        var lt = Txt(p, left, 22, TextAnchor.UpperLeft, new Color(0.92f, 0.95f, 1f), 0.025f, 0.17f, 0.485f, 0.82f);
        var rt = Txt(p, right, 22, TextAnchor.UpperLeft, new Color(0.92f, 0.95f, 1f), 0.515f, 0.17f, 0.975f, 0.82f);
        lt.supportRichText = rt.supportRichText = true;
        lt.resizeTextMinSize = rt.resizeTextMinSize = 13;
        UIFactory.Area(p, "Separador", new Color(1, 1, 1, 0.1f), 0.499f, 0.19f, 0.501f, 0.8f);

        int entry = libSel;
        if (e.lesson >= 0)
            AddButton(p, "Ver cómo funciona (animación)", new Color(0.22f, 0.4f, 0.7f), 0.025f, 0.025f, 0.485f, 0.14f, () =>
                ShowLesson(e.lesson, () => OpenMenu(8), "Volver a la Biblioteca"), 24);
        AddButton(p, Library.Studied(s, libSel) ? "Repasar otra vez" : "Ponte a prueba: verdadero o falso", Story.AwsOrange,
                  e.lesson >= 0 ? 0.515f : 0.25f, 0.025f, e.lesson >= 0 ? 0.975f : 0.75f, 0.14f, () => LibraryQuiz(entry, 0, 0), 24);
    }

    /// <summary>«Así se hizo este juego»: temas con su diagrama animado.</summary>
    void MakingOf(RectTransform p)
    {
        libTopic = Mathf.Clamp(libTopic, 0, Library.Making.Length - 1);
        for (int i = 0; i < Library.Making.Length; i++)
        {
            int idx = i;
            float x0 = 0.02f + i * 0.193f;
            var b = AddButton(p, Library.Making[i].name, i == libTopic ? Story.AwsOrange : new Color(0.22f, 0.28f, 0.45f), x0, 0.9f, x0 + 0.183f, 0.985f, () => { libTopic = idx; OpenMenu(8); }, 23);
            if (i == libTopic) b.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.9f, 0.6f, 0.9f);
        }
        var t = Library.Making[libTopic];
        if (t.diagram != null)
        {
            var area = UIFactory.Box(p, "Diagrama", new Color(0.03f, 0.05f, 0.09f, 0.9f));
            area.rectTransform.anchorMin = area.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            area.rectTransform.pivot = new Vector2(0.5f, 1f);
            area.rectTransform.anchoredPosition = new Vector2(0, -98f);
            // Se dibuja a tamaño completo y se reduce, para que los nombres no se pisen
            area.rectTransform.sizeDelta = new Vector2(1500, 700);
            area.rectTransform.localScale = Vector3.one * 0.7f;
            DiagramUI.Draw(area.rectTransform, t.diagram, 1500, 700);
        }
        var txt = Txt(p, t.text, t.diagram != null ? 21 : 27, TextAnchor.UpperLeft, new Color(0.92f, 0.95f, 1f), 0.03f, 0.02f, 0.97f, t.diagram != null ? 0.3f : 0.86f);
        txt.resizeTextMinSize = 13;
    }

    /// <summary>Tarjetas de repaso de una ficha: verdadero o falso, con la explicación de cada respuesta.</summary>
    void LibraryQuiz(int entry, int card, int right)
    {
        var e = Library.All[entry];
        var s = game.save;
        var c = OpenModal("Repaso: " + e.name, 1300, 760, false);
        if (card >= e.cards.Length)
        {
            bool all = right == e.cards.Length;
            string msg = "Acertaste " + right + " de " + e.cards.Length + ".";
            if (all && !Library.Studied(s, entry))
            {
                s.library |= 1 << entry;
                game.GiveXp(15);
                game.GiveCredits(10);
                msg += "\n\n¡Ficha estudiada!  +15 XP  ·  +10 créditos";
                if (Library.CountStudied(s) == Library.All.Length) { game.GiveCredits(300); msg += "\n\n¡Has estudiado toda la Biblioteca de Nubaria!  +300 créditos"; }
                AudioFx.Victory();
                game.SaveNow();
            }
            else if (all) msg += "\n\nYa tenías esta ficha estudiada. ¡Sigue así!";
            else msg += "\n\nRepasa la ficha y vuelve a intentarlo: la respuesta está en los conceptos clave.";
            Txt(c, msg, 34, TextAnchor.MiddleCenter, Color.white, 0.05f, 0.25f, 0.95f, 0.95f);
            if (!all) AddButton(c, "Reintentar", new Color(0.22f, 0.4f, 0.7f), 0.08f, 0f, 0.46f, 0.16f, () => LibraryQuiz(entry, 0, 0));
            AddButton(c, "Volver a la Biblioteca", Story.AwsOrange, all ? 0.28f : 0.54f, 0f, all ? 0.72f : 0.92f, 0.16f, () => OpenMenu(8));
            return;
        }
        var k = e.cards[card];
        Txt(c, "Tarjeta " + (card + 1) + " de " + e.cards.Length + "  ·  ¿Verdadero o falso?", 24, TextAnchor.MiddleLeft, Gold, 0.04f, 0.88f, 0.96f, 0.98f, true);
        var box = UIFactory.Area(c, "Tarjeta", new Color(e.color.r, e.color.g, e.color.b, 0.22f), 0.04f, 0.46f, 0.96f, 0.86f);
        box.sprite = Icons.Rounded;
        box.type = Image.Type.Sliced;
        Txt(box.transform, k.text, 36, TextAnchor.MiddleCenter, Color.white, 0.05f, 0.06f, 0.95f, 0.94f);
        var feedback = Txt(c, "", 27, TextAnchor.MiddleCenter, Color.white, 0.04f, 0.2f, 0.96f, 0.44f);
        feedback.supportRichText = true;
        Button yes = null, no = null, next = null;
        Action<bool> answer = v =>
        {
            bool ok = v == k.answer;
            if (ok) { right++; AudioFx.Correct(); } else AudioFx.Wrong();
            feedback.text = (ok ? "<color=#7CFFA0>¡Correcto!</color> " : "<color=#FF9A7A>No es así.</color> ") + k.why;
            yes.gameObject.SetActive(false);
            no.gameObject.SetActive(false);
            next.gameObject.SetActive(true);
        };
        yes = AddButton(c, "Verdadero", new Color(0.2f, 0.6f, 0.35f), 0.08f, 0f, 0.46f, 0.16f, () => answer(true));
        no = AddButton(c, "Falso", new Color(0.7f, 0.25f, 0.25f), 0.54f, 0f, 0.92f, 0.16f, () => answer(false));
        next = AddButton(c, card + 1 < e.cards.Length ? "Siguiente tarjeta" : "Ver resultado", Story.AwsOrange, 0.3f, 0f, 0.7f, 0.16f, () => LibraryQuiz(entry, card + 1, right));
        next.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ Piezas comunes del menú

    /// <summary>Cuadro redondeado del color indicado con un icono blanco (como los iconos de servicio de AWS).</summary>
    Image IconTile(Transform parent, string icon, Color color, float x0, float y0, float x1, float y1)
    {
        // El contenedor ocupa la zona indicada; dentro, el cuadro se ajusta a un cuadrado centrado
        var holder = UIFactory.Rect(parent, "Icono");
        UIFactory.SetAnchors(holder, x0, y0, x1, y1);
        var tile = UIFactory.Box(holder, "Cuadro", color);
        tile.sprite = Icons.RoundedSmall;
        tile.type = Image.Type.Sliced;
        tile.raycastTarget = false;
        var fit = tile.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 1f;
        tile.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.45f);
        var ic = UIFactory.Box(tile.transform, "Simbolo", Color.white);
        ic.sprite = Icons.Get(icon);
        ic.preserveAspect = true;
        ic.raycastTarget = false;
        UIFactory.SetAnchors(ic.rectTransform, 0.16f, 0.16f, 0.84f, 0.84f);
        return tile;
    }

    /// <summary>Etiqueta en píldora (estado de una misión, coste de un hechizo...).</summary>
    void Chip(Transform parent, string text, Color color, float x0, float y0, float x1, float y1)
    {
        var bg = UIFactory.Area(parent, "Chip", color, x0, y0, x1, y1);
        bg.sprite = Icons.RoundedSmall;
        bg.type = Image.Type.Sliced;
        bg.raycastTarget = false;
        var t = Txt(bg.transform, text, 20, TextAnchor.MiddleCenter, Color.white, 0.04f, 0f, 0.96f, 1f, true);
        t.resizeTextForBestFit = true; t.resizeTextMinSize = 12; t.resizeTextMaxSize = 20;
    }

    /// <summary>Barra de progreso redondeada.</summary>
    void Bar(Transform parent, float value, Color color, float x0, float y0, float x1, float y1)
    {
        var track = UIFactory.Area(parent, "Barra", new Color(0, 0, 0, 0.45f), x0, y0, x1, y1);
        track.sprite = Icons.RoundedSmall;
        track.type = Image.Type.Sliced;
        var fill = UIFactory.Area(track.transform, "Valor", color, 0f, 0f, Mathf.Clamp(value, 0.02f, 1f), 1f);
        fill.sprite = Icons.RoundedSmall;
        fill.type = Image.Type.Sliced;
    }

    static string SpellIcon(string id) { return id == "dynamo" ? "dynamo" : id; }

    /// <summary>Bloque de la lista de misiones, colocado a la altura que toca (cada uno puede medir distinto).</summary>
    RectTransform MissionBlock(RectTransform rows, ref float y, float h, Color bg, bool card = true)
    {
        var r = UIFactory.Box(rows, "Bloque", card ? bg : new Color(0, 0, 0, 0));
        if (card)
        {
            r.sprite = Icons.Rounded;
            r.type = Image.Type.Sliced;
            r.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 1f, 1f, 0.08f);
        }
        var rt = r.rectTransform;
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.anchoredPosition = new Vector2(0, -y);
        rt.sizeDelta = new Vector2(0, h - 10);
        y += h;
        return rt;
    }

    /// <summary>Cabecera de sección: barra de color, título y recuento, con una línea que separa del bloque anterior.</summary>
    void MissionHeader(RectTransform rows, ref float y, string title, string count, Color color)
    {
        var h = MissionBlock(rows, ref y, 70, Color.clear, false);
        UIFactory.Area(h, "Marca", color, 0f, 0.12f, 0.008f, 0.82f);
        Txt(h, title, 30, TextAnchor.MiddleLeft, color, 0.02f, 0.05f, 0.7f, 0.9f, true);
        Txt(h, count, 23, TextAnchor.MiddleRight, new Color(1f, 1f, 1f, 0.75f), 0.6f, 0.05f, 0.99f, 0.9f);
        UIFactory.Area(h, "Línea", new Color(color.r, color.g, color.b, 0.45f), 0f, 0f, 1f, 0.03f);
    }

    /// <summary>Botón «Seguir» de una misión, o la marca de que ya es la que se sigue.</summary>
    void TrackControl(RectTransform row, int mission, float x0, float y0, float x1, float y1)
    {
        if (game.Tracked == mission) Chip(row, "SIGUIENDO", new Color(0.15f, 0.62f, 0.32f), x0, y0, x1, y1);
        else AddButton(row, "Seguir", new Color(0.2f, 0.45f, 0.85f), x0, y0, x1, y1, () => { game.TrackMission(mission); OpenMenu(0); }, 24);
    }

    void QuestsTab(RectTransform body)
    {
        var s = game.save;
        var q = game.Quest;
        int sidesDone = 0, sidesActive = 0;
        for (int i = 0; i < Story.Sides.Length; i++) { if (s.sideState[i] == 3) sidesDone++; else if (s.sideState[i] > 0) sidesActive++; }
        bool storyDone = q.kind == QuestKind.Done;
        float total = Mathf.Clamp01((s.mainStage + sidesDone) / (float)(Story.Main.Length - 1 + Story.Sides.Length));

        // Resumen: cuánto llevas del juego
        var top = UIFactory.Area(body, "Resumen", new Color(1f, 1f, 1f, 0.06f), 0f, 0.895f, 1f, 1f);
        top.sprite = Icons.Rounded;
        top.type = Image.Type.Sliced;
        Txt(top.transform, "Progreso total", 24, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.8f), 0.015f, 0.1f, 0.17f, 0.9f);
        Bar(top.transform, total, new Color(0.35f, 0.9f, 0.55f), 0.17f, 0.36f, 0.56f, 0.64f);
        Txt(top.transform, Mathf.RoundToInt(total * 100f) + " %", 32, TextAnchor.MiddleLeft, new Color(0.5f, 1f, 0.7f), 0.575f, 0.1f, 0.67f, 0.9f, true);
        Txt(top.transform, "Historia " + Mathf.RoundToInt(game.MainProgress * 100f) + " %   ·   Secundarias " + sidesDone + "/" + Story.Sides.Length + "   ·   Nubaria " + s.Availability.ToString("0.##") + " %",
            22, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.8f), 0.6f, 0.1f, 0.985f, 0.9f);

        var rows = ScrollList(body, 0, 0, 1, 0.88f, 1, 100);
        float y = 0f;

        // ---------------- Historia principal
        MissionHeader(rows, ref y, "HISTORIA PRINCIPAL", "Capítulo " + Mathf.Min(s.mainStage + 1, Story.Main.Length) + " de " + Story.Main.Length, Story.AwsOrange);
        var hero = MissionBlock(rows, ref y, 196, new Color(0.2f, 0.12f, 0.03f, 0.92f));
        hero.GetComponent<Outline>().effectColor = new Color(1f, 0.75f, 0.3f, 0.7f);
        IconTile(hero, "diamond", Story.AwsOrange, 0.012f, 0.2f, 0.085f, 0.84f);
        Txt(hero, q.title, 36, TextAnchor.MiddleLeft, Color.white, 0.1f, 0.62f, 0.78f, 0.95f, true);
        Txt(hero, storyDone ? q.description : game.Tracked < 0 ? game.TrackDesc : q.description, 23, TextAnchor.UpperLeft, new Color(1f, 0.95f, 0.85f), 0.1f, 0.26f, 0.78f, 0.62f);
        Bar(hero, game.MainProgress, Story.AwsOrange, 0.1f, 0.1f, 0.68f, 0.2f);
        Txt(hero, Mathf.RoundToInt(game.MainProgress * 100f) + " %", 26, TextAnchor.MiddleLeft, Gold, 0.695f, 0.04f, 0.79f, 0.26f, true);
        if (storyDone) Chip(hero, "COMPLETADA", new Color(0.15f, 0.62f, 0.32f), 0.81f, 0.56f, 0.985f, 0.88f);
        else TrackControl(hero, -1, 0.81f, 0.52f, 0.985f, 0.9f);
        if (!storyDone && (q.credits > 0 || q.xp > 0)) Txt(hero, "+" + q.credits + " ¢  ·  +" + q.xp + " XP", 21, TextAnchor.MiddleCenter, Gold, 0.8f, 0.1f, 0.995f, 0.42f);

        // ---------------- Secundarias
        string[] states = { "Disponible", "En curso", "¡Entrégala!", "Completada" };
        Color[] stateColors = { new Color(0.25f, 0.5f, 0.9f), new Color(0.9f, 0.55f, 0.1f), new Color(0.2f, 0.7f, 0.35f), new Color(0.35f, 0.38f, 0.45f) };
        Color sideColor = new Color(0.45f, 0.75f, 1f);
        MissionHeader(rows, ref y, "MISIONES SECUNDARIAS", sidesDone + " de " + Story.Sides.Length + " completadas" + (sidesActive > 0 ? "  ·  " + sidesActive + " en curso" : ""), sideColor);
        // Primero las que tienes entre manos, luego las disponibles y al final las terminadas
        var order = new List<int>();
        foreach (int wanted in new[] { 2, 1, 0, 3 })
            for (int i = 0; i < Story.Sides.Length; i++) if (s.sideState[i] == wanted) order.Add(i);
        foreach (int i in order)
        {
            var side = Story.Sides[i];
            int st = s.sideState[i];
            float prog = game.SideProgress(i);
            var r = MissionBlock(rows, ref y, 150, st == 3 ? new Color(0.3f, 0.8f, 0.4f, 0.1f) : st == 2 ? new Color(0.3f, 0.9f, 0.4f, 0.22f) : new Color(1, 1, 1, 0.1f));
            IconTile(r, st == 3 ? "ring" : "map", stateColors[st], 0.012f, 0.2f, 0.07f, 0.82f);
            Txt(r, side.title, 29, TextAnchor.MiddleLeft, st == 3 ? new Color(0.7f, 0.9f, 0.7f) : Color.white, 0.085f, 0.6f, 0.6f, 0.96f, true);
            Chip(r, states[st], stateColors[st], 0.61f, 0.64f, 0.775f, 0.92f);
            Txt(r, (st == 0 ? "La da " + Story.Npc(side.giver).name + ".  " : "") + side.description, 21, TextAnchor.UpperLeft, new Color(0.8f, 0.85f, 0.95f), 0.085f, 0.24f, 0.775f, 0.6f);
            Bar(r, prog, st == 3 ? stateColors[3] : sideColor, 0.085f, 0.08f, 0.66f, 0.18f);
            Txt(r, Mathf.RoundToInt(prog * 100f) + " %", 23, TextAnchor.MiddleLeft, Color.white, 0.675f, 0.02f, 0.775f, 0.24f, true);
            if (st < 3) TrackControl(r, i, 0.81f, 0.5f, 0.985f, 0.9f);
            Txt(r, side.rewardText, 19, TextAnchor.MiddleCenter, Gold, 0.785f, 0.06f, 0.995f, st < 3 ? 0.46f : 0.94f);
        }

        // ---------------- En equipo y gremio
        Color teamColor = new Color(0.45f, 1f, 0.7f);
        MissionHeader(rows, ref y, "EN EQUIPO Y GREMIO", Net.I != null && Net.I.IsConnected ? "Sala " + Net.I.Room : "Sin conexión", teamColor);
        var guild = MissionBlock(rows, ref y, 128, new Color(0.3f, 0.4f, 1f, 0.2f));
        IconTile(guild, "ranking", new Color(0.35f, 0.45f, 0.95f), 0.012f, 0.14f, 0.075f, 0.86f);
        Txt(guild, s.guild.Length > 0 ? "Gremio  ·  " + Story.GuildRanks[s.GuildRank] : "Gremio", 28, TextAnchor.MiddleLeft, Color.white, 0.09f, 0.5f, 0.8f, 0.95f, true);
        Txt(guild, s.guild.Length > 0 ? "Contrato: " + game.ContractText() : "Habla con la Maestra Certa en la Villa Bucket para unirte a un gremio y conseguir contratos y bonos.", 22, TextAnchor.MiddleLeft, new Color(0.85f, 0.9f, 1f), 0.09f, 0.08f, 0.98f, 0.5f);

        int goal = game.WorldGoal > 0 ? game.WorldGoal : 150;
        var team = MissionBlock(rows, ref y, 128, new Color(0.3f, 1f, 0.6f, 0.18f));
        IconTile(team, "cloud", new Color(0.2f, 0.65f, 0.45f), 0.012f, 0.14f, 0.075f, 0.86f);
        Txt(team, "Incidente global  ·  toda la comunidad", 28, TextAnchor.MiddleLeft, teamColor, 0.09f, 0.5f, 0.78f, 0.95f, true);
        Txt(team, "Todos los jugadores suman derrotas. Al llegar a la meta, quien ayudó recibe 250 créditos.", 21, TextAnchor.MiddleLeft, Color.white, 0.09f, 0.22f, 0.78f, 0.52f);
        Bar(team, game.WorldKills / (float)goal, new Color(0.3f, 0.85f, 0.55f), 0.09f, 0.08f, 0.68f, 0.18f);
        Txt(team, Mathf.RoundToInt(Mathf.Clamp01(game.WorldKills / (float)goal) * 100f) + " %", 23, TextAnchor.MiddleLeft, Color.white, 0.695f, 0.02f, 0.78f, 0.24f, true);
        Chip(team, game.WorldKills + " / " + goal, new Color(0.2f, 0.6f, 0.4f), 0.81f, 0.4f, 0.985f, 0.8f);

        var duo = MissionBlock(rows, ref y, 128, new Color(0.3f, 1f, 0.6f, 0.14f));
        IconTile(duo, "user", new Color(0.2f, 0.65f, 0.45f), 0.012f, 0.14f, 0.075f, 0.86f);
        Txt(duo, "Trabajo en equipo", 28, TextAnchor.MiddleLeft, teamColor, 0.09f, 0.5f, 0.78f, 0.95f, true);
        Txt(duo, "Derrota 10 enemigos con otro jugador a menos de 30 m. Jugar en equipo da +25 % de XP.", 21, TextAnchor.MiddleLeft, Color.white, 0.09f, 0.22f, 0.78f, 0.52f);
        float duoProg = s.teamDone ? 1f : Mathf.Min(s.teamKills, 10) / 10f;
        Bar(duo, duoProg, new Color(0.3f, 0.85f, 0.55f), 0.09f, 0.08f, 0.68f, 0.18f);
        Txt(duo, Mathf.RoundToInt(duoProg * 100f) + " %", 23, TextAnchor.MiddleLeft, Color.white, 0.695f, 0.02f, 0.78f, 0.24f, true);
        Chip(duo, s.teamDone ? "Completada" : Mathf.Min(s.teamKills, 10) + " / 10", s.teamDone ? stateColors[3] : new Color(0.2f, 0.6f, 0.4f), 0.81f, 0.4f, 0.985f, 0.8f);

        var arena = MissionBlock(rows, ref y, 128, new Color(1f, 0.6f, 0.2f, 0.16f));
        IconTile(arena, "attack", Story.AwsOrange, 0.012f, 0.14f, 0.075f, 0.86f);
        Txt(arena, "Coliseo  ·  duelos entre jugadores", 28, TextAnchor.MiddleLeft, Gold, 0.09f, 0.5f, 0.78f, 0.95f, true);
        Txt(arena, "Al este de Villa Bucket. Reta a otro jugador de tu sala y apuesta créditos: quien pierde le paga al ganador.", 21, TextAnchor.MiddleLeft, Color.white, 0.09f, 0.08f, 0.78f, 0.5f);
        Chip(arena, s.duelWins + " ganados · " + s.duelLosses + " perdidos", new Color(0.65f, 0.4f, 0.1f), 0.79f, 0.3f, 0.99f, 0.7f);

        rows.sizeDelta = new Vector2(0, y);
    }

    void GearTab(RectTransform body)
    {
        var s = game.save;
        var p = game.player;
        // Personaje en 3D (gira y baila)
        var frame = UIFactory.Area(body, "Personaje", new Color(0.08f, 0.09f, 0.14f, 1f), 0f, 0f, 0.27f, 1f);
        frame.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.75f, 0.3f, 0.6f);
        var raw = new GameObject("Vista", typeof(RectTransform)).AddComponent<RawImage>();
        raw.transform.SetParent(frame.transform, false);
        raw.texture = CodyPreview();
        UIFactory.SetAnchors(raw.rectTransform, 0.02f, 0.14f, 0.98f, 0.98f);
        var pv = GameObject.Find("Cody vista previa");
        if (pv != null) { pv.GetComponent<Cody>().SetArmor(s.armors); pv.GetComponent<Cody>().SetWeapon(s.weapon); }
        var cl = Story.Class(s.playerClass);
        Txt(frame.transform, "Cody · Nv " + s.level, 28, TextAnchor.MiddleCenter, Color.white, 0f, 0.07f, 1f, 0.14f, true);
        Txt(frame.transform, cl.name, 22, TextAnchor.MiddleCenter, cl.color + new Color(0.25f, 0.25f, 0.25f), 0f, 0.01f, 1f, 0.07f);

        // Armaduras equipadas (6 casillas)
        Txt(body, "Equipo de AWS", 28, TextAnchor.MiddleLeft, Gold, 0.29f, 0.92f, 0.6f, 1f, true);
        for (int i = 0; i < Story.Armors.Length; i++)
        {
            var a = Story.Armors[i];
            float x0 = 0.29f + (i % 3) * 0.105f, y1 = 0.9f - (i / 3) * 0.25f;
            Slot(body, x0, y1 - 0.23f, x0 + 0.1f, y1, a.name.Replace("Armadura ", "").Replace("Amuleto ", ""), "", a.color, s.armors.Contains(a.id));
        }
        // Objetos
        Txt(body, "Inventario", 28, TextAnchor.MiddleLeft, Gold, 0.29f, 0.36f, 0.6f, 0.44f, true);
        Slot(body, 0.29f, 0.12f, 0.39f, 0.35f, "Objetos S3", s.ammo.ToString(), Story.S3Color, true);
        Slot(body, 0.395f, 0.12f, 0.495f, 0.35f, "Snapshot EBS", s.potions.ToString(), new Color(0.3f, 0.75f, 0.45f), true);
        Slot(body, 0.5f, 0.12f, 0.6f, 0.35f, "Créditos", s.credits.ToString(), Story.AwsOrange, true);
        string[] cores = { "S3", "Cómputo", "Datos", "Red", "Seguridad" };
        Color[] coreColors = { Story.S3Color, Story.EC2Color, Story.DynamoColor, Story.CloudFrontColor, Story.IAMColor };
        Txt(body, "Núcleos de servicio", 22, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.8f), 0.29f, 0.04f, 0.6f, 0.11f);
        for (int i = 0; i < 5; i++)
        {
            bool got = (s.bosses & (1 << i)) != 0;
            var core = UIFactory.Area(body, "Núcleo", got ? coreColors[i] : new Color(1, 1, 1, 0.08f), 0.29f + i * 0.062f, 0f, 0.29f + i * 0.062f + 0.05f, 0.045f);
            core.sprite = Icons.RoundedSmall;
            core.type = Image.Type.Sliced;
        }

        // Estadísticas
        string stats = "Vida  " + Mathf.RoundToInt(p.MaxHp) + "\nCapacidad  " + Mathf.RoundToInt(p.MaxCap) + "\nDefensa  " + Mathf.RoundToInt(p.Defense * 100) + " %\n" +
                       "Velocidad  " + p.Speed.ToString("0.0") + "\nXP  " + s.xp + "/" + SaveData.XpToNext(s.level) + "\n\n" +
                       s.chests.Count + "/" + World.ChestSpots.Count + " cofres\n" + s.Count(s.bosses) + "/6 jefes\n" +
                       Mathf.RoundToInt(MapUI.ExploredPercent()) + " % del mapa\n" + Mathf.FloorToInt(s.playTime / 60f) + " min jugados";
        var statBox = UIFactory.Area(body, "Estadísticas", new Color(1, 1, 1, 0.05f), 0.63f, 0.72f, 1f, 1f);
        statBox.sprite = Icons.Rounded;
        statBox.type = Image.Type.Sliced;
        Txt(statBox.transform, "Estadísticas", 24, TextAnchor.MiddleLeft, Gold, 0.04f, 0.8f, 0.6f, 0.99f, true);
        string[] statNames = { "Vida", "Capacidad", "Defensa", "Velocidad" };
        string[] statValues = { Mathf.RoundToInt(p.MaxHp).ToString(), Mathf.RoundToInt(p.MaxCap).ToString(), Mathf.RoundToInt(p.Defense * 100) + " %", p.Speed.ToString("0.0") };
        for (int i = 0; i < 4; i++)
        {
            float sx = 0.04f + (i % 2) * 0.48f, sy = 0.5f - (i / 2) * 0.27f;
            Txt(statBox.transform, statNames[i], 20, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.7f), sx, sy, sx + 0.26f, sy + 0.24f);
            Txt(statBox.transform, statValues[i], 26, TextAnchor.MiddleLeft, Color.white, sx + 0.26f, sy, sx + 0.46f, sy + 0.24f, true);
        }
        Txt(statBox.transform, s.chests.Count + "/" + World.ChestSpots.Count + " cofres  ·  " + s.Count(s.bosses) + "/6 jefes  ·  " + Mathf.RoundToInt(MapUI.ExploredPercent()) + " % del mapa", 18, TextAnchor.MiddleLeft,
            new Color(1, 1, 1, 0.65f), 0.04f, 0.02f, 0.98f, 0.2f);

        // Armas de AWS: todas las del juego; las que tienes se pueden equipar y las demás muestran cómo conseguirlas
        Txt(body, "Armas de AWS  ·  " + (s.weapons.Count + 1) + "/" + Weapons.All.Length, 24, TextAnchor.MiddleLeft, Gold, 0.63f, 0.65f, 1f, 0.71f, true);
        var wrows = ScrollList(body, 0.63f, 0f, 1f, 0.65f, Weapons.All.Length, 158);
        // Primero la equipada, luego las conseguidas y al final las que faltan
        var order = new List<Weapons.WeaponDef>(Weapons.All);
        order.Sort((x, y) => Rank(s, x).CompareTo(Rank(s, y)));
        for (int i = 0; i < order.Count; i++)
        {
            var w = order[i];
            bool have = w.id == "garras" || s.weapons.Contains(w.id);
            bool eq = s.weapon == w.id;
            var r = Row(wrows, i, 158, eq ? new Color(1f, 0.6f, 0.1f, 0.26f) : have ? new Color(w.color.r, w.color.g, w.color.b, 0.12f) : new Color(1, 1, 1, 0.03f));
            if (eq) r.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.8f, 0.3f, 0.9f);
            IconTile(r, WeaponIcon(w.id), have ? w.color : new Color(0.28f, 0.3f, 0.36f), 0.015f, 0.34f, 0.19f, 0.94f);
            Txt(r, have ? w.name : "???", 24, TextAnchor.MiddleLeft, eq ? Color.white : have ? Color.Lerp(w.color, Color.white, 0.45f) : new Color(1, 1, 1, 0.5f), 0.21f, 0.7f, 0.99f, 0.97f, true);
            Chip(r, w.rarity, have ? new Color(w.color.r * 0.7f, w.color.g * 0.7f, w.color.b * 0.7f) : new Color(0.3f, 0.3f, 0.36f), 0.21f, 0.5f, 0.43f, 0.69f);
            Txt(r, w.service, 17, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.75f), 0.45f, 0.5f, 0.99f, 0.69f);
            if (have)
            {
                Chip(r, "Daño ×" + w.damage.ToString("0.##"), new Color(0.6f, 0.2f, 0.2f), 0.21f, 0.3f, 0.45f, 0.47f);
                Chip(r, "Vel. ×" + w.speed.ToString("0.##"), new Color(0.2f, 0.4f, 0.65f), 0.46f, 0.3f, 0.68f, 0.47f);
                if (w.reach > 0f) Chip(r, "+" + w.reach.ToString("0.#") + " m", new Color(0.25f, 0.5f, 0.3f), 0.69f, 0.3f, 0.84f, 0.47f);
                if (w.crit > 0f) Chip(r, "Crít. +" + Mathf.RoundToInt(w.crit * 100) + " %", new Color(0.55f, 0.4f, 0.1f), 0.69f + (w.reach > 0f ? 0.16f : 0f), 0.3f, 0.99f, 0.47f);
            }
            var ef = Txt(r, have ? w.effect : "Sin conseguir: aparece en cofres y al derrotar jefes.", 16, TextAnchor.UpperLeft, new Color(0.88f, 0.92f, 1f, have ? 1f : 0.5f), 0.015f, 0.03f, have ? 0.7f : 0.99f, 0.28f);
            ef.resizeTextForBestFit = true; ef.resizeTextMinSize = 10; ef.resizeTextMaxSize = 16;
            if (have)
            {
                string wid = w.id;
                AddButton(r, eq ? "Equipada" : "Equipar", eq ? new Color(0.25f, 0.55f, 0.35f) : Story.AwsOrange, 0.72f, 0.04f, 0.99f, 0.27f, () => { game.EquipWeapon(wid); OpenMenu(2); }, 20);
            }
        }
    }

    static int Rank(SaveData s, Weapons.WeaponDef w)
    {
        if (s.weapon == w.id) return 0;
        return w.id == "garras" || s.weapons.Contains(w.id) ? 1 : 2;
    }

    /// <summary>Icono del servicio de AWS que representa cada arma.</summary>
    static string WeaponIcon(string id)
    {
        switch (id)
        {
            case "lambda": return "lambda";
            case "kinesis": return "stream";
            case "iam": return "iam";
            case "ec2": case "autoscaling": return "ec2";
            case "glacier": return "s3";
            case "bedrock": return "cloud";
            default: return "attack";
        }
    }

    void SpellsTab(RectTransform body)
    {
        var s = game.save;
        Txt(body, "Hechizos de servicios", 26, TextAnchor.MiddleLeft, Gold, 0f, 0.93f, 0.5f, 1f, true);
        // Seis tarjetas en dos filas de tres
        for (int i = 0; i < Story.Spells.Length; i++)
        {
            var sp = Story.Spells[i];
            bool on = game.player.SpellUnlocked(i);
            float x0 = (i % 3) / 3f, y1 = 0.92f - (i / 3) * 0.235f;
            var card = UIFactory.Area(body, "Hechizo", on ? new Color(sp.color.r * 0.3f, sp.color.g * 0.3f, sp.color.b * 0.3f, 0.92f) : new Color(1, 1, 1, 0.05f), x0 + 0.004f, y1 - 0.225f, x0 + 1f / 3f - 0.004f, y1);
            card.sprite = Icons.Rounded;
            card.type = Image.Type.Sliced;
            if (on) card.gameObject.AddComponent<Outline>().effectColor = new Color(sp.color.r, sp.color.g, sp.color.b, 0.7f);
            IconTile(card.transform, SpellIcon(sp.id), on ? sp.color : new Color(0.3f, 0.32f, 0.38f), 0.03f, 0.3f, 0.26f, 0.94f);
            Txt(card.transform, on ? sp.name : "Bloqueado", 25, TextAnchor.MiddleLeft, on ? Color.white : new Color(1, 1, 1, 0.5f), 0.29f, 0.66f, 0.98f, 0.95f, true);
            Txt(card.transform, sp.service, 20, TextAnchor.MiddleLeft, on ? sp.color + new Color(0.35f, 0.35f, 0.35f) : new Color(1, 1, 1, 0.4f), 0.29f, 0.44f, 0.98f, 0.66f, true);
            var d = Txt(card.transform, on ? sp.description : "Se aprende durante la historia.", 17, TextAnchor.UpperLeft, new Color(0.88f, 0.92f, 1f, on ? 1f : 0.45f), 0.03f, 0.03f, 0.74f, 0.3f);
            d.resizeTextForBestFit = true; d.resizeTextMinSize = 11; d.resizeTextMaxSize = 17;
            if (on) Chip(card.transform, sp.cost > 0 ? sp.cost + " cap." : "Munición", new Color(0.15f, 0.45f, 0.85f), 0.76f, 0.05f, 0.98f, 0.27f);
        }

        // Combinaciones: icono + icono = arquitectura
        Txt(body, "Combinaciones: lanza un hechizo y otro antes de 3 segundos", 24, TextAnchor.MiddleLeft, Gold, 0f, 0.38f, 1f, 0.45f, true);
        var rows = ScrollList(body, 0, 0, 1, 0.38f, Story.Combos.Length, 104);
        for (int i = 0; i < Story.Combos.Length; i++)
        {
            var cb = Story.Combos[i];
            bool found = (s.combos & (1 << i)) != 0;
            var a1 = Story.Spells[Story.SpellIndex(cb.first)];
            var b1 = Story.Spells[Story.SpellIndex(cb.second)];
            var r = Row(rows, i, 104, new Color(1, 1, 1, found ? 0.08f : 0.03f));
            IconTile(r, SpellIcon(a1.id), a1.color, 0.01f, 0.14f, 0.06f, 0.86f);
            Txt(r, "+", 34, TextAnchor.MiddleCenter, Gold, 0.062f, 0.2f, 0.082f, 0.8f, true);
            IconTile(r, SpellIcon(b1.id), b1.color, 0.084f, 0.14f, 0.134f, 0.86f);
            Txt(r, found ? cb.name : "??? (sin descubrir)", 26, TextAnchor.MiddleLeft, found ? Color.white : new Color(1, 1, 1, 0.55f), 0.15f, 0.5f, 0.8f, 0.95f, true);
            Txt(r, found ? cb.description : "Pista: combina " + a1.service + " con " + b1.service + ".", 20, TextAnchor.MiddleLeft, new Color(0.85f, 0.9f, 1f, found ? 1f : 0.6f), 0.15f, 0.05f, 0.8f, 0.5f);
            if (found)
            {
                var combo = cb;
                AddButton(r, "Ver diagrama", new Color(0.25f, 0.45f, 0.85f), 0.82f, 0.18f, 0.99f, 0.82f, () => ShowDiagram(combo.diagram, () => OpenMenu(3)), 20);
            }
        }
    }

    void CodexTab(RectTransform body)
    {
        var s = game.save;
        int[] serviceSpell = { 0, 2, 1, 3, 4, 5 };
        string[] icons = { "s3", "ec2", "lambda", "dynamo", "cloudfront", "iam" };
        Color[] cols = { new Color(0.48f, 0.63f, 0.09f), new Color(0.93f, 0.44f, 0f), new Color(0.93f, 0.44f, 0f), new Color(0.79f, 0.15f, 0.82f), new Color(0.55f, 0.31f, 1f), new Color(0.87f, 0.2f, 0.3f) };
        Txt(body, "Servicios de AWS", 26, TextAnchor.MiddleLeft, Gold, 0f, 0.93f, 0.5f, 1f, true);
        Txt(body, "Toca un servicio para ver su diagrama de arquitectura", 20, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.7f), 0.4f, 0.93f, 1f, 1f);
        // Siete tarjetas: los seis servicios y la arquitectura del propio juego
        for (int i = 0; i < 7; i++)
        {
            bool isGame = i == 6;
            bool on = isGame || game.player.SpellUnlocked(serviceSpell[i]);
            var d = isGame ? Story.GameArchitecture : Story.ServiceDiagrams[i];
            Color c = isGame ? Story.AwsOrange : cols[i];
            float x0 = i / 7f;
            var card = UIFactory.Area(body, "Servicio", on ? new Color(1f, 1f, 1f, 0.09f) : new Color(1, 1, 1, 0.03f), x0 + 0.004f, 0.6f, x0 + 1f / 7f - 0.004f, 0.92f);
            card.sprite = Icons.Rounded;
            card.type = Image.Type.Sliced;
            IconTile(card.transform, isGame ? "cloud" : icons[i], on ? c : new Color(0.3f, 0.32f, 0.38f), 0.18f, 0.4f, 0.82f, 0.95f);
            var name = Txt(card.transform, on ? (isGame ? "Este juego en AWS" : d.title) : "Sin descubrir", 19, TextAnchor.MiddleCenter, on ? Color.white : new Color(1, 1, 1, 0.45f), 0.04f, 0.06f, 0.96f, 0.38f, true);
            name.resizeTextForBestFit = true; name.resizeTextMinSize = 11; name.resizeTextMaxSize = 19;
            if (on)
            {
                var btn = card.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => { AudioFx.Click(); ShowDiagram(d, () => OpenMenu(4)); });
            }
        }

        // Combinaciones descubiertas y fragmentos de código encontrados
        var entries = new List<int>();
        for (int i = 0; i < Story.Combos.Length; i++) if ((s.combos & (1 << i)) != 0) entries.Add(i);
        var found = new List<int>();
        for (int i = 0; i < CodeScrolls.All.Length; i++) if (CodeScrolls.Found(s, i)) found.Add(i);
        Txt(body, "Fragmentos de código: " + found.Count + "/" + CodeScrolls.All.Length + "   ·   Combinaciones: " + entries.Count + "/" + Story.Combos.Length, 24, TextAnchor.MiddleLeft, Gold, 0f, 0.5f, 1f, 0.58f, true);
        var rows = ScrollList(body, 0, 0, 1, 0.5f, Mathf.Max(1, entries.Count + found.Count), 100);
        int row = 0;
        if (entries.Count + found.Count == 0)
        {
            var empty = Row(rows, 0, 100, new Color(1, 1, 1, 0.04f));
            Txt(empty, "Busca pergaminos brillantes por el mundo y lee los libros de las casas: aquí se guardará su código. Las combinaciones aparecen al descubrirlas en combate.", 22, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.75f), 0.02f, 0.05f, 0.98f, 0.95f);
        }
        foreach (int k in found)
        {
            var sc = CodeScrolls.All[k];
            var r = Row(rows, row++, 100, new Color(sc.color.r, sc.color.g, sc.color.b, 0.12f));
            IconTile(r, sc.icon, sc.color, 0.01f, 0.14f, 0.06f, 0.86f);
            Txt(r, sc.title, 26, TextAnchor.MiddleLeft, Color.white, 0.075f, 0.5f, 0.8f, 0.95f, true);
            Txt(r, sc.service + "  ·  " + sc.language, 20, TextAnchor.MiddleLeft, new Color(0.85f, 0.9f, 1f), 0.075f, 0.06f, 0.8f, 0.5f);
            AddButton(r, "Leer código", new Color(0.3f, 0.3f, 0.42f), 0.82f, 0.18f, 0.99f, 0.82f, () => ShowScroll(sc, () => OpenMenu(4)), 20);
        }
        foreach (int k in entries)
        {
            var cb = Story.Combos[k];
            var a1 = Story.Spells[Story.SpellIndex(cb.first)];
            var b1 = Story.Spells[Story.SpellIndex(cb.second)];
            var r = Row(rows, row++, 100, new Color(1, 1, 1, 0.06f));
            IconTile(r, SpellIcon(a1.id), a1.color, 0.01f, 0.14f, 0.06f, 0.86f);
            IconTile(r, SpellIcon(b1.id), b1.color, 0.065f, 0.14f, 0.115f, 0.86f);
            Txt(r, cb.diagram.title, 26, TextAnchor.MiddleLeft, Color.white, 0.13f, 0.5f, 0.8f, 0.95f, true);
            Txt(r, "Combinación: " + cb.name, 20, TextAnchor.MiddleLeft, new Color(0.85f, 0.9f, 1f), 0.13f, 0.06f, 0.8f, 0.5f);
            AddButton(r, "Ver diagrama", new Color(0.25f, 0.45f, 0.85f), 0.82f, 0.18f, 0.99f, 0.82f, () => ShowDiagram(cb.diagram, () => OpenMenu(4)), 20);
        }
    }

    // ------------------------------------------------------------------ Taller de Arquitectura (crafteo)

    /// <summary>Carta de servicio: cuadro del color de su categoría con el icono, nombre y cantidad.</summary>
    void Card(Transform parent, Crafting.CardDef c, int count, Vector2 anchorMin, Vector2 anchorMax, bool dim)
    {
        var card = UIFactory.Box(parent, "Carta", new Color(0.97f, 0.97f, 0.99f, dim ? 0.35f : 1f));
        card.sprite = Icons.Rounded;
        card.type = Image.Type.Sliced;
        card.rectTransform.anchorMin = anchorMin;
        card.rectTransform.anchorMax = anchorMax;
        card.rectTransform.offsetMin = card.rectTransform.offsetMax = Vector2.zero;
        var tile = UIFactory.Box(card.transform, "Icono", new Color(c.color.r, c.color.g, c.color.b, dim ? 0.4f : 1f));
        tile.sprite = Icons.RoundedSmall;
        tile.type = Image.Type.Sliced;
        UIFactory.SetAnchors(tile.rectTransform, 0.14f, 0.38f, 0.86f, 0.92f);
        tile.preserveAspect = true;
        var icon = UIFactory.Box(tile.transform, "Simbolo", Color.white);
        icon.sprite = Icons.Get(c.icon);
        icon.preserveAspect = true;
        UIFactory.SetAnchors(icon.rectTransform, 0.15f, 0.15f, 0.85f, 0.85f);
        var name = Txt(card.transform, c.name, 18, TextAnchor.MiddleCenter, new Color(0.14f, 0.18f, 0.24f, dim ? 0.5f : 1f), 0.04f, 0.12f, 0.96f, 0.36f, true);
        name.resizeTextForBestFit = true;
        name.resizeTextMinSize = 10;
        name.resizeTextMaxSize = 18;
        if (count >= 0)
        {
            var badge = UIFactory.Box(card.transform, "Cantidad", count > 0 ? Story.AwsOrange : new Color(0.5f, 0.5f, 0.55f));
            badge.sprite = Icons.Get("orb");
            UIFactory.SetAnchors(badge.rectTransform, 0.68f, 0.78f, 0.98f, 1.02f);
            badge.preserveAspect = true;
            Txt(badge.transform, "x" + count, 18, TextAnchor.MiddleCenter, Color.white, 0f, 0f, 1f, 1f, true);
        }
    }

    void WorkshopTab(RectTransform body)
    {
        var s = game.save;
        Txt(body, "Tus cartas de servicio", 26, TextAnchor.MiddleLeft, Gold, 0f, 0.93f, 0.5f, 1f, true);
        Txt(body, "Consíguelas en cofres, enemigos y jefes. Combínalas en arquitecturas reales para mejoras permanentes.", 20, TextAnchor.MiddleLeft,
            new Color(1, 1, 1, 0.7f), 0.3f, 0.93f, 1f, 1f);
        for (int i = 0; i < Crafting.Cards.Length; i++)
        {
            float x0 = (i % 12) / 12f;
            Card(body, Crafting.Cards[i], s.cards[i], new Vector2(x0 * 0.985f + 0.004f, 0.66f), new Vector2((x0 + 1f / 12f) * 0.985f - 0.004f, 0.92f), s.cards[i] == 0);
        }
        Txt(body, "Arquitecturas", 26, TextAnchor.MiddleLeft, Gold, 0f, 0.58f, 0.5f, 0.65f, true);
        var rows = ScrollList(body, 0, 0, 1, 0.58f, Crafting.Recipes.Length, 150);
        for (int i = 0; i < Crafting.Recipes.Length; i++)
        {
            int idx = i;
            var r = Crafting.Recipes[i];
            bool done = Crafting.Crafted(s, i), can = Crafting.CanCraft(s, i);
            var row = Row(rows, i, 150, done ? new Color(0.3f, 0.8f, 0.4f, 0.16f) : can ? new Color(1f, 0.6f, 0.1f, 0.18f) : new Color(1, 1, 1, 0.05f));
            // Ingredientes: carta + carta (+ carta)
            float x = 0.01f;
            for (int k = 0; k < r.cards.Length; k++)
            {
                int ci = Crafting.CardIndex(r.cards[k]);
                Card(row, Crafting.Cards[ci], -1, new Vector2(x, 0.08f), new Vector2(x + 0.075f, 0.92f), !done && s.cards[ci] == 0);
                x += 0.075f;
                if (k < r.cards.Length - 1) { Txt(row, "+", 36, TextAnchor.MiddleCenter, Gold, x, 0.2f, x + 0.025f, 0.8f, true); x += 0.025f; }
            }
            Txt(row, "=", 40, TextAnchor.MiddleCenter, Gold, 0.3f, 0.2f, 0.33f, 0.8f, true);
            Txt(row, r.name, 28, TextAnchor.MiddleLeft, Color.white, 0.34f, 0.55f, 0.78f, 0.95f, true);
            Txt(row, r.description + "\n<color=#FFC75A>" + r.reward + "</color>", 20, TextAnchor.UpperLeft, new Color(0.85f, 0.9f, 1f), 0.34f, 0.04f, 0.8f, 0.58f).supportRichText = true;
            if (done)
                AddButton(row, "Desplegada · Ver diagrama", new Color(0.25f, 0.55f, 0.35f), 0.81f, 0.2f, 0.99f, 0.8f, () => ShowDiagram(r.diagram, () => OpenMenu(7)), 22);
            else
                AddButton(row, can ? "Desplegar" : "Faltan cartas", can ? Story.AwsOrange : new Color(0.3f, 0.3f, 0.35f), 0.81f, 0.2f, 0.99f, 0.8f, () =>
                {
                    if (!can) { AudioFx.Play("error", 0.5f); return; }
                    CloseModal();
                    game.Craft(idx);
                }, 24);
        }
    }

    // ------------------------------------------------------------------ Salas multijugador

    void RoomsPanel(RectTransform body)
    {
        var net = Net.I;
        if (net != null) net.RequestRooms();
        Txt(body, "Salas multijugador", 26, TextAnchor.MiddleLeft, Gold, 0f, 0.93f, 0.5f, 1f, true);
        string status = net == null ? "sin conexión" : net.IsConnected ? "Estás en " + net.Room + "  ·  dificultad " + (Game.PartyScale > 1.01f ? "+" + Mathf.RoundToInt((Game.PartyScale - 1f) * 100f) + " %" : "normal") : net.Status;
        Txt(body, status + "   (cuantos más jugadores en la sala, más fuertes los enemigos y mejor el botín en equipo)", 20, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.75f), 0.3f, 0.93f, 1f, 1f);
        for (int i = 0; i < Net.Rooms.Length; i++)
        {
            string room = Net.Rooms[i];
            int players = 0;
            if (net != null) foreach (var ri in net.RoomList) if (ri.room == room) players = ri.players;
            bool here = net != null && net.Room == room;
            if (here && net.IsConnected) players = Mathf.Max(players, net.RoomPlayers);
            float x0 = i * 0.25f;
            var b = AddButton(body, "Nubaria " + (i + 1) + "\n" + players + (players == 1 ? " jugador" : " jugadores"),
                              here ? Story.AwsOrange : new Color(0.22f, 0.28f, 0.45f), x0 + 0.005f, 0.75f, x0 + 0.245f, 0.92f, () =>
                              {
                                  if (Net.I != null) { Net.I.JoinRoom(room); Toast("Entraste en la sala " + room); }
                                  OpenMenu(5);
                              }, 24);
            if (here) b.gameObject.AddComponent<Outline>().effectColor = Color.white;
        }
    }

    /// <summary>Jugadores de tu sala: nivel, distancia y un botón para viajar hasta ellos.</summary>
    void RoomPlayers(RectTransform body)
    {
        var box = UIFactory.Area(body, "Jugadores", new Color(1, 1, 1, 0.05f), 0.62f, 0f, 1f, 0.72f);
        box.sprite = Icons.Rounded;
        box.type = Image.Type.Sliced;
        var bx = box.rectTransform;
        Txt(bx, "Jugadores en tu sala", 26, TextAnchor.MiddleLeft, Gold, 0.04f, 0.9f, 0.96f, 0.99f, true);
        var list = new List<RemotePlayer>();
        if (Net.I != null) foreach (var rp in Net.I.Players) if (rp != null) list.Add(rp);
        if (list.Count == 0)
        {
            var empty = Txt(bx, "Todavía no hay nadie más en esta sala.\n\nInvita a alguien a entrar en la misma sala: os veréis en el mundo y en el mapa, con vuestras armas y armaduras.\n\n" +
                                "Jugar en equipo da +25 % de XP, botín compartido al derrotar jefes y curación compartida con el Snapshot EBS. " +
                                "Con el botón de gestos puedes usar el chat rápido y dejar una señal para que te encuentren.", 21, TextAnchor.UpperLeft, new Color(0.9f, 0.93f, 1f, 0.85f), 0.04f, 0.04f, 0.96f, 0.88f);
            empty.resizeTextMinSize = 14;
            return;
        }
        var rows = ScrollList(bx, 0.02f, 0.14f, 0.98f, 0.89f, list.Count, 84);
        Vector3 me = game.player.transform.position;
        for (int i = 0; i < list.Count; i++)
        {
            var rp = list[i];
            var r = Row(rows, i, 84, new Color(rp.Tint.r, rp.Tint.g, rp.Tint.b, 0.14f));
            IconTile(r, "user", new Color(rp.Tint.r * 0.8f, rp.Tint.g * 0.8f, rp.Tint.b * 0.8f), 0.02f, 0.12f, 0.16f, 0.88f);
            Txt(r, rp.PlayerName, 24, TextAnchor.MiddleLeft, Color.white, 0.19f, 0.48f, 0.7f, 0.94f, true);
            Txt(r, "Nivel " + rp.Level + "  ·  a " + Mathf.RoundToInt(Vector3.Distance(me, rp.transform.position)) + " m", 18, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.7f), 0.19f, 0.08f, 0.7f, 0.48f);
            AddButton(r, "Ir con " + (rp.PlayerName.Length > 8 ? "él" : rp.PlayerName), Story.AwsOrange, 0.7f, 0.14f, 0.98f, 0.86f, () =>
            {
                if (rp == null) { OpenMenu(5); return; }
                Vector3 p = rp.transform.position + new Vector3(2.5f, 0, -2.5f);
                game.player.Teleport(World.Ground(p.x, p.z));
                game.cam.SnapBehind();
                CloseModal();
                Toast("Has viajado junto a " + rp.PlayerName);
                game.QuickChat(0);
            }, 19);
        }
        Txt(bx, "En equipo: +25 % de XP, botín compartido de jefes y Snapshot EBS que cura a los que estén cerca.", 17, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.65f), 0.04f, 0.01f, 0.96f, 0.13f);
    }

    Image speakRoot;
    Text speakText;
    float speakCheck;
    RectTransform settingsRows;
    float settingsScroll;

    /// <summary>Vuelve a dibujar los ajustes sin perder el punto por el que ibas.</summary>
    void RefreshSettings()
    {
        if (settingsRows != null) settingsScroll = settingsRows.anchoredPosition.y;
        AudioFx.Click();
        OpenMenu(6);
    }

    /// <summary>Un ajuste: icono, nombre, para qué sirve y sus opciones (la activa, resaltada).</summary>
    void SettingRow(RectTransform rows, ref float y, string icon, Color tint, string title, string desc, string[] options, int current, Action<int> pick)
    {
        var r = MissionBlock(rows, ref y, 108, new Color(1f, 1f, 1f, 0.06f));
        IconTile(r, icon, tint, 0.012f, 0.14f, 0.066f, 0.86f);
        Txt(r, title, 28, TextAnchor.MiddleLeft, Color.white, 0.082f, 0.5f, 0.5f, 0.96f, true);
        var d = Txt(r, desc, 21, TextAnchor.MiddleLeft, new Color(0.8f, 0.86f, 1f, 0.85f), 0.082f, 0.06f, 0.53f, 0.52f);
        d.resizeTextForBestFit = true; d.resizeTextMinSize = 14; d.resizeTextMaxSize = 21;
        float w = 0.44f / Mathf.Max(2, options.Length);
        float x0 = 0.99f - w * options.Length;
        for (int k = 0; k < options.Length; k++)
        {
            int choice = k;
            bool on = k == current;
            var b = AddButton(r, options[k], on ? Story.AwsOrange : new Color(0.2f, 0.23f, 0.33f), x0 + k * w, 0.2f, x0 + (k + 1) * w - 0.008f, 0.8f, () => { pick(choice); RefreshSettings(); }, 24);
            if (on) b.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.92f, 0.6f, 0.9f);
        }
    }

    void SettingsTab(RectTransform body)
    {
        var s = game.save;
        var rows = ScrollList(body, 0f, 0f, 1f, 1f, 1, 2000);
        settingsRows = rows;
        float y = 0f;
        Color blue = new Color(0.3f, 0.5f, 0.9f), green = new Color(0.25f, 0.65f, 0.45f), violet = new Color(0.55f, 0.4f, 0.9f);

        // ---- Aspecto de Cody
        MissionHeader(rows, ref y, "ASPECTO DE CODY", "Los demás jugadores te ven así", Story.AwsOrange);
        var skins = MissionBlock(rows, ref y, 190, new Color(1f, 1f, 1f, 0.06f));
        int n = Cody.Skins.Length;
        for (int i = 0; i < n; i++)
        {
            int idx = i;
            var def = Cody.Skins[i];
            bool on = i == Cody.Selected;
            float x0 = 0.012f + i * (0.976f / n), x1 = x0 + 0.976f / n - 0.012f;
            var b = AddButton(skins, "", def.skin, x0, 0.34f, x1, 0.92f, () =>
            {
                Cody.Selected = idx;
                // Cody cambia de aspecto al momento (el del juego, el del inventario y el de la pantalla de título)
                foreach (var c in FindObjectsByType<Cody>(FindObjectsSortMode.None)) if (c.GetComponentInParent<RemotePlayer>() == null) c.SetSkin(idx);
                Toast("Aspecto de Cody: " + def.name);
                RefreshSettings();
            }, 20);
            UIFactory.Area(b.transform, "Escamas", def.dark, 0.08f, 0.72f, 0.92f, 0.9f).raycastTarget = false;
            var belly = UIFactory.Area(b.transform, "Panza", def.belly, 0.25f, 0.1f, 0.75f, 0.5f);
            belly.sprite = Icons.RoundedSmall;
            belly.type = Image.Type.Sliced;
            belly.raycastTarget = false;
            if (on)
            {
                var o = b.gameObject.AddComponent<Outline>();
                o.effectColor = Gold;
                o.effectDistance = new Vector2(4, -4);
            }
            Txt(skins, def.name, on ? 23 : 21, TextAnchor.MiddleCenter, on ? Gold : new Color(1, 1, 1, 0.85f), x0 - 0.01f, 0.04f, x1 + 0.01f, 0.32f, on);
        }

        // ---- Sonido y voz
        MissionHeader(rows, ref y, "SONIDO Y VOZ", "", blue);
        SettingRow(rows, ref y, "stream", blue, "Efectos de sonido", "Golpes, hechizos, avisos y voces de los personajes.", new[] { "No", "Sí" }, AudioFx.SoundOn ? 1 : 0,
            v => { AudioFx.SoundOn = v == 1; AudioFx.RefreshSettings(); });
        SettingRow(rows, ref y, "orb", blue, "Música", "Cada región tiene su tema; cambia cuando hay batalla.", new[] { "No", "Sí" }, AudioFx.MusicOn ? 1 : 0,
            v => { AudioFx.MusicOn = v == 1; AudioFx.RefreshSettings(); });
        SettingRow(rows, ref y, "user", blue, "Micrófono del chat de voz", "Seguido: se oye continuo y natural. Por voz: solo se envía cuando hablas (gasta menos datos).",
            new[] { "Por voz", "Seguido" }, VoiceChat.Continuous ? 1 : 0, v => { VoiceChat.Continuous = v == 1; });

        // ---- Cámara
        MissionHeader(rows, ref y, "CÁMARA", "", green);
        SettingRow(rows, ref y, "map", green, "Seguimiento", "Suave: se coloca sola detrás de Cody al correr. Libre: solo la mueves tú.", new[] { "Libre", "Suave" }, CameraRig.FollowMode ? 1 : 0,
            v => { CameraRig.FollowMode = v == 1; });
        SettingRow(rows, ref y, "arrow", green, "Sensibilidad", "Cuánto gira la cámara al arrastrar el dedo.", CameraRig.SensNames, CameraRig.SensLevel, v => { CameraRig.SensLevel = v; });

        // ---- Gráficos
        MissionHeader(rows, ref y, "GRÁFICOS Y FLUIDEZ", "Ahora: " + Mathf.RoundToInt(Game.Fps) + " fotogramas por segundo", violet);
        SettingRow(rows, ref y, "bolt", violet, "Fluidez", "Límite de fotogramas. Si el juego va a tirones o el celular se calienta, baja a 30.", Game.FpsNames, Game.FpsLevel, v => { Game.FpsLevel = v; });
        bool shadows = QualitySettings.shadows != ShadowQuality.Disable;
        SettingRow(rows, ref y, "cloud", violet, "Sombras", "Quitarlas hace que el juego vaya más ligero.", new[] { "No", "Sí" }, shadows ? 1 : 0,
            v => { QualitySettings.shadows = v == 1 ? ShadowQuality.HardOnly : ShadowQuality.Disable; PlayerPrefs.SetInt("shadows", v); });
        SettingRow(rows, ref y, "burst", violet, "Efectos visuales", "Brillos y color de la imagen. En Bajos el juego va más ligero.", new[] { "Bajos", "Altos" }, PostFX.Enabled ? 1 : 0,
            v => { PostFX.Enabled = v == 1; PlayerPrefs.SetInt("postfx", v); });

        // ---- Juego
        Color red = new Color(0.85f, 0.35f, 0.3f);
        MissionHeader(rows, ref y, "JUEGO", "Multijugador: " + (Net.I != null ? Net.I.Status : "desactivado"), red);
        SettingRow(rows, ref y, "shield", red, "Amenaza", "Normal · Incidente: enemigos +40 % y botín +30 % · Caos: enemigos +90 % y botín +70 %.", Game.ThreatNames, Mathf.Clamp(s.threat, 0, 2),
            v => { s.threat = v; game.SaveNow(); });
        var ctl = MissionBlock(rows, ref y, 108, new Color(1f, 1f, 1f, 0.06f));
        IconTile(ctl, "menu", red, 0.012f, 0.14f, 0.066f, 0.86f);
        Txt(ctl, "Controles táctiles", 28, TextAnchor.MiddleLeft, Color.white, 0.082f, 0.5f, 0.5f, 0.96f, true);
        Txt(ctl, "Mueve y cambia de tamaño el joystick y los botones a tu gusto.", 21, TextAnchor.MiddleLeft, new Color(0.8f, 0.86f, 1f, 0.85f), 0.082f, 0.06f, 0.6f, 0.52f);
        AddButton(ctl, "Personalizar", Story.AwsOrange, 0.74f, 0.2f, 0.982f, 0.8f, EditControls, 24);
        var keysRow = MissionBlock(rows, ref y, 108, new Color(1f, 1f, 1f, 0.06f));
        IconTile(keysRow, "api", red, 0.012f, 0.14f, 0.066f, 0.86f);
        Txt(keysRow, "Teclado y ratón", 28, TextAnchor.MiddleLeft, Color.white, 0.082f, 0.5f, 0.5f, 0.96f, true);
        Txt(keysRow, "En computadora y en la versión web: lista de todas las teclas (también con H).", 21, TextAnchor.MiddleLeft, new Color(0.8f, 0.86f, 1f, 0.85f), 0.082f, 0.06f, 0.7f, 0.52f);
        AddButton(keysRow, "Ver controles", new Color(0.25f, 0.45f, 0.85f), 0.74f, 0.2f, 0.982f, 0.8f, ShowControls, 24);
        var help = MissionBlock(rows, ref y, 230, new Color(1f, 1f, 1f, 0.04f));
        var helpText = Txt(help, "<b>Táctil:</b> joystick a la izquierda; arrastra por la derecha para girar la cámara y pellizca con dos dedos para acercarla. " +
                      "Espada: combo de 3 golpes · Bota: patada · Flechas azules: rodar (invulnerable) · Cubo: Objetos S3 · λ, EC2, DDB, CF e IAM: hechizos.\n" +
                      "<b>Teclado y ratón:</b> WASD mover, un clic en el juego captura el ratón y moverlo gira la cámara (Esc lo suelta; también valen las flechas), rueda acercarla, clic izquierdo (se puede mantener) o J atacar, clic derecho o F patada, Espacio saltar, K rodar, Shift correr, L disparar, 1-5 hechizos, R definitiva, Q curar, E interactuar, M mapa, Tab o Esc menú, H todos los controles.\n" +
                      "<b>Mando:</b> A saltar · X atacar · B rodar (mantener: correr) · Y interactuar · Start menú.",
            22, TextAnchor.UpperLeft, new Color(0.85f, 0.9f, 1f), 0.015f, 0.06f, 0.985f, 0.94f);
        helpText.supportRichText = true;
        helpText.resizeTextForBestFit = true; helpText.resizeTextMinSize = 14; helpText.resizeTextMaxSize = 22;
        var quit = MissionBlock(rows, ref y, 100, new Color(0, 0, 0, 0), false);
        AddButton(quit, "Guardar y volver al título", new Color(0.5f, 0.3f, 0.3f), 0.3f, 0.08f, 0.7f, 0.92f, () => { CloseModal(); game.QuitToTitle(); }, 26);

        rows.sizeDelta = new Vector2(0, y + 10f);
        rows.anchoredPosition = new Vector2(0, Mathf.Clamp(settingsScroll, 0f, Mathf.Max(0f, y - 600f)));
    }

    // ------------------------------------------------------------------ Pantalla de título

    public void ShowTitle(bool hasSave, Action play, Action newGame)
    {
        titleReopen = () => ShowTitle(hasSave, play, newGame);
        showingTitle = true;
        if (modalPanel != null) Destroy(modalPanel.gameObject);
        modalRoot.SetActive(true);
        modalRoot.GetComponent<Image>().color = new Color(0, 0, 0, 0f);
        var panel = UIFactory.Box(modalRoot.transform, "Title", new Color(0, 0, 0, 0));
        UIFactory.Stretch(panel.rectTransform);
        modalPanel = panel.rectTransform;
        if (game.cam != null) game.cam.titleMode = true;

        // Degradado oscuro a la izquierda para que el texto se lea sobre el mundo
        var shade = new GameObject("Sombra", typeof(RectTransform)).AddComponent<RawImage>();
        shade.transform.SetParent(panel.transform, false);
        shade.texture = HorizontalFade();
        shade.raycastTarget = false;
        UIFactory.SetAnchors(shade.rectTransform, 0f, 0f, 0.62f, 1f);

        var logo = Txt(panel.transform, "AWS QUEST", 150, TextAnchor.MiddleLeft, Story.AwsOrange, 0.05f, 0.7f, 0.6f, 0.9f, true);
        logo.gameObject.AddComponent<Outline>().effectColor = new Color(0.25f, 0.1f, 0f);
        logo.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(6, -8);
        var sub = Txt(panel.transform, "LAS CRÓNICAS DE CODY", 52, TextAnchor.MiddleLeft, Color.white, 0.055f, 0.62f, 0.6f, 0.7f, true);
        sub.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3, -3);
        var line = UIFactory.Box(panel.transform, "Line", new Color(1f, 0.75f, 0.3f, 0.9f));
        UIFactory.SetAnchors(line.rectTransform, 0.055f, 0.605f, 0.36f, 0.61f);
        Txt(panel.transform, "Un RPG de mundo abierto para aprender los servicios de AWS", 30, TextAnchor.MiddleLeft, new Color(1f, 0.93f, 0.8f), 0.055f, 0.54f, 0.6f, 0.6f);

        float y = 0.42f;
        Action enter = () =>
        {
            titleReopen = null;
            CloseModal();
            if (game.cam != null) game.cam.titleMode = false;
            play();
        };
        var main = GlassButton(panel.rectTransform, hasSave ? "Continuar" : "Comenzar aventura", true, 0.055f, y, 0.36f, y + 0.09f, enter);
        TitleRooms(panel.rectTransform, enter);
        y -= 0.105f;
        if (hasSave)
        {
            GlassButton(panel.rectTransform, "Nueva partida", false, 0.055f, y, 0.36f, y + 0.085f, () =>
                Confirm("¿Nueva partida?", "Se borrará tu progreso actual en este dispositivo.", "Sí, empezar de cero", "Cancelar", newGame));
            y -= 0.1f;
        }
        GlassButton(panel.rectTransform, "Ranking mundial", false, 0.055f, y, 0.36f, y + 0.085f, () => OpenMenu(5));
        y -= 0.1f;
        GlassButton(panel.rectTransform, "Ajustes", false, 0.055f, y, 0.36f, y + 0.085f, () => OpenMenu(6));
        // Aspecto de Cody, a la vista desde el primer momento: se elige debajo del propio Cody y cambia al instante.
        // El primero (Clásico) es el de siempre y es el que viene elegido.
        var skinBox = UIFactory.Area(panel.rectTransform, "Aspectos", new Color(0.03f, 0.05f, 0.1f, 0.6f), 0.635f, 0.02f, 0.985f, 0.15f);
        skinBox.sprite = Icons.Rounded;
        skinBox.type = Image.Type.Sliced;
        var skinName = Txt(skinBox.transform, "Aspecto de Cody: " + Cody.Skins[Cody.Selected].name, 24, TextAnchor.MiddleCenter, Color.white, 0.03f, 0.66f, 0.97f, 0.98f, true);
        int ns = Cody.Skins.Length;
        var marks = new Outline[ns];
        for (int i = 0; i < ns; i++)
        {
            int idx = i;
            var def = Cody.Skins[i];
            float x0 = 0.025f + i * (0.95f / ns), x1 = x0 + 0.95f / ns - 0.018f;
            var b = AddButton(skinBox.rectTransform, "", def.skin, x0, 0.1f, x1, 0.62f, () =>
            {
                Cody.Selected = idx;
                foreach (var c in FindObjectsByType<Cody>(FindObjectsSortMode.None)) if (c.GetComponentInParent<RemotePlayer>() == null) c.SetSkin(idx);
                skinName.text = "Aspecto de Cody: " + def.name;
                for (int k = 0; k < ns; k++) marks[k].enabled = k == idx;
            }, 20);
            var belly = UIFactory.Area(b.transform, "Panza", def.belly, 0.25f, 0.12f, 0.75f, 0.55f);
            belly.sprite = Icons.RoundedSmall;
            belly.type = Image.Type.Sliced;
            belly.raycastTarget = false;
            marks[i] = b.gameObject.AddComponent<Outline>();
            marks[i].effectColor = Gold;
            marks[i].effectDistance = new Vector2(4, -4);
            marks[i].enabled = i == Cody.Selected;
        }
        Txt(panel.transform, "Hackathon de Código Facilito  ·  AWS: CloudFront, S3, API Gateway, Lambda y DynamoDB  ·  v2.0", 22, TextAnchor.MiddleLeft,
            new Color(1, 1, 1, 0.65f), 0.055f, 0.02f, 0.9f, 0.07f).gameObject.AddComponent<Shadow>();
        AudioFx.Music("explore");
    }

    // Partidas en línea del menú de inicio: cuatro salas con sus jugadores; un toque y entras
    Text[] titleRoomCount;
    Text[] titleRoomTag;
    Image[] titleRoomRow;
    Text titleRoomStatus;
    float titleRoomTimer;

    void TitleRooms(RectTransform panel, Action enter)
    {
        var box = UIFactory.Area(panel, "Partidas", new Color(0.03f, 0.05f, 0.1f, 0.7f), 0.385f, 0.105f, 0.612f, 0.51f);
        box.sprite = Icons.Rounded;
        box.type = Image.Type.Sliced;
        Txt(box.transform, "Partidas en línea", 28, TextAnchor.MiddleLeft, Gold, 0.06f, 0.875f, 0.96f, 0.985f, true);
        titleRoomStatus = Txt(box.transform, "", 19, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.75f), 0.06f, 0.795f, 0.96f, 0.875f);
        int n = Net.Rooms.Length;
        titleRoomCount = new Text[n];
        titleRoomTag = new Text[n];
        titleRoomRow = new Image[n];
        for (int i = 0; i < n; i++)
        {
            string room = Net.Rooms[i];
            float y1 = 0.78f - i * 0.19f, y0 = y1 - 0.17f;
            var row = UIFactory.Area(box.transform, "Partida", new Color(1f, 1f, 1f, 0.08f), 0.04f, y0, 0.96f, y1);
            row.sprite = Icons.RoundedSmall;
            row.type = Image.Type.Sliced;
            titleRoomRow[i] = row;
            Txt(row.transform, "Partida " + (i + 1), 26, TextAnchor.MiddleLeft, Color.white, 0.05f, 0.48f, 0.6f, 0.98f, true);
            titleRoomCount[i] = Txt(row.transform, "", 20, TextAnchor.MiddleLeft, new Color(0.7f, 0.95f, 0.8f), 0.05f, 0.04f, 0.62f, 0.5f);
            Text l;
            var b = UIFactory.Btn(row.transform, "Unirse", 24, new Color(1f, 0.6f, 0f, 0.95f), () =>
            {
                if (Net.I != null) Net.I.JoinRoom(room);
                enter();
            }, out l);
            UIFactory.SetAnchors(b.image.rectTransform, 0.62f, 0.14f, 0.97f, 0.86f);
            l.fontStyle = FontStyle.Bold;
            titleRoomTag[i] = l;
        }
        titleRoomTimer = 0f;
        UpdateTitleRooms();
    }

    void UpdateTitleRooms()
    {
        if (titleRoomStatus == null || titleRoomCount == null) return;
        var net = Net.I;
        titleRoomTimer -= Time.unscaledDeltaTime;
        if (titleRoomTimer <= 0f) { titleRoomTimer = 2f; if (net != null) net.RequestRooms(); }
        bool online = net != null && net.IsConnected;
        titleRoomStatus.text = online ? "Elige con quién jugar: un toque y entras" : net == null ? "Sin conexión: jugarás en solitario" : "Conectando con AWS…";
        for (int i = 0; i < titleRoomCount.Length; i++)
        {
            if (titleRoomCount[i] == null) return;
            string room = Net.Rooms[i];
            int players = 0;
            if (net != null) foreach (var ri in net.RoomList) if (ri.room == room) players = ri.players;
            bool here = net != null && net.Room == room;
            // En tu sala te cuentas a ti: los demás son los que encontrarás al entrar
            int others = here && online ? Mathf.Max(players, net.RoomPlayers) - 1 : players;
            others = Mathf.Max(0, others);
            titleRoomCount[i].text = !online ? "—" : others == 0 ? "Vacía: sé el primero" : others == 1 ? "1 jugador dentro" : others + " jugadores dentro";
            titleRoomCount[i].color = others > 0 ? new Color(0.6f, 1f, 0.7f) : new Color(1f, 1f, 1f, 0.6f);
            titleRoomRow[i].color = here ? new Color(1f, 0.6f, 0f, 0.22f) : new Color(1f, 1f, 1f, 0.08f);
            titleRoomTag[i].text = here ? "Entrar" : "Unirse";
        }
    }

    static Texture2D fade;
    static Texture2D HorizontalFade()
    {
        if (fade != null) return fade;
        fade = new Texture2D(64, 4);
        fade.wrapMode = TextureWrapMode.Clamp;
        for (int x = 0; x < 64; x++)
            for (int y = 0; y < 4; y++)
                fade.SetPixel(x, y, new Color(0.02f, 0.03f, 0.08f, Mathf.Lerp(0.85f, 0f, Mathf.Pow(x / 63f, 1.4f))));
        fade.Apply();
        return fade;
    }

    Button GlassButton(RectTransform parent, string label, bool primary, float x0, float y0, float x1, float y1, Action a)
    {
        var b = AddButton(parent, label, primary ? new Color(1f, 0.6f, 0f, 0.92f) : new Color(1f, 1f, 1f, 0.16f), x0, y0, x1, y1, a, primary ? 40 : 32);
        var o = b.gameObject.AddComponent<Outline>();
        o.effectColor = primary ? new Color(1f, 0.9f, 0.6f, 0.8f) : new Color(1f, 1f, 1f, 0.35f);
        o.effectDistance = new Vector2(2, -2);
        var t = b.GetComponentInChildren<Text>();
        t.alignment = TextAnchor.MiddleLeft;
        t.rectTransform.offsetMin = new Vector2(40, 0);
        if (primary) t.fontStyle = FontStyle.Bold;
        return b;
    }

    /// <summary>Selección de clase: Cody en 3D con el color de la clase, lista de clases y detalle con estadísticas.</summary>
    public void ShowClassSelect(Action<string> done)
    {
        if (Autopilot) { done("backend"); return; }
        ShowClassPage(0, done);
    }

    static Cody previewRig;

    void ShowClassPage(int selected, Action<string> done)
    {
        var cl = Story.Classes[selected];
        var c = OpenModal("Elige tu clase", 1800, 980, false);
        // Personaje
        var frame = UIFactory.Area(c, "Personaje", new Color(0.07f, 0.08f, 0.13f, 1f), 0f, 0f, 0.3f, 1f);
        frame.sprite = Icons.Rounded;
        frame.type = Image.Type.Sliced;
        frame.gameObject.AddComponent<Outline>().effectColor = new Color(cl.color.r, cl.color.g, cl.color.b, 0.9f);
        var raw = new GameObject("Vista", typeof(RectTransform)).AddComponent<RawImage>();
        raw.transform.SetParent(frame.transform, false);
        raw.texture = CodyPreview();
        UIFactory.SetAnchors(raw.rectTransform, 0.03f, 0.1f, 0.97f, 0.98f);
        if (previewRig == null) previewRig = GameObject.Find("Cody vista previa").GetComponent<Cody>();
        previewRig.SetAccent(cl.color);
        previewRig.PlayEmote(selected == 0 ? 3 : selected == 1 ? 0 : selected == 2 ? 2 : 5);
        Txt(frame.transform, "Cody", 34, TextAnchor.MiddleCenter, Color.white, 0f, 0.02f, 1f, 0.1f, true);

        // Lista de clases
        for (int i = 0; i < Story.Classes.Length; i++)
        {
            int idx = i;
            var k = Story.Classes[i];
            bool on = i == selected;
            var b = AddButton(c, "", on ? k.color : new Color(k.color.r * 0.35f, k.color.g * 0.35f, k.color.b * 0.35f, 0.95f), 0.32f, 0.78f - i * 0.2f, 0.56f, 0.96f - i * 0.2f,
                              () => ShowClassPage(idx, done), 30);
            var ic = UIFactory.Box(b.transform, "Icono", Color.white);
            ic.sprite = Icons.Get(k.id == "seguridad" ? "iam" : k.id == "backend" ? "dynamo" : k.id == "vibecoder" ? "lambda" : "ec2");
            ic.raycastTarget = false;
            UIFactory.SetAnchors(ic.rectTransform, 0.04f, 0.2f, 0.2f, 0.8f);
            ic.preserveAspect = true;
            Txt(b.transform, k.name, 30, TextAnchor.MiddleLeft, Color.white, 0.24f, 0.45f, 0.98f, 0.92f, true);
            Txt(b.transform, k.role, 22, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.8f), 0.24f, 0.08f, 0.98f, 0.45f);
            if (on) b.gameObject.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.9f);
        }

        // Detalle
        var d = UIFactory.Area(c, "Detalle", new Color(cl.color.r * 0.18f, cl.color.g * 0.18f, cl.color.b * 0.18f, 0.95f), 0.58f, 0f, 1f, 1f);
        d.sprite = Icons.Rounded;
        d.type = Image.Type.Sliced;
        Txt(d.transform, cl.name, 44, TextAnchor.MiddleLeft, cl.color + new Color(0.3f, 0.3f, 0.3f), 0.06f, 0.86f, 0.96f, 0.97f, true);
        Txt(d.transform, cl.role, 28, TextAnchor.MiddleLeft, Gold, 0.06f, 0.79f, 0.96f, 0.86f);
        Txt(d.transform, cl.description, 24, TextAnchor.UpperLeft, Color.white, 0.06f, 0.66f, 0.94f, 0.79f);

        // Diagrama de habilidades: radar con las cinco estadísticas
        var radarHolder = UIFactory.Rect(d.transform, "Radar");
        UIFactory.SetAnchors(radarHolder, 0.06f, 0.27f, 0.56f, 0.64f);
        var vals = new float[5];
        for (int st = 0; st < 5; st++) vals[st] = cl.stats[st] / 5f;
        Radar.Build(radarHolder, vals, 120f, new Color(cl.color.r * 0.75f, cl.color.g * 0.75f, cl.color.b * 0.75f, 1f), cl.color + new Color(0.35f, 0.35f, 0.35f));
        for (int st = 0; st < 5; st++)
        {
            float ang = Mathf.PI / 2f - st * Mathf.PI * 2f / 5f;
            float cx = 0.5f + Mathf.Cos(ang) * 0.4f, cy = 0.5f + Mathf.Sin(ang) * 0.46f;
            Txt(radarHolder, Story.StatNames[st] + "  " + cl.stats[st], 20, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.92f), cx - 0.2f, cy - 0.06f, cx + 0.2f, cy + 0.06f, true);
        }

        // Árbol de habilidades: las ventajas de la clase conectadas como nodos
        var perks = cl.perks.Split('·');
        var tree = UIFactory.Rect(d.transform, "Arbol");
        UIFactory.SetAnchors(tree, 0.58f, 0.27f, 0.96f, 0.64f);
        Txt(tree, "ÁRBOL DE HABILIDADES", 18, TextAnchor.MiddleCenter, Gold, 0f, 0.9f, 1f, 1f, true);
        int np = perks.Length;
        for (int k = 0; k < np; k++)
        {
            float y1 = 0.8f - k * (0.78f / Mathf.Max(1, np - 1 + 0.0001f)) * (np > 1 ? 1f : 0f);
            if (k + 1 < np)
            {
                float y2 = 0.8f - (k + 1) * (0.78f / Mathf.Max(1, np - 1));
                var link = UIFactory.Area(tree, "Enlace", new Color(cl.color.r, cl.color.g, cl.color.b, 0.7f), 0.105f, y2, 0.125f, y1);
                link.raycastTarget = false;
            }
            var node = UIFactory.Box(tree, "Nodo", cl.color + new Color(0.1f, 0.1f, 0.1f));
            node.sprite = Icons.Get("orb");
            node.raycastTarget = false;
            node.rectTransform.anchorMin = node.rectTransform.anchorMax = new Vector2(0.115f, y1);
            node.rectTransform.sizeDelta = new Vector2(46, 46);
            node.gameObject.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.8f);
            Txt(node.transform, (k + 1).ToString(), 22, TextAnchor.MiddleCenter, Color.white, 0f, 0f, 1f, 1f, true);
            Txt(tree, perks[k].Trim(), 21, TextAnchor.MiddleLeft, Color.white, 0.22f, y1 - 0.09f, 1f, y1 + 0.09f);
        }
        string id = cl.id;
        var go = AddButton((RectTransform)d.transform, "Ser " + cl.name, cl.color, 0.06f, 0.02f, 0.94f, 0.12f, () => { CloseModal(); done(id); }, 34);
        go.gameObject.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.7f);
    }
}
