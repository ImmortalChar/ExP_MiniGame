using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// GameManager의 점수(Score)를 기반으로 플레이어의 레벨을 계산하고 UI 텍스트 및 5칸 레벨 게이지를 갱신하는 클래스입니다.
/// 
/// [레벨 계산 및 게이지 규칙]
/// - 레벨 0 -> 1: 필요 점수 50 (누적 50)
/// - 레벨 1 -> 2: 필요 점수 100 (누적 150)
/// - 레벨 2 -> 3: 필요 점수 150 (누적 300)
/// - 레벨 k-1 -> k: 필요 점수 50 * k
/// 
/// - 다음 레벨로 가기 위해 필요한 점수(다음 레벨 * 50)의 20% 마다 1칸씩 채워짐 (총 5칸)
/// - 레벨업 조건 도달 시 5칸이 가득 찬 뒤 0.2초의 유예 시간을 거치고 다음 레벨로 갱신되며 게이지가 초기화됨
/// </summary>
public class Level : MonoBehaviour
{
    /// <summary>
    /// 어디서든 쉽게 접근할 수 있도록 싱글톤 인스턴스 제공
    /// </summary>
    public static Level Instance { get; private set; }

    [Header("UI 연결")]
    [Tooltip("레벨을 표시할 TextMeshPro UI (예: 'LEVEL 1.')")]
    [SerializeField] private TextMeshProUGUI levelText;

    [Header("레벨 게이지 설정")]
    [Tooltip("레벨 진행도를 표시할 5개의 게이지 칸 이미지")]
    [SerializeField] private Image[] gaugeSegments = new Image[5];

    [Tooltip("불이 들어왔을 때(활성)의 색상")]
    [SerializeField] private Color activeColor = new Color(0.267f, 0.984f, 0.722f, 1f); // #44FBB8

    [Tooltip("불이 꺼졌을 때(비활성)의 색상")]
    [SerializeField] private Color inactiveColor = new Color(0.341f, 0.412f, 0.490f, 1f); // #57697D

    [Tooltip("레벨업 시 5칸이 가득 찬 상태를 유지할 대기 시간 (초)")]
    [SerializeField] private float levelUpDelay = 0.4f;

    [Header("배경 이미지 설정")]
    [Tooltip("상단 배경 이미지를 표시할 UI Image (Canvas > TopBackground)")]
    [SerializeField] private Image topBackgroundImage;

    [Tooltip("레벨 0~4에서 사용할 새벽(Dawn) 배경 스프라이트")]
    [SerializeField] private Sprite dawnSprite;

    [Tooltip("레벨 5~9에서 사용할 낮(Day) 배경 스프라이트")]
    [SerializeField] private Sprite daySprite;

    [Tooltip("레벨 10 이상에서 사용할 노을(Sunset) 배경 스프라이트")]
    [SerializeField] private Sprite sunsetSprite;

    /// <summary>
    /// 현재 계산된 플레이어 레벨입니다.
    /// </summary>
    public int CurrentLevel { get; private set; } = 0;

    /// <summary>
    /// 화면에 표시 중인 레벨 (레벨업 연출 중 순차 갱신에 사용)
    /// </summary>
    private int displayedLevel = 0;

    /// <summary>
    /// 이전 프레임의 점수를 기록하여 점수가 변경될 때만 레벨 계산 및 UI를 갱신합니다.
    /// </summary>
    private int lastScore = -1;

    /// <summary>
    /// 레벨업 연출 코루틴 핸들
    /// </summary>
    private Coroutine levelUpCoroutine = null;

    /// <summary>
    /// 배경 전환 페이드 연출 코루틴 핸들
    /// </summary>
    private Coroutine backgroundFadeCoroutine = null;

