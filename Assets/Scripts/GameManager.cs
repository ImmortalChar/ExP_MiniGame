using System;
using UnityEngine;

/// <summary>
/// 게임의 현재 진행 상태를 나타내는 열거형입니다.
/// </summary>
public enum GameState
{
    MainMenu,
    Playing,
    Paused,
    GameOver
}

/// <summary>
/// 게임의 전체적인 흐름과 상태 전환(시작, 일시정지, 재개, 게임 오버, 메인 메뉴 복귀)을 총괄하는 매니저입니다.
/// 점수 관리(ScoreManager), 결과 정산(GameResultHandler), 타이머, 오디오, 어빌리티 등은
/// GameManager의 라이프사이클 이벤트를 구독하여 각자의 책임을 처리합니다.
/// </summary>
[DefaultExecutionOrder(-1)] // 다른 일반 스크립트보다 Awake 먼저 실행
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // ───── 게임 라이프사이클 이벤트 (구독자들이 각자의 책임을 처리) ─────
    public static event Action OnNewGame;
    public static event Action OnPaused;
    public static event Action OnResumed;
    public static event Action OnGameOver;
    public static event Action OnReturnedToMainMenu;
    public static event Action OnGameplayCleared;

    [Header("핵심 참조")]
    [Tooltip("게임 보드를 제어하는 TileBoard 컴포넌트")]
    [SerializeField] private TileBoard board;

    [Tooltip("일시정지 시 나타날 UI 화면 (ABCityUI > PauseScreen)")]
    [SerializeField] private PauseScreenUI pauseScreen;

    /// <summary>
    /// 현재 게임 상태입니다.
    /// </summary>
    public GameState CurrentState { get; private set; } = GameState.MainMenu;

    /// <summary>
    /// 일시정지 상태 여부입니다.
    /// </summary>
    public bool IsPaused => CurrentState == GameState.Paused;

    private bool wasBoardEnabledBeforePause = true;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            DestroyImmediate(gameObject);
            return;
        }
        Instance = this;

        if (pauseScreen == null)
        {
            pauseScreen = FindFirstObjectByType<PauseScreenUI>(FindObjectsInactive.Include);
        }
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        CurrentState = GameState.MainMenu;

        if (board != null)
        {
            board.enabled = false;
        }

        if (pauseScreen != null)
        {
            pauseScreen.Hide();
        }
    }

    /// <summary>
    /// 새 게임을 초기화하고 시작합니다 (타이틀 Play / 재시작 버튼 클릭 시 호출).
    /// </summary>
    public void NewGame()
    {
        CurrentState = GameState.Playing;
        Time.timeScale = 1f;

        if (pauseScreen != null)
        {
            pauseScreen.Hide();
        }

        if (board != null)
        {
            board.ClearBoard();
            board.CreateTile();
            board.CreateTile();
            board.enabled = true;
        }

        OnNewGame?.Invoke();
    }

    /// <summary>
    /// 게임을 일시정지하고 PauseScreen을 표시합니다.
    /// (Canvas > OtherUI > Pause 버튼 클릭 시 호출)
    /// </summary>
    public void PauseGame()
    {
        if (CurrentState != GameState.Playing) return;

        CurrentState = GameState.Paused;
        wasBoardEnabledBeforePause = board != null && board.enabled;

        if (board != null)
        {
            board.enabled = false;
        }

        Time.timeScale = 0f;

        if (pauseScreen != null)
        {
            pauseScreen.Show();
        }

        OnPaused?.Invoke();
    }

    /// <summary>
    /// 일시정지 상태를 해제하고 진행 중이던 게임으로 복귀합니다.
    /// (PauseScreen > ResumeButton 클릭 시 호출)
    /// </summary>
    public void ResumeGame()
    {
        if (CurrentState != GameState.Paused) return;

        CurrentState = GameState.Playing;
        Time.timeScale = 1f;

        if (pauseScreen != null)
        {
            pauseScreen.Hide();
        }

        if (board != null)
        {
            board.enabled = wasBoardEnabledBeforePause;
        }

        OnResumed?.Invoke();
    }

    /// <summary>
    /// 더 이상 타일을 움직일 수 없거나 시간이 만료되었을 때 호출되는 게임 오버 처리 함수입니다.
    /// 결과 정산(OnGameOver) 완료 직후 게임 화면을 즉시 비웁니다.
    /// </summary>
    public void GameOver()
    {
        if (CurrentState == GameState.GameOver) return;

        CurrentState = GameState.GameOver;
        Time.timeScale = 1f;

        if (board != null)
        {
            board.enabled = false;
        }

        // 1. 최종 점수/시간 기준으로 코인 지급, 기록 저장, 게임오버 UI 표시 먼저 수행
        OnGameOver?.Invoke();

        // 2. 정산 완료 직후 보드 및 플레이 HUD 즉시 비우기
        ClearGameplayView();
    }

    /// <summary>
    /// 진행 중이던 게임을 정리하고 메인 메뉴(타이틀 화면) 복귀 준비 상태로 초기화합니다.
    /// (PauseScreen / GameOverScreen > MainmenuButton 클릭 시 호출)
    /// </summary>
    public void ReturnToMainMenu()
    {
        CurrentState = GameState.MainMenu;
        Time.timeScale = 1f;

        if (pauseScreen != null)
        {
            pauseScreen.Hide();
        }

        ClearGameplayView();
        OnReturnedToMainMenu?.Invoke();
    }

    /// <summary>
    /// 보드의 타일을 모두 제거하고 입력을 비활성화한 뒤, 점수/타이머/히스토리 등 플레이 화면 초기화를 알립니다.
    /// </summary>
    private void ClearGameplayView()
    {
        if (board != null)
        {
            board.ClearBoard();
            board.enabled = false;
        }

        OnGameplayCleared?.Invoke();
    }
}
