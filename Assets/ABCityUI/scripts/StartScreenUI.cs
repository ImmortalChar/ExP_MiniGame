using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 앱 시작 화면: 프레임 반복 재생 + 아무 곳이나 터치하면 페이드아웃 후 다음 화면
// 이 오브젝트(또는 자식)에 화면 전체를 덮는 Image(Raycast Target 켬)가 있어야 터치를 받음
public class StartScreenUI : MonoBehaviour, IPointerClickHandler
{
    [Header("애니메이션")]
    [SerializeField] private Image targetImage;
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float fps = 6f;

    [Header("페이드아웃")]
    [SerializeField] private float fadeDuration = 0.4f;

    [Header("터치 효과음")]
    [SerializeField] private AudioClip touchSound;

    [Header("외부 연결 (인스펙터에서 연결)")]
    public UnityEvent onStart;  // 타이틀 메뉴 열기

    private float startTime;
    private bool isLeaving;  // 페이드 중 중복 터치 방지

    private void OnEnable()
    {
        startTime = Time.unscaledTime;  // 켜질 때마다 첫 프레임부터
        isLeaving = false;
        SetAlpha(1f);
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0) return;

        int index = (int)((Time.unscaledTime - startTime) * fps) % frames.Length;
        targetImage.sprite = frames[index];
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (isLeaving) return;
        isLeaving = true;

        if (UIAudio.Instance != null) UIAudio.Instance.PlaySfx(touchSound);
        StartCoroutine(FadeOutAndStart());
    }

    // 이미지만 투명하게 → 뒤의 검은 바탕이 드러나며 어두워짐
    private IEnumerator FadeOutAndStart()
    {
        float time = 0f;
        while (time < fadeDuration)
        {
            time += Time.unscaledDeltaTime;
            SetAlpha(1f - time / fadeDuration);
            yield return null;
        }

        Hide();
        onStart?.Invoke();
    }

    private void SetAlpha(float alpha)
    {
        Color color = targetImage.color;
        color.a = Mathf.Clamp01(alpha);
        targetImage.color = color;
    }

    public void Show() => gameObject.SetActive(true);
    public void Hide() => gameObject.SetActive(false);
}
