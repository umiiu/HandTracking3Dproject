using UnityEngine;

namespace HandTrackingProject.Core
{
  // Chi dung de xem hinh camera khi debug. Logic game khong can den.
  public interface ICameraPreview
  {
    Texture PreviewTexture { get; } // null neu camera chua san sang
    bool PreviewFlipHorizontally { get; }
    bool PreviewFlipVertically { get; }
    bool IsMirrored { get; } // co lat guong khong (khong tinh xoay man hinh)
  }
}
