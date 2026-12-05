using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 게임의 전체적인 흐름과 상태(점수, 최고점수, 게임 시작, 게임 오버 등)를 총괄하는 관리자 클래스입니다.
/// 싱글톤(Singleton) 패턴을 사용하여 어디서든 GameManager.Instance를 통해 접근할 수 있습니다.
/// </summary>
[DefaultExecutionOrder(-1)]// 다른 일반 스크립트보다 Awake 먼저 실행 위해 우선순위 높임
public class GameManager : MonoBehaviour
{
    /// <summary>
    /// 전역에서 접근 가능한 유일한 GameManager 인스턴스 (싱글톤)
    /// </summary>
    public static GameManager Instance { get; private set; }

    [Header("참조 컴포넌트")]
    [Tooltip("게임 보드를 제어하는 TileBoard 컴포넌트")]
    [SerializeField] private TileBoard board;

    [Tooltip("게임 오버 시 나타날 UI 화면 (ABCityUI > GameOverScreen)")]
    [SerializeField] private GameOverScreenUI gameOverScreen;

    [Tooltip("일시정지 시 나타날 UI 화면 (ABCityUI > PauseScreen)")]
    [SerializeField] private PauseScreenUI pauseScreen;

    [Tooltip("기록을 저장하고 표시할 UI 화면 (ABCityUI > RecordsScreen)")]
    [SerializeField] private RecordsScreenUI recordsScreen;

    [Tooltip("현재 점수를 표시하는 텍스트 UI")]
    [SerializeField] private TextMeshProUGUI scoreText;

    [Tooltip("최고 점수를 표시하는 텍스트 UI")]
    [SerializeField] private TextMeshProUGUI hiscoreText;

    [Tooltip("Undo 어빌리티 컴포넌트")]
    [SerializeField] private UndoAbility undoAbility;

    [Tooltip("Swap 어빌리티 컴포넌트")]
    [SerializeField] private TileSwapAbility swapAbility;

    [Tooltip("Tp 어빌리티 컴포넌트")]
    [SerializeField] private TileTpAbility tpAbility;

    [Tooltip("Bomb 어빌리티 컴포넌트")]
    [SerializeField] private BombAbility bombAbility;

    [Tooltip("Erase 어빌리티 컴포넌트")]
    [SerializeField] private EraseAbility eraseAbility;

    [Tooltip("Rotate 어빌리티 컴포넌트")]
    [SerializeField] private RotateAbility rotateAbility;

    [Tooltip("장착된 스킬을 슬롯에 배치 및 초기화하는 AbilitySlotManager (비어있으면 자동 탐색)")]
    [SerializeField] private AbilitySlotManager abilitySlotManager;

    /// <summary>
    /// 현재 게임의 획득 점수입니다.
    /// </summary>
    public int score { get; private set; } = 0;

    /// <summary>
    /// 게임 오버 중복 호출 방지 플래그입니다.
    /// </summary>
    private bool isGameOver = false;

    /// <summary>
    /// 일시정지 상태 플래그입니다.
    /// </summary>
    public bool IsPaused => isPaused;
    private bool isPaused = false;
    private bool wasBoardEnabledBeforePause = true;

    /// <summary>
    /// 점수 2배 버프를 활성화한 소스 목록 (Berserk, Goldentime 등)
    /// </summary>
    private readonly HashSet<object> doubleScoreSources = new HashSet<object>();

    /// <summary>
    /// 현재 점수 배율 (버프 활성 시 2배, 기본 1배)
    /// </summary>
    public int ScoreMultiplier => doubleScoreSources.Count > 0 ? 2 : 1;

