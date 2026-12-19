namespace Uukino.GameOver
{
    /// <summary>
    /// ゲームオーバー画面に表示する結果。
    /// バトル側でゲームオーバーになったら、GameOverScreen を読み込む前に Set(...) を呼ぶ。
    /// 例: GameOverResult.Set(hud.KO, maxCombo, elapsedSeconds, peakViewers, hud.Score);
    /// 何もセットされていないときは GameOverSequence のデモ用の値が表示される。
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GameOverResult
    {
        public static bool HasResult { get; private set; }
        public static int KO { get; private set; }
        public static int MaxCombo { get; private set; }
        public static float SurvivalSeconds { get; private set; }
        public static int PeakViewers { get; private set; }
        public static int Score { get; private set; }

        public static void Set(int ko, int maxCombo, float survivalSeconds, int peakViewers, int score)
        {
            KO = ko;
            MaxCombo = maxCombo;
            SurvivalSeconds = survivalSeconds;
            PeakViewers = peakViewers;
            Score = score;
            HasResult = true;
        }

        public static void Clear() => HasResult = false;
    }
}
