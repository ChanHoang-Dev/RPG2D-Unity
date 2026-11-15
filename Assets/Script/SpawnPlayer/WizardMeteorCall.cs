using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chiêu "Meteor Call" của Wizard (bấm K), dùng 2 prefab có Animator:
/// 1. purplePrefab chạy tại chân Wizard lúc bấm, đi theo Wizard nếu di chuyển.
/// 2. Sau fireDelaySeconds, firePrefab chạy tại chỗ quái gần Wizard nhất
///    (không có quái -> rơi trước mặt Wizard).
/// 3. Sau damageDelaySeconds kể từ lúc lửa bắt đầu, gây damage x2 một lần trong vùng nổ.
/// 4. Mỗi prefab bị xóa khi hết clip animation của nó; cái nào hết trước xóa trước.
/// Thời gian tính bằng giây nên không phụ thuộc sample rate của clip.
/// </summary>
public class WizardMeteorCall : MonoBehaviour
{
    [Header("Prefab chiêu thức")]
    [SerializeField] private GameObject purplePrefab;
    [SerializeField] private GameObject firePrefab;

    [Header("Input")]
    [SerializeField] private KeyCode castKey = KeyCode.K;
    [SerializeField] private float cooldown = 8f;

    [Header("Sát thương")]
    [SerializeField] private CombatEntity ownerCombat;
    [SerializeField] private LayerMask enemyLayer;
    [Tooltip("Dame của chiêu = dame đánh thường của Wizard x hệ số này.")]
    [SerializeField] private float damageMultiplier = 2f;
    [Tooltip("Tắt = chiêu không bao giờ Miss (roll lại nếu trượt).")]
    [SerializeField] private bool allowMiss = false;
    [SerializeField] private int fallbackDamage = 1;

    [Header("Thời gian (giây)")]
    [Tooltip("Từ lúc bấm K đến lúc lửa bắt đầu. 41 frame x 33ms = 1.367s")]
    [SerializeField] private float fireDelaySeconds = 1.3667f;
    [Tooltip("Từ lúc lửa bắt đầu đến lúc nổ chạm đất (gây damage). 19 frame x 33ms = 0.633s")]
    [SerializeField] private float damageDelaySeconds = 0.6333f;
    [Tooltip("Dùng khi prefab không có Animator/clip.")]
    [SerializeField] private float fallbackLifetime = 3f;

    [Header("Cột tím")]
    [SerializeField] private bool purpleFollowsWizard = true;
    [Tooltip("Lệch của prefab tím so với chân Wizard (x sẽ lật theo hướng).")]
    [SerializeField] private Vector2 purpleOffset = Vector2.zero;

    [Header("Lửa / mục tiêu")]
    [Tooltip("Bán kính quanh Wizard để tìm quái gần nhất.")]
    [SerializeField] private float searchRadius = 15f;
    [Tooltip("Vị trí tâm vụ nổ trong prefab lửa, tính từ pivot prefab (đơn vị local, ở scale prefab). x sẽ lật theo hướng.")]
    [SerializeField] private Vector2 fireImpactOffset = new Vector2(3.4f, 0f);
    [Tooltip("Không có quái: lửa rơi cách Wizard bao xa về phía trước.")]
    [SerializeField] private float noTargetDistance = 3.4f;
    [Tooltip("Vùng nổ gây damage (đơn vị world, trước effectScale).")]
    [SerializeField] private Vector2 damageBoxSize = new Vector2(2.3f, 1f);
    [Tooltip("Tâm vùng nổ cao hơn điểm rơi bao nhiêu.")]
    [SerializeField] private float damageBoxCenterY = 0.45f;

    [Header("Kích thước")]
    [Tooltip("Nhân thêm vào scale sẵn có của 2 prefab (1 = giữ nguyên).")]
    [SerializeField] private float effectScale = 1f;

    private SpriteRenderer bodyRenderer;
    private Collider2D bodyCollider;
    private float nextCastTime;
    private readonly List<GameObject> activeObjects = new List<GameObject>();

