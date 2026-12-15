using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 게임의 점수, 점수 배율 버프(2배), 최고 점수 저장 및 점수 UI 갱신을 전담하는 매니저입니다.
/// GameManager의 라이프사이클 이벤트를 구독하여 점수와 버프 상태를 자동으로 초기화합니다.
/// </summary>
[DefaultExecutionOrder(-1)]
public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    /// <summary>
    /// 점수가 변경될 때 새 점수를 전달하는 이벤트 (Level, 점수 UI 등 구독용)
    /// </summary>
    public static event Action<int> OnScoreChanged;

    [Header("UI 참조")]
    [Tooltip("현재 점수를 표시하는 텍스트 UI")]
    [SerializeField] private TextMeshProUGUI scoreText;

    /// <summary>
    /// 현재 게임의 획득 점수입니다.
    /// </summary>
    public int Score { get; private set; } = 0;

    /// <summary>
    /// 점수 2배 버프를 활성화한 소스 목록 (Berserk, Goldentime 등)
    /// </summary>
    private readonly HashSet<object> doubleScoreSources = new HashSet<object>();

    /// <summary>
    /// 현재 점수 배율 (버프 활성 시 2배, 기본 1배)
    /// </summary>
    public int ScoreMultiplier => doubleScoreSources.Count > 0 ? 2 : 1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        GameManager.OnNewGame += ResetScore;
        GameManager.OnGameOver += ClearDoubleScoreSources;
        GameManager.OnGameplayCleared += ResetScore;
    }

    private void OnDisable()
    {
        GameManager.OnNewGame -= ResetScore;
        GameManager.OnGameOver -= ClearDoubleScoreSources;
        GameManager.OnGameplayCleared -= ResetScore;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>
    /// 타일이 합쳐지거나 어빌리티로 점수를 획득할 때 호출합니다.
    /// 점수 2배 버프가 활성화되어 있으면 2배로 가산됩니다.
    /// </summary>
    public void IncreaseScore(int points)
    {
        SetScore(Score + points * ScoreMultiplier);
    }

    /// <summary>
    /// 특정 소스(어빌리티)의 점수 2배 버프 활성/해제를 등록합니다.
    /// </summary>
    public void SetDoubleScore(object source, bool active)
    {
        if (source == null) return;
        if (active) doubleScoreSources.Add(source);
        else doubleScoreSources.Remove(source);
    }

    /// <summary>
    /// 점수와 배율 버프를 초기 상태(0)로 리셋합니다.
    /// </summary>
    public void ResetScore()
    {
        doubleScoreSources.Clear();
        SetScore(0);
    }

    /// <summary>
    /// 활성화된 모든 점수 2배 버프를 해제합니다.
    /// </summary>
    public void ClearDoubleScoreSources()
    {
        doubleScoreSources.Clear();
    }

    /// <summary>
    /// 점수를 지정된 값으로 설정하고 UI 갱신, 최고 점수 저장, 변경 이벤트를 발행합니다.
    /// </summary>
    public void SetScore(int newScore)
    {
        Score = newScore;

        if (scoreText != null)
        {
            scoreText.text = Score.ToString();
        }

        SaveHiscore();
        OnScoreChanged?.Invoke(Score);
    }

    private void SaveHiscore()
    {
        int hiscore = LoadHiscore();
        if (Score > hiscore)
        {
            PlayerPrefs.SetInt("hiscore", Score);
        }
    }

    public int LoadHiscore()
    {
        return PlayerPrefs.GetInt("hiscore", 0);
    }
}
