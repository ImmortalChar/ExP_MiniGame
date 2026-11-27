using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면에 보여지는 실제 개별 타일 오브젝트를 제어하는 클래스입니다.
/// 타일의 숫자, 배경색, 애니메이션(이동 및 합체), 소속된 셀(TileCell)과의 연결 등을 관리합니다.
/// </summary>
public class Tile : MonoBehaviour
{
    /// <summary>
    /// 현재 타일의 상태 정보(숫자, 배경 색상, 텍스트 색상)입니다.
    /// </summary>
    public TileState state { get; private set; }

    /// <summary>
    /// 현재 이 타일이 위치하고 있는 격자 칸(TileCell)입니다.
    /// </summary>
    public TileCell cell { get; private set; }

    /// <summary>
    /// 한 번의 이동(턴) 중에 이미 다른 타일과 합쳐졌는지 여부를 나타냅니다.
    /// 2048 규칙상 한 턴에 같은 타일이 연속으로 2번 합쳐지는 것을 방지하기 위해 잠금(lock)을 겁니다.
    /// (예: 2 + 2 + 4를 왼쪽으로 밀었을 때 한 번에 8이 되지 않고 4와 4가 되도록 방지)
    /// </summary>
    public bool locked { get; set; }

    /// <summary>
    /// 이 타일이 합쳐질 때 타이머 시간을 늘려주는 특수 타일인지 여부입니다.
    /// </summary>
    public bool isTimerBonus { get; private set; }

    /// <summary>
    /// 특수 타일일 때 적용할 스킨 (Golden 또는 Silver)
    /// </summary>
    public SpecialTileSkin specialTileSkin { get; private set; } = SpecialTileSkin.Golden;

    [Header("특수 타일 (타이머 보너스) 비주얼 설정")]
    [Tooltip("특수 타일일 때 적용할 배경 색상 (황금빛 골드/오렌지)")]
    [SerializeField] private Color bonusBackgroundColor = new Color(1f, 0.82f, 0.35f, 1f);

    [Tooltip("특수 타일일 때 적용할 텍스트 색상 (선택 사항, 진한 갈색 텍스트)")]
    [SerializeField] private Color bonusTextColor = new Color(0.35f, 0.22f, 0.05f, 1f);

    [Tooltip("특수 타일일 때 숫자 뒤에 붙는 기호 (예: +)")]
    [SerializeField] private string bonusTextSuffix = "";

    /// <summary>
    /// 타일의 배경 색상을 칠하기 위한 UI Image 컴포넌트입니다.
    /// </summary>
    private Image background;

    /// <summary>
    /// 타일 중앙에 숫자를 표시하기 위한 TextMeshPro UI 컴포넌트입니다.
    /// </summary>
    private TextMeshProUGUI text;

    /// <summary>
    /// 프리팹 원본에 설정되어 있던 기본 타일 스프라이트 (스프라이트가 없는 4096 이상 복구용)
    /// </summary>
    private Sprite defaultTileSprite;

    private Coroutine highlightCoroutine;
    private Vector3 baseScale = Vector3.one;

    /// <summary>
    /// 타일의 기본(기준) 스케일 크기입니다.
    /// </summary>
    public Vector3 BaseScale => baseScale;

    /// <summary>
    /// 오브젝트가 생성될 때 UI 컴포넌트 참조들을 초기화합니다.
    /// </summary>
    private void Awake()
    {
        baseScale = transform.localScale;
        EnsureComponents();
    }

    /// <summary>
    /// UI 컴포넌트 참조가 없으면 가져옵니다.
    /// </summary>
    private void EnsureComponents()
    {
        if (background == null)
        {
            background = GetComponent<Image>();
            if (background != null && defaultTileSprite == null)
            {
                defaultTileSprite = background.sprite;
            }
        }
        if (text == null) text = GetComponentInChildren<TextMeshProUGUI>();
    }

    /// <summary>
    /// 타일의 상태(숫자 및 색상)를 갱신합니다.
    /// 타일이 처음 생길 때나 다른 타일과 합쳐져 숫자가 커질 때 호출됩니다.
    /// </summary>
    /// <param name="state">새로 적용할 타일 상태 데이터(ScriptableObject)</param>
    public void SetState(TileState state)
    {
        this.state = state;
        UpdateVisual();
    }

    /// <summary>
    /// 특수 타일(타이머 보너스) 여부 및 스킨을 설정하고 UI를 갱신합니다.
    /// </summary>
    /// <param name="isBonus">특수 타일 여부</param>
    /// <param name="skin">적용할 특수 타일 스킨 (기본값: Golden)</param>
    public void SetTimerBonus(bool isBonus, SpecialTileSkin skin = SpecialTileSkin.Golden)
    {
        this.isTimerBonus = isBonus;
        this.specialTileSkin = skin;
        UpdateVisual();
    }

