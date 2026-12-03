using UnityEngine;

namespace HandTrackingProject.DebugTools
{
  // Gioi han FPS ve hinh de CPU/GPU khong chay thua.
  public class FrameRateLimiter : MonoBehaviour
  {
    [SerializeField] private int _targetFps = 60;

    private void Awake()
    {
      QualitySettings.vSyncCount = 0; // neu bat vSync thi targetFrameRate bi bo qua
      Application.targetFrameRate = _targetFps;
    }
  }
}
