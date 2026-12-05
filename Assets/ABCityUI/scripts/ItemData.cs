using UnityEngine;
using UnityEngine.Serialization;

// 본게임 어빌리티 클래스와 1:1 대응
// 숫자 고정: 기존 에셋 값이 밀리지 않도록 (Undo=0, Erase=4 삭제됨)
public enum SkillType
{
    Swap = 1,       // TileSwapAbility
    Tp = 2,         // TileTpAbility
    Bomb = 3,       // BombAbility
    Rotate = 5,     // RotateAbility
    Berserk = 6,    // BerserkAbility
    Goldentime = 7  // GoldentimeAbility
}

[CreateAssetMenu(menuName = "Item Data")]
public class ItemData : ScriptableObject
{
    public SkillType skillType;
    public string displayName;
    [TextArea] public string description;

    // 보유량별 아이콘, [0] = 0개 ~ [3] = 3개 (본게임 어빌리티의 normalSprites와 같은 이름)
    [FormerlySerializedAs("countIcons")]
    public Sprite[] normalSprites = new Sprite[4];

    [Header("업그레이드 (영구, 레벨 = 한 판 사용 횟수)")]
    // 배열 길이 = 최대 레벨, [0]은 1레벨로 올리는 가격
    public int[] upgradePrices = { 250, 500, 1000 };

    public int MaxLevel => upgradePrices.Length;
}
