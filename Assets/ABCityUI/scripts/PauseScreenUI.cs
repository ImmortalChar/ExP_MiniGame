using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// 일시정지 화면 (ABCityUI > PauseScreen)
public class PauseScreenUI : MonoBehaviour
{
    [Header("버튼")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button mainMenuButton;

    [Header("외부 연결 (인스펙터에서 연결)")]
    public UnityEvent onResume;    // 진행 중이던 게임으로 복귀 (GameManager.ResumeGame)
    public UnityEvent onNewGame;   // 새 게임 시작 (GameManager.NewGame)
    public UnityEvent onMainMenu;  // 타이틀 화면으로 돌아가기 (TitleScreenUI.Show)

    private void Awake()
    {
        if (resumeButton != null) resumeButton.onClick.AddListener(OnClickResume);
        if (newGameButton != null) newGameButton.onClick.AddListener(OnClickNewGame);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnClickMainMenu);
    }

    private void OnDestroy()
    {
        if (resumeButton != null) resumeButton.onClick.RemoveListener(OnClickResume);
        if (newGameButton != null) newGameButton.onClick.RemoveListener(OnClickNewGame);
        if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(OnClickMainMenu);
    }

    public void Show() => gameObject.SetActive(true);
    public void Hide() => gameObject.SetActive(false);

    private void OnClickResume()
    {
        Hide();
        onResume?.Invoke();
    }

    private void OnClickNewGame()
    {
        Hide();
        onNewGame?.Invoke();
    }

    private void OnClickMainMenu()
    {
        Time.timeScale = 1f;
        Hide();
        onMainMenu?.Invoke();
    }
}
