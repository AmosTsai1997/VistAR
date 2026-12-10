using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 掛在 Quit 按鈕上：按下時關閉整個 App。
/// 會自己綁定按鈕的點擊事件，不用再到 Inspector 的 On Click () 設定。
/// </summary>
[RequireComponent(typeof(Button))]
public class QuitButton : MonoBehaviour
{
    void Awake()
    {
        GetComponent<Button>().onClick.AddListener(QuitApp);
    }

    public void QuitApp()
    {
#if UNITY_EDITOR
        // 在 Unity Editor 裡 Application.Quit() 沒有作用，改成停止 Play 模式，方便測試
        UnityEditor.EditorApplication.isPlaying = false;
#else
        // 手機上：關閉 App
        Application.Quit();
#endif
    }
}