    /// <summary>
    /// 싱글톤 패턴 초기화: 씬에 단 하나의 GameManager만 존재하도록 보장합니다.
    /// </summary>
    private void Awake()
{
    // 모바일 등에서 60 FPS 보장 (vSync가 켜져 있으면 targetFrameRate가 무시될 수 있으므로 vSyncCount = 0 설정)
    QualitySettings.vSyncCount = 0;
    Application.targetFrameRate = 60; // 필요시 120

    // 싱글톤 패턴 초기화
    if (Instance != null) {
        DestroyImmediate(gameObject);
    } else {
        Instance = this;
    }

    if (rotateAbility == null) {
        rotateAbility = FindFirstObjectByType<RotateAbility>(FindObjectsInactive.Include);
    }

    if (abilitySlotManager == null) {
        abilitySlotManager = FindFirstObjectByType<AbilitySlotManager>(FindObjectsInactive.Include);
    }

    if (pauseScreen == null) {
        pauseScreen = FindFirstObjectByType<PauseScreenUI>(FindObjectsInactive.Include);
    }
}

    /// <summary>
    /// 게임오브젝트가 파괴될 때 싱글톤 참조를 안전하게 비워줍니다.
    /// </summary>
    private void OnDestroy()
    {
        Time.timeScale = 1f;
        if (Instance == this) {
            Instance = null;
        }
    }

    /// <summary>
    /// 첫 프레임 업데이트 전에 호출됩니다.
    /// 타이틀 화면의 Play 버튼으로 NewGame()이 호출되기 전까지는 보드와 타이머를 대기 상태로 둡니다.
    /// </summary>
    private void Start()
    {
        if (board != null) {
            board.enabled = false;
        }

        if (gameOverScreen != null) {
            gameOverScreen.Hide();
        }

        if (pauseScreen != null) {
            pauseScreen.Hide();
        }

        if (Timer.Instance != null) {
            Timer.Instance.StopTimer();
        }
    }

    /// <summary>
    /// 새 게임을 초기화하고 시작합니다 (재시작 버튼 클릭 시에도 호출 가능).
    /// </summary>
    public void NewGame()
    {
        isGameOver = false;
        isPaused = false;
        Time.timeScale = 1f;
        doubleScoreSources.Clear();

        // 1. 점수를 0으로 리셋하고, 저장된 최고 점수를 불러와 UI에 표시합니다.
        SetScore(0);
        hiscoreText.text = LoadHiscore().ToString();

        // 2. 게임 오버 및 일시정지 UI 창을 숨깁니다.
        if (gameOverScreen != null) {
            gameOverScreen.Hide();
        }

        if (pauseScreen != null) {
            pauseScreen.Hide();
        }

        // 3. 보드를 초기화하고 시작 타일 2개를 생성한 뒤 입력을 활성화합니다.
        board.ClearBoard();
        board.CreateTile();
        board.CreateTile();
        board.enabled = true;

        //타이머를 초기화합니다.
        if (Timer.Instance != null) {
            Timer.Instance.GameStart();
        }

        // 이전 보드 기록을 초기화합니다.
        if (BoardHistoryManager.Instance != null) {
            BoardHistoryManager.Instance.ClearHistory();
        }

        // 되돌리기 횟수를 초기화합니다.
        if (undoAbility != null) {
            undoAbility.ResetUndoCount();
        }

        // 지우기 어빌리티 횟수를 초기화합니다.
        if (eraseAbility != null) {
            eraseAbility.ResetEraseCount();
        }

        // 장착된 스킬을 SkillTab 순서대로 슬롯에 배치하고 사용 횟수를 초기화합니다.
        if (abilitySlotManager != null) {
            abilitySlotManager.ResetEquippedAbilities();
        } else {
            if (swapAbility != null) swapAbility.ResetSwapCount();
            if (tpAbility != null) tpAbility.ResetTpCount();
            if (bombAbility != null) bombAbility.ResetBombCount();
            if (rotateAbility != null) rotateAbility.ResetRotateCount();
        }

        // 배경음악(BGM)을 무작위로 재생합니다.
        if (AudioManager.Instance != null) {
            AudioManager.Instance.PlayRandomBGM();
        }
    }

