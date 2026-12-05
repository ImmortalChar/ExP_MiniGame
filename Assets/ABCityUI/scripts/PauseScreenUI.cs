using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// 일시정지 화면 (ABCityUI > PauseScreen)
public class PauseScreenUI : MonoBehaviour
{
    [Header("버튼")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button recordsButton;
    [SerializeField] private Button shopButton;
    [SerializeField] private Button quitButton;

    [Header("외부 연결 (인스펙터에서 연결)")]
    public UnityEvent onResume;       // 진행 중이던 게임으로 복귀 (GameManager.ResumeGame)
    public UnityEvent onNewGame;      // 새 게임 시작 (GameManager.NewGame)
    public UnityEvent onOpenRecords;  // 기록 화면 열기
    public UnityEvent onOpenShop;     // 상점 화면 열기

    private void Awake()
    {
        if (resumeButton != null) resumeButton.onClick.AddListener(OnClickResume);
        if (newGameButton != null) newGameButton.onClick.AddListener(OnClickNewGame);
        if (recordsButton != null) recordsButton.onClick.AddListener(OnClickRecords);
        if (shopButton != null) shopButton.onClick.AddListener(OnClickShop);
        if (quitButton != null) quitButton.onClick.AddListener(OnClickQuit);
    }

    private void OnDestroy()
    {
        if (resumeButton != null) resumeButton.onClick.RemoveListener(OnClickResume);
        if (newGameButton != null) newGameButton.onClick.RemoveListener(OnClickNewGame);
        if (recordsButton != null) recordsButton.onClick.RemoveListener(OnClickRecords);
        if (shopButton != null) shopButton.onClick.RemoveListener(OnClickShop);
        if (quitButton != null) quitButton.onClick.RemoveListener(OnClickQuit);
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

    private void OnClickRecords()
    {
        onOpenRecords?.Invoke();
    }

    private void OnClickShop()
    {
        onOpenShop?.Invoke();
    }

    private void OnClickQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;  // 에디터에서는 플레이 모드 종료
#else
        Application.Quit();  // 안드로이드 앱 종료
#endif
    }
}
