using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// 상점 Skill 탭: 스킬 적용/해제 + 업그레이드 (코인/레벨/적용 상태는 SaveData에 저장)
public class ItemScreenUI : MonoBehaviour
{
    [Header("데이터")]
    [SerializeField] private ItemData[] items;
    [SerializeField] private int maxEquippedSkills = 4;

    [Header("UI")]
    [SerializeField] private ItemSlotUI slotPrefab;
    [SerializeField] private Transform slotParent;
    [SerializeField] private TextMeshProUGUI coinText;
    [SerializeField] private Button backButton;
    [SerializeField] private Button resetButton;
    [SerializeField] private Button warningButton;

    [Header("외부 연결 (인스펙터에서 연결)")]
    public UnityEvent onBack;  // 타이틀로 돌아가기

    // 장착 상태가 변경될 때 알림 (본게임 슬롯 배치 갱신용)
    public event Action onEquippedChanged;

    public int MaxEquippedSkills => maxEquippedSkills;

    private readonly List<ItemSlotUI> slots = new List<ItemSlotUI>();

    private void Awake()
    {
        // 에디터 미리보기용으로 배치된 기존 슬롯이 있다면 정리
        for (int i = slotParent.childCount - 1; i >= 0; i--)
        {
            Destroy(slotParent.GetChild(i).gameObject);
        }

        foreach (ItemData data in items)
        {
            ItemSlotUI slot = Instantiate(slotPrefab, slotParent);
            slot.Setup(data, OnClickEquip, OnClickUpgrade);
            slots.Add(slot);
        }

        backButton.onClick.AddListener(OnClickBack);
        if (resetButton != null) resetButton.onClick.AddListener(OnClickReset);
        if (warningButton != null)
        {
            warningButton.transform.SetAsLastSibling();
            warningButton.gameObject.SetActive(false);
            warningButton.onClick.AddListener(OnClickWarning);
        }
    }

    private void OnDestroy()
    {
        backButton.onClick.RemoveListener(OnClickBack);
        if (resetButton != null) resetButton.onClick.RemoveListener(OnClickReset);
        if (warningButton != null) warningButton.onClick.RemoveListener(OnClickWarning);
    }

    private void OnEnable()
    {
        if (warningButton != null) warningButton.gameObject.SetActive(false);

        if (UIAudio.Instance != null) UIAudio.Instance.PlayMenuBgm();

        RefreshAll();

        ScrollRect scrollRect = slotParent != null ? slotParent.GetComponentInParent<ScrollRect>() : null;
        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private void OnDisable()
    {
        if (warningButton != null) warningButton.gameObject.SetActive(false);

        if (gameObject.scene.isLoaded && UIAudio.Instance != null)
        {
            UIAudio.Instance.EndPreview();
        }
    }

    public void Show() => gameObject.SetActive(true);
    public void Hide() => gameObject.SetActive(false);

    // ───── 본게임 연결용 ─────

    public int GetLevel(SkillType type) => SaveData.Current.GetSkillLevel(type);
    public bool IsEquipped(SkillType type) => SaveData.Current.IsEquipped(type);

    // 한 판 사용 횟수 = 적용했으면 업그레이드 레벨, 아니면 0
    public int GetUseCount(SkillType type) => IsEquipped(type) ? GetLevel(type) : 0;

    // 현재 장착 중인 스킬 개수 (SkillTab에 등록된 구매 완료 스킬 기준)
    public int GetEquippedCount()
    {
        int count = 0;
        if (items == null) return 0;

        foreach (ItemData data in items)
        {
            if (data != null && IsEquipped(data.skillType))
            {
                count++;
            }
        }
        return count;
    }

    // SkillTab(items 배열) 순서대로 장착된 스킬 목록을 최대 maxEquippedSkills개 반환
    public List<SkillType> GetOrderedEquippedSkills()
    {
        List<SkillType> ordered = new List<SkillType>(maxEquippedSkills);
        if (items == null) return ordered;

        foreach (ItemData data in items)
        {
            if (data == null) continue;
            if (!IsEquipped(data.skillType)) continue;

            ordered.Add(data.skillType);
            if (ordered.Count >= maxEquippedSkills) break;
        }
        return ordered;
    }

    // ───── 버튼 처리 ─────

    // 적용 ↔ 해제 토글 (코인 사용 없음, 미구매 스킬 및 최대 장착 개수 초과 방지)
    private void OnClickEquip(ItemSlotUI slot)
    {
        SkillType type = slot.Data.skillType;
        bool currentlyEquipped = IsEquipped(type);

        if (!currentlyEquipped)
        {
            if (GetLevel(type) <= 0) return;
            if (GetEquippedCount() >= maxEquippedSkills) return;
        }

        SaveData.Current.SetEquipped(type, !currentlyEquipped);
        SaveData.Save();

        RefreshAll();
        onEquippedChanged?.Invoke();
    }

    private void OnClickUpgrade(ItemSlotUI slot)
    {
        ItemData data = slot.Data;
        SaveData save = SaveData.Current;
        int level = save.GetSkillLevel(data.skillType);
        if (level >= data.MaxLevel) return;

        int price = data.upgradePrices[level];
        if (save.coin < price) return;

        save.coin -= price;
        save.SetSkillLevel(data.skillType, level + 1);
        SaveData.Save();

        RefreshAll();
    }

    private void OnClickBack()
    {
        if (warningButton != null) warningButton.gameObject.SetActive(false);
        Hide();
        onBack?.Invoke();
    }

    // 1단계: RESET 클릭 -> Warning 버튼 표시
    private void OnClickReset()
    {
        if (warningButton == null) return;
        warningButton.transform.SetAsLastSibling();
        warningButton.gameObject.SetActive(true);
    }

    // 2단계: Warning 클릭 -> 다시 RESET 버튼으로 복귀하며 SaveData 초기화
    private void OnClickWarning()
    {
        if (warningButton != null) warningButton.gameObject.SetActive(false);

        SaveData.ResetAll();
        RefreshAll();
        onEquippedChanged?.Invoke();

        SoundTabUI soundTab = GetComponentInChildren<SoundTabUI>(true);
        if (soundTab != null) soundTab.RefreshAll();
    }

    private void RefreshAll()
    {
        int coin = SaveData.Current.coin;
        coinText.text = coin.ToString();

        int equippedCount = GetEquippedCount();

        foreach (ItemSlotUI slot in slots)
        {
            SkillType type = slot.Data.skillType;
            int level = GetLevel(type);
            bool equipped = IsEquipped(type);
            bool canEquip = equipped || (level > 0 && equippedCount < maxEquippedSkills);
            slot.Refresh(level, equipped, coin, canEquip);
        }
    }
}