    private void Awake()
    {
        if (ownerCombat == null) ownerCombat = GetComponent<CombatEntity>();
        bodyCollider = GetComponent<Collider2D>();
        bodyRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (!Input.GetKeyDown(castKey) || Time.time < nextCastTime) return;
        if (purplePrefab == null || firePrefab == null)
        {
            Debug.LogWarning("[MeteorCall] Chưa gán purplePrefab / firePrefab.");
            return;
        }

        nextCastTime = Time.time + cooldown;
        int dir = transform.localScale.x >= 0 ? 1 : -1;
        StartCoroutine(CastRoutine(GetFeet(), dir));
    }

    private IEnumerator CastRoutine(Vector3 origin, int dir)
    {
        GameObject purple = Spawn(purplePrefab, PurplePosition(origin, origin, dir), dir, 0);
        float purpleLife = GetLifetime(purple);

        GameObject fire = null;
        float fireLife = 0f, fireStartTime = 0f;
        Vector3 impactPoint = origin;
        int fireDir = dir;
        bool fireStarted = false, damaged = false;
        float t = 0f;

        while (!fireStarted || purple != null || fire != null)
        {
            t += Time.deltaTime;

            // --- cột tím ---
            if (purple != null)
            {
                if (t >= purpleLife) { Destroy(purple); purple = null; }
                else if (purpleFollowsWizard)
                    purple.transform.position = PurplePosition(origin, GetFeet(), dir);
            }

            // --- bắt đầu lửa ---
            if (!fireStarted && t >= fireDelaySeconds)
            {
                fireStarted = true;
                fireStartTime = t;
                ResolveTarget(origin, dir, out impactPoint, out fireDir);

                Vector3 fireRoot = impactPoint - FireImpactWorld(firePrefab, fireDir);
                fire = Spawn(firePrefab, fireRoot, fireDir, 1);
                fireLife = GetLifetime(fire);
            }

            // --- lửa đang chạy ---
            if (fire != null)
            {
                float ft = t - fireStartTime;

                if (!damaged && ft >= damageDelaySeconds)
                {
                    damaged = true;
                    DealDamage(impactPoint);
                }

                if (ft >= fireLife) { Destroy(fire); fire = null; }
            }

            yield return null;
        }
    }

    // Wizard bị hủy (chết/đổi scene) thì coroutine dừng -> dọn hiệu ứng đang chạy
    private void OnDestroy()
    {
        foreach (GameObject g in activeObjects)
            if (g != null) Destroy(g);
    }

    private Vector3 GetFeet()
    {
        float y = bodyCollider != null ? bodyCollider.bounds.min.y : transform.position.y;
        return new Vector3(transform.position.x, y, transform.position.z);
    }

    private Vector3 PurplePosition(Vector3 origin, Vector3 feetNow, int dir)
    {
        return feetNow + new Vector3(dir * purpleOffset.x, purpleOffset.y, 0f) * effectScale;
    }

    // Offset tâm vụ nổ -> world (có tính scale prefab, effectScale và hướng)
    private Vector3 FireImpactWorld(GameObject prefab, int dir)
    {
        Vector3 s = prefab.transform.localScale;
        return new Vector3(
            dir * fireImpactOffset.x * Mathf.Abs(s.x) * effectScale,
            fireImpactOffset.y * Mathf.Abs(s.y) * effectScale,
            0f);
    }

    private GameObject Spawn(GameObject prefab, Vector3 pos, int dir, int orderBoost)
    {
        GameObject go = Instantiate(prefab, pos, Quaternion.identity);
        Vector3 s = prefab.transform.localScale;
        go.transform.localScale = new Vector3(
            Mathf.Abs(s.x) * dir * effectScale,
            s.y * effectScale,
            s.z);

        // Hiện phía trước Wizard
        if (bodyRenderer != null)
        {
            foreach (SpriteRenderer sr in go.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.sortingLayerID = bodyRenderer.sortingLayerID;
                sr.sortingOrder += bodyRenderer.sortingOrder + 10 + orderBoost;
            }
        }

        activeObjects.Add(go);
        return go;
    }

