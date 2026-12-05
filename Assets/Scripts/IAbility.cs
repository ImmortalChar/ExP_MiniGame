/// <summary>
/// 보드 하단(Canvas > Board > Abilities)의 스킬 슬롯에 배치되는 어빌리티 공통 인터페이스입니다.
/// 차후 새 스킬을 추가할 때 이 인터페이스를 구현하면 AbilitySlotManager가 자동으로 초기화 및 취소를 처리합니다.
/// </summary>
public interface IAbility
{
    SkillType SkillType { get; }
    void ResetAbilityCount();
    void CancelAbilityMode();
}
