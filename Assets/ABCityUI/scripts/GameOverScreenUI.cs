using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// 게임오버 후 다시 하기 화면
public class GameOverScreenUI : MonoBehaviour
{
    [Header("점수")]
    [SerializeField] private TextMeshProUGUI scoreText;

    [Header("버튼")]
    [SerializeField] private Button retryButton;
    [SerializeField] private Button recordsButton;
    [SerializeField] private Button shopButton;
    [SerializeField] private Button quitButton;

    [Header("외부 연결 (인스펙터에서 연결)")]
    public UnityEvent onRetry;        // 새 게임 시작 (나중에 GameManager.NewGame 연결)
    public UnityEvent onOpenRecords;  // 기록 화면 열기
    public UnityEvent onOpenShop;     // 상점 화면 열기

    private void Awake()
    {
        retryButton.onClick.AddListener(OnClickRetry);
        recordsButton.onClick.AddListener(OnClickRecords);
        shopButton.onClick.AddListener(OnClickShop);
        quitButton.onClick.AddListener(OnClickQuit);
    }

    private void OnDestroy()
    {
        retryButton.onClick.RemoveListener(OnClickRetry);
        recordsButton.onClick.RemoveListener(OnClickRecords);
        shopButton.onClick.RemoveListener(OnClickShop);
        quitButton.onClick.RemoveListener(OnClickQuit);
    }

    public void Show() => gameObject.SetActive(true);
    public void Hide() => gameObject.SetActive(false);

    // 본게임 연결용: 게임오버 시 SetScore → Show 순서로 호출
    public void SetScore(int score)
    {
        scoreText.text = score.ToString("000000");  // 기록 화면과 같은 6자리
    }

    private void OnClickRetry()
    {
        Hide();
        onRetry?.Invoke();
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
