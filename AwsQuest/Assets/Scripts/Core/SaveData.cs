using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Partida guardada (JSON en PlayerPrefs).</summary>
[Serializable]
public class SaveData
{
    public int version = 2;
    public int storyVersion;
    public int[] cards = new int[12];   // cartas de servicio del Taller de Arquitectura
    public int crafted;
    public bool squidDone;
    public int threat;                 // nivel de amenaza: 0 Normal, 1 Incidente, 2 Caos
    public int scrolls;
    public int library;                // máscara de fichas de la Biblioteca ya estudiadas
    public List<string> weapons = new List<string>();   // armas conseguidas
    public string weapon = "garras";                       // arma equipada                // máscara de fragmentos de código encontrados            // calamar del fondo del lago derrotado               // máscara de arquitecturas desplegadas      // 2: se añadió la misión de entrenamiento
    public int level = 1, xp, credits = 30, ammo = 25, potions = 2;
    public int mainStage;
    public int duelWins, duelLosses;        // duelos del Coliseo
    public int tracked = -1;                // misión que sigue el jugador: -1 la historia, 0 en adelante una secundaria
    public int spells;            // máscara de hechizos aprendidos
    public float capacityBonus;
    public List<string> armors = new List<string>();
    public bool multiAzCharged;
    public List<int> chests = new List<int>();
    public List<string> collected = new List<string>();
    public int[] sideState = new int[6];    // 0 sin aceptar, 1 activa, 2 completada
    public int[] sideProgress = new int[6];
    public int towers;
    public int bosses;
    public int combos;
    public int kills;
    public int stageKills;
    public string guild = "";
    public string playerClass = "";
    public int guildXp;
    public int contractKind = -1, contractGoal, contractProgress;
    public int dungeons;          // máscara de mazmorras completadas al menos una vez
    public int dungeonRuns;
    public int quizzesPassed;
    public float playTime;
    public float px, pz;
    public bool hasPos;
    public bool prologueSeen;
    public bool epilogueSeen;
    public int tutorial;
    public string fog = "";      // zonas exploradas del mapa (base64)
    public int teamKills;
    public bool teamDone;          // máscara de consejos del tutorial ya mostrados

    const string Key = "awsquest_save_v2";

    public static SaveData Load()
    {
        var json = PlayerPrefs.GetString(Key, "");
        if (string.IsNullOrEmpty(json)) return new SaveData();
        try
        {
            var s = JsonUtility.FromJson<SaveData>(json);
            if (s.sideState == null || s.sideState.Length < 6) s.sideState = new int[6];
            if (s.sideProgress == null || s.sideProgress.Length < 6) s.sideProgress = new int[6];
            if (s.cards == null || s.cards.Length < 12) s.cards = new int[12];
            if (s.weapons == null) s.weapons = new List<string>();
            if (string.IsNullOrEmpty(s.weapon)) s.weapon = "garras";
            return s;
        }
        catch (ArgumentException)
        {
            return new SaveData();
        }
    }

    public void Save()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }

    public static bool Exists() { return PlayerPrefs.HasKey(Key); }

    public static void Delete()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }

    public static int XpToNext(int level) { return 60 + level * level * 18; }

    public int GuildRank
    {
        get
        {
            int[] steps = { 0, 150, 450, 1000, 2000 };
            int r = 0;
            for (int i = 0; i < steps.Length; i++) if (guildXp >= steps[i]) r = i;
            return r;
        }
    }

    public int Count(int mask)
    {
        int n = 0;
        for (int i = 0; i < 32; i++) if ((mask & (1 << i)) != 0) n++;
        return n;
    }

    /// <summary>Disponibilidad de Nubaria (objetivo del juego): sube con cada núcleo y llega a 99,99 % al vencer a Lord Downtime.</summary>
    public float Availability
    {
        get
        {
            if ((bosses & (1 << 5)) != 0) return 99.99f;
            return 12f + Count(bosses & 31) * 17f + Mathf.Min(mainStage, 18) * 0.2f;
        }
    }

    /// <summary>Puntuación para el ranking mundial.</summary>
    public int Score
    {
        get
        {
            return mainStage * 120 + level * 60 + chests.Count * 25 + Count(combos) * 80 + Count(bosses) * 300
                   + dungeonRuns * 90 + quizzesPassed * 40 + GuildRank * 150;
        }
    }
}
