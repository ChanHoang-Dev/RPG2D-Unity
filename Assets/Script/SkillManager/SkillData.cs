using System;
using UnityEngine;

/// <summary>
/// Dữ liệu một skill. Mỗi nhân vật có danh sách skill trong CharacterData.skills.
/// Chỉ số gốc (hệ số sát thương, hồi chiêu, thời gian) nên khớp với script skill trong prefab nhân vật.
/// </summary>
[CreateAssetMenu(fileName = "Skill_", menuName = "Game/Skill Data")]
public class SkillData : ScriptableObject
{
    [Tooltip("Mã riêng của skill, dùng để lưu tiến trình nâng cấp. Không được trùng giữa các skill.")]
    public string skillId;

    [Header("Thông tin")]
    public string skillName;
    public Sprite icon;
    public string skillType = "Kỹ năng chủ động";
    public string damageType = "Vật lý";

    [Header("Chỉ số cấp I")]
    [Tooltip("Hệ số nhân với ATK của nhân vật. 0 = skill không gây sát thương.")]
    public float damageMultiplier = 1f;
    [Tooltip("0 = không hiện dòng hồi chiêu.")]
    public float cooldown;
    [Tooltip("0 = không hiện dòng thời gian hiệu lực.")]
    public float duration;
    [Tooltip("Các dòng chỉ số riêng của skill, ví dụ tầm tìm địch, thời gian cảnh báo.")]
    public SkillStat[] extraStats;

    [Header("Các cấp nâng cấp")]
    public SkillLevelData[] levels;

    public int LevelCount => levels != null ? levels.Length : 0;

    /// <summary>Hệ số sát thương sau khi cộng bonus của các cấp đã mở.</summary>
    public float GetDamageMultiplier(int unlockedLevels)
    {
        float bonus = 0f;
        int count = Mathf.Min(unlockedLevels, LevelCount);
        for (int i = 0; i < count; i++)
            bonus += levels[i].damageBonus;

        return damageMultiplier * (1f + bonus);
    }
}

[Serializable]
public class SkillLevelData
{
    public string title = "Cấp I";

    [TextArea(2, 4)]
    public string description;

    [Tooltip("Cộng thêm % sát thương kỹ năng khi cấp này được mở. 0.1 = +10%.")]
    public float damageBonus;

    [Tooltip("Số skill coin cần để mở cấp này.")]
    public int upgradeCost = 1;
}

[Serializable]
public class SkillStat
{
    public string label;
    public string value;
}