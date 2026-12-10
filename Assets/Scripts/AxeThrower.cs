using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 點擊螢幕時，從點擊的位置往畫面深處丟出一把斧頭。
/// 掛在 Canvas → Panel → Weapon 上：會自動找底下的斧頭當「樣本」，樣本本身隱藏，每次丟出去的是它的複製品。
/// </summary>
public class AxeThrower : MonoBehaviour
{
    [Tooltip("斧頭樣本（身上要有 Weapon 腳本）；留空會自動找子物件")]
    public Weapon axeTemplate;
    [Tooltip("AR 攝影機；留空會使用標籤為 MainCamera 的攝影機（ARCamera）")]
    public Camera arCamera;

    [Header("丟擲")]
    [Tooltip("丟出去的斧頭大小（模型原本約 1 單位長；圖卡寬 100）")]
    public float axeScale = 20f;
    [Tooltip("斧頭出現在鏡頭前方多遠的位置")]
    public float spawnDistance = 30f;
    [Tooltip("兩次丟擲之間的最短間隔（秒）")]
    public float cooldown = 0.3f;

    private float nextThrowTime;
    private static readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    void Awake()
    {
        if (axeTemplate == null) axeTemplate = GetComponentInChildren<Weapon>(true);
        if (arCamera == null) arCamera = Camera.main;

        if (axeTemplate == null)
        {
            Debug.LogWarning($"{name}：找不到斧頭樣本，請在 Inspector 指定 Axe Template（身上要有 Weapon 腳本）。", this);
            return;
        }
        axeTemplate.gameObject.SetActive(false); // 樣本只拿來複製，本身不顯示
    }

    void Update()
    {
        if (axeTemplate == null || arCamera == null) return;
        if (!TryGetTap(out Vector2 screenPos)) return;
        if (Time.time < nextThrowTime) return; // 冷卻中
        if (IsOverButton(screenPos)) return;   // 點到按鈕時交給按鈕處理

        Throw(screenPos);
        nextThrowTime = Time.time + cooldown;
    }

    // 手機：手指剛按下的那一幀；電腦：滑鼠左鍵按下（方便在 Editor 裡測試）
    bool TryGetTap(out Vector2 screenPos)
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.phase == TouchPhase.Began)
            {
                screenPos = touch.position;
                return true;
            }
        }

        if (Input.touchCount == 0 && Input.GetMouseButtonDown(0))
        {
            screenPos = Input.mousePosition;
            return true;
        }

        screenPos = Vector2.zero;
        return false;
    }

    void Throw(Vector2 screenPos)
    {
        // 從鏡頭穿過點擊位置的射線：起點在鏡頭，方向指向畫面深處
        Ray ray = arCamera.ScreenPointToRay(screenPos);
        Vector3 spawnPos = ray.origin + ray.direction * spawnDistance;
        Quaternion spawnRot = Quaternion.LookRotation(ray.direction, arCamera.transform.up);

        // 複製樣本（不指定父物件 = 放在世界座標，不會跟著 Canvas）
        Weapon axe = Instantiate(axeTemplate, spawnPos, spawnRot);
        axe.transform.localScale = Vector3.one * axeScale;
        axe.gameObject.SetActive(true); // 樣本是隱藏的，複製品要打開
        axe.Launch(ray.direction, arCamera.transform.right); // 往前飛，並以鏡頭的右方為軸往前翻滾
    }

    // 點到 Button 這類可互動的 UI 才算「點到 UI」；全螢幕的透明 Panel 不算
    bool IsOverButton(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;

        PointerEventData data = new PointerEventData(EventSystem.current) { position = screenPos };
        uiHits.Clear();
        EventSystem.current.RaycastAll(data, uiHits);

        foreach (RaycastResult hit in uiHits)
        {
            if (hit.gameObject.GetComponentInParent<Selectable>() != null) return true;
        }
        return false;
    }
}
