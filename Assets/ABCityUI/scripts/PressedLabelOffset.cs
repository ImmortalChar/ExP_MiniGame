using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 버튼이 눌린 동안 글자를 살짝 내려서 키캡이 눌리는 느낌을 줌
[RequireComponent(typeof(Button))]
public class PressedLabelOffset : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private RectTransform label;  // 비우면 자식 TMP 글자 자동 사용
    [SerializeField] private Vector2 pressedOffset = new Vector2(0, -6);

    private Button button;
    private Vector2 basePosition;
    private bool isDown;

    private void Awake()
    {
        button = GetComponent<Button>();
        if (label == null) label = GetComponentInChildren<TMP_Text>(true)?.rectTransform;
        if (label != null) basePosition = label.anchoredPosition;
    }

    private void OnDisable()
    {
        // 눌린 채로 화면이 꺼져도 다음에 원래 자리로 보이게
        isDown = false;
        UpdateLabel();
    }

    public void OnPointerDown(PointerEventData eventData) { isDown = true; UpdateLabel(); }
    public void OnPointerUp(PointerEventData eventData) { isDown = false; UpdateLabel(); }

    // Unity 버튼의 눌림 이미지 조건과 동일 (누르고 있음 + 활성), 밖으로 나가도 유지
    private void UpdateLabel()
    {
        if (label == null) return;

        bool pressed = isDown && button.IsInteractable();
        label.anchoredPosition = basePosition + (pressed ? pressedOffset : Vector2.zero);
    }
}
