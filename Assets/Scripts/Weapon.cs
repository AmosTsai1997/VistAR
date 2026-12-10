using UnityEngine;

/// <summary>
/// 丟出去的斧頭：沿著指定方向飛，打中怪物就造成傷害並消失。
/// 這支腳本只負責「飛」和「打」；什麼時候、從哪裡丟出去，由 AxeThrower 決定。
/// </summary>
public class Weapon : MonoBehaviour
{
    [Header("攻擊")]
    [Tooltip("每次打中造成的傷害")]
    public int damage = 50;

    [Header("飛行")]
    [Tooltip("飛行速度（每秒移動的距離，單位跟 ImageTarget 一樣；圖卡寬 100）")]
    public float throwSpeed = 400f;
    [Tooltip("每秒往前翻滾幾圈")]
    public float spinTurnsPerSecond = 3f;
    [Tooltip("沒打中的話，幾秒後自動消失")]
    public float lifeTime = 3f;

    private Rigidbody rb;
    private bool hasHit = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();

        // 斧頭模型本身沒有 Collider，沒有的話依模型大小自動加一個 BoxCollider，才打得到怪物
        if (GetComponentInChildren<Collider>() == null)
        {
            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            MeshFilter mf = GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                box.center = mf.sharedMesh.bounds.center;
                box.size = mf.sharedMesh.bounds.size;
            }
        }
    }

    /// <summary>由 AxeThrower 呼叫：往 direction 丟出去，並繞 spinAxis 翻滾。</summary>
    public void Launch(Vector3 direction, Vector3 spinAxis)
    {
        // 飛行完全由程式控制：不受重力影響
        rb.isKinematic = false;
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; // 飛很快也不會直接穿過怪物

        rb.velocity = direction.normalized * throwSpeed;
        rb.maxAngularVelocity = 100f; // Unity 預設最多每秒轉約 1 圈，要先調高上限
        rb.angularVelocity = spinAxis.normalized * spinTurnsPerSecond * 2f * Mathf.PI;

        Destroy(gameObject, lifeTime); // 沒打中也不會一直留在場景裡
    }

    void OnCollisionEnter(Collision collision)
    {
        HitEnemy(collision.collider);
    }

    // 斧頭或怪物的 Collider 勾了 Is Trigger 時改由這裡觸發
    void OnTriggerEnter(Collider other)
    {
        HitEnemy(other);
    }

    void HitEnemy(Collider other)
    {
        if (hasHit) return; // 一把斧頭只會造成一次傷害

        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy == null) return; // 撞到的不是怪物

        hasHit = true;
        enemy.TakeDamage(damage);
        Destroy(gameObject);
    }
}
