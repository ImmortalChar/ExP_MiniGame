#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.SceneManagement;

// 테스트용: 키보드 0 → 저장 데이터 전체 초기화 + 씬 다시 불러오기 (출시 빌드에서는 제외)
public class DebugResetKey : MonoBehaviour
{
    // 씬에 붙이지 않아도 게임 시작 시 자동 생성
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        GameObject go = new GameObject("[DebugResetKey]");
        go.AddComponent<DebugResetKey>();
        DontDestroyOnLoad(go);  // 씬을 다시 불러와도 유지
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))
        {
            SaveData.ResetAll();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
#endif
