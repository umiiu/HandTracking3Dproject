using UnityEngine;

namespace HandTrackingProject.Core
{
  public enum HandSide { Unknown, Left, Right }

  // Du lieu cua MOT ban tay.
  public class HandData
  {
    public const int LandmarkCount = 21;

    public HandSide Side;
    public float Score; // do chac chan cua nhan trai/phai (0..1)

    // Toa do theo anh: x, y tu 0 den 1, goc (0,0) o goc TREN-TRAI; z la do sau tuong doi.
    public readonly Vector3[] Landmarks = new Vector3[LandmarkCount];

    // Toa do "world" cua MediaPipe, don vi xap xi met. Dung cho tay 3D sau nay.
    public readonly Vector3[] WorldLandmarks = new Vector3[LandmarkCount];
  }

  // Du lieu tracking chung cho moi nen tang. Cap phat mot lan roi tai su dung.
  public class HandTrackingData
  {
    public const int MaxHands = 2;

    public readonly HandData[] Hands = { new HandData(), new HandData() };
    public int HandCount;  // chi Hands[0..HandCount-1] la hop le
    public int FrameId;    // tang moi khi co ket qua moi
    public float ImageAspect = 4f / 3f; // rong / cao cua anh camera

    public bool IsDetected => HandCount > 0;
  }
}
