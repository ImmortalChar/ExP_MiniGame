using System.Collections.Generic;
using UnityEngine;

// 상점 Sound 탭: UIAudio 목록으로 BGM 줄 / 축 줄 생성, 적용 표시 갱신
public class SoundTabUI : MonoBehaviour
{
    [SerializeField] private SoundRowUI rowPrefab;
    [SerializeField] private Transform bgmParent;     // BGM 줄이 들어갈 곳 (Vertical Layout Group 권장)
    [SerializeField] private Transform switchParent;  // 축 줄이 들어갈 곳
    [SerializeField] private Sprite[] switchIcons;    // 적축, 청축, 흑축 순서

    private readonly List<SoundRowUI> rows = new List<SoundRowUI>();
    private bool built;

    private void OnEnable()
    {
        if (!built) Build();
        RefreshAll();
    }

    // 탭을 나가면(탭 전환, BACK) 미리 듣기 끝 → 적용된 BGM으로
    private void OnDisable()
    {
        if (UIAudio.Instance != null) UIAudio.Instance.EndPreview();
    }

    private void Build()
    {
        if (UIAudio.Instance == null)
        {
            return;
        }

        var bgms = UIAudio.Instance.Bgms;
        for (int i = 0; i < bgms.Length; i++)
        {
            SoundRowUI row = Instantiate(rowPrefab, bgmParent);
            row.Setup(SoundRowUI.Kind.Bgm, i, bgms[i].displayName, null, RefreshAll);
            rows.Add(row);
        }

        var switches = UIAudio.Instance.Switches;
        for (int i = 0; i < switches.Length; i++)
        {
            Sprite icon = switchIcons != null && i < switchIcons.Length ? switchIcons[i] : null;
            SoundRowUI row = Instantiate(rowPrefab, switchParent);
            row.Setup(SoundRowUI.Kind.Switch, i, switches[i].displayName, icon, RefreshAll);
            rows.Add(row);
        }

        built = true;
    }

    // 적용된 줄만 ◆ + 버튼 회색
    public void RefreshAll()
    {
        if (UIAudio.Instance == null) return;

        int bgmIndex = ClampIndex(SaveData.Current.bgmIndex, UIAudio.Instance.Bgms.Length);
        int switchIndex = ClampIndex(SaveData.Current.switchIndex, UIAudio.Instance.Switches.Length);

        foreach (SoundRowUI row in rows)
        {
            int applied = row.RowKind == SoundRowUI.Kind.Bgm ? bgmIndex : switchIndex;
            row.Refresh(row.Index == applied);
        }
    }

    // 저장된 번호가 범위를 벗어나면 가까운 값으로 (UIAudio와 같은 규칙)
    private static int ClampIndex(int index, int count)
    {
        return count == 0 ? -1 : Mathf.Clamp(index, 0, count - 1);
    }
}
