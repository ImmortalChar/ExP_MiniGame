using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class TitleScreenUI : MonoBehaviour
{
    // FormerlySerializedAs: 이름 변경 전 인스펙터 연결 유지
    [Header("버튼")]
    [SerializeField] private Button startButton;
    [FormerlySerializedAs("itemButton")]
    [SerializeField] private Button shopButton;
    [FormerlySerializedAs("settingButton")]
    [SerializeField] private Button recordsButton;
    [SerializeField] private Button quitButton;

    [Header("페이드")]
    [SerializeField] private float fadeDuration = 0.5f;

    [Header("외부 연결 (인스펙터에서 연결)")]
    public UnityEvent onStartGame;  // 메인게임 시작
    [FormerlySerializedAs("onOpenItem")]
    public UnityEvent onOpenShop;     // 상점 화면 열기
    [FormerlySerializedAs("onOpenSetting")]
    public UnityEvent onOpenRecords;  // 기록 화면 열기

    private CanvasGroup canvasGroup;

    private void Awake()
    {
        // 투명도 조절용, 없으면 자동 추가
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

        startButton.onClick.AddListener(OnClickStart);
        shopButton.onClick.AddListener(OnClickShop);
        recordsButton.onClick.AddListener(OnClickRecords);
        quitButton.onClick.AddListener(OnClickQuit);
    }

    private void OnEnable()
    {
        if (UIAudio.Instance != null)
        {
            UIAudio.Instance.PlayMenuBgm();
        }
    }

    private void OnDestroy()
    {
        startButton.onClick.RemoveListener(OnClickStart);
        shopButton.onClick.RemoveListener(OnClickShop);
        recordsButton.onClick.RemoveListener(OnClickRecords);
        quitButton.onClick.RemoveListener(OnClickQuit);
    }

    public void Show()
    {
        gameObject.SetActive(true);
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
    }

    public void Hide() => gameObject.SetActive(false);

    private void OnClickStart()
    {
        StartCoroutine(FadeOutAndStart());
    }

    private IEnumerator FadeOutAndStart()
    {
        canvasGroup.interactable = false;  // 페이드 중 중복 터치 방지

        float time = 0f;
        while (time < fadeDuration)
        {
            time += Time.unscaledDeltaTime;
            canvasGroup.alpha = 1f - time / fadeDuration;
            yield return null;
        }

        canvasGroup.alpha = 0f;
        Hide();

        onStartGame?.Invoke();
    }

    private void OnClickShop()
    {
        onOpenShop?.Invoke();
    }

    private void OnClickRecords()
    {
        onOpenRecords?.Invoke();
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
