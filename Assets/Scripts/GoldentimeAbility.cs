using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 스크립트명: GoldentimeAbility
/// 기능: 발동 시 3초간 다음 효과를 동시에 적용하는 버프 어빌리티입니다.
/// 1. 타이머 정지
/// 2. 얻는 점수 2배
/// 3. 신규 타일(A) 생성 중단
/// </summary>
public class GoldentimeAbility : MonoBehaviour, IAbility
{
    public SkillType SkillType => SkillType.Goldentime;
    public void ResetAbilityCount() => ResetGoldentimeCount();
    public void CancelAbilityMode() => CancelGoldentimeEffect();

    [Header("상점(ItemSlotUI) 연동")]
    [Tooltip("스킬 업그레이드/장착 상태를 관리하는 ItemScreenUI (비어있으면 씬에서 자동 탐색)")]
    [SerializeField] private ItemScreenUI itemScreen;

    [Header("버프 설정")]
    [Tooltip("골든타임 효과 지속 시간 (초)")]
    [SerializeField] private float duration = 3f;

    [Header("보드 참조")]
    [Tooltip("TileBoard 컴포넌트 참조 (비어있으면 씬에서 자동 탐색)")]
    [SerializeField] private TileBoard board;

    [Header("UI 컴포넌트")]
    [Tooltip("남은 사용 횟수를 표시할 TextMeshPro UI (선택 사항)")]
    [SerializeField] private TextMeshProUGUI goldentimeCountText;

    [Tooltip("Goldentime 버튼 컴포넌트 (비어있으면 현재 오브젝트에서 자동 탐색)")]
    [SerializeField] private Button goldentimeButton;

    [Header("키캡 스프라이트 설정")]
    [Tooltip("일반(normal) 상태 스프라이트 (인덱스 0~3: 남은 횟수 0~3)")]
    [SerializeField] private Sprite[] normalSprites;

    [Tooltip("활성(pressed) 상태 스프라이트 (인덱스 0~3: 남은 횟수 0~3)")]
    [SerializeField] private Sprite[] pressedSprites;

    public bool IsGoldentimeActive => isGoldentimeActive;

    private int maxGoldentimeCount;
    private int goldentimeCount;
    private bool isGoldentimeActive;
    private Coroutine activeCoroutine;
    private Image buttonImage;

    private void Awake()
    {
        if (board == null)
        {
            board = FindFirstObjectByType<TileBoard>();
        }

        if (goldentimeButton == null)
        {
            goldentimeButton = GetComponent<Button>();
        }

        if (itemScreen == null)
        {
            itemScreen = FindFirstObjectByType<ItemScreenUI>(FindObjectsInactive.Include);
        }

        if (goldentimeButton != null)
        {
            buttonImage = goldentimeButton.GetComponent<Image>();
        }

        maxGoldentimeCount = GetLinkedUseCount();
        goldentimeCount = maxGoldentimeCount;
    }

    private void Start()
    {
        UpdateButtonVisual();
    }

    private void OnDisable()
    {
        CancelGoldentimeEffect();
    }

    /// <summary>
    /// Goldentime 버튼 클릭 시 호출됩니다.
    /// </summary>
    public void OnClickGoldentimeButton()
    {
        if (isGoldentimeActive) return;
        if (goldentimeCount <= 0)
        {
            Debug.Log("[GoldentimeAbility] 골든타임 능력을 모두 사용했습니다.");
            return;
        }

        goldentimeCount--;
        activeCoroutine = StartCoroutine(GoldentimeRoutine());
    }

    public void UseGoldentimeAbility()
    {
        OnClickGoldentimeButton();
    }

    private IEnumerator GoldentimeRoutine()
    {
        isGoldentimeActive = true;
        ApplyEffects(true);

        UpdateButtonVisual();
        Debug.Log($"[GoldentimeAbility] 골든타임 발동! {duration}초간 타이머 정지 / 점수 2배 / 신규 타일 생성 중단 (남은 횟수: {goldentimeCount}/{maxGoldentimeCount})");

        yield return new WaitForSeconds(duration);

        EndGoldentimeEffect();
    }

    private void ApplyEffects(bool active)
    {
        if (Timer.Instance != null)
        {
            Timer.Instance.SetFrozen(this, active);
        }

        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.SetDoubleScore(this, active);
        }

        if (board == null)
        {
            board = FindFirstObjectByType<TileBoard>();
        }

        if (board != null)
        {
            board.SetSuppressTileSpawn(this, active);
        }
    }

    private void EndGoldentimeEffect()
    {
        isGoldentimeActive = false;
        activeCoroutine = null;
        ApplyEffects(false);

        UpdateButtonVisual();
        Debug.Log("[GoldentimeAbility] 골든타임 효과가 종료되었습니다.");
    }

    public void CancelGoldentimeEffect()
    {
        if (activeCoroutine != null)
        {
            StopCoroutine(activeCoroutine);
            activeCoroutine = null;
        }

        if (isGoldentimeActive)
        {
            isGoldentimeActive = false;
            ApplyEffects(false);
        }

        UpdateButtonVisual();
    }

    public void UpdateButtonVisual()
    {
        if (buttonImage == null && goldentimeButton != null)
        {
            buttonImage = goldentimeButton.GetComponent<Image>();
        }

        if (buttonImage != null)
        {
            int countIndex = Mathf.Clamp(goldentimeCount, 0, 3);
            Sprite targetSprite = null;

            if (isGoldentimeActive && pressedSprites != null && countIndex < pressedSprites.Length && pressedSprites[countIndex] != null)
            {
                targetSprite = pressedSprites[countIndex];
            }
            else if (normalSprites != null && countIndex < normalSprites.Length && normalSprites[countIndex] != null)
            {
                targetSprite = normalSprites[countIndex];
            }

            if (targetSprite != null)
            {
                buttonImage.sprite = targetSprite;
                buttonImage.color = Color.white;
                buttonImage.preserveAspect = true;
            }
        }

        if (goldentimeCountText != null)
        {
            goldentimeCountText.text = goldentimeCount.ToString();
        }

        if (goldentimeButton != null)
        {
            // 활성 중에는 pressed 스프라이트가 어둡게 처리되지 않도록 interactable 유지 (중복 클릭은 OnClick에서 차단)
            goldentimeButton.interactable = isGoldentimeActive || goldentimeCount > 0;
        }
    }

    private int GetLinkedUseCount()
    {
        if (itemScreen != null)
        {
            return itemScreen.GetUseCount(SkillType.Goldentime);
        }

        SaveData save = SaveData.Current;
        return save.IsEquipped(SkillType.Goldentime) ? save.GetSkillLevel(SkillType.Goldentime) : 0;
    }

    public void ResetGoldentimeCount()
    {
        CancelGoldentimeEffect();
        maxGoldentimeCount = GetLinkedUseCount();
        goldentimeCount = maxGoldentimeCount;
        UpdateButtonVisual();
    }
}
