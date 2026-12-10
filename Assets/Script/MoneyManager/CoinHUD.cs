using TMPro;
using UnityEngine;

/// <summary>
/// Hiển thị số lượng 2 loại coin trên HUD. Tự cập nhật khi CoinWallet thay đổi,
/// nên ăn coin ở đâu thì số trên canvas tăng ngay.
/// Gắn lên Canvas (hoặc object con của Canvas) ở mỗi scene có HUD.
/// </summary>
public class CoinHUD : MonoBehaviour
{
    [Header("Text")]
    [Tooltip("Text hiển thị số coin mua nhân vật.")]
    [SerializeField] private TextMeshProUGUI characterCoinText;
    [Tooltip("Text hiển thị số coin nâng chiêu.")]
    [SerializeField] private TextMeshProUGUI skillCoinText;

    [Tooltip("Định dạng hiển thị. {0} là số coin. Ví dụ: \"x{0}\" sẽ hiện x12.")]
    [SerializeField] private string format = "{0}";

    [Header("Hiệu ứng khi tăng")]
    [SerializeField] private bool pulseOnGain = true;
    [SerializeField] private float pulseScale = 1.25f;
    [SerializeField] private float pulseTime = 0.2f;

    // Số đang hiển thị, -1 nghĩa là chưa hiển thị lần nào
    private int shownCharacter = -1;
    private int shownSkill = -1;

    private float pulseTimerCharacter;
    private float pulseTimerSkill;
    private Vector3 characterBaseScale = Vector3.one;
    private Vector3 skillBaseScale = Vector3.one;

    private void Awake()
    {
        if (characterCoinText != null) characterBaseScale = characterCoinText.transform.localScale;
        if (skillCoinText != null) skillBaseScale = skillCoinText.transform.localScale;
    }

    private void OnEnable()
    {
        CoinWallet.OnCoinsChanged += HandleCoinsChanged;

        // Hiện số hiện tại ngay khi vào scene
        Refresh(CoinType.CharacterCoin, CoinWallet.CharacterCoins);
        Refresh(CoinType.SkillCoin, CoinWallet.SkillCoins);
    }

    private void OnDisable()
    {
        CoinWallet.OnCoinsChanged -= HandleCoinsChanged;
    }

    private void Update()
    {
        Pulse(characterCoinText, ref pulseTimerCharacter, characterBaseScale);
        Pulse(skillCoinText, ref pulseTimerSkill, skillBaseScale);
    }

    private void HandleCoinsChanged(CoinType type, int newValue)
    {
        Refresh(type, newValue);
    }

    private void Refresh(CoinType type, int value)
    {
        bool isCharacter = type == CoinType.CharacterCoin;
        TextMeshProUGUI txt = isCharacter ? characterCoinText : skillCoinText;
        int previous = isCharacter ? shownCharacter : shownSkill;

        if (txt != null)
        {
            txt.text = string.Format(format, value);

            // Chỉ pulse khi số tăng và không phải lần hiển thị đầu tiên
            if (pulseOnGain && previous >= 0 && value > previous)
            {
                if (isCharacter) pulseTimerCharacter = pulseTime;
                else pulseTimerSkill = pulseTime;
            }
        }

        if (isCharacter) shownCharacter = value;
        else shownSkill = value;
    }

    private void Pulse(TextMeshProUGUI txt, ref float timer, Vector3 baseScale)
    {
        if (txt == null || timer <= 0f) return;

        // Dùng unscaled để hiệu ứng vẫn chạy khi game bị pause
        timer -= Time.unscaledDeltaTime;
        if (timer <= 0f)
        {
            txt.transform.localScale = baseScale;
            return;
        }

        float progress = 1f - timer / pulseTime;               // 0 -> 1
        float scale = 1f + (pulseScale - 1f) * Mathf.Sin(progress * Mathf.PI);
        txt.transform.localScale = baseScale * scale;
    }
}