using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MythicChronicles.EditorTools
{
    /// <summary>
    /// Batchmode battle screenshot rig: renders the first Broken Nile battle
    /// (stage 1, starter squad) at several timestamps into PNG files under
    /// vfx-captures/, so the real battle composition - arena, backdrop, hero
    /// rigs - can be reviewed from CI artifacts without a device build. Run:
    ///   Unity -batchmode -nographics -executeMethod MythicChronicles.EditorTools.ChroniclesBattleScreenshotRig.Capture -quit
    /// </summary>
    public static class ChroniclesBattleScreenshotRig
    {
        public static void Capture()
        {
            int shots = CaptureFrames();
            EditorApplication.Exit(shots >= 5 ? 0 : 1);
        }

        // Writes battle_stage1_*.png (arena view) and battle_panel_*.png (comic
        // screen, the default) and returns how many were captured. Does not exit
        // the editor, so sibling rigs can run in the same session.
        public static int CaptureFrames()
        {
            string outDir = Path.Combine(Directory.GetCurrentDirectory(), "vfx-captures");
            Directory.CreateDirectory(outDir);
            int shots = CaptureArena(outDir);
            shots += CaptureComic("battle_panel_stage1_", 1, WorldsCatalog.StartingHeroes, outDir);
            // High rarity heroes with painted ultimates, against a chapter guardian.
            shots += CaptureComic("battle_panel_gods_", 20, new[] { "ra", "hades", "athena", "isis", "thor", "nyx" }, outDir);
            // The other chapter guardians, one opening frame each.
            foreach (int chapter in new[] { 1, 3, 4, 5, 6 })
                shots += CaptureComic("battle_guardian_" + chapter + "_", chapter * 10, WorldsCatalog.StartingHeroes, outDir, 1);
            shots += CaptureMenus(outDir);
            return shots;
        }

        // Paints the menu pages as a player some way into the game would see them.
        private static int CaptureMenus(string outDir)
        {
            string root = Path.Combine(Path.GetTempPath(), "chronicles-menu-" + System.Guid.NewGuid().ToString("N"));
            var progress = new PlayerProgressService(root);
            PlayerSave save = progress.Data;
            string[] team = { "ra", "hades", "athena", "isis", "thor", "nyx" };
            foreach (string id in team)
                if (progress.FindOwnedHero(id) == null) save.heroes.Add(new OwnedHero { id = id, level = 12, stars = 3 });
            save.selectedTeam = new List<string>(team);
            save.tutorialCompleted = true;
            save.lastClearedStage = 13;
            save.gold = 128400; save.gems = 5320; save.summonTickets = 14;

            var holder = new GameObject("menu capture");
            ChroniclesGame game = holder.AddComponent<ChroniclesGame>();
            var view = new GameObject("menu view");
            view.transform.position = new Vector3(0f, 500f, -10f);
            Camera cam = view.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            RenderTexture rt = new RenderTexture(720, 1600, 24);
            cam.aspect = rt.width / (float)rt.height;
            string[] pages = { "Home", "Heroes", "HeroDetails", "Summon", "Chapters", "Formation", "StageStory", "More",
                "Quests", "Events", "Login", "Shop", "Towers", "Settings", "Results" };
            for (int i = 0; i < pages.Length; i++)
            {
                game.Capture(pages[i], cam, progress, "hades", rt.width, rt.height);
                Save(cam, rt, Path.Combine(outDir, "menu_" + i.ToString("00") + "_" + pages[i] + ".png"));
            }
            rt.Release();
            Object.DestroyImmediate(view);
            Object.DestroyImmediate(holder);
            if (Directory.Exists(root)) Directory.Delete(root, true);
            Debug.Log("BattleScreenshotRig: wrote " + pages.Length + " menu pages");
            return pages.Length;
        }

        // Plays a battle on the comic screen and captures its telling moments: the
        // opening, then a basic attack, skill and ultimate in flight and landing.
        private static int CaptureComic(string prefix, int stageId, IEnumerable<string> heroes, string outDir, int limit = 12)
        {
            var squad = new List<OwnedHero>();
            foreach (string id in heroes) squad.Add(new OwnedHero { id = id, level = 12, stars = 1 });
            var battleGo = new GameObject("battle capture");
            ChroniclesBattle battle = battleGo.AddComponent<ChroniclesBattle>();
            battle.PanelLayout = true;
            battle.Seed = 7;
            battle.Initialize(WorldsCatalog.GetStage(stageId), squad, new PlayerSave(), won => { });
            Camera cam = battleGo.GetComponentInChildren<Camera>();
            // A tall phone, 1080x2400 at half size.
            RenderTexture rt = new RenderTexture(540, 1200, 24);
            cam.aspect = rt.width / (float)rt.height;
            var taken = new HashSet<string>();
            int shots = 0, ultimates = 0;
            float was = 0f;
            const float step = 1f / 30f;
            for (int frame = 0; frame < 6000 && !battle.Complete && shots < limit; frame++)
            {
                battle.Tick(step, step);
                string moment = null;
                ComicCast cast = battle.ComicCast;
                if (frame == 28) moment = "intro";
                if (cast.time < was && cast.Ultimate) ultimates++;
                was = cast.time;
                if (cast.actor >= 0 && cast.kind != TurnActionKind.Skip)
                {
                    float left = cast.impact - cast.time;
                    string name = cast.kind.ToString().ToLowerInvariant() + (cast.Ultimate ? ultimates.ToString() : "");
                    if (cast.Ultimate && left < .75f && left > .5f) moment = name + "_art";
                    else if (left < .16f && left > 0f) moment = name + "_flight";
                    else if (left < -.12f && left > -.3f) moment = name + "_hit";
                }
                if (moment == null || !taken.Add(moment)) continue;
                Save(cam, rt, Path.Combine(outDir, prefix + shots.ToString("00") + "_" + moment + ".png"));
                shots++;
            }
            rt.Release();
            Object.DestroyImmediate(battleGo);
            Debug.Log("BattleScreenshotRig: wrote " + shots + " comic frames for " + prefix);
            return shots;
        }

        private static void Save(Camera cam, RenderTexture rt, string path)
        {
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            Texture2D png = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            png.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            png.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(path, png.EncodeToPNG());
            Object.DestroyImmediate(png);
        }

        private static int CaptureArena(string outDir)
        {
            // Batchmode has no player loop, so MonoBehaviour Updates never run:
            // skill FX spawned by earlier captures (the rarity VFX demos share
            // this session) freeze at spawn and would ghost into these frames.
            foreach (HeroSkillEffects fx in Object.FindObjectsByType<HeroSkillEffects>(
                FindObjectsSortMode.None))
                Object.DestroyImmediate(fx.gameObject);
            foreach (FirstFiveURVisualEffects fx in Object.FindObjectsByType<FirstFiveURVisualEffects>(
                FindObjectsSortMode.None))
                Object.DestroyImmediate(fx.gameObject);
            StageDefinition stage = WorldsCatalog.GetStage(1);
            var squad = new List<OwnedHero>();
            foreach (string id in WorldsCatalog.StartingHeroes)
                squad.Add(new OwnedHero { id = id, level = 3, stars = 1 });

            var battleGo = new GameObject("battle capture");
            ChroniclesBattle battle = battleGo.AddComponent<ChroniclesBattle>();
            battle.Initialize(stage, squad, new PlayerSave(), won => { });

            Camera cam = null;
            foreach (Camera candidate in Object.FindObjectsByType<Camera>(
                FindObjectsSortMode.None))
            {
                if (cam == null) cam = candidate;
                if (candidate.gameObject.name == "Chronicles Portrait Camera")
                    cam = candidate;
            }
            if (cam == null)
            {
                Debug.LogError("BattleScreenshotRig: no battle camera found");
                Object.DestroyImmediate(battleGo);
                return 0;
            }

            // Game time advances at the Update clamp: .05s per Tick at Speed 1.
            const float step = .12f;
            float[] captureAt = { .5f, 3f, 6f, 9f, 12f };
            RenderTexture rt = new RenderTexture(540, 960, 24);
            cam.aspect = 540f / 960f; // phone aspect: layout reads cam.aspect live
            float t = 0f;
            int shot = 0;
            int guard = 0;
            var fxElapsed = typeof(HeroSkillEffects).GetField("elapsed",
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance);
            while (shot < captureAt.Length && guard < 2000)
            {
                battle.Tick(step, step);
                // Batchmode has no player loop: MonoBehaviour Updates never run,
                // so battle-spawned skill FX would freeze at spawn (all shards
                // stacked at the cast point) and ghost as white blobs. Tick
                // their clocks manually like the rarity demo rig does; at t>=1
                // their material alpha reaches zero, so even the never-flushed
                // Destroy leaves nothing visible.
                foreach (HeroSkillEffects fx in Object.FindObjectsByType<HeroSkillEffects>(
                    FindObjectsSortMode.None))
                {
                    fxElapsed.SetValue(fx,
                        (float)fxElapsed.GetValue(fx) + step);
                    fx.SendMessage("Update", SendMessageOptions.DontRequireReceiver);
                }
                t += .05f;
                guard++;
                if (t + 1e-4f < captureAt[shot]) continue;
                Save(cam, rt, Path.Combine(outDir,
                    "battle_stage1_t" + captureAt[shot].ToString("0.0") + "s.png"));
                shot++;
            }
            rt.Release();
            Object.DestroyImmediate(battleGo);
            Debug.Log("BattleScreenshotRig: wrote " + shot + " frames to " + outDir);
            return shot;
        }
    }
}
