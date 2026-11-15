using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// WarriorFantas: bấm K -> sinh object sét (SpriteRenderer + Animator) tại vị trí quái gần nhất.
/// - Mép dưới sprite sét luôn canh vào MẶT ĐẤT thật (raycast xuống), kể cả khi Player đang nhảy.
/// - Damage CHỈ gây ở frame 4 của sét, mỗi quái 1 lần cho mỗi lần tung chiêu.
/// - Frame cuối phát đủ thời gian của nó là xoá sét ngay, không để kẹt hình frame cuối.
/// </summary>
public class ElectricStrikeSkill : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private KeyCode castKey = KeyCode.K;
    [SerializeField] private float cooldown = 3f;

    [Header("Hiệu ứng")]
    [Tooltip("Prefab object sét: có SpriteRenderer + Animator (clip KHÔNG tick Loop Time).")]
    [SerializeField] private GameObject lightningPrefab;
    [Tooltip("Tự canh mép dưới sprite sét vào mặt đất (khi bật thì visualOffsetY không dùng).")]
    [SerializeField] private bool alignBottomToGround = true;
    [Tooltip("Tinh chỉnh thêm sau khi canh. Dương = nâng sét lên, âm = hạ xuống.")]
    [SerializeField] private float groundOffsetY = 0f;
    [Tooltip("Chỉ dùng khi tắt alignBottomToGround: dời sét so với vị trí quái theo trục Y.")]
    [SerializeField] private float visualOffsetY = 0f;
    [Tooltip("Xoá an toàn sau chừng này giây nếu animation lỗi không chạy tới frame cuối.")]
    [SerializeField] private float maxLifetime = 1.5f;

    [Header("Mặt đất")]
    [Tooltip("Layer mặt đất (Ground, và platform nếu muốn sét đứng trên platform).")]
    [SerializeField] private LayerMask groundLayer;
    [Tooltip("Raycast xuống bắt đầu từ cao hơn điểm sét chừng này.")]
    [SerializeField] private float groundRayStartHeight = 0.5f;
    [SerializeField] private float groundRayDistance = 30f;

    [Header("Frame gây damage / frame cuối")]
    [Tooltip("Tên sprite của frame 4 (frame sét chạm quái).")]
    [SerializeField] private string[] damageSpriteNames = { "ElectricLighting1_3" };
    [Tooltip("Tên sprite của frame cuối cùng.")]
    [SerializeField] private string lastSpriteName = "ElectricLighting1_5";
    [Tooltip("Thời gian frame cuối được hiển thị trước khi xoá sét.")]
    [SerializeField] private float lastFrameDuration = 0.11f;

    [Header("Chọn mục tiêu")]
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private float searchRadius = 8f;
    [Tooltip("Tick: sét bám theo quái theo chiều ngang. Bỏ tick: sét đứng yên tại chỗ lúc bấm K.")]
    [SerializeField] private bool followTarget = false;
    [Tooltip("Không có quái trong tầm: sét đánh xuống điểm cách Player chừng này theo hướng đang nhìn.")]
    [SerializeField] private float emptyStrikeDistance = 3f;

    [Header("Vùng damage")]
    [Tooltip("Vùng trúng sét, tâm tại vị trí sét đánh.")]
    [SerializeField] private Vector2 damageBoxSize = new Vector2(1.5f, 3f);
    [SerializeField] private float damageMultiplier = 1.5f;
    [SerializeField] private bool allowMiss = false;
    [SerializeField] private int fallbackDamage = 1;

    private CombatEntity combat;
    private PlayerHealth playerHealth;
    private PlayerMovement movement;
    private float nextCastTime;

    private readonly HashSet<Health> hitThisCast = new HashSet<Health>();

    private void Awake()
    {
        combat = GetComponent<CombatEntity>();
        playerHealth = GetComponent<PlayerHealth>();
        movement = GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        if (!Input.GetKeyDown(castKey)) return;
        if (Time.time < nextCastTime) return;
        if (playerHealth != null && playerHealth.IsDead) return;
        if (lightningPrefab == null)
        {
            Debug.LogWarning("ElectricStrikeSkill: chưa gán Lightning Prefab.", this);
            return;
        }

        nextCastTime = Time.time + cooldown;

        PickTarget(out Health target, out Vector2 strikePoint);
        StartCoroutine(StrikeRoutine(target, strikePoint));
    }

    // ───────────── Chọn mục tiêu ─────────────

    private void PickTarget(out Health target, out Vector2 strikePoint)
    {
        target = null;

        Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, searchRadius, enemyLayer);
        float bestDist = float.MaxValue;

        foreach (Collider2D c in cols)
        {
            if (c.isTrigger) continue;
            Health h = c.GetComponentInParent<Health>();
            if (h == null || h.IsDead() || h.GetComponent<PlayerHealth>() != null) continue;

            float d = ((Vector2)h.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; target = h; }
        }

        if (target != null)
        {
            strikePoint = target.transform.position; // vị trí của quái
            return;
        }

        // Không có quái: đánh xuống phía trước Player
        int dir = movement != null ? movement.FacingDirection : (transform.localScale.x >= 0 ? 1 : -1);
        strikePoint = (Vector2)transform.position + Vector2.right * dir * emptyStrikeDistance;
    }

    // ───────────── Tung chiêu ─────────────

    private IEnumerator StrikeRoutine(Health target, Vector2 strikePoint)
    {
        // Mặt đất thật bên dưới điểm sét (không phụ thuộc Player đang nhảy hay không)
        float groundY = GetGroundY(strikePoint, GetFootY(target, strikePoint));

        // Không có quái: hạ điểm đánh xuống sát đất để vùng damage cũng nằm ở mặt đất
        if (target == null)
            strikePoint.y = groundY + damageBoxSize.y * 0.5f;

        GameObject go = Instantiate(lightningPrefab, new Vector3(strikePoint.x, strikePoint.y, 0f), Quaternion.identity);

        SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>();
        Animator anim = go.GetComponentInChildren<Animator>();

        if (sr == null)
            Debug.LogWarning("ElectricStrikeSkill: prefab sét không có SpriteRenderer.", this);

        // Độ dời Y của sét so với điểm sét, tính 1 lần
        float yShift = visualOffsetY;
        if (alignBottomToGround && sr != null)
        {
            float groundRel = groundY - strikePoint.y;                          // mặt đất so với điểm sét
            float spriteBottomRel = sr.bounds.min.y - go.transform.position.y;  // mép dưới sprite so với tâm object
            yShift = groundRel + groundOffsetY - spriteBottomRel;
        }
        go.transform.position = new Vector3(strikePoint.x, strikePoint.y + yShift, 0f);

        hitThisCast.Clear();

        float life = 0f;
        float lastFrameShownAt = -1f; // thời điểm frame cuối bắt đầu hiện

        while (go != null && life < maxLifetime)
        {
            life += Time.deltaTime;

            // Bám theo quái theo chiều ngang (luôn giữ sét trên mặt đất)
            if (followTarget && target != null && !target.IsDead())
            {
                strikePoint = target.transform.position;
                go.transform.position = new Vector3(strikePoint.x, go.transform.position.y, 0f);
            }

            if (sr != null && sr.sprite != null)
            {
                string spriteName = sr.sprite.name;

                // Chỉ gây damage ở frame 4
                if (IsDamageSprite(spriteName))
                    DealDamageAt(strikePoint);

                // Frame cuối bắt đầu hiện -> bấm giờ
                if (lastFrameShownAt < 0f && spriteName == lastSpriteName)
                    lastFrameShownAt = Time.time;
            }

            // Frame cuối phát đủ thời gian của nó -> xoá ngay
            if (lastFrameShownAt >= 0f && Time.time - lastFrameShownAt >= lastFrameDuration)
                break;

            // Phòng hờ: clip chạy hết mà không thấy frame cuối (sai tên sprite)
            if (anim != null)
            {
                AnimatorStateInfo st = anim.GetCurrentAnimatorStateInfo(0);
                if (!anim.IsInTransition(0) && st.normalizedTime >= 1f) break;
            }

            yield return null;
        }

        if (go != null)
        {
            if (sr != null) sr.enabled = false; // tắt hình trước để không kẹt frame cuối
            Destroy(go);
        }
    }

    // ───────────── Tìm mặt đất ─────────────

    // Raycast thẳng xuống tìm mặt đất; không thấy thì dùng giá trị dự phòng
    private float GetGroundY(Vector2 point, float fallbackY)
    {
        Vector2 origin = point + Vector2.up * groundRayStartHeight;
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, groundRayDistance, groundLayer);
        return hit.collider != null ? hit.point.y : fallbackY;
    }

    // Dự phòng khi raycast không trúng: đáy collider của quái, không có quái thì chân Player
    private float GetFootY(Health target, Vector2 strikePoint)
    {
        if (target != null)
        {
            foreach (Collider2D c in target.GetComponentsInChildren<Collider2D>())
                if (!c.isTrigger) return c.bounds.min.y;
        }

        Collider2D own = GetComponent<Collider2D>();
        return own != null ? own.bounds.min.y : strikePoint.y;
    }

    private bool IsDamageSprite(string spriteName)
    {
        foreach (string n in damageSpriteNames)
            if (spriteName == n) return true;
        return false;
    }

    // ───────────── Damage ─────────────

    private void DealDamageAt(Vector2 strikePoint)
    {
        Collider2D[] cols = Physics2D.OverlapBoxAll(strikePoint, damageBoxSize, 0f, enemyLayer);

        foreach (Collider2D c in cols)
        {
            if (c.isTrigger) continue;
            if (c.GetComponentInParent<PlayerHealth>() != null) continue;

            Health h = c.GetComponentInParent<Health>();
            if (h == null || h.IsDead()) continue;
            if (!hitThisCast.Add(h)) continue; // mỗi quái 1 lần

            ApplyDamage(h, c);
        }
    }

    private void ApplyDamage(Health target, Collider2D targetCollider)
    {
        CombatEntity targetCombat = targetCollider.GetComponentInParent<CombatEntity>();

        if (combat != null && targetCombat != null)
        {
            DamageResult result = combat.DealDamageTo(targetCombat);

            if (!allowMiss)
            {
                for (int i = 0; i < 5 && result.isMiss; i++)
                    result = combat.DealDamageTo(targetCombat);

                if (result.isMiss)
                    result = new DamageResult { amount = Mathf.Max(1, fallbackDamage) };
            }

            if (!result.isMiss && !Mathf.Approximately(damageMultiplier, 1f))
                result.amount = Mathf.Max(1, Mathf.RoundToInt(result.amount * damageMultiplier));

            target.TakeDamage(result); // popup số damage vẫn hiện
        }
        else
        {
            target.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(fallbackDamage * damageMultiplier)));
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, searchRadius);
    }
}