using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 탭 버튼 ↔ 패널 전환 + 선택 탭 색 표시
public class TabGroupUI : MonoBehaviour
{
    [Serializable]
    public class Tab
    {
        public Button button;
        public GameObject panel;
    }

    [SerializeField] private Tab[] tabs;
    [SerializeField] private int defaultIndex = 0;  // 화면 열릴 때 선택될 탭

    [Header("색상")]
    [SerializeField] private Color selectedColor = new Color(0.91f, 0.85f, 0.77f);
    [SerializeField] private Color normalColor = new Color(0.3f, 0.3f, 0.32f);
    [SerializeField] private Color selectedTextColor = new Color(0.12f, 0.1f, 0.08f);
    [SerializeField] private Color normalTextColor = new Color(0.95f, 0.95f, 0.9f);

    private void Awake()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;  // 람다 캡처용 복사
            tabs[i].button.onClick.AddListener(() => Select(index));
        }
    }

    private void OnEnable()
    {
        Select(defaultIndex);
    }

    public void Select(int index)
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            bool selected = i == index;
            tabs[i].panel.SetActive(selected);

            if (tabs[i].button.targetGraphic != null)
                tabs[i].button.targetGraphic.color = selected ? selectedColor : normalColor;

            TMP_Text label = tabs[i].button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.color = selected ? selectedTextColor : normalTextColor;
        }
    }
}
