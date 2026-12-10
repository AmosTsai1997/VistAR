using System.Collections;
using UnityEngine;
using Vuforia;

/// <summary>
/// 怪物：掃到 ImageTarget 才出現，出現後在固定的 Y 高度隨機左右移動。
/// 用法：把怪物放在 ImageTarget 底下當子物件，再掛上這個腳本。
/// 移動用的是 ImageTarget 的本地座標（X = 圖卡左右、Y = 離圖卡的高度），所以怪物會跟著圖卡走。
/// </summary>
public class Enemy : MonoBehaviour
{
    [Header("敵人參數")]
    [Tooltip("血量（被扣多少由武器的 Damage 決定）")]
    public int health = 100;
    [Tooltip("怪物身上沒有 Collider 時，自動依模型大小加一個 BoxCollider，斧頭才打得到")]
    public bool autoAddCollider = true;

    [Header("出現（ImageTarget）")]
    [Tooltip("要偵測的 ImageTarget；留空會自動找父物件上的 ImageTarget")]
    public ObserverBehaviour imageTarget;

    [Header("左右移動（ImageTarget 的本地座標）")]
    [Tooltip("移動速度（每秒移動的距離，單位跟 ImageTarget 一樣；目前圖卡寬 100）")]
    public float speed = 20f;
    [Tooltip("勾選：用怪物在場景裡擺放的高度當固定 Y；不勾：用下面的 Fixed Y")]
    public bool useStartY = true;
    [Tooltip("固定的 Y 高度（Use Start Y 沒勾時才使用）")]
    public float fixedY = 0f;
    [Tooltip("左邊界（X 最小值）")]
    public float minX = -40f;
    [Tooltip("右邊界（X 最大值）")]
    public float maxX = 40f;
    [Tooltip("走到目標點後停下來的最短秒數")]
    public float minPause = 0.5f;
    [Tooltip("走到目標點後停下來的最長秒數")]
    public float maxPause = 2f;

    [Header("轉身（選用）")]
    [Tooltip("勾選後，往右走 / 往左走時會轉身")]
    public bool turnToMoveDirection = false;
    [Tooltip("轉身角度；方向轉反了就改成負數（例如 -90）")]
    public float turnAngle = 90f;

    [Header("受擊 / 死亡")]
    [Tooltip("被打中時變紅的秒數")]
    public float hitFlashTime = 0.2f;
    [Tooltip("死亡後幾秒刪除物件（留時間播死亡動畫）")]
    public float destroyDelay = 2f;

    public bool isGettingHit = false;

    private Renderer[] renderers;
    private Collider[] colliders;
    private Animator animator;
    private Quaternion startRotation;
    private MaterialPropertyBlock hitBlock;
    private Coroutine hitFlash;

    private bool isTracked = false;   // 現在有沒有掃到圖卡
    private bool hasAppeared = false; // 是否已經出現過（第一次掃到才決定起始位置）
    private bool isDead = false;
    private float targetX;            // 這一段要走到的 X
    private float pauseTimer;         // 到點後的停頓倒數

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        if (autoAddCollider && GetComponentInChildren<Collider>(true) == null) AddColliderFromRenderers();
        colliders = GetComponentsInChildren<Collider>(true);
        animator = GetComponentInChildren<Animator>();
        startRotation = transform.localRotation;
        hitBlock = new MaterialPropertyBlock();

