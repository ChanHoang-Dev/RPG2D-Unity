using UnityEngine;

/// <summary>
/// Coin rơi ra từ quái:
///   - Khi spawn sẽ "nảy" nhẹ lên rồi rơi về.
///   - Sau đó dao động lên xuống quanh vị trí cố định (sin wave) và chạy animation Spin.
///   - Player chạm vào: cộng coin, chạy animation Collect, rồi tự hủy.
///
/// Yêu cầu prefab: Collider2D (Is Trigger = true), Rigidbody2D (Body Type = Kinematic),
/// Animator dùng Gold.controller có trigger "Collect".
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class CoinPickup : MonoBehaviour
{
    [Header("Coin")]
    [SerializeField] private CoinType coinType = CoinType.CharacterCoin;
    [SerializeField] private int amount = 1;

    [Header("Bob (dao động lên xuống)")]
    [Tooltip("Biên độ dao động tính bằng unit thế giới.")]
    [SerializeField] private float bobHeight = 0.12f;
    [Tooltip("Số dao động mỗi giây.")]
    [SerializeField] private float bobSpeed = 2.5f;
    [Tooltip("Lệch pha ngẫu nhiên để các coin không dao động đồng bộ.")]
    [SerializeField] private bool randomizePhase = true;

    [Header("Pop khi spawn")]
    [Tooltip("Độ cao nảy lên khi vừa rơi ra.")]
    [SerializeField] private float popHeight = 0.5f;
    [SerializeField] private float popDuration = 0.35f;

    [Header("Animation")]
    [Tooltip("Để trống sẽ tự lấy Animator trên cùng object.")]
    [SerializeField] private Animator animator;
    [Tooltip("Tên trigger trong Animator Controller, chạy state Gold_Collect.")]
    [SerializeField] private string collectTrigger = "Collect";
    [Tooltip("Thời gian chờ animation Collect chạy xong rồi mới hủy coin (Gold_Collect dài khoảng 0.6s).")]
    [SerializeField] private float collectDuration = 0.6f;

    [Header("Pickup")]
    [Tooltip("Thời gian chờ trước khi có thể nhặt, tránh nhặt ngay lúc vừa rơi.")]
    [SerializeField] private float pickupDelay = 0.4f;
    [SerializeField] private string playerTag = "Player";

    private Vector3 basePosition;
    private float phase;
    private float spawnTime;
    private bool collected;
    private bool hasCollectTrigger;

    public CoinType Type => coinType;
    public int Amount => amount;

    private void Awake()
    {
        basePosition = transform.position;
        spawnTime = Time.time;
        phase = randomizePhase ? Random.Range(0f, Mathf.PI * 2f) : 0f;

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        if (animator == null) animator = GetComponent<Animator>();
        hasCollectTrigger = HasTrigger(collectTrigger);
    }

    private void Update()
    {
        // Đã nhặt thì đứng yên, không dao động nữa
        if (collected) return;

        float elapsed = Time.time - spawnTime;

        // Nảy lên rồi rơi về (parabol: 0 -> popHeight -> 0)
        float t = Mathf.Clamp01(elapsed / popDuration);
        float hop = popHeight * 4f * t * (1f - t);

        // Dao động lên xuống, luôn >= 0 để coin không bị lún xuống dưới vị trí gốc
        float bob = (Mathf.Sin(Time.time * bobSpeed * Mathf.PI * 2f + phase) + 1f) * 0.5f * bobHeight;

        transform.position = new Vector3(basePosition.x, basePosition.y + hop + bob, basePosition.z);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;
        if (Time.time - spawnTime < pickupDelay) return;
        if (!IsPlayer(other)) return;

        collected = true;

        // Cộng coin ngay để người chơi thấy số tăng lập tức
        CoinWallet.Add(coinType, amount);

        // Tắt collider để không bị nhặt lặp lại trong lúc chạy animation
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        if (animator != null && hasCollectTrigger)
        {
            animator.SetTrigger(collectTrigger);
            Destroy(gameObject, collectDuration);
        }
        else
        {
            // Không có animation Collect thì hủy luôn
            Destroy(gameObject);
        }
    }

    private bool IsPlayer(Collider2D other)
    {
        // Collider của Player có thể nằm ở object con, nên kiểm tra thêm root và Rigidbody
        if (other.CompareTag(playerTag)) return true;
        if (other.transform.root.CompareTag(playerTag)) return true;
        return other.attachedRigidbody != null && other.attachedRigidbody.CompareTag(playerTag);
    }

    private bool HasTrigger(string triggerName)
    {
        if (animator == null || string.IsNullOrEmpty(triggerName)) return false;

        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Trigger && p.name == triggerName)
                return true;
        }
        return false;
    }
}