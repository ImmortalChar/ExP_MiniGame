using System;
using UnityEngine;

// UI 소리 담당: 선택한 BGM 반복 재생, 버튼 클릭음(선택한 축 소리), 미리 듣기
// 선택/볼륨은 SaveData에 저장됨
public class UIAudio : MonoBehaviour
{
    public static UIAudio Instance { get; private set; }

    [Serializable]
    public class SoundEntry
    {
        public string displayName;
        public AudioClip clip;
    }

    [Header("메뉴 BGM (TitleScreen / ItemScreen)")]
    [SerializeField] private AudioClip menuBgmClip;
    [Range(0f, 1f)]
    [SerializeField] private float menuBgmVolume = 1f;

    [Header("게임 내 BGM / 스위치 사운드 (Sound 탭 목록)")]
    [SerializeField] private SoundEntry[] bgms;      // 위에서부터 Sound 탭 순서
    [SerializeField] private SoundEntry[] switches;  // 적축, 청축, 흑축

    public SoundEntry[] Bgms => bgms;
    public SoundEntry[] Switches => switches;

    private AudioSource bgmSource;
    private AudioSource sfxSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ───── BGM ─────

    // 메뉴(TitleScreen, ItemScreen) 전용 BGM 반복 재생 (이미 재생 중이면 이어서)
    public void PlayMenuBgm()
    {
        if (menuBgmClip == null)
        {
            PlaySelectedBgm();
            return;
        }

        bgmSource.volume = menuBgmVolume;
        if (bgmSource.clip == menuBgmClip && bgmSource.isPlaying) return;

        bgmSource.clip = menuBgmClip;
        bgmSource.Play();
    }

    // 게임 내 BGM: SoundTab에서 선택된 BGM 재생 (이미 재생 중이면 볼륨만 맞춤)
    public void PlaySelectedBgm()
    {
        int index = Clamp(SaveData.Current.bgmIndex, bgms);
        if (index < 0) return;

        PlayBgm(index, restart: false);
    }

    public void StopBgm() => bgmSource.Stop();

    // 이미 그 곡이 재생 중이면 이어서 (슬라이더를 여러 번 만져도 처음으로 안 돌아감)
    public void PreviewBgm(int index)
    {
        if (Clamp(index, bgms) != index) return;
        PlayBgm(index, restart: false);
    }

    // 미리 듣기 끝 (ItemScreen 이탈 시) → 메뉴 BGM(BusyMoment)으로 복귀
    public void EndPreview() => PlayMenuBgm();

    public void ApplyBgm(int index)
    {
        SaveData.Current.bgmIndex = index;
        SaveData.Save();
        PlaySelectedBgm();  // ItemScreen을 벗어나기 전까지 선택한 BGM 재생 유지
    }

    public void SetBgmVolume(int index, float volume)
    {
        SaveData.SetVolume(SaveData.Current.bgmVolumes, index, volume);
        if (bgmSource.clip == bgms[index].clip) bgmSource.volume = volume;
    }

    private void PlayBgm(int index, bool restart)
    {
        AudioClip clip = bgms[index].clip;
        bgmSource.volume = SaveData.GetVolume(SaveData.Current.bgmVolumes, index);

        if (!restart && bgmSource.clip == clip && bgmSource.isPlaying) return;

        bgmSource.clip = clip;
        bgmSource.Play();
    }

    // 지정한 효과음 1회 (시작화면 터치 등)
    public void PlaySfx(AudioClip clip)
    {
        if (clip != null) sfxSource.PlayOneShot(clip);
    }

    // ───── 축 소리 ─────

    // 모든 버튼 클릭음
    public void PlayClick()
    {
        int index = Clamp(SaveData.Current.switchIndex, switches);
        if (index >= 0) PlaySwitch(index);
    }

    public void PreviewSwitch(int index)
    {
        if (Clamp(index, switches) == index) PlaySwitch(index);
    }

    public void ApplySwitch(int index)
    {
        SaveData.Current.switchIndex = index;
        SaveData.Save();
        if (Clamp(index, switches) == index) PlaySwitch(index);
    }

    public void SetSwitchVolume(int index, float volume)
    {
        SaveData.SetVolume(SaveData.Current.switchVolumes, index, volume);
    }

    private void PlaySwitch(int index)
    {
        AudioClip clip = switches[index].clip;
        if (clip == null) return;

        sfxSource.PlayOneShot(clip, SaveData.GetVolume(SaveData.Current.switchVolumes, index));
    }

    // 범위 밖이면 가까운 값으로, 목록이 비었으면 -1
    private static int Clamp(int index, SoundEntry[] list)
    {
        if (list == null || list.Length == 0) return -1;
        return Mathf.Clamp(index, 0, list.Length - 1);
    }
}