        // AR 裡怪物要跟著圖卡走：有 Rigidbody 的話改成 Kinematic，避免被重力拉走或被武器撞飛
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        if (useStartY) fixedY = transform.localPosition.y;
        if (imageTarget == null) imageTarget = GetComponentInParent<ObserverBehaviour>();
    }

    void Start()
    {
        SetVisible(false); // 還沒掃到圖卡之前先藏起來

        if (imageTarget == null)
        {
            Debug.LogWarning($"{name}：找不到 ImageTarget。請把怪物放到 ImageTarget 底下，或在 Inspector 指定 Image Target。", this);
            return;
        }

        imageTarget.OnTargetStatusChanged += OnTargetStatusChanged;
        OnTargetStatusChanged(imageTarget, imageTarget.TargetStatus); // 開場時圖卡已經在鏡頭裡的情況
    }

    void Update()
    {
        if (!isTracked || isDead) return;
        Move();
    }

    void OnDestroy()
    {
        if (imageTarget != null) imageTarget.OnTargetStatusChanged -= OnTargetStatusChanged;
    }

    // Vuforia 追蹤狀態改變時呼叫：掃到就出現，丟失就隱藏並暫停移動
    void OnTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus status)
    {
        isTracked = status.Status == Status.TRACKED || status.Status == Status.EXTENDED_TRACKED;

        if (isTracked && !hasAppeared) Appear();
        SetVisible(isTracked);
    }

    // 第一次掃到：在左右範圍內隨機選一個起始位置
    void Appear()
    {
        hasAppeared = true;
        Vector3 pos = transform.localPosition;
        transform.localPosition = new Vector3(Random.Range(minX, maxX), fixedY, pos.z);
        PickNextTarget();
    }



    // 只改 X，Y 鎖在 fixedY，Z 維持原位
    void Move()
    {
        if (pauseTimer > 0f)
        {
            pauseTimer -= Time.deltaTime;
            return;
        }

        Vector3 pos = transform.localPosition;
        float newX = Mathf.MoveTowards(pos.x, targetX, speed * Time.deltaTime);
        transform.localPosition = new Vector3(newX, fixedY, pos.z);

        if (turnToMoveDirection && newX != pos.x)
        {
            float angle = newX > pos.x ? turnAngle : -turnAngle;
            transform.localRotation = Quaternion.AngleAxis(angle, Vector3.up) * startRotation;
        }

        if (Mathf.Approximately(newX, targetX))     // 到了
        {
            pauseTimer = Random.Range(minPause, maxPause); // 停一下
            PickNextTarget();  // 下個位置
        }
    }

    // 隨機選下一個目標 X；至少走範圍的 20%，避免在原地抖動
    void PickNextTarget()
    {
        float currentX = transform.localPosition.x;
        float minStep = (maxX - minX) * 0.2f;
        for (int i = 0; i < 10; i++)
        {
            targetX = Random.Range(minX, maxX);
            if (Mathf.Abs(targetX - currentX) >= minStep) break;
        }
    }

    void SetVisible(bool visible)
    {
        foreach (Renderer r in renderers) r.enabled = visible;
        foreach (Collider c in colliders) c.enabled = visible && !isDead;
    }

    // 把所有模型的範圍合成一個方塊，換算成怪物自己的本地座標，加上 BoxCollider
    void AddColliderFromRenderers()
    {
        if (renderers.Length == 0) return;

        Bounds world = renderers[0].bounds;
        foreach (Renderer r in renderers) world.Encapsulate(r.bounds);

        Vector3 min = world.min, max = world.max;
        Bounds local = new Bounds(transform.InverseTransformPoint(world.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3((i & 1) == 0 ? min.x : max.x,
                                         (i & 2) == 0 ? min.y : max.y,
                                         (i & 4) == 0 ? min.z : max.z);
            local.Encapsulate(transform.InverseTransformPoint(corner));
        }

        BoxCollider box = gameObject.AddComponent<BoxCollider>();
        box.center = local.center;
        box.size = local.size;
    }

    /// <summary>被武器打中時由 Weapon 呼叫，扣掉 amount 點血量。</summary>
    public void TakeDamage(int amount)
    {
        if (isDead) return;

        isGettingHit = true;
        health -= amount;

        if (hitFlash != null) StopCoroutine(hitFlash);
        hitFlash = StartCoroutine(HitFlash());

        if (health <= 0) Die();
    }

    // 變紅一下再恢復原本的顏色（用 MaterialPropertyBlock，不會改到共用的材質）
    IEnumerator HitFlash()
    {
        hitBlock.SetColor("_Color", Color.red);
        foreach (Renderer r in renderers) r.SetPropertyBlock(hitBlock);

        yield return new WaitForSeconds(hitFlashTime);

        foreach (Renderer r in renderers) r.SetPropertyBlock(null);
        isGettingHit = false;
    }

    void Die()
    {
        isDead = true;
        foreach (Collider c in colliders) c.enabled = false;

        if (animator != null && HasParameter(animator, "Die")) animator.SetTrigger("Die");

        Destroy(gameObject, destroyDelay); // 等死亡動畫播完再刪除
    }

    static bool HasParameter(Animator anim, string paramName)
    {
        foreach (AnimatorControllerParameter p in anim.parameters)
        {
            if (p.name == paramName) return true;
        }
        return false;
    }
}
