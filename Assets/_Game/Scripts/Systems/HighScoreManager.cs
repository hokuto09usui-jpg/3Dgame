
using UnityEngine;

public static class HighScoreManager
{
    private static string GetKey(int stageId)
    {
        return "BestScore_" + stageId;
    }

    // ハイスコア取得
    public static int GetBestScore(int stageId)
    {
        return PlayerPrefs.GetInt(
            GetKey(stageId), 0
        );
    }

    // ハイスコア更新
    // 新記録の場合はtrueを返す
    public static bool TrySaveScore(
        int stageId,
        int score
    )
    {
        int bestScore = GetBestScore(stageId);

        if (score <= bestScore)
            return false;

        PlayerPrefs.SetInt(
            GetKey(stageId),
            score
        );

        PlayerPrefs.Save();

        return true;
    }

    // 指定ステージの記録を削除
    public static void ResetScore(int stageId)
    {
        PlayerPrefs.DeleteKey(GetKey(stageId));
        PlayerPrefs.Save();
    }
}
