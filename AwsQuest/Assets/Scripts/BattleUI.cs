using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Combate por turnos: acertar la pregunta golpea al enemigo; fallar hace que él golpee a Dino.</summary>
public class BattleUI : MonoBehaviour
{
    GameObject root, answersRoot, feedbackRoot;
    Text playerName, enemyName, playerHpText, enemyHpText, questionText, feedbackText;
    RectTransform playerFill, enemyFill;
    Image enemyTag;
    readonly Text[] answerTexts = new Text[4];

    List<Question> pool;
    readonly List<Question> queue = new List<Question>();
    Question current;
    readonly int[] order = { 0, 1, 2, 3 };
    int enemyHp, enemyMax, enemyDamage, streak;

    /// <summary>Aciertos y fallos del último combate.</summary>
    public int Hits { get; private set; }
    public int Misses { get; private set; }
    Action<bool> onEnd;

    public bool Active { get { return root != null && root.activeSelf; } }

    public void Build()
    {
        var canvas = UIFactory.CreateCanvas("BattleCanvas", 20, transform);
        var bg = UIFactory.Box(canvas.transform, "Battle", new Color(0.07f, 0.09f, 0.15f, 0.97f));
        UIFactory.Stretch(bg.rectTransform);
        root = bg.gameObject;

        // Dino (izquierda)
        var left = UIFactory.Area(root.transform, "Player", new Color(0.30f, 0.75f, 0.35f, 0.9f), 0.04f, 0.76f, 0.44f, 0.96f);
        playerName = TopLabel(left.transform);
        playerFill = HpBar(left.transform, new Color(0.25f, 0.9f, 0.35f), out playerHpText);

        // Enemigo (derecha)
        enemyTag = UIFactory.Area(root.transform, "Enemy", Color.red, 0.56f, 0.76f, 0.96f, 0.96f);
        enemyName = TopLabel(enemyTag.transform);
        enemyFill = HpBar(enemyTag.transform, new Color(0.95f, 0.3f, 0.3f), out enemyHpText);

        var vs = UIFactory.Rect(root.transform, "VS");
        UIFactory.SetAnchors(vs, 0.45f, 0.86f, 0.55f, 0.96f);
        UIFactory.Label(vs, "VS", 52, TextAnchor.MiddleCenter, UIFactory.Orange).fontStyle = FontStyle.Bold;

        var flee = UIFactory.Rect(root.transform, "Flee");
        UIFactory.SetAnchors(flee, 0.455f, 0.765f, 0.545f, 0.845f);
        Text fleeText;
        var fleeBtn = UIFactory.Btn(flee, "Huir", 30, new Color(0.4f, 0.4f, 0.45f), () => End(false), out fleeText);
        UIFactory.Stretch(fleeBtn.image.rectTransform);

        // Pregunta
        var qBox = UIFactory.Area(root.transform, "Question", UIFactory.Ink, 0.04f, 0.45f, 0.96f, 0.73f);
        questionText = UIFactory.Label(qBox.transform, "", 46, TextAnchor.MiddleCenter, Color.white, 24f);
        questionText.resizeTextForBestFit = true;
        questionText.resizeTextMinSize = 24;
        questionText.resizeTextMaxSize = 46;

        // Respuestas (2 x 2)
        var answers = UIFactory.Rect(root.transform, "Answers");
        UIFactory.SetAnchors(answers, 0.04f, 0.04f, 0.96f, 0.42f);
        answersRoot = answers.gameObject;
        for (int i = 0; i < 4; i++)
        {
            int slot = i;
            float x0 = (i % 2) * 0.51f;
            float y0 = i < 2 ? 0.52f : 0f;
            var btn = UIFactory.Btn(answers, "", 36, new Color(0.18f, 0.35f, 0.62f), () => Answer(slot), out answerTexts[i]);
            UIFactory.SetAnchors(btn.image.rectTransform, x0, y0, x0 + 0.49f, y0 + 0.48f);
        }

        // Resultado de la respuesta
        var fb = UIFactory.Area(root.transform, "Feedback", UIFactory.Ink, 0.04f, 0.04f, 0.96f, 0.42f);
        feedbackRoot = fb.gameObject;
        var fbTextArea = UIFactory.Rect(fb.transform, "Body");
        UIFactory.SetAnchors(fbTextArea, 0.03f, 0.38f, 0.97f, 0.96f);
        feedbackText = UIFactory.Label(fbTextArea, "", 38, TextAnchor.MiddleCenter, Color.white);
        feedbackText.resizeTextForBestFit = true;
        feedbackText.resizeTextMinSize = 22;
        feedbackText.resizeTextMaxSize = 38;
        Text contText;
        var cont = UIFactory.Btn(fb.transform, "Continuar", 38, UIFactory.Orange, Continue, out contText);
        UIFactory.SetAnchors(cont.image.rectTransform, 0.34f, 0.06f, 0.66f, 0.34f);

        root.SetActive(false);
    }

