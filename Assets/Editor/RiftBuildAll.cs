using System;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Satu tombol untuk menyusun semua UI: Rift Hockey > Build All UI.
// Urutan: font & sprite -> Main Menu -> HUD + layar VICTORY/DEFEAT + hitung mundur + skill karakter di scene main -> kembali ke Main Menu.
public static class RiftBuildAll
{
    [MenuItem("Rift Hockey/Build All UI", false, 0)]
    public static void BuildAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!EditorUtility.DisplayDialog("Build All UI",
                "Semua UI akan disusun ulang:\n" +
                "- Main Menu (termasuk pilih karakter, How to Play dan rekor)\n" +
                "- HUD pertandingan\n" +
                "- Layar VICTORY / DEFEAT\n" +
                "- Hitung mundur 3-2-1-GO! di awal pertandingan\n" +
                "- Skill karakter (SHIFT) + indikator skill di HUD\n\n" +
                "Scene 'Main Menu' dan 'main' akan dibuka lalu disimpan. UI lama tidak dihapus, hanya dinonaktifkan (OLD_).\nLanjutkan?",
                "Build", "Batal"))
            return;

        bool failed = Run(out string log);
        EditorUtility.DisplayDialog(failed ? "Build All UI: ada masalah" : "Build All UI selesai", log, "OK");
    }

    // Versi tanpa dialog untuk command line:
    // Unity.exe -batchmode -quit -projectPath <folder> -executeMethod RiftBuildAll.BuildBatch
    public static void BuildBatch()
    {
        if (Run(out string log)) throw new Exception("Build All UI gagal:\n" + log);
    }

    static bool Run(out string report)
    {
        var log = new StringBuilder();
        bool failed = false;
        try
        {
            EditorUtility.DisplayProgressBar("Rift Hockey", "Menyiapkan font dan sprite...", 0.1f);
            RiftMenuBuilder.PrepareAssets();

            EditorUtility.DisplayProgressBar("Rift Hockey", "Menyusun Main Menu...", 0.35f);
            log.AppendLine(RiftMenuBuilder.BuildScene());

            EditorUtility.DisplayProgressBar("Rift Hockey", "Menyusun HUD, layar hasil, dan hitung mundur...", 0.65f);
            var scene = EditorSceneManager.OpenScene(RiftHudBuilder.ScenePath, OpenSceneMode.Single);
            string hud = RiftHudBuilder.BuildInScene(scene);
            string result = RiftResultBuilder.BuildInScene(scene);
            string countdown = RiftCountdownBuilder.BuildInScene(scene);
            string skills = RiftSkillBuilder.BuildInScene(scene);
            log.AppendLine(hud);
            log.AppendLine(result);
            log.AppendLine(countdown);
            log.AppendLine(skills);
            failed = hud.Contains("GAGAL") || result.Contains("GAGAL") || countdown.Contains("GAGAL") || skills.Contains("GAGAL");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            EditorUtility.DisplayProgressBar("Rift Hockey", "Selesai", 1f);
            EditorSceneManager.OpenScene(RiftMenuBuilder.ScenePath, OpenSceneMode.Single);
        }
        catch (Exception e)
        {
            failed = true;
            log.AppendLine("ERROR: " + e.Message);
            Debug.LogException(e);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        log.AppendLine();
        log.AppendLine("Font: " + RiftMenuBuilder.FontStatus);
        string sceneWarning = CheckBuildSettings();
        if (sceneWarning != null) log.AppendLine(sceneWarning);

        Debug.Log("[Rift Hockey] Build All UI selesai.\n" + log);
        report = log.ToString();
        return failed;
    }

    // Tombol PLAY memuat scene index 1 dan MAIN MENU memuat scene index 0.
    static string CheckBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes;
        bool ok = scenes != null && scenes.Length >= 2 &&
                  scenes[0].enabled && scenes[0].path == RiftMenuBuilder.ScenePath &&
                  scenes[1].enabled && scenes[1].path == RiftHudBuilder.ScenePath;
        return ok ? null : "PERINGATAN: di File > Build Settings, urutan scene harus 0 = Main Menu, 1 = main.";
    }

    // Pasang set suara UI terbaru ke semua MenuAudio di scene Main Menu dan main
    // tanpa menyusun ulang UI, jadi perubahan manual di scene tetap aman.
    [MenuItem("Rift Hockey/Update UI Sounds", false, 30)]
    static void UpdateUiSounds()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Update UI Sounds", "Keluar dari Play Mode dulu, lalu jalankan lagi.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string startScene = SceneManager.GetActiveScene().path;
        var log = new StringBuilder();
        string missing = "";
        int total = 0;
        try
        {
            foreach (string path in new[] { RiftMenuBuilder.ScenePath, RiftHudBuilder.ScenePath })
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int count = 0;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var a in root.GetComponentsInChildren<MenuAudio>(true))
                    {
                        missing = RiftMenuBuilder.AssignSounds(a);
                        count++;
                    }
                if (count > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                total += count;
                log.AppendLine(count > 0
                    ? $"Scene '{scene.name}': {count} MenuAudio diperbarui."
                    : $"Scene '{scene.name}': belum ada MenuAudio. Jalankan Build All UI dulu.");
            }
        }
        catch (Exception e)
        {
            log.AppendLine("ERROR: " + e.Message);
            Debug.LogException(e);
        }
        finally
        {
            string back = string.IsNullOrEmpty(startScene) ? RiftMenuBuilder.ScenePath : startScene;
            if (SceneManager.GetActiveScene().path != back) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
        }

        log.AppendLine();
        log.AppendLine("Hover & tik slider = DM-CGS-21, Klik = DM-CGS-07, Kembali = DM-CGS-16, PLAY/START = DM-CGS-26.");
        if (!string.IsNullOrEmpty(missing))
            log.AppendLine("PERINGATAN: file suara tidak ditemukan: " + missing +
                           "\nCek folder Assets/Casual Game Sounds U6/CasualGameSounds.");
        else if (total > 0)
            log.AppendLine("Tekan Play di scene Main Menu lalu arahkan mouse ke tombol untuk mencoba.");

        Debug.Log("[Rift Hockey] Update UI Sounds selesai.\n" + log);
        EditorUtility.DisplayDialog("Update UI Sounds", log.ToString(), "OK");
    }

    [MenuItem("Rift Hockey/Reset Player Stats", false, 40)]
    static void ResetStats()
    {
        if (!EditorUtility.DisplayDialog("Reset Player Stats",
                "Hapus semua rekor menang/kalah, win streak, dan best time yang tersimpan di komputer ini?",
                "Hapus", "Batal"))
            return;
        GameStats.ResetAll();
        Debug.Log("[Rift Hockey] Statistik pemain sudah di-reset.");
    }

    // Untuk mencoba layar VICTORY / DEFEAT tanpa harus mencetak 5 gol. Hanya aktif saat Play Mode.
    [MenuItem("Rift Hockey/Tes: Menang Sekarang (Play Mode)", false, 60)]
    static void TestWin() => EndMatch(true);

    [MenuItem("Rift Hockey/Tes: Kalah Sekarang (Play Mode)", false, 61)]
    static void TestLose() => EndMatch(false);

    [MenuItem("Rift Hockey/Tes: Menang Sekarang (Play Mode)", true)]
    [MenuItem("Rift Hockey/Tes: Kalah Sekarang (Play Mode)", true)]
    static bool CanEndMatch() => EditorApplication.isPlaying;

    static void EndMatch(bool playerWins)
    {
        var score = Object.FindFirstObjectByType<ScoreScript>();
        if (score == null)
        {
            Debug.LogWarning("[Rift Hockey] Buka scene main lalu tekan Play dulu.");
            return;
        }
        var scorer = playerWins ? ScoreScript.Score.PlayerScore : ScoreScript.Score.AiScore;
        for (int i = 0; i < 100 && score.PlayerHealth > 0 && score.AiHealth > 0; i++)
            score.Increment(scorer);
    }
}
