using HandTrackingProject.Core;
using UnityEngine;

namespace HandTrackingProject.Processing
{
  // Doi toa do anh camera -> toa do 3D trong Unity, roi lam muot de bot rung.
  // Ghep tay giua cac frame theo VI TRI co tay, khong tin nhan Trai/Phai o tung frame (nhan hay nhay).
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

    [Header("Tam voi cua tay")]
    [Tooltip("BAT: toan bo chieu ngang anh camera (0..1) duoc trai ra het chieu ngang MAN HINH. " +
             "Dien thoai co man hinh rat dai (20:9) nen khong bat thi tay phai ra sat mep camera moi cham duoc chuong / vi nuong.")]
    [SerializeField] private bool _fillScreenWidth = true;
    [Tooltip("He so tam voi (chi doi VI TRI tay, khong doi kich thuoc ban tay). 1 = tay phai ra het mep anh camera moi toi mep man hinh. " +
             "1.2 = chi can di ~83% quang duong. Tang neu van kho voi toi chuong / vi nuong; giam neu tay bay qua nhanh.")]
    [Range(1f, 2f)] [SerializeField] private float _reachGain = 1.2f;

    [Header("Lam muot")]
    [Tooltip("Do muot khi tay dung yen (giay). Cao hon = it rung hon nhung tre hon.")]
    [SerializeField] private float _smoothingTime = 0.08f;
    [Tooltip("Tay cang nhanh thi cang giam lam muot, de khong bi tre. 0 = tat.")]
    [SerializeField] private float _speedResponse = 1f;

    [Header("Lam muot rieng cho dien thoai (Android)")]
    [Tooltip("Tren dien thoai tay da bi tre do camera + nhan dien, nen lam muot it hon de bot cam giac cham. " +
             "Chi dung khi chay tren Android (PC van dung 'Smoothing Time' o tren). Tang len neu tay bi rung.")]
    [SerializeField] private float _phoneSmoothingTime = 0.03f;
    [Tooltip("Tren Android: tay di cang nhanh cang it lam muot (cao hon = theo tay sat hon).")]
    [SerializeField] private float _phoneSpeedResponse = 3f;

    [Header("Ghep tay giua cac frame")]
    [Tooltip("Co tay moi cach co tay cu toi da bao nhieu (theo ti le anh 0..1) thi van coi la CUNG MOT tay. " +
             "Tang len neu vay tay rat nhanh ma hay mat tay; giam xuong neu hai tay hay bi ghep nham.")]
    [SerializeField] private float _matchDistance = 0.3f;
    [Tooltip("Bat de ghi Console moi khi nhan Trai/Phai cua MediaPipe khong khop voi o dang giu. De kiem tra nhan co nhay khong.")]
    [SerializeField] private bool _logLabelFlips = false;

    private readonly ProcessedHand[] _hands = { new ProcessedHand(), new ProcessedHand() };
    private readonly Vector2[] _lastWrist = new Vector2[2];            // co tay (toa do anh 0..1) o lan ghep truoc
    private readonly int[] _slotOfDetected = new int[HandTrackingData.MaxHands]; // tay phat hien thu i -> o nao
    private readonly bool[] _slotUsed = new bool[2];
    private readonly bool[] _labelDisagrees = new bool[2];
    private IHandTrackingProvider _provider;
    private int _lastFrameId = -1;

    // index: LeftIndex hoac RightIndex (day la "o" ma tay duoc gan vao, khong dam bao la tay trai/phai that)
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
      var count = Mathf.Min(data.HandCount, HandTrackingData.MaxHands);

      // Chi ghep lai khi co ket qua tracking MOI. Cac frame render o giua van dung ket qua ghep cu,
      // chi tiep tuc lam muot.
      if (data.FrameId != _lastFrameId)
      {
        _lastFrameId = data.FrameId;
        AssignHands(data, count);
      }

      _slotUsed[LeftIndex] = false;
      _slotUsed[RightIndex] = false;
      for (var i = 0; i < count; i++)
      {
        var slot = _slotOfDetected[i];
        _slotUsed[slot] = true;
        Process(data.Hands[i], _hands[slot], data.ImageAspect);
      }

