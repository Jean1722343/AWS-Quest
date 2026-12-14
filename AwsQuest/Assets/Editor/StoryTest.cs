using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class StoryTest
{
    const string Key = "AwsQuestStoryTest";
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static int step, failures;
    static double t0;

    static StoryTest() { if (SessionState.GetBool(Key, false)) EditorApplication.update += Tick; }

    public static void Run()
    {
        PlayerPrefs.DeleteAll();
        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        SessionState.SetBool(Key, true);
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static object Get(object o, string f) { return o.GetType().GetField(f, F).GetValue(o); }
    static object Call(object o, string m, params object[] a) { return o.GetType().GetMethod(m, F).Invoke(o, a); }
    static void Check(bool ok, string what) { if (!ok) failures++; Debug.Log((ok ? "ST OK   " : "ST FAIL ") + what); }

    static void Kill(Unit u) { if (u != null && u.Alive) u.Hit(u.hp + 1f, u.transform.position, 0f); }

    static void Icon(Game g)
    {
        var p = g.player;
        foreach (var r in p.GetComponentsInChildren<Renderer>()) r.gameObject.layer = 30;
        var go = new GameObject("IconCam");
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(1f, 0.62f, 0.1f);
        cam.cullingMask = 1 << 30;
        cam.fieldOfView = 30f;
        Vector3 head = p.transform.position + Vector3.up * 1.95f;
        go.transform.position = head + p.transform.forward * 4.6f + Vector3.up * 0.3f + p.transform.right * 0.6f;
        go.transform.LookAt(head + Vector3.up * 0.05f);
        var rt = new RenderTexture(512, 512, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(512, 512, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 512, 512), 0, 0);
        tex.Apply();
        Directory.CreateDirectory("Assets/Icon");
        File.WriteAllBytes("Assets/Icon/icon.png", tex.EncodeToPNG());
        File.WriteAllBytes(Path.Combine(Path.GetTempPath(), "aq-icon.png"), tex.EncodeToPNG());
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(go);
        foreach (var r in p.GetComponentsInChildren<Renderer>()) r.gameObject.layer = 0;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        if (t0 == 0) t0 = EditorApplication.timeSinceStartup;
        double t = EditorApplication.timeSinceStartup - t0;
        var g = Game.I;
        if (g == null || t < 2) return;
        try
        {
            if (step == 0)
            {
                step = 1;
                GameUI.Autopilot = true;
                g.ui.ForgetTitle();
                g.GetType().GetField("titleOpen", F).SetValue(g, false);
                Call(g, "BeginPlay");
                Icon(g);
                var npcs = (Dictionary<string, Npc>)Get(g, "npcs");
                var chests = (List<Chest>)Get(g, "chests");
                Check(Unit.All.Count >= 0 && chests.Count >= 20, "mundo con " + chests.Count + " cofres y " + npcs.Count + " NPC");
                Check(World.Height(0, -100) > 0f && World.IsDeepWater(Story.LakeCenter.x, Story.LakeCenter.y), "terreno y lago correctos");

                // ---------- Historia principal
                int guard = 0;
                while (g.Quest.kind != QuestKind.Done && guard++ < 60)
                {
                    var q = g.Quest;
                    int before = g.save.mainStage;
                    switch (q.kind)
                    {
                        case QuestKind.Talk:
                        case QuestKind.Learn:
                            g.TalkTo(npcs[q.arg]);
                            break;
                        case QuestKind.Tutorial:
                        {
                            var gt = typeof(Game);
                            var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                            System.Action tick = () => { gt.GetField("tutTimer", bf).SetValue(g, 2f); Call(g, "UpdateTutorial"); };
                            Check((int)gt.GetField("tutStep", bf).GetValue(g) == 0, "entrenamiento: empieza en el paso 1");
                            g.player.Teleport(World.Ground(Story.TrainingGround)); tick();
                            var mp = (RectTransform)typeof(GameUI).GetField("modalPanel", bf).GetValue(g.ui); Debug.Log("ST DEBUG panel=" + (mp != null ? mp.name + " / " + string.Join(",", System.Linq.Enumerable.Select(mp.GetComponentsInChildren<UnityEngine.UI.Text>(), x => x.text)).Substring(0, 120) : "null")); Debug.Log("ST DEBUG paused=" + g.Paused + " modal=" + g.ui.ModalOpen + " dlg=" + g.ui.DialogueActive + " step=" + gt.GetField("tutStep", bf).GetValue(g) + " pos=" + g.player.transform.position + " target=" + Story.TrainingGround + " ground=" + World.Ground(Story.TrainingGround));
                            Check((int)gt.GetField("tutStep", bf).GetValue(g) == 1, "entrenamiento: caminar al círculo");
                            g.cam.yaw += 90f; tick();
                            Check((int)gt.GetField("tutStep", bf).GetValue(g) == 2, "entrenamiento: girar la cámara");
                            g.player.Jumps++; tick();
                            Check((int)gt.GetField("tutStep", bf).GetValue(g) == 3, "entrenamiento: saltar");
                            g.player.ComboFinishers++; tick();
                            Check((int)gt.GetField("tutStep", bf).GetValue(g) == 4, "entrenamiento: combo");
                            g.player.Dodges++; tick();
                            Check((int)gt.GetField("tutStep", bf).GetValue(g) == 5, "entrenamiento: rodar");
                            var bucket = (PracticeBucket)gt.GetField("tutBucket", bf).GetValue(g);
                            Check(bucket != null && bucket.gameObject.activeSelf, "entrenamiento: aparece el bucket de prácticas");
                            for (int k = 0; k < 3; k++) { Unit.ProjectileHit = true; bucket.Hit(10f, bucket.transform.position, 0f, false); Unit.ProjectileHit = false; }
                            Check(bucket.objects == 3, "entrenamiento: PUT de 3 objetos S3 (" + bucket.objects + ")");
                            tick();
                            Check((int)gt.GetField("tutStep", bf).GetValue(g) == 6, "entrenamiento: subir objetos a S3");
                            g.player.UsePotion(); tick();
                            Check(g.save.mainStage == before + 1, "entrenamiento completo con el Snapshot EBS");
                            break;
                        }
                        case QuestKind.Chest:
                            g.OpenChest(chests[0]);
                            break;
                        case QuestKind.Kills:
                            for (int i = 0; i < q.amount; i++) Kill(Enemy.Create(Story.Spawns[0], g.player.transform.position + Vector3.forward * 5));
                            break;
                        case QuestKind.Boss:
                            Check(g.boss != null && g.boss.def.id == q.arg, "jefe " + q.arg + " aparece");
                            if (g.boss != null) { g.OnBossEngaged(g.boss); Kill(g.boss); }
                            break;
                        case QuestKind.Visit:
                        case QuestKind.Gate:
                            g.player.Teleport(World.Ground(q.target));
                            Call(g, "SlowUpdate");
                            break;
                    }
                    if (g.save.mainStage == before) { Check(false, "la misión '" + q.title + "' no avanza"); break; }
                }
                for (int k = 0; k < 12; k++) g.save.cards[k] = 1;
                float hpBefore = g.player.MaxHp;
                Check(g.Craft(2), "desplegar arquitectura de alta disponibilidad");
                Check(g.player.MaxHp >= hpBefore + 40f - 0.1f && !g.Craft(2), "mejora permanente y no se repite");
                g.player.Teleport(World.Ground(Story.LakeCenter + new Vector2(0, Story.LakeRadius + 10f)));
                Call(g, "SlowUpdate");
                var sq = (Enemy)typeof(Game).GetField("squid", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(g);
                Check(sq != null && sq.requiresDive, "calamar del fondo del lago aparece");
                if (sq != null)
                {
                    float hp0 = sq.hp;
                    g.player.diving = false; sq.Hit(50f, sq.transform.position, 0f);
                    Check(sq.hp == hp0, "sin bucear no se le puede golpear");
                    g.player.diving = true; Kill(sq); g.player.diving = false;
                    Check(g.save.squidDone, "calamar derrotado buceando");
                }
                Check(g.save.weapons.Contains("lambda") && g.save.weapon == "lambda", "el primer cofre da la Espada Lambda y se equipa");
                g.GiveWeapon(Weapons.Get("glacier")); g.EquipWeapon("glacier");
                Check(g.save.weapon == "glacier", "equipar el Mandoble Glacier");
                g.ReadScroll(0);
                Check(CodeScrolls.Found(g.save, 0), "fragmento de código guardado en el Códex");
                Check(World.Houses.Count >= 15, "casas con puerta: " + World.Houses.Count);
                Interior.Enter(0);
                Check(Interior.Inside && g.player.transform.position.y > 400f, "entrar a una casa");
                Interior.Exit();
                Check(!Interior.Inside && Mathf.Abs(g.player.transform.position.y - World.Height(g.player.transform.position.x, g.player.transform.position.z)) < 2f, "salir de la casa");
                Check(g.Quest.kind == QuestKind.Done, "historia completa (" + g.save.mainStage + "/" + (Story.Main.Length - 1) + ")");
                Check(g.save.bosses == 63, "6 jefes derrotados (máscara " + g.save.bosses + ")");
                Check(g.save.spells == 63, "6 hechizos aprendidos (máscara " + g.save.spells + ")");
                Check(World.GateBarrier == null, "la barrera de la fortaleza cae");
                Check(g.save.level >= 8, "nivel alcanzado: " + g.save.level);

                // ---------- Misiones secundarias
                var collectibles = (List<Collectible>)Get(g, "collectibles");
                for (int s = 0; s < Story.Sides.Length; s++)
                {
                    var side = Story.Sides[s];
                    g.TalkTo(npcs[side.giver]);
                    if (side.kind == SideKind.Collect || side.kind == SideKind.Visit)
                        foreach (var c in collectibles.ToArray()) if (c != null && c.side == s) g.Collect(c);
                    if (side.kind == SideKind.Kills)
                    {
                        g.player.Teleport(World.Ground(-115, -10));
                        for (int i = 0; i < side.amount; i++) Kill(Enemy.Create(Story.Spawns[3], World.Ground(-112, -8)));
                    }
                    if (side.kind == SideKind.Chests)
                    {
                        foreach (var c in chests) if (!c.opened && g.save.chests.Count < side.amount) g.OpenChest(c);
                        Call(g, "CheckChestSide");
                    }
                    if (g.save.sideState[s] == 2) g.TalkTo(npcs[side.giver]);
                    Check(g.save.sideState[s] == 3, "misión secundaria '" + side.title + "' completada (estado " + g.save.sideState[s] + ")");
                }
                foreach (var a in new[] { "autoscaling", "waf", "cloudfront", "iam", "vpc" })
                    Check(g.save.armors.Contains(a), "armadura " + a);

                // ---------- Mazmorra
                g.player.Teleport(World.Ground(Story.Dungeons[0].pos + new Vector2(0, -5)));
                g.StartDungeon(0);
                for (int w = 0; w < 8 && g.DungeonActive; w++)
                {
                    foreach (var u in Unit.All.ToArray()) { var e = u as Enemy; if (e != null && e.fromDungeon) Kill(e); }
                    Call(g, "UpdateDungeon");
                }
                Check(!g.DungeonActive && (g.save.dungeons & 1) != 0, "mazmorra superada");

                // ---------- Gremio
                g.JoinGuild("devops");
                g.TakeContract();
                if (g.save.contractKind >= 0) g.save.contractProgress = g.save.contractGoal;
                g.ClaimContract();
                Check(g.save.guildXp == 120 && g.save.contractKind == -1, "contrato de gremio cobrado (reputación " + g.save.guildXp + ")");

                // ---------- Tienda
                g.save.credits = 2000;
                int pot = g.save.potions, ammo = g.save.ammo;
                foreach (var item in Story.Shop) g.Buy(item);
                Check(g.save.potions == pot + 1 && g.save.ammo == ammo + 15 && g.save.armors.Contains("multiaz") && g.save.multiAzCharged, "compras en la tienda");

                // ---------- Combos y emotes
                g.player.cap = g.player.MaxCap;
                g.save.ammo = 10;
                var cds = (float[])Get(g.player, "cooldowns");
                g.player.Cast(0);
                g.player.Cast(1);
                Check((g.save.combos & 1) != 0, "combo Evento S3 → Lambda");
                g.player.Emote(2);
                Check(g.player.rig.CurrentEmote == 2, "emote de baile");

                // ---------- Daño, Multi-AZ, caída y reaparición
                g.player.ResetStats();
                Call(g.player, "Hurt", 99999f, g.player.transform.position + Vector3.forward);
                Check(g.player.Alive && !g.save.multiAzCharged, "el Amuleto Multi-AZ salva a Cody");
                g.player.GetType().GetField("invuln", F).SetValue(g.player, 0f);
                Call(g.player, "Hurt", 99999f, g.player.transform.position + Vector3.forward);
                Check(!g.player.Alive, "Cody cae sin amuleto");
                Call(g, "Respawn");
                Check(g.player.Alive && g.player.hp == g.player.MaxHp, "Cody reaparece en una torre");

                // ---------- Guardado
                g.SaveNow();
                var loaded = SaveData.Load();
                Check(loaded.mainStage == g.save.mainStage && loaded.armors.Count == g.save.armors.Count && loaded.level == g.save.level, "partida guardada y cargada");
                Check(g.save.Score > 0, "puntuación para el ranking: " + g.save.Score);
                Debug.Log("ST resumen: nivel " + g.save.level + ", créditos " + g.save.credits + ", cofres " + g.save.chests.Count + ", puntuación " + g.save.Score);
            }
            else if (t > 4) Finish();
        }
        catch (Exception e)
        {
            Debug.LogError("ST EXCEPTION " + e);
            failures++;
            Finish();
        }
    }

    static void Finish()
    {
        GameUI.Autopilot = false;
        SessionState.SetBool(Key, false);
        PlayerPrefs.DeleteAll();
        Debug.Log("STORY TEST DONE failures=" + failures);
        EditorApplication.Exit(failures == 0 ? 0 : 1);
    }
}
