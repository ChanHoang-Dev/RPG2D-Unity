using UnityEngine;

/// <summary>
/// Lưu số cấp đã mở của từng skill theo từng nhân vật. Lưu bằng PlayerPrefs, giống CoinWallet.
/// Nâng cấp sẽ trừ SkillCoin qua CoinWallet.TrySpend.
/// </summary>
public static class SkillProgress
{
    private static string Key(CharacterData character, SkillData skill)
    {
        string cid = string.IsNullOrEmpty(character.characterId) ? character.name : character.characterId;
        return $"SkillLevel_{cid}_{skill.skillId}";
    }

    public static int GetUnlockedLevels(CharacterData character, SkillData skill)
    {
        if (character == null || skill == null) return 0;
        return Mathf.Clamp(PlayerPrefs.GetInt(Key(character, skill), 0), 0, skill.LevelCount);
    }

    /// <summary>Mở cấp tiếp theo nếu đủ skill coin. Trả về true nếu nâng cấp thành công.</summary>
    public static bool TryUpgrade(CharacterData character, SkillData skill)
    {
        if (character == null || skill == null) return false;

        int current = GetUnlockedLevels(character, skill);
        if (current >= skill.LevelCount) return false;

        int cost = skill.levels[current].upgradeCost;
        if (!CoinWallet.TrySpend(CoinType.SkillCoin, cost)) return false;

        PlayerPrefs.SetInt(Key(character, skill), current + 1);
        PlayerPrefs.Save();
        return true;
    }
}