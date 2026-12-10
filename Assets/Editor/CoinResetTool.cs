using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu Tools > Coin > Reset Coins để đưa coin về 0.
/// Dùng được cả khi đang Play lẫn khi không Play.
/// </summary>
public static class CoinResetTool
{
    [MenuItem("Tools/Coin/Reset Coins (về 0)")]
    private static void ResetCoins()
    {
        CoinWallet.ResetAll();
        Debug.Log("[Coin] Đã reset Coin Character và Coin Skill về 0.");
    }
}