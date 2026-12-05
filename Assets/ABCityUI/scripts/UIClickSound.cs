using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 버튼을 누르는 순간 선택된 축 소리 재생 (키캡처럼 누를 때 소리)
[RequireComponent(typeof(Selectable))]
public class UIClickSound : MonoBehaviour, IPointerDownHandler
{
    private Selectable selectable;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isActiveAndEnabled || !selectable.IsInteractable()) return;  // 비활성/회색 버튼은 소리 없음
        if (UIAudio.Instance != null) UIAudio.Instance.PlayClick();
    }
}
