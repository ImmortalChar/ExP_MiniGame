using System;
using System.Collections.Generic;
using UnityEngine;

// 앱 전체 저장 데이터 (PlayerPrefs에 JSON 한 덩어리로 저장)
// 사용: SaveData.Current로 읽고 값 변경 후 SaveData.Save()
[Serializable]
public class SaveData
{
    private const string Key = "ABCity_Save";

    [Serializable]
    public class SkillLevel
    {
        public SkillType type;
        public int level;
    }

    public int coin = 0;  // 임시 시작 코인
    public List<SkillLevel> skillLevels = new List<SkillLevel>();
    public List<SkillType> equippedSkills = new List<SkillType>();  // 적용한 스킬 (게임에 가져감)
    public List<RecordsScreenUI.RecordEntry> records = new List<RecordsScreenUI.RecordEntry>();

    [Header("사운드")]
    public int bgmIndex;     // 0 = 맨 위
    public int switchIndex;
    public List<float> bgmVolumes = new List<float>();
    public List<float> switchVolumes = new List<float>();

    // ───── 불러오기 / 저장 ─────

    private static SaveData current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        current = null;
    }

    public static SaveData Current
    {
        get
        {
            if (current == null) Load();
            return current;
        }
    }

    public static void Load()
    {
        string json = PlayerPrefs.GetString(Key, "");
        current = string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json);
        current.SanitizeEquippedSkills();
    }

    public static void Save()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current));
        PlayerPrefs.Save();
    }

    // 테스트용 전체 초기화
    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(Key);
        current = new SaveData();
    }

    // ───── 도우미 ─────

    public int GetSkillLevel(SkillType type)
    {
        SkillLevel entry = skillLevels.Find(s => s.type == type);
        return entry != null ? entry.level : 0;
    }

    public void SetSkillLevel(SkillType type, int level)
    {
        SkillLevel entry = skillLevels.Find(s => s.type == type);
        if (entry == null)
        {
            entry = new SkillLevel { type = type };
            skillLevels.Add(entry);
        }
        entry.level = level;
    }

    public bool IsEquipped(SkillType type) => GetSkillLevel(type) > 0 && equippedSkills.Contains(type);

    public void SetEquipped(SkillType type, bool equipped)
    {
        if (equipped)
        {
            if (GetSkillLevel(type) <= 0) return;
            if (!equippedSkills.Contains(type)) equippedSkills.Add(type);
        }
        else
        {
            equippedSkills.Remove(type);
        }
    }

    // 미구매(레벨 0) 스킬이 장착 목록에 남아있으면 정리
    public void SanitizeEquippedSkills()
    {
        if (equippedSkills == null)
        {
            equippedSkills = new List<SkillType>();
            return;
        }

        equippedSkills.RemoveAll(type => GetSkillLevel(type) <= 0);
    }

    // 목록에 값이 없으면 기본 볼륨 1
    public static float GetVolume(List<float> volumes, int index)
    {
        return index >= 0 && index < volumes.Count ? volumes[index] : 1f;
    }

    public static void SetVolume(List<float> volumes, int index, float volume)
    {
        while (volumes.Count <= index) volumes.Add(1f);
        volumes[index] = Mathf.Clamp01(volume);
    }
}
