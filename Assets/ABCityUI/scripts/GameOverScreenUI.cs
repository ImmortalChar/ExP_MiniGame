using System.Collections;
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
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button recordsButton;
    [SerializeField] private Button shopButton;
    [SerializeField] private Button quitButton;

    [Header("페이드 인")]
    [SerializeField] private float fadeDelay = 0f;
    [SerializeField] private float fadeDuration = 0.6f;

    [Header("효과음")]
    [SerializeField] private AudioClip gameOverSound;

    [Header("외부 연결 (인스펙터에서 연결)")]
    public UnityEvent onRetry;        // 새 게임 시작 (나중에 GameManager.NewGame 연결)
    public UnityEvent onMainMenu;     // 타이틀 화면으로 돌아가기 (GameManager.ReturnToMainMenu → TitleScreenUI.Show)
    public UnityEvent onOpenRecords;  // 기록 화면 열기
    public UnityEvent onOpenShop;     // 상점 화면 열기

    private CanvasGroup canvasGroup;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        if (retryButton != null) retryButton.onClick.AddListener(OnClickRetry);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnClickMainMenu);
        if (recordsButton != null) recordsButton.onClick.AddListener(OnClickRecords);
        if (shopButton != null) shopButton.onClick.AddListener(OnClickShop);
        if (quitButton != null) quitButton.onClick.AddListener(OnClickQuit);
    }

    private void OnDestroy()
    {
        if (retryButton != null) retryButton.onClick.RemoveListener(OnClickRetry);
        if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(OnClickMainMenu);
        if (recordsButton != null) recordsButton.onClick.RemoveListener(OnClickRecords);
        if (shopButton != null) shopButton.onClick.RemoveListener(OnClickShop);
        if (quitButton != null) quitButton.onClick.RemoveListener(OnClickQuit);
    }

    private void EnsureCanvasGroup()
    {
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }

    public void Show()
    {
        gameObject.SetActive(true);
        EnsureCanvasGroup();

        if (gameOverSound != null && UIAudio.Instance != null)
        {
            UIAudio.Instance.PlaySfx(gameOverSound);
        }

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
        fadeCoroutine = StartCoroutine(FadeIn());
    }

    public void Hide()
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }
        gameObject.SetActive(false);
    }

    private IEnumerator FadeIn()
    {
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = true;

        if (fadeDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(fadeDelay);
        }

        if (fadeDuration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Clamp01(elapsed / fadeDuration);
                yield return null;
            }
        }

        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        fadeCoroutine = null;
    }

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

    private void OnClickMainMenu()
    {
        Time.timeScale = 1f;
        Hide();
        onMainMenu?.Invoke();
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