    // Thời gian sống = clip dài nhất trong các Animator của prefab
    private float GetLifetime(GameObject go)
    {
        float max = 0f;
        foreach (Animator a in go.GetComponentsInChildren<Animator>(true))
        {
            if (a.runtimeAnimatorController == null) continue;
            float speed = Mathf.Max(0.01f, Mathf.Abs(a.speed));
            foreach (AnimationClip c in a.runtimeAnimatorController.animationClips)
                max = Mathf.Max(max, c.length / speed);
        }
        return max > 0f ? max : fallbackLifetime;
    }

    /// <summary>
    /// Quái gần Wizard nhất -> điểm rơi = chân quái, lửa quay về phía quái.
    /// Không có quái -> rơi trước mặt Wizard.
    /// </summary>
    private void ResolveTarget(Vector3 wizardFeet, int facingDir, out Vector3 impactPoint, out int fireDir)
    {
        fireDir = facingDir;
        impactPoint = wizardFeet + new Vector3(facingDir * noTargetDistance * effectScale, 0f, 0f);

        Vector2 wizardPos = bodyCollider != null ? (Vector2)bodyCollider.bounds.center : (Vector2)transform.position;
        Collider2D[] hits = Physics2D.OverlapCircleAll(wizardPos, searchRadius, enemyLayer);

        Collider2D best = null;
        float bestDist = float.MaxValue;
        foreach (Collider2D c in hits)
        {
            if (c.isTrigger) continue;
            if (c.GetComponentInParent<PlayerHealth>() != null) continue;
            Health h = c.GetComponentInParent<Health>();
            if (h == null || h.IsDead()) continue;

            float d = ((Vector2)c.bounds.center - wizardPos).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = c; }
        }

        if (best == null) return;

        impactPoint = new Vector3(best.bounds.center.x, best.bounds.min.y, wizardFeet.z);
        float dx = impactPoint.x - transform.position.x;
        fireDir = Mathf.Abs(dx) < 0.01f ? facingDir : (dx > 0 ? 1 : -1);
    }

    private void DealDamage(Vector3 impactPoint)
    {
        Vector2 center = new Vector2(impactPoint.x, impactPoint.y + damageBoxCenterY * effectScale);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, damageBoxSize * effectScale, 0f, enemyLayer);
        var done = new HashSet<Health>();

        foreach (Collider2D c in hits)
        {
            if (c.isTrigger) continue;
            if (c.GetComponentInParent<PlayerHealth>() != null) continue;

            Health h = c.GetComponentInParent<Health>();
            if (h == null || h.IsDead() || !done.Add(h)) continue;

            CombatEntity target = c.GetComponentInParent<CombatEntity>();
            if (ownerCombat != null && target != null)
            {
                DamageResult r = ownerCombat.DealDamageTo(target);
                for (int i = 0; i < 5 && !allowMiss && r.isMiss; i++)
                    r = ownerCombat.DealDamageTo(target);
                if (r.isMiss && !allowMiss)
                    r = new DamageResult { amount = Mathf.Max(1, fallbackDamage) };

                if (!r.isMiss)
                    r.amount = Mathf.Max(1, Mathf.RoundToInt(r.amount * damageMultiplier));
                h.TakeDamage(r); // qua OnDamageTaken nên popup số damage vẫn hiện
            }
            else
            {
                h.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(fallbackDamage * damageMultiplier)));
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 feet = bodyCollider != null
            ? new Vector3(transform.position.x, bodyCollider.bounds.min.y, 0f)
            : transform.position;

        // Vòng tìm quái
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(feet, searchRadius);

        // Vùng nổ khi không có quái (trước mặt Wizard)
        Vector3 p = feet + new Vector3(noTargetDistance * effectScale, 0f, 0f);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(p + new Vector3(0f, damageBoxCenterY * effectScale, 0f), damageBoxSize * effectScale);
    }
}