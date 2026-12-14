using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Caja de diálogo: se avanza tocando cualquier parte de la pantalla.</summary>
public class DialogueUI : MonoBehaviour
{
    GameObject root;
    Text nameText, bodyText;
    Image nameTag;
    string[] lines;
    int index;
    Action onEnd;

    public bool Active { get { return root != null && root.activeSelf; } }

    public void Build()
    {
        var canvas = UIFactory.CreateCanvas("DialogueCanvas", 10, transform);

        // Fondo invisible a pantalla completa que captura el toque.
        var catcher = UIFactory.Box(canvas.transform, "Dialogue", new Color(0, 0, 0, 0.15f));
        UIFactory.Stretch(catcher.rectTransform);
        var btn = catcher.gameObject.AddComponent<Button>();
        btn.targetGraphic = catcher;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(Next);
        root = catcher.gameObject;

        var panel = UIFactory.Area(root.transform, "Panel", new Color(0.14f, 0.18f, 0.24f, 0.96f), 0.08f, 0.04f, 0.92f, 0.38f);

        nameTag = UIFactory.Area(panel.transform, "NameTag", UIFactory.Orange, 0.02f, 0.76f, 0.45f, 0.95f);
        nameText = UIFactory.Label(nameTag.transform, "", 38, TextAnchor.MiddleCenter, Color.white, 6f);
        nameText.fontStyle = FontStyle.Bold;
        nameText.resizeTextForBestFit = true;
        nameText.resizeTextMinSize = 20;
        nameText.resizeTextMaxSize = 38;

        var body = UIFactory.Rect(panel.transform, "Body");
        UIFactory.SetAnchors(body, 0.03f, 0.16f, 0.97f, 0.72f);
        bodyText = UIFactory.Label(body, "", 44, TextAnchor.UpperLeft, Color.white);
        bodyText.resizeTextForBestFit = true;
        bodyText.resizeTextMinSize = 24;
        bodyText.resizeTextMaxSize = 44;

        var hint = UIFactory.Rect(panel.transform, "Hint");
        UIFactory.SetAnchors(hint, 0.5f, 0.02f, 0.97f, 0.15f);
        UIFactory.Label(hint, "Toca para continuar", 28, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.6f));

        root.SetActive(false);
    }

    public void Show(string speaker, Color color, string[] dialogueLines, Action onFinished = null)
    {
        lines = dialogueLines;
        index = 0;
        onEnd = onFinished;
        nameText.text = speaker;
        nameTag.color = color;
        bodyText.text = lines[0];
        root.SetActive(true);
    }

    void Next()
    {
        index++;
        if (index < lines.Length)
        {
            bodyText.text = lines[index];
            return;
        }
        root.SetActive(false);
        var callback = onEnd;
        onEnd = null;
        if (callback != null) callback();
    }
}