    /// <summary>
    /// 현재 상태와 특수 타일 여부에 따라 UI(배경색, 스프라이트, 텍스트)를 갱신합니다.
    /// A~K(2~2048)는 키캡 스프라이트를 적용하고, L(4096) 이상은 기존 숫자 타일을 유지합니다.
    /// </summary>
    public void UpdateVisual()
    {
        if (state == null) return;
        EnsureComponents();

        // 1. 특수(골든/실버) 타일 여부에 따라 우선 적용할 스프라이트 결정
        Sprite spriteToUse = null;
        if (isTimerBonus)
        {
            spriteToUse = state.GetSpecialTileSprite(specialTileSkin);
        }
        else if (state.tileSprite != null)
        {
            spriteToUse = state.tileSprite;
        }

        // 2. 크기(Scale) 배율 적용 (좌우 X / 상하 Y 분리)
        Vector2 targetScale = state.GetScale(isTimerBonus, specialTileSkin);
        baseScale = new Vector3(targetScale.x, targetScale.y, 1f);
        if (highlightCoroutine == null)
        {
            transform.localScale = baseScale;
        }

        // 3. 스프라이트가 지정되어 있는 경우 (알파벳 키캡 타일)
        if (spriteToUse != null)
        {
            if (background != null)
            {
                background.sprite = spriteToUse;
                background.color = Color.white; // 키캡 자체의 그래픽 색상 온전히 표시
            }

            // 키캡 자체에 알파벳이 그려져 있으므로 텍스트 컴포넌트 비활성화
            if (text != null)
            {
                text.gameObject.SetActive(false);
            }
        }
        else
        {
            // 3. 스프라이트가 없는 경우 (L = 4096 이상, 기존 타일 방식 유지)
            if (background != null)
            {
                if (defaultTileSprite != null)
                {
                    background.sprite = defaultTileSprite;
                }
                background.color = isTimerBonus ? bonusBackgroundColor : state.backgroundColor;
            }

            if (text != null)
            {
                text.gameObject.SetActive(true);
                text.color = isTimerBonus ? bonusTextColor : state.textColor;
                text.text = isTimerBonus ? (state.number + bonusTextSuffix) : state.number.ToString();
            }
        }
    }

    /// <summary>
    /// 특정 셀(TileCell)에 타일을 처음 배치(스폰)합니다.
    /// 이동 애니메이션 없이 해당 셀의 위치로 즉시 순간 이동합니다.
    /// </summary>
    /// <param name="cell">타일을 배치할 목표 칸</param>
    public void Spawn(TileCell cell)
    {
        // 이전에 연결되어 있던 셀이 있다면 관계를 끊어줍니다.
        if (this.cell != null) {
            this.cell.tile = null;
        }

        // 새로운 셀과 상호 참조를 연결합니다.
        this.cell = cell;
        this.cell.tile = this;

        // 타일의 실제 월드/UI 위치를 해당 셀의 위치와 같게 맞춥니다.
        transform.position = cell.transform.position;
    }

    /// <summary>
    /// 타일을 비어 있는 다른 셀(TileCell)로 부드럽게 이동시킵니다.
    /// </summary>
    /// <param name="cell">이동할 목표 칸</param>
    public void MoveTo(TileCell cell)
    {
        // 기존 칸과의 연결을 해제합니다.
        if (this.cell != null) {
            this.cell.tile = null;
        }

        // 새로운 칸과 연결합니다.
        this.cell = cell;
        this.cell.tile = this;

        // 목표 위치로 부드럽게 미끄러지듯 이동하는 코루틴을 시작합니다 (merging = false).
        StartCoroutine(Animate(cell.transform.position, false));
    }

    /// <summary>
    /// 스왑 어빌리티 사용 시 두 타일 간의 위치를 교환할 때 호출됩니다.
    /// 기존 셀의 tile 참조를 null로 초기화하지 않고 목표 셀과 연결한 뒤 부드럽게 이동합니다.
    /// </summary>
    /// <param name="cell">교환될 목표 칸</param>
    public void MoveToForSwap(TileCell cell)
    {
        this.cell = cell;
        this.cell.tile = this;
        StartCoroutine(Animate(cell.transform.position, false));
    }

