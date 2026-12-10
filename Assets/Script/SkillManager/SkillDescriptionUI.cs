using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Panel mô tả chiêu. Toàn bộ nội dung (icon, tên, loại, kim cương, chỉ số, danh sách cấp)
/// nằm trong ScrollView. Nút nâng cấp nằm ngoài ScrollView để luôn bấm được.
/// Gọi SetCharacter(character) khi chọn nhân vật, rồi ShowSkill(index) từ các nút chọn skill.
/// </summary>
public class SkillDescriptionUI : MonoBehaviour
{
    [Header("Scroll")]
    [Tooltip("ScrollRect của cả panel. Content của ScrollRect là object chứa toàn bộ nội dung.")]
    [SerializeField] private ScrollRect scrollRect;

    [Header("Header (nằm trong Content)")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI typeText;
    [Tooltip("Mỗi ô là một cấp. Số ô nên bằng số cấp của skill.")]
    [SerializeField] private Image[] diamonds;
    [SerializeField] private Color filledColor = Color.white;
    [SerializeField] private Color emptyColor = new Color(1f, 1f, 1f, 0.25f);

    [Header("Chỉ số (nằm trong Content)")]
    [SerializeField] private TextMeshProUGUI statsText;

    [Header("Danh sách cấp (nằm trong Content)")]
    [Tooltip("Object con của Content dùng để chứa các dòng cấp. Code chỉ xóa/tạo lại các dòng bên trong nó.")]
    [SerializeField] private RectTransform levelListRoot;
    [SerializeField] private SkillLevelEntry levelEntryPrefab;

    [Header("Nâng cấp (nằm ngoài ScrollView)")]
    [SerializeField] private Button upgradeButton;
    [SerializeField] private TextMeshProUGUI upgradeText;
    [SerializeField] private string maxLevelText = "MAX";

    private readonly List<SkillLevelEntry> entries = new List<SkillLevelEntry>();
    private CharacterData currentCharacter;
    private SkillData currentSkill;

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private void Awake()
    {
        if (upgradeButton != null) upgradeButton.onClick.AddListener(OnUpgradeClicked);
    }

    private void OnEnable()
    {
        CoinWallet.OnCoinsChanged += HandleCoinsChanged;
    }

    private void OnDisable()
    {
        CoinWallet.OnCoinsChanged -= HandleCoinsChanged;
    }

    private void HandleCoinsChanged(CoinType type, int value)
    {
        if (type == CoinType.SkillCoin) RefreshUpgradeButton();
    }

    /// <summary>Đặt nhân vật đang xem và hiện skill đầu tiên.</summary>
    public void SetCharacter(CharacterData character)
    {
        currentCharacter = character;
        ShowSkill(0);
    }

    /// <summary>Hiện skill thứ index trong CharacterData.skills. Dùng làm OnClick của nút chọn skill.</summary>
    public void ShowSkill(int index)
    {
        if (currentCharacter == null || currentCharacter.skills == null) return;
        if (index < 0 || index >= currentCharacter.skills.Length) return;

        Show(currentCharacter, currentCharacter.skills[index]);
    }

    public void Show(CharacterData character, SkillData skill, bool resetScroll = true)
    {
        currentCharacter = character;
        currentSkill = skill;
        if (skill == null) return;

        int unlocked = SkillProgress.GetUnlockedLevels(character, skill);

        RefreshHeader(skill, unlocked);
        RefreshStats(character, skill, unlocked);
        RebuildLevelList(skill, unlocked);
        RefreshUpgradeButton();

        if (resetScroll) ResetScrollToTop();
    }

    private void OnUpgradeClicked()
    {
        if (!SkillProgress.TryUpgrade(currentCharacter, currentSkill)) return;

        // Làm mới để cấp vừa mở hiện đậm, giữ nguyên vị trí cuộn
        Show(currentCharacter, currentSkill, resetScroll: false);
    }

    private void RefreshHeader(SkillData skill, int unlocked)
    {
        if (iconImage != null) iconImage.sprite = skill.icon;
        if (nameText != null) nameText.text = skill.skillName;
        if (typeText != null) typeText.text = skill.skillType;

        for (int i = 0; i < diamonds.Length; i++)
        {
            if (diamonds[i] == null) continue;
            diamonds[i].gameObject.SetActive(i < skill.LevelCount);
            diamonds[i].color = i < unlocked ? filledColor : emptyColor;
        }
    }

    private void RefreshStats(CharacterData character, SkillData skill, int unlocked)
    {
        if (statsText == null) return;

        var lines = new List<string>();

        // Sát thương = ATK hiện tại của nhân vật (theo level) x hệ số skill x bonus các cấp đã mở.
        // Khoảng dao động lấy theo damageRollPercentMax trong PlayerStatsSO. Chưa tính crit và giáp.
        if (skill.damageMultiplier > 0f && character != null && character.statsSO != null)
        {
            float atk = character.playerStatsRuntime.GetAttack(character.statsSO);
            float mult = skill.GetDamageMultiplier(unlocked);
            float roll = character.statsSO.damageRollPercentMax;

            float min = atk * (1f - roll) * mult;
            float max = atk * (1f + roll) * mult;

            lines.Add($"Sát thương: {FormatInt(min)} - {FormatInt(max)}");
            lines.Add($"Loại sát thương: {skill.damageType}");
        }

        if (skill.cooldown > 0f) lines.Add($"Hồi chiêu: {FormatSeconds(skill.cooldown)} giây");
        if (skill.duration > 0f) lines.Add($"Thời gian hiệu lực: {FormatSeconds(skill.duration)} giây");

        if (skill.extraStats != null)
        {
            foreach (SkillStat s in skill.extraStats)
                lines.Add($"{s.label}: {s.value}");
        }

        statsText.text = string.Join("\n", lines);
    }

    private void RebuildLevelList(SkillData skill, int unlocked)
    {
        foreach (SkillLevelEntry e in entries)
        {
            if (e != null) Destroy(e.gameObject);
        }
        entries.Clear();

        if (levelListRoot == null || levelEntryPrefab == null) return;

        for (int i = 0; i < skill.LevelCount; i++)
        {
            SkillLevelData level = skill.levels[i];
            SkillLevelEntry entry = Instantiate(levelEntryPrefab, levelListRoot);
            entry.Setup(level.title, level.description, i < unlocked);
            entries.Add(entry);
        }
    }

    private void ResetScrollToTop()
    {
        if (scrollRect == null) return;

        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 1f;
    }

    private void RefreshUpgradeButton()
    {
        if (currentSkill == null) return;

        int unlocked = SkillProgress.GetUnlockedLevels(currentCharacter, currentSkill);

        if (unlocked >= currentSkill.LevelCount)
        {
            if (upgradeButton != null) upgradeButton.interactable = false;
            if (upgradeText != null) upgradeText.text = maxLevelText;
            return;
        }

        SkillLevelData next = currentSkill.levels[unlocked];
        bool canAfford = CoinWallet.SkillCoins >= next.upgradeCost;

        if (upgradeButton != null) upgradeButton.interactable = canAfford;
        if (upgradeText != null) upgradeText.text = $"Mở {next.title} - {next.upgradeCost} coin";
    }

    private static string FormatInt(float value)
    {
        // 44271 -> "44 271", giống bảng mô tả mẫu
        return Mathf.RoundToInt(value).ToString("#,0", Inv).Replace(',', ' ');
    }

    private static string FormatSeconds(float value)
    {
        // 0.19 -> "0,19" theo kiểu tiếng Việt
        return value.ToString("0.00", Inv).Replace('.', ',');
    }
}