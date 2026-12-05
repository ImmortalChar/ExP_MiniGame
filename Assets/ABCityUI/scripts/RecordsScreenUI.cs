using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// 기록 화면: 저장된 기록 중 상위 5개 (순위 / 점수 / 플레이 시간 / 레벨)
public class RecordsScreenUI : MonoBehaviour
{
    [Serializable]
    public class RecordEntry
    {
        public int score;
        public float playTime;  // 초
        public int level;
    }

    [Serializable]
    public class RowTexts
    {
        public TextMeshProUGUI rank;
        public TextMeshProUGUI score;
        public TextMeshProUGUI time;
        public TextMeshProUGUI level;
    }

    [Header("UI")]
    [SerializeField] private RowTexts[] rows;  // 5줄
    [SerializeField] private Button backButton;

    [Header("색상")]
    [SerializeField] private Color firstColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color normalColor = new Color(0.55f, 1f, 0.35f);

    [Header("외부 연결 (인스펙터에서 연결)")]
    public UnityEvent onBack;  // 타이틀로 돌아가기

    private const int MaxRecords = 5;
    private const string Empty = "----";

    private void Awake()
    {
        backButton.onClick.AddListener(OnClickBack);
    }

    private void OnDestroy()
    {
        backButton.onClick.RemoveListener(OnClickBack);
    }

    private void OnEnable()
    {
        Refresh();
    }

    public void Show() => gameObject.SetActive(true);
    public void Hide() => gameObject.SetActive(false);

    // 본게임 연결용: 게임오버 때 호출 → 상위 5개만 남기고 저장
    public void AddRecord(int score, float playTime, int level)
    {
        List<RecordEntry> records = SaveData.Current.records;
        records.Add(new RecordEntry { score = score, playTime = playTime, level = level });

        records.Sort((a, b) => b.score.CompareTo(a.score));  // 점수 높은 순
        if (records.Count > MaxRecords) records.RemoveRange(MaxRecords, records.Count - MaxRecords);

        SaveData.Save();

        if (gameObject.activeInHierarchy) Refresh();
    }

    private void Refresh()
    {
        List<RecordEntry> top = SaveData.Current.records
            .OrderByDescending(r => r.score).Take(rows.Length).ToList();

        for (int i = 0; i < rows.Length; i++)
        {
            RowTexts row = rows[i];
            row.rank.text = (i + 1).ToString("00");

            if (i < top.Count)
            {
                RecordEntry r = top[i];
                row.score.text = r.score.ToString("000000");
                row.time.text = FormatTime(r.playTime);
                row.level.text = r.level.ToString();
            }
            else
            {
                row.score.text = row.time.text = row.level.text = Empty;
            }

            Color color = i == 0 && top.Count > 0 ? firstColor : normalColor;
            row.rank.color = row.score.color = row.time.color = row.level.color = color;
        }
    }

    // 초 → "mm:ss"
    private static string FormatTime(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        return $"{total / 60:00}:{total % 60:00}";
    }

    private void OnClickBack()
    {
        Hide();
        onBack?.Invoke();
    }
}
