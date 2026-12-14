using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>Configuración de AWS que escribe backend/deploy.py en Resources/aws_config.json.</summary>
[Serializable]
public class AwsConfig
{
    public string api = "";
    public string ws = "";

    static AwsConfig loaded;

    public static AwsConfig Get
    {
        get
        {
            if (loaded != null) return loaded;
            loaded = new AwsConfig();
            var json = Resources.Load<TextAsset>("aws_config");
            if (json != null && json.text.Trim().Length > 0)
            {
                try { loaded = JsonUtility.FromJson<AwsConfig>(json.text); }
                catch (ArgumentException) { loaded = new AwsConfig(); }
            }
            loaded.api = (loaded.api ?? "").Trim().TrimEnd('/');
            loaded.ws = (loaded.ws ?? "").Trim();
            return loaded;
        }
    }
}

/// <summary>Ranking mundial (API Gateway + Lambda + DynamoDB).</summary>
public static class LeaderboardUI
{
    [Serializable] class ScoreEntry { public string name; public int score; public int level; public int badges; }
    [Serializable] class ScoreList { public ScoreEntry[] scores; }
    [Serializable] class Submission { public string playerId; public string name; public int score; public int level; public int badges; }

    static ScoreEntry[] cached;
    static string status = "";
    static Text[] rowTexts;
    static Text statusText;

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
                n = "Cody" + UnityEngine.Random.Range(1000, 10000);
                PlayerPrefs.SetString("playerName", n);
            }
            return n;
        }
        set { PlayerPrefs.SetString("playerName", value); PlayerPrefs.Save(); }
    }

    public static void SyncNow()
    {
        if (Game.I != null) Game.I.StartCoroutine(Request(true));
    }

    /// <summary>Contenido de la pestaña Ranking del menú.</summary>
    public static void Build(RectTransform body, GameUI ui)
    {
        var nameLabel = UIFactory.Rect(body, "NameLabel");
        UIFactory.SetAnchors(nameLabel, 0.01f, 0.88f, 0.2f, 0.99f);
        UIFactory.Label(nameLabel, "Tu nombre:", 30, TextAnchor.MiddleLeft, Color.white);
        var inputBg = UIFactory.Area(body, "NameInput", Color.white, 0.2f, 0.88f, 0.6f, 0.99f);
        var inputText = UIFactory.Label(inputBg.transform, "", 30, TextAnchor.MiddleLeft, UIFactory.Ink, 10f);
        inputText.supportRichText = false;
        var input = inputBg.gameObject.AddComponent<InputField>();
        input.targetGraphic = inputBg;
        input.textComponent = inputText;
        input.characterLimit = 16;
        input.text = PlayerName;
        Text l;
        var save = UIFactory.Btn(body, "Guardar nombre", 28, Story.AwsOrange, () =>
        {
            var v = input.text.Trim();
            if (v.Length > 0) { PlayerName = v; SyncNow(); }
        }, out l);
        UIFactory.SetAnchors(save.image.rectTransform, 0.62f, 0.88f, 0.98f, 0.99f);

        rowTexts = new Text[10];
        for (int i = 0; i < 10; i++)
        {
            float top = 0.85f - i * 0.075f;
            var row = UIFactory.Area(body, "Row", new Color(1, 1, 1, i % 2 == 0 ? 0.07f : 0.03f), 0.01f, top - 0.07f, 0.99f, top);
            rowTexts[i] = UIFactory.Label(row.transform, (i + 1) + ".", 28, TextAnchor.MiddleLeft, i < 3 ? new Color(1f, 0.85f, 0.4f) : Color.white, 10f);
        }
        var st = UIFactory.Rect(body, "Status");
        UIFactory.SetAnchors(st, 0.01f, 0f, 0.99f, 0.08f);
        statusText = UIFactory.Label(st, "", 26, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.75f));
        Render();
        if (Game.I != null) Game.I.StartCoroutine(Request(true));
    }

    static void Render()
    {
        if (rowTexts == null || rowTexts[0] == null) return;
        for (int i = 0; i < rowTexts.Length; i++)
        {
            if (cached != null && i < cached.Length)
            {
                var s = cached[i];
                rowTexts[i].text = (i + 1) + ".  " + s.name + "   ·   " + s.score + " pts   ·   Nivel " + s.level + "   ·   " + s.badges + "/6 jefes";
            }
            else rowTexts[i].text = (i + 1) + ".";
        }
        if (statusText != null) statusText.text = status;
    }

    static IEnumerator Request(bool submit)
    {
        var cfg = AwsConfig.Get;
        if (string.IsNullOrEmpty(cfg.api))
        {
            status = "Ranking sin configurar: despliega el backend con backend/deploy.py.";
            Render();
            yield break;
        }
        var game = Game.I;
        submit = submit && game != null && game.save.Score > 0;
        status = "Conectando con AWS...";
        Render();
        using (var req = new UnityWebRequest(cfg.api + "/scores", submit ? "POST" : "GET"))
        {
            if (submit)
            {
                var body = new Submission
                {
                    playerId = PlayerId, name = PlayerName, score = game.save.Score, level = game.save.level, badges = game.save.Count(game.save.bosses)
                };
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
                req.SetRequestHeader("Content-Type", "application/json");
            }
            req.downloadHandler = new DownloadHandlerBuffer();
            req.timeout = 8;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                status = "No se pudo conectar con el ranking.";
                Render();
                yield break;
            }
            ScoreList list = null;
            try { list = JsonUtility.FromJson<ScoreList>(req.downloadHandler.text); }
            catch (ArgumentException) { }
            if (list != null && list.scores != null) cached = list.scores;
            status = game != null ? "Tu puntuación: " + game.save.Score + " pts  ·  Servido por API Gateway + Lambda + DynamoDB" : "";
            Render();
        }
    }
}
