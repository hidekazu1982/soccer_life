using SoccerClub.Data;

namespace SoccerClub.UI
{
    public enum TrainingChoice
    {
        None,
        Accept,
        Decline
    }

    /// <summary>
    /// スキルが目覚めた・スキルを覚えたときの、選手のひとこと。
    /// 画面は ClubDialogView.FlatSkill.cs（特訓の提案、スキルの目覚め）。
    /// </summary>
    public static class SkillTrainingLines
    {
        static readonly string[] AwakeLines =
        {
            "なんだか体が軽い…！\n今ならいける気がします！",
            "これが、自分の中に眠っていた力…！\n早く試合で試したいです！",
            "特訓のおかげで、何かが目を覚ましました。\nコーチ、ありがとうございます！"
        };

        static readonly string[] LearnedLines =
        {
            "続けてきてよかった！\n体にしっかり染み込んだ気がします！",
            "居残り練習の成果が出ました！\n次の試合で試してみます！",
            "2人で積み重ねてきたおかげです！\n新しい武器が手に入りました！"
        };

        public static string Awake(Player player) => Pick(AwakeLines, 17, player.Id ?? "");

        public static string Learned(Player player, SkillDef skill) => Pick(LearnedLines, 23, (player.Id ?? "") + "|" + (skill.Id ?? ""));

        static string Pick(string[] lines, int hash, string key)
        {
            for (int i = 0; i < key.Length; i++) hash = unchecked(hash * 31 + key[i]);
            return lines[(hash & int.MaxValue) % lines.Length];
        }
    }
}
