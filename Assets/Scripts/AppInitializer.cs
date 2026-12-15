using UnityEngine;

/// <summary>
/// 앱 시작 시 프레임레이트 등 전역 시스템 설정을 초기화합니다.
/// </summary>
public static class AppInitializer
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        // 모바일 등에서 60 FPS 보장 (vSync가 켜져 있으면 targetFrameRate가 무시될 수 있으므로 vSyncCount = 0 설정)
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
    }
}