      if (!_slotUsed[LeftIndex]) _hands[LeftIndex].IsTracked = false;
      if (!_slotUsed[RightIndex]) _hands[RightIndex].IsTracked = false;
    }

    // Quyet dinh moi tay phat hien duoc thuoc o nao (Left/Right slot).
    private void AssignHands(HandTrackingData data, int count)
    {
      if (count == 0) return; // Update se danh dau ca hai o la mat tay

      if (count == 1)
      {
        var wrist = Wrist(data.Hands[0]);
        var slot = NearestActiveSlot(wrist);
        var continuing = slot >= 0;
        if (!continuing)
        {
          // Tay moi: dung nhan Trai/Phai de chon o. Nhan khong ro thi lay o dang trong.
          slot = SideToSlot(data.Hands[0].Side);
          if (slot < 0) slot = _hands[LeftIndex].IsTracked ? RightIndex : LeftIndex;
        }
        Commit(0, slot, continuing, wrist, data.Hands[0].Side);
        return;
      }

      var a = Wrist(data.Hands[0]);
      var b = Wrist(data.Hands[1]);
      var active0 = _hands[LeftIndex].IsTracked;
      var active1 = _hands[RightIndex].IsTracked;

      if (active0 && active1)
      {
        // Ca hai o deu co tay o lan truoc: chon cach ghep (giu nguyen hoac trao) co tong khoang cach nho nhat
        var keep = Vector2.Distance(a, _lastWrist[0]) + Vector2.Distance(b, _lastWrist[1]);
        var swap = Vector2.Distance(a, _lastWrist[1]) + Vector2.Distance(b, _lastWrist[0]);
        var slotA = keep <= swap ? 0 : 1;
        var slotB = 1 - slotA;
        var contA = Vector2.Distance(a, _lastWrist[slotA]) <= _matchDistance;
        var contB = Vector2.Distance(b, _lastWrist[slotB]) <= _matchDistance;
        Commit(0, slotA, contA, a, data.Hands[0].Side);
        Commit(1, slotB, contB, b, data.Hands[1].Side);
        return;
      }

      if (active0 || active1)
      {
        // Chi mot o co tay o lan truoc: tay nao gan o do nhat thi giu o do, tay con lai la tay moi
        var s = active0 ? 0 : 1;
        var distA = Vector2.Distance(a, _lastWrist[s]);
        var distB = Vector2.Distance(b, _lastWrist[s]);
        if (Mathf.Min(distA, distB) <= _matchDistance)
        {
          var aKeeps = distA <= distB;
          Commit(0, aKeeps ? s : 1 - s, aKeeps, a, data.Hands[0].Side);
          Commit(1, aKeeps ? 1 - s : s, !aKeeps, b, data.Hands[1].Side);
          return;
        }
      }

      // Khong co tay cu nao de bam theo (hai tay deu moi): dung nhan Trai/Phai de chia o
      var sa = SideToSlot(data.Hands[0].Side);
      var sb = SideToSlot(data.Hands[1].Side);
      int newA, newB;
      if (sa >= 0 && sb >= 0 && sa != sb) { newA = sa; newB = sb; }
      else if (sa >= 0) { newA = sa; newB = 1 - sa; }
      else if (sb >= 0) { newB = sb; newA = 1 - sb; }
      else { newA = 0; newB = 1; }
      Commit(0, newA, false, a, data.Hands[0].Side);
      Commit(1, newB, false, b, data.Hands[1].Side);
    }

    // Ghi lai ket qua ghep. Neu day KHONG phai tay cu thi cho o do nhay thang toi vi tri moi (khong truot tu cho cu).
    private void Commit(int detectedIndex, int slot, bool continuing, Vector2 wrist, HandSide side)
    {
      _slotOfDetected[detectedIndex] = slot;
      _lastWrist[slot] = wrist;
      if (!continuing) _hands[slot].IsTracked = false;

      var labelSlot = SideToSlot(side);
      var disagrees = continuing && labelSlot >= 0 && labelSlot != slot;
      if (_logLabelFlips && disagrees != _labelDisagrees[slot])
      {
        Debug.Log($"[LandmarkProcessor] Slot {slot}: MediaPipe label is now {side} -> " +
                  (disagrees ? "DISAGREES with this slot (hand kept)" : "agrees with this slot again"));
      }
      _labelDisagrees[slot] = disagrees;
    }

    // O dang co tay (o lan truoc) gan co tay nay nhat, trong gioi han _matchDistance. -1 neu khong co.
    private int NearestActiveSlot(Vector2 wrist)
    {
      var best = -1;
      var bestDistance = _matchDistance;
      for (var s = 0; s < 2; s++)
      {
        if (!_hands[s].IsTracked) continue;
        var d = Vector2.Distance(wrist, _lastWrist[s]);
        if (d <= bestDistance)
        {
          best = s;
          bestDistance = d;
        }
      }
      return best;
    }

    private static Vector2 Wrist(HandData hand)
    {
      var p = hand.Landmarks[0]; // diem 0 = co tay; x, y theo anh 0..1
      return new Vector2(p.x, p.y);
    }

    private static int SideToSlot(HandSide side)
    {
      if (side == HandSide.Left) return LeftIndex;
      if (side == HandSide.Right) return RightIndex;
      return -1;
    }

    private void Process(HandData source, ProcessedHand target, float aspect)
    {
      // Kich thuoc "man chieu" ao nam truoc camera, vua khit chieu cao man hinh
      var height = 2f * _distance * Mathf.Tan(_viewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
      var width = height * aspect; // kich thuoc that cua ban tay (giu nguyen de tay khong bi meo)

      // Chi DICH CHUYEN ca ban tay theo co tay: co tay di tu 0..1 trong anh se phu het man hinh (nhan them he so tam voi).
      // Cac khop con lai giu nguyen vi tri tuong doi so voi co tay => hinh dang ban tay khong bi keo gian.
      var reachWidth = _fillScreenWidth ? height * _viewCamera.aspect : width;
      var wrist = source.Landmarks[0];
      var shiftX = (wrist.x - 0.5f) * (reachWidth * _reachGain - width);
      var shiftY = (0.5f - wrist.y) * height * (_reachGain - 1f);

      for (var i = 0; i < HandData.LandmarkCount; i++)
      {
        target.ShapePoints[i] = source.WorldLandmarks[i];
        var p = source.Landmarks[i];
        // Anh: goc tren-trai, y huong xuong. Unity: y huong len, goc o giua.
        var local = new Vector3(
          (p.x - 0.5f) * width + shiftX,
          (0.5f - p.y) * height + shiftY,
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
#if UNITY_ANDROID && !UNITY_EDITOR
        var time = _phoneSmoothingTime / (1f + speed * _phoneSpeedResponse * 5f);
#else
        var time = _smoothingTime / (1f + speed * _speedResponse * 5f);
#endif
        var alpha = time > 0f ? 1f - Mathf.Exp(-Time.deltaTime / time) : 1f;
        target.Positions[i] = Vector3.Lerp(target.Positions[i], goal, alpha);
      }

      target.IsTracked = true;
    }
  }
}