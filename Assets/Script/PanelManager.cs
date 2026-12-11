using System.Collections.Generic;
using UnityEngine;

public class PanelManager : MonoBehaviour
{
    [Tooltip("Kéo tất cả panel cần quản lý vào đây (Main, CharDetailPn, Skill_DescriptionPn...).")]
    [SerializeField] private GameObject[] panels;

    [Tooltip("Panel hiện khi scene bắt đầu (tùy chọn). Ví dụ: Main.")]
    [SerializeField] private GameObject startPanel;

    // Mỗi lần mở lưu lại panel mở và trạng thái bật/tắt của toàn mảng trước khi mở
    private class Frame
    {
        public GameObject target;
        public bool[] snapshot;
    }

    private readonly Stack<Frame> history = new Stack<Frame>();

    private void Start()
    {
        HideAllPanels();
        if (startPanel != null) startPanel.SetActive(true);
    }

    /// <summary>Mở panel và ẩn các panel khác trong mảng (thay thế màn hiện tại).</summary>
    public void Open(GameObject target)
    {
        if (target == null || target.activeSelf) return;

        Push(target);
        HideAllPanels();
        target.SetActive(true);
    }

    /// <summary>Mở panel đè lên trên, giữ nguyên các panel đang hiện.</summary>
    public void Overlay(GameObject target)
    {
        if (target == null || target.activeSelf) return;

        Push(target);
        target.SetActive(true);
    }

    /// <summary>Đóng panel mở gần nhất và khôi phục trạng thái trước khi nó mở.</summary>
    public void Close()
    {
        if (history.Count == 0) return;

        Frame frame = history.Pop();
        if (frame.target != null) frame.target.SetActive(false);
        ApplySnapshot(frame.snapshot);
    }

    /// <summary>Ẩn tất cả panel và xóa lịch sử.</summary>
    public void HideAll()
    {
        HideAllPanels();
        history.Clear();
    }

    private void Push(GameObject target)
    {
        history.Push(new Frame { target = target, snapshot = TakeSnapshot() });
    }

    private void HideAllPanels()
    {
        foreach (GameObject panel in panels)
        {
            if (panel != null) panel.SetActive(false);
        }
    }

    private bool[] TakeSnapshot()
    {
        bool[] state = new bool[panels.Length];
        for (int i = 0; i < panels.Length; i++)
        {
            state[i] = panels[i] != null && panels[i].activeSelf;
        }
        return state;
    }

    private void ApplySnapshot(bool[] state)
    {
        for (int i = 0; i < panels.Length && i < state.Length; i++)
        {
            if (panels[i] != null) panels[i].SetActive(state[i]);
        }
    }
}