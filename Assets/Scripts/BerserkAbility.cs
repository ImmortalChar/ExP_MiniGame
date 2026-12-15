using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 스크립트명: BerserkAbility
/// 기능: 발동 시 5초간 얻는 점수를 2배로 적용하는 버프 어빌리티입니다.
/// </summary>
public class BerserkAbility : MonoBehaviour, IAbility
{
    public SkillType SkillType => SkillType.Berserk;
    public void ResetAbilityCount() => ResetBerserkCount();
    public void CancelAbilityMode() => CancelBerserkEffect();

    [Header("상점(ItemSlotUI) 연동")]
    [Tooltip("스킬 업그레이드/장착 상태를 관리하는 ItemScreenUI (비어있으면 씬에서 자동 탐색)")]
    [SerializeField] private ItemScreenUI itemScreen;

    [Header("버프 설정")]
    [Tooltip("점수 2배 효과 지속 시간 (초)")]
    [SerializeField] private float duration = 5f;

    [Header("UI 컴포넌트")]
    [Tooltip("남은 사용 횟수를 표시할 TextMeshPro UI (선택 사항)")]
    [SerializeField] private TextMeshProUGUI berserkCountText;

    [Tooltip("Berserk 버튼 컴포넌트 (비어있으면 현재 오브젝트에서 자동 탐색)")]
    [SerializeField] private Button berserkButton;

    [Header("키캡 스프라이트 설정")]
    [Tooltip("일반(normal) 상태 스프라이트 (인덱스 0~3: 남은 횟수 0~3)")]
    [SerializeField] private Sprite[] normalSprites;

    [Tooltip("활성(pressed) 상태 스프라이트 (인덱스 0~3: 남은 횟수 0~3)")]
    [SerializeField] private Sprite[] pressedSprites;

    public bool IsBerserkActive => isBerserkActive;

    private int maxBerserkCount;
    private int berserkCount;
    private bool isBerserkActive;
    private Coroutine activeCoroutine;
    private Image buttonImage;

    private void Awake()
    {
        if (berserkButton == null)
        {
            berserkButton = GetComponent<Button>();
        }

        if (itemScreen == null)
        {
            itemScreen = FindFirstObjectByType<ItemScreenUI>(FindObjectsInactive.Include);
        }

        if (berserkButton != null)
        {
            buttonImage = berserkButton.GetComponent<Image>();
        }

        maxBerserkCount = GetLinkedUseCount();
        berserkCount = maxBerserkCount;
    }

    private void Start()
    {
        UpdateButtonVisual();
    }

    private void OnDisable()
    {
        CancelBerserkEffect();
    }

    /// <summary>
    /// Berserk 버튼 클릭 시 호출됩니다.
    /// </summary>
    public void OnClickBerserkButton()
    {
        if (isBerserkActive) return;
        if (berserkCount <= 0)
        {
            Debug.Log("[BerserkAbility] 버서크 능력을 모두 사용했습니다.");
            return;
        }

        berserkCount--;
        activeCoroutine = StartCoroutine(BerserkRoutine());
    }

    public void UseBerserkAbility()
    {
        OnClickBerserkButton();
    }

    private IEnumerator BerserkRoutine()
    {
        isBerserkActive = true;
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.SetDoubleScore(this, true);
        }

        UpdateButtonVisual();
        Debug.Log($"[BerserkAbility] 버서크 발동! {duration}초간 점수 2배 적용 (남은 횟수: {berserkCount}/{maxBerserkCount})");

        yield return new WaitForSeconds(duration);

        EndBerserkEffect();
    }

    private void EndBerserkEffect()
    {
        isBerserkActive = false;
        activeCoroutine = null;

        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.SetDoubleScore(this, false);
        }

        UpdateButtonVisual();
        Debug.Log("[BerserkAbility] 버서크 효과가 종료되었습니다.");
    }

    public void CancelBerserkEffect()
    {
        if (activeCoroutine != null)
        {
            StopCoroutine(activeCoroutine);
            activeCoroutine = null;
        }

        if (isBerserkActive)
        {
            isBerserkActive = false;
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.SetDoubleScore(this, false);
            }
        }

        UpdateButtonVisual();
    }

    public void UpdateButtonVisual()
    {
        if (buttonImage == null && berserkButton != null)
        {
            buttonImage = berserkButton.GetComponent<Image>();
        }

        if (buttonImage != null)
        {
            int countIndex = Mathf.Clamp(berserkCount, 0, 3);
            Sprite targetSprite = null;

            if (isBerserkActive && pressedSprites != null && countIndex < pressedSprites.Length && pressedSprites[countIndex] != null)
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

        if (berserkCountText != null)
        {
            berserkCountText.text = berserkCount.ToString();
        }

        if (berserkButton != null)
        {
            // 활성 중에는 pressed 스프라이트가 어둡게 처리되지 않도록 interactable 유지 (중복 클릭은 OnClick에서 차단)
            berserkButton.interactable = isBerserkActive || berserkCount > 0;
        }
    }

    private int GetLinkedUseCount()
    {
        if (itemScreen != null)
        {
            return itemScreen.GetUseCount(SkillType.Berserk);
        }

        SaveData save = SaveData.Current;
        return save.IsEquipped(SkillType.Berserk) ? save.GetSkillLevel(SkillType.Berserk) : 0;
    }

    public void ResetBerserkCount()
    {
        CancelBerserkEffect();
        maxBerserkCount = GetLinkedUseCount();
        berserkCount = maxBerserkCount;
        UpdateButtonVisual();
    }
}
