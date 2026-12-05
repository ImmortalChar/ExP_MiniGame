using System;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

// 상점 Skill 탭의 한 줄 (표시 + 클릭 전달만 담당)
public class ItemSlotUI : MonoBehaviour
{
    [Header("정보")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI descText;
    [SerializeField] private TextMeshProUGUI levelText;  // "0/3"

    [Header("레벨 게이지")]
    [SerializeField] private Transform gaugeParent;  // Horizontal Layout Group 권장
    [SerializeField] private Sprite gaugeCellSprite;  // 비우면 각진 사각형
    [SerializeField] private Color filledColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color emptyColor = new Color(0.4f, 0.4f, 0.4f);

    [Header("적용 / 해제 (이전 구매 버튼 재사용)")]
    [FormerlySerializedAs("buyButton")]
    [SerializeField] private Button equipButton;
    [FormerlySerializedAs("buyLabelText")]
    [SerializeField] private TextMeshProUGUI equipLabelText;
    [SerializeField] private Color equippedColor = new Color(0.6f, 0.6f, 0.6f);  // 적용 상태 = 회색

    [Header("업그레이드 (버튼 안에 가격)")]
    [SerializeField] private Button upgradeButton;
    [SerializeField] private TextMeshProUGUI upgradePriceText;

    public ItemData Data { get; private set; }

    private Image[] gaugeCells;
    private Image equipImage;
    private Color equipNormalColor;

    public void Setup(ItemData data, Action<ItemSlotUI> onEquip, Action<ItemSlotUI> onUpgrade)
    {
        Data = data;

        nameText.text = data.displayName;
        descText.text = data.description;

        // 아이콘은 0칸 이미지로 고정
        Sprite icon = data.normalSprites != null && data.normalSprites.Length > 0 ? data.normalSprites[0] : null;
        iconImage.sprite = icon;
        iconImage.enabled = icon != null;

        // 적용 버튼 원래 색 기억 (해제 상태 색)
        equipImage = equipButton.GetComponent<Image>();
        equipNormalColor = equipImage.color;

        CreateGauge(data.MaxLevel);

        equipButton.onClick.RemoveAllListeners();
        equipButton.onClick.AddListener(() => onEquip?.Invoke(this));
        upgradeButton.onClick.RemoveAllListeners();
        upgradeButton.onClick.AddListener(() => onUpgrade?.Invoke(this));
    }

    public void Refresh(int level, bool equipped, int coin, bool canEquip = true)
    {
        // 업그레이드: 레벨 표시 + 게이지
        levelText.text = $"{level}/{Data.MaxLevel}";
        for (int i = 0; i < gaugeCells.Length; i++)
        {
            gaugeCells[i].color = i < level ? filledColor : emptyColor;
        }

        bool isMaxLevel = level >= Data.MaxLevel;
        int upgradePrice = isMaxLevel ? 0 : Data.upgradePrices[level];
        upgradePriceText.text = isMaxLevel ? "MAX" : upgradePrice.ToString();
        upgradeButton.interactable = !isMaxLevel && coin >= upgradePrice;

        // 장착 / 해제: 장착 상태는 회색 + "해제" (다시 누르면 해제), 미구매 또는 슬롯 가득 참 시 비활성화
        equipLabelText.text = equipped ? "해제" : "장착";
        equipImage.color = equipped ? equippedColor : equipNormalColor;
        equipButton.interactable = canEquip;
    }

    // 최대 레벨 수만큼 게이지 칸 생성
    private void CreateGauge(int count)
    {
        foreach (Transform child in gaugeParent)
        {
            Destroy(child.gameObject);
        }

        gaugeCells = new Image[count];
        for (int i = 0; i < count; i++)
        {
            GameObject cell = new GameObject($"Cell{i + 1}", typeof(RectTransform), typeof(Image));
            cell.transform.SetParent(gaugeParent, false);

            gaugeCells[i] = cell.GetComponent<Image>();
            gaugeCells[i].raycastTarget = false;
            if (gaugeCellSprite != null)
            {
                gaugeCells[i].sprite = gaugeCellSprite;
                gaugeCells[i].type = Image.Type.Sliced;  // 모서리 유지하며 늘림
            }
        }
    }
}
