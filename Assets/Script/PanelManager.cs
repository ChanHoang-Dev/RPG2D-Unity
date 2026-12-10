using UnityEngine;

public class PanelManager : MonoBehaviour
{
    [Tooltip("Kéo tất cả panel cần quản lý vào đây.")]
    [SerializeField] private GameObject[] panels;

    /// <summary>Bật hoặc tắt tất cả panel trong danh sách.</summary>
    public void SetAll(bool active)
    {
        foreach (GameObject panel in panels)
        {
            if (panel != null) panel.SetActive(active);
        }
    }

    /// <summary>Chỉ hiện đúng một panel, các panel khác sẽ bị ẩn.</summary>
    public void ShowOnly(GameObject target)
    {
        foreach (GameObject panel in panels)
        {
            if (panel != null) panel.SetActive(panel == target);
        }
    }

    public void HideAll() => SetAll(false);
    public void ShowAll() => SetAll(true);
}