    /// <summary>
    /// 게임을 일시정지하고 타이머를 정지한 뒤 PauseScreen을 표시합니다.
    /// (Canvas > OtherUI > Pause 버튼 클릭 시 호출)
    /// </summary>
    public void PauseGame()
    {
        if (isGameOver || isPaused) return;
        if (Timer.Instance != null && !Timer.Instance.IsRunning) return;

        isPaused = true;
        wasBoardEnabledBeforePause = board != null && board.enabled;

        if (board != null) {
            board.enabled = false;
        }

        if (Timer.Instance != null) {
            Timer.Instance.SetFrozen(this, true);
        }

        Time.timeScale = 0f;

        if (pauseScreen != null) {
            pauseScreen.Show();
        }
    }

    /// <summary>
    /// 일시정지 상태를 해제하고 진행 중이던 게임으로 복귀합니다.
    /// (PauseScreen > ResumeButton 클릭 시 호출)
    /// </summary>
    public void ResumeGame()
    {
        if (!isPaused) return;

        isPaused = false;
        Time.timeScale = 1f;

        if (Timer.Instance != null) {
            Timer.Instance.SetFrozen(this, false);
        }

        if (pauseScreen != null) {
            pauseScreen.Hide();
        }

        if (board != null && !isGameOver) {
            board.enabled = wasBoardEnabledBeforePause;
        }
    }

    /// <summary>
    /// 더 이상 타일을 움직일 수 없을 때 호출되는 게임 오버 처리 함수입니다.
    /// </summary>
    public void GameOver()
    {
        if (isGameOver) return;
        isGameOver = true;
        isPaused = false;
        Time.timeScale = 1f;
        doubleScoreSources.Clear();

        // 보드의 타일 조작 입력을 비활성화합니다.
        board.enabled = false;

        // 타이머 정지
        if (Timer.Instance != null) {
            Timer.Instance.StopTimer();
        }

        // 획득 점수의 1/10만큼 코인 지급
        int earnedCoins = score / 10;
        if (earnedCoins > 0) {
            SaveData.Current.coin += earnedCoins;
            SaveData.Save();
        }

        // 기록 화면에 점수, 플레이 시간, 레벨 저장
        if (recordsScreen != null) {
            float playTime = Timer.Instance != null ? Timer.Instance.ElapsedTime : 0f;
            int level = Level.Instance != null ? Level.Instance.CalculateLevel(score) : 0;
            recordsScreen.AddRecord(score, playTime, level);
        }

        // 게임 오버 UI에 점수를 설정하고 표시합니다.
        if (gameOverScreen != null) {
            gameOverScreen.SetScore(score);
            gameOverScreen.Show();
        }

        // 게임 오버 시 BGM 정지
        if (AudioManager.Instance != null) {
            AudioManager.Instance.StopBGM();
        }
    }

    /// <summary>
    /// 타일이 합쳐졌을 때 점수를 가산하는 함수입니다.
    /// 점수 2배 버프(Berserk, Goldentime)가 활성화되어 있으면 2배로 적용됩니다.
    /// </summary>
    /// <param name="points">추가할 기본 점수 (새로 합쳐진 타일의 숫자)</param>
    public void IncreaseScore(int points)
    {
        SetScore(score + points * ScoreMultiplier);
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
    /// 점수를 갱신하고 점수 UI 텍스트를 업데이트하며, 최고 점수 갱신 여부를 체크합니다.
    /// </summary>
    /// <param name="score">설정할 새 점수</param>
    public void SetScore(int score)
    {
        this.score = score;
        scoreText.text = score.ToString();

        SaveHiscore();
    }

    /// <summary>
    /// 현재 점수가 최고 점수보다 높다면 Unity의 PlayerPrefs를 이용해 로컬 저장소에 최고 점수를 저장합니다.
    /// </summary>
    private void SaveHiscore()
    {
        int hiscore = LoadHiscore();

        if (score > hiscore) {
            PlayerPrefs.SetInt("hiscore", score);
        }
    }

    /// <summary>
    /// 기기 저장소(PlayerPrefs)에 저장된 이전 최고 점수를 불러옵니다.
    /// 저장된 값이 없으면 기본값 0을 반환합니다.
    /// </summary>
    /// <returns>불러온 최고 점수</returns>
    private int LoadHiscore()
    {
        return PlayerPrefs.GetInt("hiscore", 0);
    }
}
