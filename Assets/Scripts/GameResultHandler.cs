using UnityEngine;

/// <summary>
/// 게임오버 시 결과 정산(코인 보상 지급, 최고 기록 저장, 게임오버 화면 표시)을 전담하는 컴포넌트입니다.
/// GameManager의 라이프사이클 이벤트를 구독하여 동작합니다.
/// </summary>
public class GameResultHandler : MonoBehaviour
{
    [Header("UI 참조")]
    [Tooltip("게임 오버 시 나타날 UI 화면 (ABCityUI > GameOverScreen)")]
    [SerializeField] private GameOverScreenUI gameOverScreen;

    [Tooltip("기록을 저장하고 표시할 UI 화면 (ABCityUI > RecordsScreen)")]
    [SerializeField] private RecordsScreenUI recordsScreen;

    [Header("보상 설정")]
    [Tooltip("코인 1개를 얻기 위해 필요한 점수 (기본: 10점당 1코인)")]
    [SerializeField] private int scorePerCoin = 10;

    private void Start()
    {
        if (gameOverScreen != null)
        {
            gameOverScreen.Hide();
        }
    }

    private void OnEnable()
    {
        GameManager.OnNewGame += HandleHideGameOver;
        GameManager.OnReturnedToMainMenu += HandleHideGameOver;
        GameManager.OnGameOver += HandleGameOver;
    }

    private void OnDisable()
    {
        GameManager.OnNewGame -= HandleHideGameOver;
        GameManager.OnReturnedToMainMenu -= HandleHideGameOver;
        GameManager.OnGameOver -= HandleGameOver;
    }

    private void HandleHideGameOver()
    {
        if (gameOverScreen != null)
        {
            gameOverScreen.Hide();
        }
    }

    private void HandleGameOver()
    {
        int finalScore = ScoreManager.Instance != null ? ScoreManager.Instance.Score : 0;

        // 1. 획득 점수 비례 코인 지급
        if (scorePerCoin > 0)
        {
            int earnedCoins = finalScore / scorePerCoin;
            if (earnedCoins > 0)
            {
                SaveData.Current.coin += earnedCoins;
                SaveData.Save();
            }
        }

        // 2. 기록 화면에 점수, 플레이 시간, 레벨 저장
        if (recordsScreen != null)
        {
            float playTime = Timer.Instance != null ? Timer.Instance.ElapsedTime : 0f;
            int level = Level.Instance != null ? Level.Instance.CalculateLevel(finalScore) : 0;
            recordsScreen.AddRecord(finalScore, playTime, level);
        }

        // 3. 게임 오버 UI에 점수를 설정하고 표시
        if (gameOverScreen != null)
        {
            gameOverScreen.SetScore(finalScore);
            gameOverScreen.Show();
        }
    }
}
