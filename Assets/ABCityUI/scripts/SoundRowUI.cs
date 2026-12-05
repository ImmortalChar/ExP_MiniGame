using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Sound 탭의 한 줄 (BGM 또는 축 소리): ◆ 적용 표시, 이름, 볼륨 슬라이더, 적용 버튼
public class SoundRowUI : MonoBehaviour
{
    public enum Kind { Bgm, Switch }

    [SerializeField] private Image appliedMark;  // 선택: 적용된 줄만 보임 (비워도 됨)
    [SerializeField] private Image icon;         // 축 키캡 (BGM 줄은 꺼서 이름이 왼쪽으로 붙음)
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Button applyButton;

    public Kind RowKind { get; private set; }
    public int Index { get; private set; }

    private Action onApplied;

    public void Setup(Kind kind, int index, string displayName, Sprite iconSprite, Action onApplied)
    {
        RowKind = kind;
        Index = index;
        this.onApplied = onApplied;

        nameText.text = displayName;
        if (icon != null)
        {
            icon.sprite = iconSprite;
            icon.gameObject.SetActive(iconSprite != null);  // 꺼야 가로 정렬에서 자리가 빠짐
        }

        // 저장된 볼륨으로 시작 (이벤트 없이)
        var volumes = kind == Kind.Bgm ? SaveData.Current.bgmVolumes : SaveData.Current.switchVolumes;
        volumeSlider.SetValueWithoutNotify(SaveData.GetVolume(volumes, index));
        volumeSlider.onValueChanged.RemoveAllListeners();
        volumeSlider.onValueChanged.AddListener(OnVolumeChanged);

        // 슬라이더 눌림/뗌 감지 (슬라이더 자체에는 이 이벤트가 없음)
        EventTrigger trigger = volumeSlider.GetComponent<EventTrigger>();
        if (trigger == null) trigger = volumeSlider.gameObject.AddComponent<EventTrigger>();
        trigger.triggers.Clear();
        AddTrigger(trigger, EventTriggerType.PointerDown, OnSliderDown);
        AddTrigger(trigger, EventTriggerType.PointerUp, OnSliderUp);

        // 축 적용 버튼은 PointerDown 시 이전 축 소리가 먼저 나지 않도록 UIClickSound를 끄고,
        // OnClickApply -> UIAudio.ApplySwitch에서 새로 적용한 축 소리를 재생함
        UIClickSound applyClickSound = applyButton.GetComponent<UIClickSound>();
        if (applyClickSound != null)
        {
            applyClickSound.enabled = kind != Kind.Switch;
        }

        applyButton.onClick.RemoveAllListeners();
        applyButton.onClick.AddListener(OnClickApply);
    }

    // 적용된 줄: 버튼 회색(비활성) (+ 표시가 있으면 보임)
    public void Refresh(bool applied)
    {
        if (appliedMark != null) appliedMark.enabled = applied;
        applyButton.interactable = !applied;
    }

    private void OnSliderDown()
    {
        if (UIAudio.Instance == null) return;

        if (RowKind == Kind.Bgm) UIAudio.Instance.PreviewBgm(Index);
        else UIAudio.Instance.PreviewSwitch(Index);
    }

    // 미리 듣기는 탭을 나갈 때 끝남 (SoundTabUI.OnDisable)
    private void OnSliderUp()
    {
        SaveData.Save();  // 드래그 중엔 저장 안 하고 뗄 때 한 번
    }

    private void OnVolumeChanged(float volume)
    {
        if (UIAudio.Instance == null) return;

        if (RowKind == Kind.Bgm) UIAudio.Instance.SetBgmVolume(Index, volume);
        else UIAudio.Instance.SetSwitchVolume(Index, volume);
    }

    private void OnClickApply()
    {
        if (UIAudio.Instance != null)
        {
            if (RowKind == Kind.Bgm) UIAudio.Instance.ApplyBgm(Index);
            else UIAudio.Instance.ApplySwitch(Index);
        }

        onApplied?.Invoke();  // 탭 전체 표시 갱신
    }

    private static void AddTrigger(EventTrigger trigger, EventTriggerType type, Action action)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }
}
