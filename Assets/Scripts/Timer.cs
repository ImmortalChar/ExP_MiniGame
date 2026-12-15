using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 스크립트명: Timer
/// 기능: 60초의 게임시간을 부여하며 0초가 되면 게임 오버 판정을 내림.
/// 게임오버는 GameManager 스크립트의 GameOver() 함수를 호출하여 바로 사용
/// (GameManager.Instance.GameOver())
/// public 함수 목록:
/// AddTime(float t): 시간을 더함
/// GameStart(): 게임 시작, 즉 60초로 재설정 > GameManager 스크립트의 NewGame 함수에 포함
/// </summary>
public class Timer : MonoBehaviour
{
    /// <summary>
    /// 어디서든 쉽게 접근할 수 있도록 싱글톤 인스턴스 제공
    /// </summary>
    public static Timer Instance { get; private set; }

    [Header("시간 설정")]
    [Tooltip("게임 시작 시 주어지는 기본 제한 시간 (초)")]
    [SerializeField] private float initialTime = 60f;

    [Header("UI 연결 ")]
    [Tooltip("남은 시간을 표시할 TextMeshPro UI (연결하지 않아도 정상 작동)")]
    [SerializeField] private TextMeshProUGUI timerText;

    [Tooltip("남은 시간을 시각적으로 표시할 게이지 바 이미지 (연결하지 않아도 정상 작동)")]
    [SerializeField] private Image timeBarFill;

    /// <summary>
    /// 현재 남은 시간 (초)
    /// </summary>
    public float CurrentTime { get; private set; }

    /// <summary>
    /// 게임 시작 후 경과한 실제 플레이 시간 (초)
    /// </summary>
    public float ElapsedTime { get; private set; }

    /// <summary>
    /// 타이머 동작 여부 플래그
    /// </summary>
    public bool IsRunning { get; private set; }

    /// <summary>
    /// 타이머 일시 정지(감소 중단)를 요청한 소스 목록 (Goldentime 등)
    /// </summary>
    private readonly HashSet<object> freezeSources = new HashSet<object>();

    /// <summary>
    /// 현재 타이머 감소가 정지된 상태인지 여부
    /// </summary>
    public bool IsFrozen => freezeSources.Count > 0;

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
        GameManager.OnNewGame += GameStart;
        GameManager.OnPaused += HandlePaused;
        GameManager.OnResumed += HandleResumed;
        GameManager.OnGameOver += StopTimer;
        GameManager.OnGameplayCleared += ResetTimer;
    }

    private void OnDisable()
    {
        GameManager.OnNewGame -= GameStart;
        GameManager.OnPaused -= HandlePaused;
        GameManager.OnResumed -= HandleResumed;
        GameManager.OnGameOver -= StopTimer;
        GameManager.OnGameplayCleared -= ResetTimer;
    }

    private void HandlePaused() => SetFrozen(this, true);
    private void HandleResumed() => SetFrozen(this, false);

    private void Start()
    {
        // Play 버튼으로 GameManager.NewGame() -> GameStart()가 호출되기 전까지는 대기 상태로 초기화만 수행
        if (!IsRunning)
        {
            CurrentTime = initialTime;
            ElapsedTime = 0f;
            UpdateTimerUI();
        }
    }

    private void Update()
    {
        if (!IsRunning) return;

        // 매 프레임 경과 시간 누적 및 남은 시간 감소 (정지 버프 중에는 남은 시간 감소 중단)
        ElapsedTime += Time.deltaTime;
        if (IsFrozen) return;

        CurrentTime -= Time.deltaTime;

        // 0초 이하가 되면 게임 오버 처리
        if (CurrentTime <= 0f)
        {
            CurrentTime = 0f;
            IsRunning = false;
            UpdateTimerUI();

            // GameManager의 GameOver() 함수 호출
            if (GameManager.Instance != null)
            {
                GameManager.Instance.GameOver();
            }
            return;
        }

        // 실시간 UI 갱신
        UpdateTimerUI();
    }

    /// <summary>
    /// 시간을 추가합니다 (예: 타일 합체 보너스 시간 부여 등).
    /// </summary>
    /// <param name="t">추가할 시간(초)</param>
    public void AddTime(float t)
    {
        if (!IsRunning) return;

        CurrentTime += t;
        UpdateTimerUI();
    }

    /// <summary>
    /// 게임 시작 및 새 게임 시 60초로 재설정하고 타이머를 가동합니다.
    /// GameManager의 NewGame() 함수에서 호출됩니다.
    /// </summary>
    public void GameStart()
    {
        freezeSources.Clear();
        CurrentTime = initialTime;
        ElapsedTime = 0f;
        IsRunning = true;
        UpdateTimerUI();
    }

    /// <summary>
    /// 타이머를 멈춥니다 (게임 오버 시 등).
    /// </summary>
    public void StopTimer()
    {
        freezeSources.Clear();
        IsRunning = false;
    }

    /// <summary>
    /// 타이머를 멈추고 초기 시간(60초) 및 UI 상태로 되돌립니다 (메인 메뉴 복귀 시).
    /// </summary>
    public void ResetTimer()
    {
        StopTimer();
        CurrentTime = initialTime;
        ElapsedTime = 0f;
        UpdateTimerUI();
    }

    /// <summary>
    /// 특정 소스(어빌리티)의 타이머 정지 상태를 설정합니다.
    /// 정지 중에도 AddTime() 보너스 시간 추가는 정상 동작합니다.
    /// </summary>
    public void SetFrozen(object source, bool frozen)
    {
        if (source == null) return;
        if (frozen) freezeSources.Add(source);
        else freezeSources.Remove(source);
    }

    /// <summary>
    /// 남은 시간을 UI 텍스트에 갱신합니다.
    /// timerText가 연결되어 있을 때만 실행됩니다.
    /// </summary>
    private void UpdateTimerUI()
    {
        if (timerText != null)
        {
            // 남은 시간을 올림 정수로 깔끔하게 표시 (예: 60, 59, 58... 0)
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, CurrentTime));
            timerText.text = seconds.ToString();
        }

        if (timeBarFill != null)
        {
            timeBarFill.fillAmount = Mathf.Clamp01(CurrentTime / initialTime);
        }
    }
}
