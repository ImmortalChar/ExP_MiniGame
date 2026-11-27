using UnityEngine;

/// <summary>
/// 특수 타일(보너스 타일)의 외형 스킨 종류입니다.
/// </summary>
public enum SpecialTileSkin
{
    Golden,
    Silver
}

/// <summary>
/// 각 타일의 숫자와 시각적 스타일(배경색, 글자색) 정보를 저장하는 ScriptableObject 데이터 클래스입니다.
/// 프로젝트 창에서 우클릭 -> Create -> Tile State 메뉴를 통해 에셋 형태로 생성할 수 있습니다.
/// (예: 숫자 2용 TileState 에셋, 숫자 4용 TileState 에셋 등)
/// </summary>
[CreateAssetMenu(menuName = "Tile State")]
public class TileState : ScriptableObject
{
    [Tooltip("타일에 표시될 숫자 (예: 2, 4, 8, 16, ... 2048)")]
    public int number;

    [Tooltip("타일의 배경 색상")]
    public Color backgroundColor;

    [Tooltip("타일 위 숫자의 텍스트 색상")]
    public Color textColor;

    [Header("스프라이트 설정")]
    [Tooltip("타일에 표시할 알파벳/키캡 기본 스프라이트 (null이면 기존 배경색과 텍스트 사용)")]
    public Sprite tileSprite;

    [Tooltip("특수(골든) 타일일 때 표시할 스프라이트 (예: Golden A)")]
    public Sprite specialTileSprite;

    [Tooltip("특수(실버) 타일일 때 표시할 스프라이트 (예: Silver A)")]
    public Sprite specialTileSpriteSilver;

    [Header("타일 크기(Scale) 배율 설정 (X: 좌우, Y: 상하)")]
    [Tooltip("해당 타일의 기본 크기 배율 (기본값: 1, 1)")]
    public Vector2 tileScale = Vector2.one;

    [Tooltip("특수 골든 타일 표시 시 크기 배율 (0 이하인 축은 기본 tileScale 적용)")]
    public Vector2 specialTileScaleGolden = Vector2.one;

    [Tooltip("특수 실버 타일 표시 시 크기 배율 (0 이하인 축은 기본 tileScale 적용)")]
    public Vector2 specialTileScaleSilver = Vector2.one;

    private void OnEnable()
    {
        if (tileScale.x <= 0.01f) tileScale.x = 1.0f;
        if (tileScale.y <= 0.01f) tileScale.y = 1.0f;
        if (specialTileScaleGolden.x <= 0.01f) specialTileScaleGolden.x = 1.0f;
        if (specialTileScaleGolden.y <= 0.01f) specialTileScaleGolden.y = 1.0f;
        if (specialTileScaleSilver.x <= 0.01f) specialTileScaleSilver.x = 1.0f;
        if (specialTileScaleSilver.y <= 0.01f) specialTileScaleSilver.y = 1.0f;
    }

    private void OnValidate()
    {
        if (tileScale.x <= 0.01f) tileScale.x = 1.0f;
        if (tileScale.y <= 0.01f) tileScale.y = 1.0f;
        if (Application.isPlaying && TileBoard.Instance != null)
        {
            TileBoard.Instance.UpdateAllTilesVisual();
        }
    }

    /// <summary>
    /// 현재 상태와 스킨에 맞는 최종 스케일 배율(X: 좌우, Y: 상하)을 반환합니다.
    /// </summary>
    public Vector2 GetScale(bool isBonus, SpecialTileSkin skin)
    {
        Vector2 baseS = new Vector2(
            tileScale.x <= 0.01f ? 1.0f : tileScale.x,
            tileScale.y <= 0.01f ? 1.0f : tileScale.y
        );

        if (isBonus)
        {
            Vector2 target = (skin == SpecialTileSkin.Silver) ? specialTileScaleSilver : specialTileScaleGolden;
            return new Vector2(
                target.x > 0.01f ? target.x : baseS.x,
                target.y > 0.01f ? target.y : baseS.y
            );
        }
        return baseS;
    }

    /// <summary>
    /// 지정된 스킨에 해당하는 특수 타일 스프라이트를 반환합니다.
    /// 해당 스킨의 스프라이트가 비어있다면 기본 specialTileSprite(골든)를 대신 반환합니다.
    /// </summary>
    public Sprite GetSpecialTileSprite(SpecialTileSkin skin)
    {
        if (skin == SpecialTileSkin.Silver && specialTileSpriteSilver != null)
        {
            return specialTileSpriteSilver;
        }
        return specialTileSprite;
    }
}
