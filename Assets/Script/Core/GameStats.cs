using UnityEngine;

// Statistik pemain yang disimpan di PlayerPrefs: menang/kalah per difficulty,
// win streak, dan waktu menang tercepat. Dipakai layar VICTORY/DEFEAT dan Main Menu.
public static class GameStats
{
    public struct Result
    {
        public bool Won;
        public AiScript.Difficulty Difficulty;
        public int Wins, Losses;         // rekor melawan difficulty ini (sudah termasuk pertandingan barusan)
        public int Streak, BestStreak;   // win streak global
        public float Time;               // lama pertandingan barusan (detik)
        public float BestTime;           // waktu menang tercepat di difficulty ini (0 = belum ada)
        public bool NewBestTime;         // memecahkan rekor waktu sebelumnya
        public bool FirstClear;          // kemenangan pertama melawan difficulty ini
    }

    private const string KeyStreak = "stats.streak";
    private const string KeyBestStreak = "stats.bestStreak";

    private static string Key(AiScript.Difficulty d, string name) => "stats." + d.ToString().ToLowerInvariant() + "." + name;

    public static int Wins(AiScript.Difficulty d) => PlayerPrefs.GetInt(Key(d, "wins"), 0);
    public static int Losses(AiScript.Difficulty d) => PlayerPrefs.GetInt(Key(d, "losses"), 0);
    public static float BestTime(AiScript.Difficulty d) => PlayerPrefs.GetFloat(Key(d, "bestTime"), 0f);
    public static int Streak => PlayerPrefs.GetInt(KeyStreak, 0);
    public static int BestStreak => PlayerPrefs.GetInt(KeyBestStreak, 0);

    public static int TotalWins
    {
        get
        {
            int n = 0;
            foreach (AiScript.Difficulty d in System.Enum.GetValues(typeof(AiScript.Difficulty))) n += Wins(d);
            return n;
        }
    }

    public static int TotalLosses
    {
        get
        {
            int n = 0;
            foreach (AiScript.Difficulty d in System.Enum.GetValues(typeof(AiScript.Difficulty))) n += Losses(d);
            return n;
        }
    }

    // Catat hasil pertandingan lalu kembalikan ringkasannya untuk ditampilkan.
    public static Result Record(bool won, AiScript.Difficulty d, float seconds)
    {
        var r = new Result { Won = won, Difficulty = d, Time = seconds };
        int wins = Wins(d), losses = Losses(d), streak = Streak, best = BestStreak;
        float bestTime = BestTime(d);

        if (won)
        {
            r.FirstClear = wins == 0;
            wins++;
            streak++;
            if (streak > best) best = streak;
            if (seconds > 0f && (bestTime <= 0f || seconds < bestTime))
            {
                r.NewBestTime = bestTime > 0f; // kemenangan pertama ditandai FirstClear, bukan rekor waktu
                bestTime = seconds;
            }
        }
        else
        {
            losses++;
            streak = 0;
        }

        PlayerPrefs.SetInt(Key(d, "wins"), wins);
        PlayerPrefs.SetInt(Key(d, "losses"), losses);
        PlayerPrefs.SetFloat(Key(d, "bestTime"), bestTime);
        PlayerPrefs.SetInt(KeyStreak, streak);
        PlayerPrefs.SetInt(KeyBestStreak, best);
        PlayerPrefs.Save();

        r.Wins = wins; r.Losses = losses; r.Streak = streak; r.BestStreak = best; r.BestTime = bestTime;
        return r;
    }

    // 134.2 -> "02:14"
    public static string FormatTime(float seconds)
    {
        if (seconds <= 0f) return "--:--";
        int s = Mathf.FloorToInt(seconds);
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }

    public static string FormatRecord(int wins, int losses) => wins + "W - " + losses + "L";

    // Dipanggil dari menu Rift Hockey > Reset Player Stats.
    public static void ResetAll()
    {
        foreach (AiScript.Difficulty d in System.Enum.GetValues(typeof(AiScript.Difficulty)))
        {
            PlayerPrefs.DeleteKey(Key(d, "wins"));
            PlayerPrefs.DeleteKey(Key(d, "losses"));
            PlayerPrefs.DeleteKey(Key(d, "bestTime"));
        }
        PlayerPrefs.DeleteKey(KeyStreak);
        PlayerPrefs.DeleteKey(KeyBestStreak);
        PlayerPrefs.Save();
    }
}