    /// <summary>
    /// 다른 타일과 합쳐질 때 호출되는 함수입니다.
    /// 상대방 타일 위치로 이동한 뒤, 이동이 끝나면 이 타일 오브젝트는 파괴(Destroy)됩니다.
    /// </summary>
    /// <param name="cell">합쳐질 대상 타일이 위치한 칸</param>
    public void Merge(TileCell cell)
    {
        // 기존 칸과의 연결을 끊습니다.
        if (this.cell != null) {
            this.cell.tile = null;
        }

        this.cell = null;
        // 합쳐진 상대방 타일은 이번 턴에 더 이상 합쳐지지 않도록 잠금(locked) 처리합니다.
        cell.tile.locked = true;

        // 목표 타일 위치로 이동한 후 스스로 파괴되는 코루틴을 실행합니다 (merging = true).
        StartCoroutine(Animate(cell.transform.position, true));
    }

    /// <summary>
    /// 타일을 현재 위치에서 목표 위치(to)까지 부드럽게 이동시키는 애니메이션 코루틴입니다.
    /// </summary>
    /// <param name="to">이동할 최종 목적지 위치</param>
    /// <param name="merging">합체 여부 (true인 경우 이동 완료 후 해당 타일 게임오브젝트를 파괴함)</param>
    private IEnumerator Animate(Vector3 to, bool merging)
    {
        float elapsed = 0f;      // 이동 경과 시간
        float duration = 0.15f;    // 전체 이동에 걸리는 시간 (0.1초 동안 빠르게 슬라이드)

        Vector3 from = transform.position; // 출발 위치

        // 0.1초 동안 매 프레임 선형 보간(Lerp)을 사용하여 부드럽게 위치를 이동합니다.
        while (elapsed < duration)
        {
            // Vector3.Lerp(출발점, 도착점, 진행비율 0~1): 두 지점 사이의 중간 좌표를 계산
            transform.position = Vector3.Lerp(from, to, elapsed / duration);
            elapsed += Time.deltaTime; // 지난 프레임 시간을 누적
            yield return null;         // 다음 프레임까지 대기
        }

        // 오차를 없애기 위해 마지막에 정확한 도착점 좌표로 보정합니다.
        transform.position = to;

        // 다른 타일 속으로 합쳐져 들어간 경우, 역할이 끝났으므로 이 타일 오브젝트를 삭제합니다.
        if (merging) {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 타일을 지속적으로 확대/원복시키는 선택 하이라이트 상태를 설정합니다.
    /// </summary>
    /// <param name="isHighlighted">강조 여부</param>
    /// <param name="scaleMultiplier">확대 배율 (기본값: 1.15배)</param>
    public void SetHighlight(bool isHighlighted, float scaleMultiplier = 1.15f)
    {
        if (highlightCoroutine != null)
        {
            StopCoroutine(highlightCoroutine);
            highlightCoroutine = null;
        }

        transform.localScale = isHighlighted ? baseScale * scaleMultiplier : baseScale;
    }

    /// <summary>
    /// 어빌리티 발동 시 타일이 돋보이도록 순간적으로 팝(Pop, 확대 후 복귀)되는 하이라이트 애니메이션을 재생합니다.
    /// </summary>
    /// <param name="peakMultiplier">최대 확대 배율 (기본값: 1.25배)</param>
    /// <param name="duration">애니메이션 재생 시간 (기본값: 0.2초)</param>
    public void PlayHighlightEffect(float peakMultiplier = 1.25f, float duration = 0.2f)
    {
        if (gameObject.activeInHierarchy)
        {
            if (highlightCoroutine != null)
            {
                StopCoroutine(highlightCoroutine);
            }
            highlightCoroutine = StartCoroutine(HighlightPopRoutine(peakMultiplier, duration));
        }
    }

    /// <summary>
    /// 타일이 순간적으로 확대되었다가 기본 크기로 부드럽게 복귀하는 팝 코루틴입니다.
    /// </summary>
    private IEnumerator HighlightPopRoutine(float peakMultiplier, float duration)
    {
        Vector3 startScale = transform.localScale;
        Vector3 targetScale = baseScale * peakMultiplier;
        float halfDuration = Mathf.Max(0.01f, duration * 0.5f);

        // 1. 목표 배율까지 빠르게 확대
        float elapsed = 0f;
        while (elapsed < halfDuration)
        {
            if (this == null) yield break;
            transform.localScale = Vector3.Lerp(startScale, targetScale, elapsed / halfDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.localScale = targetScale;

        // 2. 기본 원래 크기로 부드럽게 복귀
        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            if (this == null) yield break;
            transform.localScale = Vector3.Lerp(targetScale, baseScale, elapsed / halfDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.localScale = baseScale;
        highlightCoroutine = null;
    }
}
