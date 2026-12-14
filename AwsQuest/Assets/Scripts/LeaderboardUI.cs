using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// Ranking mundial. Habla con el backend de AWS (API Gateway + Lambda + DynamoDB)
/// cuya URL está en Assets/Resources/aws_api_url.txt (la escribe backend/deploy.py).
/// </summary>
public class LeaderboardUI : MonoBehaviour
{
    [Serializable] class ScoreEntry { public string name; public int score; public int level; public int badges; }
    [Serializable] class ScoreList { public ScoreEntry[] scores; }
    [Serializable] class Submission { public string playerId; public string name; public int score; public int level; public int badges; }

    const int Rows = 10;

    GameObject root;
    InputField nameInput;
    Text statusText;
    readonly Text[] rowTexts = new Text[Rows];
    string apiUrl;

    public bool Active { get { return root != null && root.activeSelf; } }

    public static string PlayerId
    {
        get
        {
            string id = PlayerPrefs.GetString("playerId", "");
            if (id.Length != 32)
            {
                id = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString("playerId", id);
            }
            return id;
        }
    }

    public static string PlayerName
    {
        get
        {
            string n = PlayerPrefs.GetString("playerName", "");
            if (n.Length == 0)
            {
                n = "Dino" + UnityEngine.Random.Range(1000, 10000);
                PlayerPrefs.SetString("playerName", n);
            }
            return n;
        }
        set { PlayerPrefs.SetString("playerName", value); }
    }

    public void Build()
    {
        var urlAsset = Resources.Load<TextAsset>("aws_api_url");
        apiUrl = urlAsset != null ? urlAsset.text.Trim().TrimEnd('/') : "";

        var canvas = UIFactory.CreateCanvas("LeaderboardCanvas", 30, transform);
        var dim = UIFactory.Box(canvas.transform, "Leaderboard", new Color(0, 0, 0, 0.6f));
        UIFactory.Stretch(dim.rectTransform);
        root = dim.gameObject;

        var panel = UIFactory.Area(root.transform, "Panel", new Color(0.14f, 0.18f, 0.24f, 0.98f), 0.18f, 0.05f, 0.82f, 0.95f);

        var title = UIFactory.Rect(panel.transform, "Title");
        UIFactory.SetAnchors(title, 0.04f, 0.89f, 0.7f, 0.98f);
        UIFactory.Label(title, "Ranking mundial", 48, TextAnchor.MiddleLeft, UIFactory.Orange).fontStyle = FontStyle.Bold;

        Text closeText;
        var close = UIFactory.Btn(panel.transform, "Cerrar", 34, new Color(0.4f, 0.4f, 0.45f), () => root.SetActive(false), out closeText);
        UIFactory.SetAnchors(close.image.rectTransform, 0.78f, 0.9f, 0.97f, 0.975f);

        // Nombre del jugador
        var nameLabel = UIFactory.Rect(panel.transform, "NameLabel");
        UIFactory.SetAnchors(nameLabel, 0.04f, 0.79f, 0.3f, 0.87f);
        UIFactory.Label(nameLabel, "Tu nombre:", 34, TextAnchor.MiddleLeft, Color.white);

        var inputBg = UIFactory.Area(panel.transform, "NameInput", Color.white, 0.3f, 0.79f, 0.72f, 0.87f);
        var inputText = UIFactory.Label(inputBg.transform, "", 34, TextAnchor.MiddleLeft, UIFactory.Ink, 10f);
        inputText.supportRichText = false;
        nameInput = inputBg.gameObject.AddComponent<InputField>();
        nameInput.targetGraphic = inputBg;
        nameInput.textComponent = inputText;
        nameInput.characterLimit = 16;
        nameInput.onEndEdit.AddListener(OnNameEdited);

        Text saveText;
        var save = UIFactory.Btn(panel.transform, "Guardar", 32, UIFactory.Orange, () => OnNameEdited(nameInput.text), out saveText);
        UIFactory.SetAnchors(save.image.rectTransform, 0.75f, 0.79f, 0.97f, 0.87f);

        // Filas
        for (int i = 0; i < Rows; i++)
        {
            float top = 0.76f - i * 0.068f;
            var row = UIFactory.Area(panel.transform, "Row", new Color(1, 1, 1, i % 2 == 0 ? 0.08f : 0.03f), 0.04f, top - 0.064f, 0.96f, top);
            rowTexts[i] = UIFactory.Label(row.transform, "", 32, TextAnchor.MiddleLeft, Color.white, 8f);
        }

        var status = UIFactory.Rect(panel.transform, "Status");
        UIFactory.SetAnchors(status, 0.04f, 0.01f, 0.96f, 0.07f);
        statusText = UIFactory.Label(status, "", 28, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.75f));

        root.SetActive(false);
    }

    public void Open()
    {
        nameInput.text = PlayerName;
        for (int i = 0; i < Rows; i++) rowTexts[i].text = (i + 1) + ".";
        root.SetActive(true);
        Sync();
    }

    void OnNameEdited(string value)
    {
        value = value.Trim();
        if (value.Length == 0 || value == PlayerName) return;
        PlayerName = value;
        PlayerPrefs.Save();
        Sync();
    }

    /// <summary>Envía la puntuación actual (si hay) y refresca la tabla.</summary>
    public void Sync()
    {
        if (string.IsNullOrEmpty(apiUrl))
        {
            if (Active) statusText.text = "Ranking sin configurar: ejecuta backend/deploy.py para desplegarlo en AWS.";
            return;
        }
        StartCoroutine(Request());
    }

    IEnumerator Request()
    {
        var gm = GameManager.I;
        bool submit = gm.score > 0;
        if (Active) statusText.text = "Conectando con AWS...";

        using (var req = new UnityWebRequest(apiUrl + "/scores", submit ? "POST" : "GET"))
        {
            if (submit)
            {
                var body = new Submission
                {
                    playerId = PlayerId, name = PlayerName, score = gm.score, level = gm.level, badges = gm.BadgeCount()
                };
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
                req.SetRequestHeader("Content-Type", "application/json");
            }
            req.downloadHandler = new DownloadHandlerBuffer();
            req.timeout = 8;
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                statusText.text = "No se pudo conectar con el ranking. Revisa tu conexión.";
                yield break;
            }

            ScoreList list = null;
            try { list = JsonUtility.FromJson<ScoreList>(req.downloadHandler.text); }
            catch (ArgumentException) { }
            if (list == null || list.scores == null)
            {
                statusText.text = "Respuesta inesperada del ranking.";
                yield break;
            }

            for (int i = 0; i < Rows; i++)
            {
                if (i < list.scores.Length)
                {
                    var s = list.scores[i];
                    rowTexts[i].text = (i + 1) + ".  " + s.name + "   ·   " + s.score + " pts   ·   Nivel " + s.level + "   ·   " + s.badges + "/6 insignias";
                }
                else rowTexts[i].text = (i + 1) + ".";
            }
            statusText.text = "Tu puntuación: " + gm.score + " pts";
        }
    }
}
