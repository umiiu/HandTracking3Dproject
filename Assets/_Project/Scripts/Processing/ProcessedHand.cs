using HandTrackingProject.Core;
using UnityEngine;

namespace HandTrackingProject.Processing
{
  // Mot ban tay da duoc doi sang toa do Unity va lam muot.
  public class ProcessedHand
  {
    public bool IsTracked;
    public readonly Vector3[] Positions = new Vector3[HandData.LandmarkCount]; // World Space

    // Hinh dang tay theo don vi xap xi met cua MediaPipe, dung de nhan cu chi
    public readonly Vector3[] ShapePoints = new Vector3[HandData.LandmarkCount];
  }
}
