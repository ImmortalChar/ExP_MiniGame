using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Canvas > Board > Abilities 하위의 스킬 오브젝트들을
/// ABCityUI > ItemScreen > SkillTab 순서대로 최대 4개 슬롯 위치에 동적 배치합니다.
/// - 장착된 스킬이 없으면 해당 슬롯(및 초기 상태의 모든 슬롯)을 비워둡니다.
/// - 차후 스킬이 6개로 늘어나도 abilityEntries에 항목만 추가하면 6개 중 최대 4개 선택 구조로 동작합니다.
/// </summary>
public class AbilitySlotManager : MonoBehaviour
{
    [Serializable]
    public class SkillSlotEntry
    {
        public SkillType skillType;
        public RectTransform abilityTransform;
    }

    [Header("상점 연동")]
    [Tooltip("SkillTab 순서와 장착 목록을 제공하는 ItemScreenUI (비어있으면 자동 탐색)")]
    [SerializeField] private ItemScreenUI itemScreen;

    [Header("슬롯 위치 (최대 4개)")]
    [Tooltip("장착된 스킬이 순서대로 배치될 4개의 슬롯 기준점 (RectTransform)")]
    [SerializeField] private RectTransform[] slotPoints;

    [Header("등록된 스킬 목록 (차후 6개까지 확장)")]
    [Tooltip("각 SkillType에 대응하는 Abilities 하위 스킬 오브젝트")]
    [SerializeField] private List<SkillSlotEntry> abilityEntries = new List<SkillSlotEntry>();

    // slotPoints가 비어있을 때 사용할 기본 슬롯 좌표 (기존 4개 버튼 위치)
    private static readonly Vector2[] DefaultSlotPositions =
    {
        new Vector2(-161f, 206f),
        new Vector2(-49.55f, 206f),
        new Vector2(60.9f, 206f),
        new Vector2(173f, 206f),
    };

    private void Awake()
    {
        if (itemScreen == null)
        {
            itemScreen = FindFirstObjectByType<ItemScreenUI>(FindObjectsInactive.Include);
        }

        if (itemScreen != null)
        {
            itemScreen.onEquippedChanged += RefreshSlots;
        }
    }

    private void OnEnable()
    {
        GameManager.OnNewGame += ResetEquippedAbilities;
    }

    private void OnDisable()
    {
        GameManager.OnNewGame -= ResetEquippedAbilities;
    }

    private void Start()
    {
        // 각 어빌리티의 Awake() 초기화가 끝난 뒤 초기 장착 상태에 맞춰 배치 (미장착 시 전부 비움)
        RefreshSlots();
    }

    private void OnDestroy()
    {
        if (itemScreen != null)
        {
            itemScreen.onEquippedChanged -= RefreshSlots;
        }
    }

    /// <summary>
    /// SkillTab 순서대로 장착된 스킬을 슬롯에 배치하고, 미장착 스킬은 비활성화하여 자리를 비웁니다.
    /// </summary>
    public void RefreshSlots()
    {
        List<SkillType> orderedEquipped = GetOrderedEquippedSkills();
        int maxSlots = GetSlotCount();
        int displayCount = Mathf.Min(orderedEquipped.Count, maxSlots);

        HashSet<SkillType> activeSkills = new HashSet<SkillType>();
        for (int i = 0; i < displayCount; i++)
        {
            activeSkills.Add(orderedEquipped[i]);
        }

        // 1. 장착되지 않은 스킬은 진행 중이던 모드를 취소하고 비활성화 (자리 비움)
        foreach (SkillSlotEntry entry in abilityEntries)
        {
            if (entry == null || entry.abilityTransform == null) continue;

            if (!activeSkills.Contains(entry.skillType))
            {
                GameObject go = entry.abilityTransform.gameObject;
                if (go.activeSelf)
                {
                    IAbility ability = go.GetComponent<IAbility>();
                    ability?.CancelAbilityMode();
                    go.SetActive(false);
                }
            }
        }

        // 2. 장착된 스킬을 SkillTab 순서대로 0번 슬롯부터 배치 및 활성화
        for (int i = 0; i < displayCount; i++)
        {
            SkillType skillType = orderedEquipped[i];
            SkillSlotEntry entry = FindEntry(skillType);
            if (entry == null || entry.abilityTransform == null) continue;

            entry.abilityTransform.anchoredPosition = GetSlotPosition(i);

            if (!entry.abilityTransform.gameObject.activeSelf)
            {
                entry.abilityTransform.gameObject.SetActive(true);
            }
        }
    }

    /// <summary>
    /// 새 게임 시작 시 슬롯 배치를 갱신하고, 장착되어 활성화된 스킬들의 사용 횟수를 초기화합니다.
    /// </summary>
    public void ResetEquippedAbilities()
    {
        RefreshSlots();

        foreach (SkillSlotEntry entry in abilityEntries)
        {
            if (entry == null || entry.abilityTransform == null) continue;
            if (!entry.abilityTransform.gameObject.activeSelf) continue;

            IAbility ability = entry.abilityTransform.GetComponent<IAbility>();
            ability?.ResetAbilityCount();
        }
    }

    private List<SkillType> GetOrderedEquippedSkills()
    {
        if (itemScreen == null)
        {
            itemScreen = FindFirstObjectByType<ItemScreenUI>(FindObjectsInactive.Include);
        }

        if (itemScreen != null)
        {
            return itemScreen.GetOrderedEquippedSkills();
        }

        // Fallback: ItemScreenUI를 찾지 못한 경우 등록된 abilityEntries 순서 기준
        List<SkillType> fallback = new List<SkillType>();
        SaveData save = SaveData.Current;
        int maxSlots = GetSlotCount();
        foreach (SkillSlotEntry entry in abilityEntries)
        {
            if (entry == null) continue;
            if (!save.IsEquipped(entry.skillType)) continue;

            fallback.Add(entry.skillType);
            if (fallback.Count >= maxSlots) break;
        }
        return fallback;
    }

    private SkillSlotEntry FindEntry(SkillType type)
    {
        foreach (SkillSlotEntry entry in abilityEntries)
        {
            if (entry != null && entry.skillType == type)
            {
                return entry;
            }
        }
        return null;
    }

    private int GetSlotCount()
    {
        if (slotPoints != null && slotPoints.Length > 0)
        {
            return slotPoints.Length;
        }
        return DefaultSlotPositions.Length;
    }

    private Vector2 GetSlotPosition(int index)
    {
        if (slotPoints != null && index < slotPoints.Length && slotPoints[index] != null)
        {
            return slotPoints[index].anchoredPosition;
        }
        return DefaultSlotPositions[Mathf.Clamp(index, 0, DefaultSlotPositions.Length - 1)];
    }
}