    /// <summary>
    /// 레벨업 연출 진행 중 여부
    /// </summary>
    private bool isLevelingUp = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        ScoreManager.OnScoreChanged += HandleScoreChanged;
    }

    private void OnDisable()
    {
        ScoreManager.OnScoreChanged -= HandleScoreChanged;
    }

    private void Start()
    {
        // 시작 시 초기 점수(0)에 맞춰 레벨 및 UI를 갱신합니다.
        int initialScore = ScoreManager.Instance != null ? ScoreManager.Instance.Score : 0;
        UpdateLevelForScore(initialScore, forceUpdate: true);
    }

    private void HandleScoreChanged(int newScore)
    {
        UpdateLevelForScore(newScore, forceUpdate: false);
    }

    /// <summary>
    /// 전달받은 점수를 기준으로 레벨과 UI를 갱신합니다.
    /// </summary>
    /// <param name="currentScore">현재 점수</param>
    /// <param name="forceUpdate">점수 변동 여부와 관계없이 강제 갱신할지 여부</param>
    private void UpdateLevelForScore(int currentScore, bool forceUpdate)
    {

        // 점수가 감소한 경우 (예: 새 게임 시작 NewGame) 또는 강제 초기화
        if (currentScore < lastScore || forceUpdate)
        {
            if (levelUpCoroutine != null)
            {
                StopCoroutine(levelUpCoroutine);
                levelUpCoroutine = null;
            }
            if (backgroundFadeCoroutine != null)
            {
                StopCoroutine(backgroundFadeCoroutine);
                backgroundFadeCoroutine = null;
            }
            isLevelingUp = false;
            lastScore = currentScore;
            CurrentLevel = CalculateLevel(currentScore);
            displayedLevel = CurrentLevel;
            UpdateLevelUI();
            UpdateBackground(displayedLevel, instant: true);
            UpdateGaugeVisual(currentScore, displayedLevel);
            return;
        }

        // 점수가 변경된 경우
        if (currentScore != lastScore)
        {
            lastScore = currentScore;
            int newLevel = CalculateLevel(currentScore);

            if (newLevel > CurrentLevel)
            {
                CurrentLevel = newLevel;
                // 레벨업 연출 시작
                if (levelUpCoroutine != null)
                {
                    StopCoroutine(levelUpCoroutine);
                }
                levelUpCoroutine = StartCoroutine(LevelUpRoutine(newLevel, currentScore));
            }
            else if (!isLevelingUp)
            {
                // 레벨업 중이 아닐 때는 현재 레벨 기준 게이지 갱신
                UpdateGaugeVisual(currentScore, displayedLevel);
            }
        }
    }

    /// <summary>
    /// 레벨업 시 5칸을 모두 켜고 0.4초 대기 후 다음 레벨로 전환하는 연출 코루틴입니다.
    /// </summary>
    private IEnumerator LevelUpRoutine(int targetLevel, int score)
    {
        isLevelingUp = true;

        while (displayedLevel < targetLevel)
        {
            // 1. 5칸 모두 점등
            SetGaugeFilledCount(5);

            // 2. 0.4초 유예 대기
            yield return new WaitForSeconds(levelUpDelay);

            // 3. 레벨 텍스트 갱신 및 칸 불 끄기
            displayedLevel++;
            UpdateLevelUI();
            UpdateBackground(displayedLevel, instant: false);
            SetGaugeFilledCount(0);
        }

        // 최종 도달 레벨에서 남은 점수 진행도 반영
        UpdateGaugeVisual(score, displayedLevel);

        isLevelingUp = false;
        levelUpCoroutine = null;
    }

    /// <summary>
    /// 지정된 레벨의 진행도에 맞춰 게이지 칸의 색상을 갱신합니다.
    /// (20% 단위로 1칸씩, 0~4칸 채움)
    /// </summary>
    private void UpdateGaugeVisual(int score, int forLevel)
    {
        int baseScore = GetRequiredScoreForLevel(forLevel);
        int needed = (forLevel + 1) * 50;
        int progress = Mathf.Max(0, score - baseScore);

        float ratio = Mathf.Clamp01((float)progress / needed);
        // 20% 마다 1칸씩 (최대 4칸 채움, 5칸은 레벨업 순간에만 점등)
        int filledCount = Mathf.Clamp(Mathf.FloorToInt(ratio / 0.2f), 0, 4);

        SetGaugeFilledCount(filledCount);
    }

    /// <summary>
    /// 앞에서부터 filledCount 개의 칸을 activeColor로, 나머지는 inactiveColor로 설정합니다.
    /// </summary>
    private void SetGaugeFilledCount(int filledCount)
    {
        if (gaugeSegments == null) return;

        for (int i = 0; i < gaugeSegments.Length; i++)
        {
            if (gaugeSegments[i] != null)
            {
                gaugeSegments[i].color = (i < filledCount) ? activeColor : inactiveColor;
            }
        }
    }

    /// <summary>
    /// 점수를 바탕으로 도달한 레벨을 계산합니다.
    /// </summary>
    /// <param name="score">현재 점수</param>
    /// <returns>해당 점수에 해당하는 레벨</returns>
    public int CalculateLevel(int score)
    {
        if (score < 0) return 0;

        int level = 0;
        int requiredNext = 50;
        int accumulated = 0;

        while (score >= accumulated + requiredNext)
        {
            accumulated += requiredNext;
            level++;
            requiredNext += 50;
        }

        return level;
    }

    /// <summary>
    /// 현재 레벨에 맞춰 UI 텍스트를 "LEVEL ?." 형식으로 갱신합니다.
    /// </summary>
    private void UpdateLevelUI()
    {
        if (levelText != null)
        {
            levelText.text = $"LEVEL {displayedLevel}.";
        }
    }

    /// <summary>
    /// 지정된 레벨에 맞춰 상단 배경 스프라이트를 교체합니다.
    /// (0~2: Dawn, 3~5: Day, 6 이상: Sunset)
    /// </summary>
    /// <param name="level">기준 레벨</param>
    /// <param name="instant">페이드 연출 없이 즉시 교체할지 여부 (시작/재시작 시 true)</param>
    private void UpdateBackground(int level, bool instant = false)
    {
        if (topBackgroundImage == null) return;

        Sprite targetSprite;
        if (level >= 10)
        {
            targetSprite = sunsetSprite;
        }
        else if (level >= 5)
        {
            targetSprite = daySprite;
        }
        else
        {
            targetSprite = dawnSprite;
        }

        if (targetSprite != null && topBackgroundImage.sprite != targetSprite)
        {
            if (instant)
            {
                if (backgroundFadeCoroutine != null)
                {
                    StopCoroutine(backgroundFadeCoroutine);
                    backgroundFadeCoroutine = null;
                }
                topBackgroundImage.sprite = targetSprite;
                topBackgroundImage.color = Color.white;
            }
            else
            {
                if (backgroundFadeCoroutine != null)
                {
                    StopCoroutine(backgroundFadeCoroutine);
                }
                backgroundFadeCoroutine = StartCoroutine(FadeBackgroundRoutine(targetSprite));
            }
        }
    }

    /// <summary>
    /// 배경 이미지를 RGB 0,0,0(완전한 암전)까지 0.4초간 어둡게 만든 뒤 스프라이트를 교체하고,
    /// 다시 0.4초간 원래 밝기로 돌아오는 부드러운 전환 코루틴입니다.
    /// </summary>
    private IEnumerator FadeBackgroundRoutine(Sprite targetSprite)
    {
        float fadeOutDuration = 0.4f;
        float fadeInDuration = 0.4f;

        Color startColor = topBackgroundImage.color;
        Color blackColor = new Color(0f, 0f, 0f, startColor.a);
        Color fullColor = new Color(1f, 1f, 1f, startColor.a);

        // 1. 완전히 RGB 0, 0, 0까지 어두워지기 (0.4초)
        float elapsed = 0f;
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.deltaTime;
            topBackgroundImage.color = Color.Lerp(startColor, blackColor, elapsed / fadeOutDuration);
            yield return null;
        }
        topBackgroundImage.color = blackColor;

        // 2. 완전히 어두워진 상태에서 이미지 교체
        topBackgroundImage.sprite = targetSprite;

        // 3. 다시 원래 밝기로 돌아오기 (0.4초)
        elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.deltaTime;
            topBackgroundImage.color = Color.Lerp(blackColor, fullColor, elapsed / fadeInDuration);
            yield return null;
        }
        topBackgroundImage.color = fullColor;

        backgroundFadeCoroutine = null;
    }

    /// <summary>
    /// 특정 레벨에 도달하기 위해 필요한 총 누적 점수를 반환합니다.
    /// (예: 1레벨 -> 50, 2레벨 -> 150, 3레벨 -> 300)
    /// </summary>
    public int GetRequiredScoreForLevel(int targetLevel)
    {
        if (targetLevel <= 0) return 0;
        return 25 * targetLevel * (targetLevel + 1);
    }
}
