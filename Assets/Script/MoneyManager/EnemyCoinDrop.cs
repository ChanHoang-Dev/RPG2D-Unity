using System;
using UnityEngine;

/// <summary>
/// Gắn lên quái. Khi quái chết, Health gọi DropCoins() để roll tỉ lệ rơi từng loại coin.
/// Mỗi entry là một prefab coin (có CoinPickup) + tỉ lệ rơi + số lượng min/max.
/// </summary>
public class EnemyCoinDrop : MonoBehaviour
{
    [Serializable]
    public class DropEntry
    {
        [Tooltip("Prefab coin có gắn CoinPickup.")]
        public CoinPickup prefab;

        [Range(0f, 1f)]
        [Tooltip("Xác suất loại coin này rơi ra (0 = không bao giờ, 1 = luôn rơi).")]
        public float chance = 0.3f;

        [Min(0)] public int minCount = 1;
        [Min(0)] public int maxCount = 1;
    }

    [SerializeField] private DropEntry[] drops;

    [Header("Vị trí rơi")]
    [Tooltip("Lệch so với tâm quái, để coin xuất hiện phía trên mặt đất.")]
    [SerializeField] private Vector2 spawnOffset = new Vector2(0f, 0.3f);
    [Tooltip("Rải coin ngẫu nhiên theo trục X trong khoảng này.")]
    [SerializeField] private float spreadX = 0.3f;

    private bool dropped;

    /// <summary>Gọi một lần khi quái chết. Gọi lặp lại sẽ không rơi thêm.</summary>
    public void DropCoins()
    {
        if (dropped || drops == null) return;
        dropped = true;

        foreach (DropEntry entry in drops)
        {
            if (entry == null || entry.prefab == null) continue;
            if (UnityEngine.Random.value > entry.chance) continue;

            int count = UnityEngine.Random.Range(entry.minCount, Mathf.Max(entry.minCount, entry.maxCount) + 1);
            for (int i = 0; i < count; i++)
                SpawnCoin(entry.prefab);
        }
    }

    private void SpawnCoin(CoinPickup prefab)
    {
        float x = UnityEngine.Random.Range(-spreadX, spreadX);
        Vector3 pos = transform.position + new Vector3(spawnOffset.x + x, spawnOffset.y, 0f);

        // Không parent vào quái: quái bị Destroy sau 5s nhưng coin vẫn còn để người chơi nhặt
        Instantiate(prefab, pos, Quaternion.identity);
    }
}