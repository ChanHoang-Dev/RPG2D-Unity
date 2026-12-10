using System;
using UnityEngine;

/// <summary>
/// Ví lưu số lượng 2 loại coin. Lưu bằng PlayerPrefs để không cần đụng tới hệ thống save hiện có.
/// Nếu muốn gom vào CharacterSaveManager/GameSessionManager thì chỉ cần đổi phần Load/Save.
/// </summary>
public static class CoinWallet
{
    private const string CHARACTER_KEY = "Coin_Character";
    private const string SKILL_KEY = "Coin_Skill";

    public static int CharacterCoins { get; private set; }
    public static int SkillCoins { get; private set; }

    /// <summary>(loại coin, số lượng mới) - dùng để cập nhật HUD.</summary>
    public static event Action<CoinType, int> OnCoinsChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        CharacterCoins = PlayerPrefs.GetInt(CHARACTER_KEY, 0);
        SkillCoins = PlayerPrefs.GetInt(SKILL_KEY, 0);
    }

    public static int Get(CoinType type)
    {
        return type == CoinType.CharacterCoin ? CharacterCoins : SkillCoins;
    }

    public static void Add(CoinType type, int amount)
    {
        if (amount <= 0) return;

        if (type == CoinType.CharacterCoin)
        {
            CharacterCoins += amount;
            PlayerPrefs.SetInt(CHARACTER_KEY, CharacterCoins);
            OnCoinsChanged?.Invoke(type, CharacterCoins);
        }
        else
        {
            SkillCoins += amount;
            PlayerPrefs.SetInt(SKILL_KEY, SkillCoins);
            OnCoinsChanged?.Invoke(type, SkillCoins);
        }
        PlayerPrefs.Save();
    }

    /// <summary>Trừ coin nếu đủ. Dùng cho mua nhân vật / nâng cấp chiêu thức.</summary>
    public static bool TrySpend(CoinType type, int amount)
    {
        if (amount <= 0) return true;
        if (Get(type) < amount) return false;

        Add(type, -amount);
        return true;
    }    /// <summary>Đưa cả 2 loại coin về 0 và xóa dữ liệu đã lưu.</summary>
    public static void ResetAll()
    {
        CharacterCoins = 0;
        SkillCoins = 0;

        // Chỉ xóa đúng 2 key của coin, không ảnh hưởng dữ liệu PlayerPrefs khác
        PlayerPrefs.DeleteKey(CHARACTER_KEY);
        PlayerPrefs.DeleteKey(SKILL_KEY);
        PlayerPrefs.Save();

        // Báo cho HUD cập nhật số về 0
        OnCoinsChanged?.Invoke(CoinType.CharacterCoin, 0);
        OnCoinsChanged?.Invoke(CoinType.SkillCoin, 0);
    }
}