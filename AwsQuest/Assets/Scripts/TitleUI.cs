using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Pantalla de título: jugar o continuar, nueva partida y ranking.</summary>
public class TitleUI : MonoBehaviour
{
    GameObject root;
    Text playLabel;
    GameObject newGameBtn;
    RectTransform rankingRect;
    Action onPlay, onNewGame, onRanking;

    public bool Active { get { return root != null && root.activeSelf; } }

    public void Build(Action play, Action newGame, Action ranking)
    {
        onPlay = play;
        onNewGame = newGame;
        onRanking = ranking;

        var canvas = UIFactory.CreateCanvas("TitleCanvas", 25, transform);
        var bg = UIFactory.Box(canvas.transform, "Title", new Color(0.07f, 0.09f, 0.15f, 0.88f));
        UIFactory.Stretch(bg.rectTransform);
        root = bg.gameObject;

        var title = UIFactory.Rect(root.transform, "Name");
        UIFactory.SetAnchors(title, 0.05f, 0.66f, 0.95f, 0.88f);
        var t = UIFactory.Label(title, "AWS Quest", 150, TextAnchor.MiddleCenter, UIFactory.Orange);
        t.fontStyle = FontStyle.Bold;
        t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.6f);

        var sub = UIFactory.Rect(root.transform, "Subtitle");
        UIFactory.SetAnchors(sub, 0.05f, 0.56f, 0.95f, 0.66f);
        UIFactory.Label(sub, "La aventura de Dino en el Reino de la Nube", 52, TextAnchor.MiddleCenter, Color.white);

        var credit = UIFactory.Rect(root.transform, "Credit");
        UIFactory.SetAnchors(credit, 0.05f, 0.02f, 0.95f, 0.09f);
        UIFactory.Label(credit, "Hackathon de Código Facilito  ·  Aprende S3, EC2, Lambda, DynamoDB, CloudFront e IAM",
                        28, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f));

        var play1 = UIFactory.Btn(root.transform, "Jugar", 56, UIFactory.Orange, Play, out playLabel);
        UIFactory.SetAnchors(play1.image.rectTransform, 0.36f, 0.38f, 0.64f, 0.5f);

        Text label;
        var newGameButton = UIFactory.Btn(root.transform, "Nueva partida", 40, new Color(0.18f, 0.35f, 0.62f), NewGame, out label);
        UIFactory.SetAnchors(newGameButton.image.rectTransform, 0.36f, 0.25f, 0.495f, 0.35f);
        newGameBtn = newGameButton.gameObject;

        var rankingButton = UIFactory.Btn(root.transform, "Ranking", 40, new Color(0.18f, 0.35f, 0.62f), () => onRanking(), out label);
        rankingRect = rankingButton.image.rectTransform;
    }

    public void Show(bool hasProgress)
    {
        playLabel.text = hasProgress ? "Continuar" : "Jugar";
        newGameBtn.SetActive(hasProgress);
        if (hasProgress) UIFactory.SetAnchors(rankingRect, 0.505f, 0.25f, 0.64f, 0.35f);
        else UIFactory.SetAnchors(rankingRect, 0.36f, 0.25f, 0.64f, 0.35f);
        root.SetActive(true);
    }

    void Play()
    {
        root.SetActive(false);
        onPlay();
    }

    void NewGame()
    {
        root.SetActive(false);
        onNewGame();
    }
}
