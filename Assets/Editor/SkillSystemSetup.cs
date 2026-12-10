using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Skill > Create Project Skills
///   - Tạo SkillData cho các skill đang có trong code (thư mục Assets/SkillSO).
///   - Chạy lại sẽ đồng bộ chỉ số (hệ số, hồi chiêu, thời gian, dòng chỉ số riêng).
///   - Tên, loại, mô tả và các cấp chỉ được điền lần đầu nên không ghi đè chỉnh sửa của bạn.
///   - Gán skill vào CharacterData.skills theo characterName.
/// </summary>
public static class SkillSetupTool
{
    private const string FolderName = "SkillSO";
    private const string FolderPath = "Assets/" + FolderName;

    private class Def
    {
        public string character;
        public string skillId;
        public string skillName;
        public string skillType = "Kỹ năng chủ động";
        public string damageType = "Vật lý";
        public float damageMultiplier;
        public float cooldown;
        public float duration;
        // Mỗi dòng dạng "Nhãn|Giá trị"
        public string[] extra = new string[0];
        public string baseDescription;
        public string upgradeDescription = "Sát thương kỹ năng +10%";
    }

    // Số liệu lấy từ các script skill trong prefab nhân vật
    private static readonly Def[] Defs =
    {
        new Def
        {
            character = "WarriorFantas", skillId = "ElectricStrike", skillName = "Sét Đánh",
            damageMultiplier = 1.5f, cooldown = 1f,
            extra = new[] { "Tầm tìm địch|8 đơn vị" },
            baseDescription = "Triệu hồi tia sét đánh xuống kẻ địch gần nhất, gây sát thương cho mọi kẻ địch trong vùng sét.",
        },
        new Def
        {
            character = "Archer", skillId = "ArrowRain", skillName = "Mưa Tên",
            damageMultiplier = 1f, cooldown = 1f, duration = 4f,
            extra = new[] { "Cảnh báo trước|1,5 giây" },
            baseDescription = "Khoanh vùng khu vực, sau thời gian cảnh báo sẽ có mưa tên rơi xuống, gây sát thương cho kẻ địch trong vùng.",
        },
        new Def
        {
            character = "Wizard", skillId = "CallMeteor", skillName = "Thiên Thạch",
            damageMultiplier = 2f, cooldown = 2f,
            extra = new[] { "Thời gian nổ|0,63 giây" },
            baseDescription = "Triệu hồi thiên thạch rơi xuống phía trước, gây sát thương gấp đôi cho kẻ địch trong vùng nổ.",
        },
        new Def
        {
            character = "HeroBaby", skillId = "FireRing", skillName = "Vòng Lửa",
            skillType = "Kỹ năng bị động", damageMultiplier = 1f,
            extra = new[] { "Gây sát thương mỗi|3 giây" },
            baseDescription = "Tạo vòng lửa quanh nhân vật, kẻ địch đứng trong vòng lửa sẽ nhận sát thương định kỳ.",
        },
        new Def
        {
            // Skill không gây sát thương: mô tả cấp nâng cấp cần sửa lại trong SkillData
            character = "LoreonKnight", skillId = "Invincible", skillName = "Bất Tử",
            cooldown = 10f, duration = 10f,
            baseDescription = "Trong thời gian hiệu lực, nhân vật bất tử và không nhận sát thương.",
            upgradeDescription = "(Sửa mô tả cấp nâng cấp)",
        },
        new Def
        {
            character = "DarkSamurai", skillId = "Stealth", skillName = "Tàng Hình",
            cooldown = 10f, duration = 10f,
            baseDescription = "Nhân vật tàng hình và mờ đi trong thời gian hiệu lực.",
            upgradeDescription = "(Sửa mô tả cấp nâng cấp)",
        },
    };

    [MenuItem("Tools/Skill/Create Project Skills")]
    public static void CreateProjectSkills()
    {
        EnsureFolder();
        Dictionary<string, CharacterData> characters = LoadCharacters();

        int created = 0;
        foreach (Def def in Defs)
        {
            string path = $"{FolderPath}/{def.skillId}.asset";
            SkillData skill = AssetDatabase.LoadAssetAtPath<SkillData>(path);

            bool isNew = skill == null;
            if (isNew)
            {
                skill = ScriptableObject.CreateInstance<SkillData>();
                AssetDatabase.CreateAsset(skill, path);
                created++;
            }

            SyncStats(skill, def);
            if (isNew) FillDisplay(skill, def);
            EditorUtility.SetDirty(skill);

            AssignToCharacter(characters, def.character, skill);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[SkillSetup] Xong. Tạo mới {created}/{Defs.Length} skill trong {FolderPath}.");
    }

    private static void SyncStats(SkillData skill, Def def)
    {
        skill.skillId = def.skillId;
        skill.damageMultiplier = def.damageMultiplier;
        skill.cooldown = def.cooldown;
        skill.duration = def.duration;

        var stats = new List<SkillStat>();
        foreach (string line in def.extra)
        {
            string[] parts = line.Split('|');
            if (parts.Length != 2) continue;
            stats.Add(new SkillStat { label = parts[0], value = parts[1] });
        }
        skill.extraStats = stats.ToArray();
    }

    private static void FillDisplay(SkillData skill, Def def)
    {
        skill.skillName = def.skillName;
        skill.skillType = def.skillType;
        skill.damageType = def.damageType;
        skill.levels = new[]
        {
            new SkillLevelData { title = "Cấp I",   description = def.baseDescription,    damageBonus = 0f,   upgradeCost = 1 },
            new SkillLevelData { title = "Cấp II",  description = def.upgradeDescription, damageBonus = 0.1f, upgradeCost = 2 },
            new SkillLevelData { title = "Cấp III", description = def.upgradeDescription, damageBonus = 0.1f, upgradeCost = 3 },
        };
    }

    private static void AssignToCharacter(Dictionary<string, CharacterData> characters, string characterName, SkillData skill)
    {
        if (!characters.TryGetValue(characterName, out CharacterData character))
        {
            Debug.LogWarning($"[SkillSetup] Không tìm thấy CharacterData có characterName = '{characterName}'.");
            return;
        }

        var list = new List<SkillData>(character.skills ?? new SkillData[0]);
        if (!list.Contains(skill)) list.Add(skill);

        character.skills = list.ToArray();
        EditorUtility.SetDirty(character);
    }

    private static Dictionary<string, CharacterData> LoadCharacters()
    {
        var dict = new Dictionary<string, CharacterData>();
        foreach (string guid in AssetDatabase.FindAssets("t:CharacterData"))
        {
            var c = AssetDatabase.LoadAssetAtPath<CharacterData>(AssetDatabase.GUIDToAssetPath(guid));
            if (c != null && !dict.ContainsKey(c.characterName)) dict[c.characterName] = c;
        }
        return dict;
    }

    private static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(FolderPath))
            AssetDatabase.CreateFolder("Assets", FolderName);
    }
}