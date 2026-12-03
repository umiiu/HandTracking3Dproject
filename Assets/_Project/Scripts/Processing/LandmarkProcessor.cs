using HandTrackingProject.Core;
using UnityEngine;

namespace HandTrackingProject.Processing
{
  // Doi toa do anh camera -> toa do 3D trong Unity, roi lam muot de bot rung.
  public class LandmarkProcessor : MonoBehaviour
  {
    public const int LeftIndex = 0;
    public const int RightIndex = 1;

    [Header("Vi tri trong scene")]
    [Tooltip("De trong se tu dung Main Camera.")]
    [SerializeField] private Camera _viewCamera;
    [Tooltip("Ban tay hien cach camera bao xa.")]
    [SerializeField] private float _distance = 5f;
    [Tooltip("Do phong dai do sau (truc Z).")]
    [SerializeField] private float _depthScale = 1f;

    [Header("Lam muot")]
    [Tooltip("Do muot khi tay dung yen (giay). Cao hon = it rung hon nhung tre hon.")]
    [SerializeField] private float _smoothingTime = 0.08f;
    [Tooltip("Tay cang nhanh thi cang giam lam muot, de khong bi tre. 0 = tat.")]
    [SerializeField] private float _speedResponse = 1f;

    private readonly ProcessedHand[] _hands = { new ProcessedHand(), new ProcessedHand() };
    private IHandTrackingProvider _provider;

    // index: LeftIndex hoac RightIndex
    public ProcessedHand GetHand(int index) => _hands[index];

    // Mat phang choi: noi ban tay 3D xuat hien
    public Camera ViewCamera => _viewCamera;
    public float Distance => _distance;

    private void Awake()
    {
      _provider = GetComponent<IHandTrackingProvider>();
      if (_viewCamera == null) _viewCamera = Camera.main;
      if (_provider == null || _viewCamera == null)
      {
        Debug.LogError("LandmarkProcessor needs a tracking provider and a camera.");
        enabled = false;
      }
    }

    private void Update()
    {
      var data = _provider.GetTrackingData();
      var leftUsed = false;
      var rightUsed = false;

      for (var i = 0; i < data.HandCount; i++)
      {
        var hand = data.Hands[i];
        // Xep tay theo trai/phai de khong bi lan khi MediaPipe doi thu tu.
        // Neu 2 tay cung nhan, tay thu hai dung o con lai.
        var toRight = hand.Side == HandSide.Right;
        if (toRight && rightUsed) toRight = false;
        else if (!toRight && leftUsed) toRight = true;

        if (toRight) rightUsed = true;
        else leftUsed = true;

        Process(hand, _hands[toRight ? RightIndex : LeftIndex], data.ImageAspect);
      }

      if (!leftUsed) _hands[LeftIndex].IsTracked = false;
      if (!rightUsed) _hands[RightIndex].IsTracked = false;
    }

    private void Process(HandData source, ProcessedHand target, float aspect)
    {
      // Kich thuoc "man chieu" ao nam truoc camera, vua khit chieu cao man hinh
      var height = 2f * _distance * Mathf.Tan(_viewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
      var width = height * aspect;

      for (var i = 0; i < HandData.LandmarkCount; i++)
      {
        target.ShapePoints[i] = source.WorldLandmarks[i];
        var p = source.Landmarks[i];
        // Anh: goc tren-trai, y huong xuong. Unity: y huong len, goc o giua.
        var local = new Vector3(
          (p.x - 0.5f) * width,
          (0.5f - p.y) * height,
          _distance + p.z * width * _depthScale);
        var goal = _viewCamera.transform.TransformPoint(local);

        // Tay vua xuat hien: nhay thang toi vi tri moi, khong truot tu cho cu
        if (!target.IsTracked)
        {
          target.Positions[i] = goal;
          continue;
        }

        // EMA: moi frame di mot phan quang duong toi vi tri moi
        var speed = Vector3.Distance(target.Positions[i], goal);
        var time = _smoothingTime / (1f + speed * _speedResponse * 5f);
        var alpha = time > 0f ? 1f - Mathf.Exp(-Time.deltaTime / time) : 1f;
        target.Positions[i] = Vector3.Lerp(target.Positions[i], goal, alpha);
      }

      target.IsTracked = true;
    }
  }
}
