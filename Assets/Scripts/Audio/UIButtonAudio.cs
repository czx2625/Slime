using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SlimePuzzle.Audio;

public class UIButtonAudio : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IPointerClickHandler
{
    private bool isInit = false;

    private void Start()
    {
        // 防止游戏刚开始（还没操作时）疯狂触发音效
        isInit = true;
    }

    // 鼠标移动上去
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isInit) return;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayUIHover();

        // （可选进阶）让鼠标悬停也能选中按钮
        EventSystem.current.SetSelectedGameObject(gameObject);
    }

    // 键盘上下键选中（或者代码强制选中）
    public void OnSelect(BaseEventData eventData)
    {
        if (!isInit) return;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayUIHover();
    }

    // 鼠标点击
    public void OnPointerClick(PointerEventData eventData)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
    }
}