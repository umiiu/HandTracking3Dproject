namespace HandTrackingProject.Core
{
  // "Hop dong" chung: Windows va Android deu phai lam duoc nhung viec nay.
  public interface IHandTrackingProvider
  {
    bool IsRunning { get; }
    string StatusMessage { get; }
    float TrackingFps { get; }
    float LatencyMs { get; }

    void StartTracking();
    void StopTracking();

    // Luon tra ve cung mot object (khong tao moi), duoc cap nhat trong Update.
    HandTrackingData GetTrackingData();
  }
}
