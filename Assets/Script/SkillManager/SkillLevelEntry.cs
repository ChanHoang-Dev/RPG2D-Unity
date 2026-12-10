using TMPro;
using UnityEngine;

/// <summary>
/// Một dòng cấp trong ScrollView. Cấp chưa mở: mờ và chữ thường. Cấp đã mở: rõ và chữ đậm.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class SkillLevelEntry : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI descriptionText;

    [Tooltip("Độ mờ khi cấp chưa mở. 0 = ẩn hoàn toàn, 1 = rõ hoàn toàn.")]
    [SerializeField, Range(0f, 1f)] private float lockedAlpha = 0.4f;

    private CanvasGroup canvasGroup;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
    }

    public void Setup(string title, string description, bool unlocked)
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();

        titleText.text = title;
        descriptionText.text = description;

        canvasGroup.alpha = unlocked ? 1f : lockedAlpha;

        FontStyles style = unlocked ? FontStyles.Bold : FontStyles.Normal;
        titleText.fontStyle = style;
        descriptionText.fontStyle = style;
    }
}