    static Text TopLabel(Transform parent)
    {
        var area = UIFactory.Rect(parent, "Name");
        UIFactory.SetAnchors(area, 0.03f, 0.5f, 0.97f, 0.97f);
        var t = UIFactory.Label(area, "", 40, TextAnchor.MiddleLeft, Color.white);
        t.fontStyle = FontStyle.Bold;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 20;
        t.resizeTextMaxSize = 40;
        return t;
    }

    static RectTransform HpBar(Transform parent, Color fillColor, out Text label)
    {
        RectTransform bar;
        var fill = UIFactory.Bar(parent, new Color(0, 0, 0, 0.55f), fillColor, out bar);
        UIFactory.SetAnchors(bar, 0.03f, 0.1f, 0.97f, 0.46f);
        label = UIFactory.Label(bar, "", 28, TextAnchor.MiddleCenter, Color.white);
        return fill;
    }

    public void Begin(string enemy, Color enemyColor, int enemyHits, int damage, List<Question> questions, Action<bool> onFinished)
    {
        pool = questions;
        queue.Clear();
        enemyHp = enemyMax = enemyHits;
        enemyDamage = damage;
        streak = 0;
        Hits = 0;
        Misses = 0;
        onEnd = onFinished;
        enemyName.text = enemy;
        enemyTag.color = new Color(enemyColor.r, enemyColor.g, enemyColor.b, 0.9f);
        playerName.text = "Dino  ·  Nivel " + GameManager.I.level;
        root.SetActive(true);
        RefreshBars();
        NextQuestion();
    }

    void RefreshBars()
    {
        var gm = GameManager.I;
        UIFactory.SetBar(playerFill, (float)gm.hp / gm.maxHp);
        playerHpText.text = "Vida " + Mathf.Max(0, gm.hp) + " / " + gm.maxHp;
        UIFactory.SetBar(enemyFill, (float)enemyHp / enemyMax);
        enemyHpText.text = "Vida " + Mathf.Max(0, enemyHp) + " / " + enemyMax;
    }

    void NextQuestion()
    {
        if (queue.Count == 0)
        {
            queue.AddRange(pool);
            for (int i = queue.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                var tmp = queue[i]; queue[i] = queue[j]; queue[j] = tmp;
            }
        }
        current = queue[queue.Count - 1];
        queue.RemoveAt(queue.Count - 1);

        for (int i = 3; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int tmp = order[i]; order[i] = order[j]; order[j] = tmp;
        }
        questionText.text = current.text;
        for (int i = 0; i < 4; i++) answerTexts[i].text = current.options[order[i]];

        feedbackRoot.SetActive(false);
        answersRoot.SetActive(true);
    }

    void Answer(int slot)
    {
        var gm = GameManager.I;
        if (order[slot] == current.correct)
        {
            streak++;
            Hits++;
            AudioFx.Correct();
            bool critical = streak % 2 == 0;
            enemyHp -= critical ? 2 : 1;
            feedbackText.text = (critical ? "¡Correcto! ¡Golpe crítico por racha!" : "¡Correcto! Dino ataca.") + "\n" + current.explain;
            feedbackText.color = new Color(0.6f, 1f, 0.65f);
        }
        else
        {
            streak = 0;
            Misses++;
            AudioFx.Wrong();
            gm.hp -= enemyDamage;
            feedbackText.text = "Incorrecto. Era: " + current.options[current.correct] + ".\n" + current.explain;
            feedbackText.color = new Color(1f, 0.7f, 0.65f);
        }
        RefreshBars();
        answersRoot.SetActive(false);
        feedbackRoot.SetActive(true);
    }

    void Continue()
    {
        if (enemyHp <= 0) End(true);
        else if (GameManager.I.hp <= 0) End(false);
        else NextQuestion();
    }

    void End(bool win)
    {
        root.SetActive(false);
        var callback = onEnd;
        onEnd = null;
        if (callback != null) callback(win);
    }
}
