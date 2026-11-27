using UnityEngine;
using UnityEditor;

/// <summary>
/// TileBoard 컴포넌트의 인스펙터에 타일별 좌우(X) / 상하(Y) 크기(Scale) 배율을 한곳에서 편리하게 조절할 수 있는 GUI를 제공합니다.
/// </summary>
[CustomEditor(typeof(TileBoard))]
public class TileBoardEditor : Editor
{
    private bool showScalesFoldout = true;

    public override void OnInspectorGUI()
    {
        // 1. 기본 인스펙터 필드 출력
        DrawDefaultInspector();

        TileBoard board = (TileBoard)target;
        if (board.TileStates == null || board.TileStates.Length == 0)
        {
            return;
        }

        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

        // 2. 타일 크기 빠른 조절 폴드아웃
        GUIStyle foldoutStyle = new GUIStyle(EditorStyles.foldoutHeader)
        {
            fontStyle = FontStyle.Bold,
            fontSize = 12
        };

        showScalesFoldout = EditorGUILayout.Foldout(showScalesFoldout, " 타일 크기(Scale) 빠른 조절 (좌우 X / 상하 Y 분리)", true, foldoutStyle);

        if (showScalesFoldout)
        {
            EditorGUILayout.HelpBox("각 타일 에셋(TileState)의 좌우(X) / 상하(Y) 크기 배율을 개별 조절할 수 있습니다.\n인게임 재생 중 조절하면 화면의 타일 크기가 실시간으로 반영됩니다.", MessageType.Info);
            EditorGUILayout.Space(4);

            bool changed = false;

            for (int i = 0; i < board.TileStates.Length; i++)
            {
                TileState state = board.TileStates[i];
                if (state == null) continue;

                string letter = GetLetterForNumber(state.number);
                string label = string.IsNullOrEmpty(letter) ? $"타일 {state.number}" : $"타일 {letter} ({state.number})";

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField(label, EditorStyles.boldLabel);

                // 일반 타일 기본 크기 (좌우 / 상하)
                Vector2 newScale = DrawScaleXYSliders("기본", state.tileScale, out bool baseChanged);
                if (baseChanged)
                {
                    Undo.RecordObject(state, $"Change Scale for {label}");
                    state.tileScale = newScale;
                    EditorUtility.SetDirty(state);
                    changed = true;
                }

                // 특수 타일 (A / 2 타일)인 경우 Golden / Silver 개별 슬라이더 제공
                if (state.number == 2 || state.specialTileSprite != null)
                {
                    EditorGUILayout.Space(4);
                    EditorGUI.indentLevel++;

                    // Golden
                    EditorGUILayout.LabelField("└ 특수 Golden", EditorStyles.miniBoldLabel);
                    Vector2 newGoldenScale = DrawScaleXYSliders("Golden", state.specialTileScaleGolden, out bool goldenChanged);
                    if (goldenChanged)
                    {
                        Undo.RecordObject(state, "Change Golden Scale");
                        state.specialTileScaleGolden = newGoldenScale;
                        EditorUtility.SetDirty(state);
                        changed = true;
                    }

                    // Silver
                    EditorGUILayout.LabelField("└ 특수 Silver", EditorStyles.miniBoldLabel);
                    Vector2 newSilverScale = DrawScaleXYSliders("Silver", state.specialTileScaleSilver, out bool silverChanged);
                    if (silverChanged)
                    {
                        Undo.RecordObject(state, "Change Silver Scale");
                        state.specialTileScaleSilver = newSilverScale;
                        EditorUtility.SetDirty(state);
                        changed = true;
                    }

                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.EndVertical();
            }

            // 초기화 버튼
            EditorGUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("모든 배율 (1.0, 1.0)으로 초기화", GUILayout.Width(210), GUILayout.Height(24)))
            {
                for (int i = 0; i < board.TileStates.Length; i++)
                {
                    TileState state = board.TileStates[i];
                    if (state == null) continue;
                    Undo.RecordObject(state, "Reset All Tile Scales");
                    state.tileScale = Vector2.one;
                    state.specialTileScaleGolden = Vector2.one;
                    state.specialTileScaleSilver = Vector2.one;
                    EditorUtility.SetDirty(state);
                }
                changed = true;
            }
            EditorGUILayout.EndHorizontal();

            // 인게임 실행 중 실시간 갱신
            if (changed && Application.isPlaying)
            {
                board.UpdateAllTilesVisual();
            }
        }
    }

    private Vector2 DrawScaleXYSliders(string prefix, Vector2 current, out bool changed)
    {
        EditorGUI.BeginChangeCheck();
        float x = EditorGUILayout.Slider($"{prefix} 좌우 (X)", current.x, 0.5f, 2.0f);
        float y = EditorGUILayout.Slider($"{prefix} 상하 (Y)", current.y, 0.5f, 2.0f);
        changed = EditorGUI.EndChangeCheck();
        return new Vector2(x, y);
    }

    private string GetLetterForNumber(int number)
    {
        switch (number)
        {
            case 2: return "A";
            case 4: return "B";
            case 8: return "C";
            case 16: return "D";
            case 32: return "E";
            case 64: return "F";
            case 128: return "G";
            case 256: return "H";
            case 512: return "I";
            case 1024: return "J";
            case 2048: return "K";
            default: return "";
        }
    }
}
