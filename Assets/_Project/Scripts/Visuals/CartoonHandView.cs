using HandTrackingProject.Core;
using HandTrackingProject.Processing;
using UnityEngine;

namespace HandTrackingProject.Visuals
{
  // Hien ban tay cartoon (model 3D co rig) theo GOC NHIN CUA NGUOI CHOI: mu ban tay quay ve phia camera,
  // ngon chi len tren man hinh va hoi nghieng vao trong. Do cong tung ngon lay tu tay that.
  //
  // Chon model tay trai/phai:
  //   1. Hoc "tay that thuoc loai nao" tu cac ngon dang gap (ngon chi gap ve phia long ban tay).
  //   2. Moi tay khi VUA xuat hien bat dau tu gia dinh theo o (Left/Right slot) cua LandmarkProcessor.
  //   3. Chi doi quyet dinh khi bang chung vuot nguong (hysteresis), nen tay khong nhay trai-phai.
  //   4. Neu anh camera dang bi lat guong (selfie) thi loai tay trong du lieu nguoc voi tay that:
  //      script tu doc co nay tu ICameraPreview (cung GameObject), hoac dung o "Image Is Mirrored".
  // Co ca 2 model (the_hand va the_hand_left) thi dung dung model theo tay that va lat diem tracking neu can.
  [DefaultExecutionOrder(200)]
  public class CartoonHandView : MonoBehaviour, IHandSideSource
  {
    [Header("Model")]
    [Tooltip("Model tay PHAI (the_hand, da import).")]
    [SerializeField] private GameObject _handPrefab;
    [Tooltip("Model tay TRAI (the_hand_left, ban lat guong). De trong thi dung chung model tay phai.")]
    [SerializeField] private GameObject _mirroredHandPrefab;
    [Tooltip("Keo DebugMat vao day de phu mau cartoon len model (model goc khong co mau).")]
    [SerializeField] private Material _material;
    [SerializeField] private Color _color = new Color(1f, 0.92f, 0.8f);
    [Tooltip("Da do san tu file the_hand.glb (de TAT). Chi doi neu ban doi sang model tay khac va thay long/mu ban tay bi nguoc.")]
    [SerializeField] private bool _modelNormalPointsToPalm = false;

    [Header("Goc nhin cua nguoi choi")]
    [Tooltip("Ngon tay nghieng vao trong man hinh bao nhieu do (0 = chi thang len tren, 90 = chi thang vao man hinh). Nen 25-45.")]
    [SerializeField] private float _pitchDown = 25f;
    [Tooltip("Tay ao nghieng trai/phai theo tay that bao nhieu. 0 = luon thang, 1 = theo het.")]
    [SerializeField, Range(0f, 1f)] private float _yawFollow = 0.6f;
    [Tooltip("Goc nghieng toi da sang trai/phai (do).")]
    [SerializeField] private float _maxYaw = 70f;
    [Tooltip("Do muot cua goc nghieng (giay). Cao hon = it rung hon nhung cham hon. 0 = tat.")]
    [SerializeField] private float _rollSmoothing = 0.08f;
    [Tooltip("Phong to / thu nho so voi ban tay that.")]
    [SerializeField] private float _sizeMultiplier = 0.6f;
    [Tooltip("Tu tat HandSkinView (ban tay ong tron cu) khi dung tay cartoon.")]
    [SerializeField] private bool _hideOldSkin = true;

    [Header("Nhan biet tay trai / phai")]
    [Tooltip("Tu doc viec anh camera co bi lat guong hay khong tu provider (khuyen dung).")]
    [SerializeField] private bool _autoDetectImageMirror = true;
    [Tooltip("Chi dung khi tat Auto Detect: anh dua cho MediaPipe co bi lat guong khong (khop voi 'Mirror Horizontally' cua provider).")]
    [SerializeField] private bool _imageIsMirrored = true;
    [Tooltip("Tick neu tay trai that lai hien thanh tay phai (dao ket qua cuoi cung).")]
    [SerializeField] private bool _swapLeftRight = false;
    [Tooltip("Do manh cua gia dinh ban dau theo o Left/Right khi tay vua xuat hien.")]
    [SerializeField] private float _slotPriorStrength = 1.5f;
    [Tooltip("Bang chung phai vuot nguong nay moi doi loai tay. Cao hon = on dinh hon nhung sua sai cham hon.")]
    [SerializeField] private float _switchThreshold = 1.0f;
    [Tooltip("Moi frame cong bao nhieu diem bang chung tu cac ngon dang gap.")]
    [SerializeField] private float _voteGain = 0.15f;
    [Tooltip("Ghi Console moi khi tay doi loai trai/phai (de bao loi).")]
    [SerializeField] private bool _logSideChanges = false;

    private const int HandCount = 2;
    private const string WristBone = "Hand_Base_02";
    private const float MaxScore = 3f;

    // Xuong tung ngon (tu goc den dau ngon): cai, tro, giua, ap ut, ut
    private static readonly string[][] FingerBones =
    {
      new[] { "Finger_Thumb1_020", "Finger_Thumb2_021", "Finger_Thumb3_022", "Finger_Thumb_end_023" },
      new[] { "Finger_Index1_04", "Finger_Index2_05", "Finger_Index3_06", "Finger_Index_end_07" },
      new[] { "Finger_Middle1_08", "Finger_Middle2_09", "Finger_Middle3_010", "Finger_Middle_end_011" },
      new[] { "Finger_Ring1_012", "Finger_Ring2_013", "Finger_Ring3_014", "Finger_Ring_end_015" },
      new[] { "Finger_Pinky1_016", "Finger_Pinky2_017", "Finger_Pinky3_018", "Finger_Pinky_end_019" },
    };

    // Diem MediaPipe tuong ung voi tung xuong o tren (chuan 21 diem)
    private static readonly int[][] FingerPoints =
    {
      new[] { 1, 2, 3, 4 }, new[] { 5, 6, 7, 8 }, new[] { 9, 10, 11, 12 },
      new[] { 13, 14, 15, 16 }, new[] { 17, 18, 19, 20 },
    };

    private class Rig
    {
      public Transform Holder;
      public Transform[] AllBones;
      public Quaternion[] RestLocal;
      public Transform[][] Chains;
      public Vector3 RestWristPosition;
      public Quaternion RestFrameInverse;
      public float RestLength;
      public bool IsRightHandModel;      // model nay la tay phai hay tay trai
      public bool NormalPointsToPalm;    // phap tuyen (cong thuc) cua model chi ve long ban tay hay mu ban tay
      public readonly Vector3[] Points = new Vector3[21];
    }

    // Trang thai nhan biet rieng cho tung o tay
    private class HandState
    {
      public bool WasTracked;
      public float Score;               // > 0: phap tuyen du lieu chi ve long ban tay. < 0: chi ve mu
      public bool NormalPointsToPalm;   // quyet dinh hien tai (co hysteresis)
      public float Roll;                // goc nghieng trai/phai da lam muot
      public float PinchBlend;          // muc "dang chum" da lam muot (0..1), dung de dat vi tri tay ao
      public int ShownSide;             // 0 = chua co, 1 = tay phai, 2 = tay trai (de log)
    }

    private LandmarkProcessor _processor;
    private ICameraPreview _preview;
    private Transform _viewTransform;
    private readonly Rig[] _rightRigs = new Rig[HandCount];
    private readonly Rig[] _leftRigs = new Rig[HandCount];   // null neu khong co model tay trai
    private readonly HandState[] _states = { new HandState(), new HandState() };
    private Material _materialInstance;

    // Tay o o 'slot' dang duoc ve la tay nao: Left / Right, hoac Unknown neu chua ve.
    // HandStatusHUD dung cai nay de chu L/R tren man hinh khop voi ban tay 3D (so o KHONG noi len trai/phai).
    public HandSide GetShownSide(int slot)
    {
      var state = _states[slot];
      if (!isActiveAndEnabled || !state.WasTracked) return HandSide.Unknown;
      if (state.ShownSide == 1) return HandSide.Right;
      if (state.ShownSide == 2) return HandSide.Left;
      return HandSide.Unknown;
    }

    private bool ImageIsMirrored
    {
      get
      {
        if (_autoDetectImageMirror && _preview != null) return _preview.PreviewFlipHorizontally;
        return _imageIsMirrored;
      }
    }

    private void Awake()
    {
      _processor = GetComponent<LandmarkProcessor>();
      _preview = GetComponent<ICameraPreview>();
      if (_processor == null || _processor.ViewCamera == null || _handPrefab == null || _material == null)
      {
        Debug.LogError("CartoonHandView needs LandmarkProcessor (with a camera) on the same GameObject, plus Hand Prefab and Material assigned.");
        enabled = false;
        return;
      }
      _viewTransform = _processor.ViewCamera.transform;

      _materialInstance = new Material(_material) { color = _color };
      for (var h = 0; h < HandCount; h++)
      {
        var side = h == LandmarkProcessor.LeftIndex ? "Left" : "Right";
        _rightRigs[h] = BuildRig(_handPrefab, side + "CartoonHand_R", true);
        if (_rightRigs[h] == null) { enabled = false; return; }

        if (_mirroredHandPrefab != null)
        {
          _leftRigs[h] = BuildRig(_mirroredHandPrefab, side + "CartoonHand_L", false);
          if (_leftRigs[h] == null) { enabled = false; return; }
        }
      }
    }

    private void Start()
    {
      if (!_hideOldSkin) return;
      var oldSkin = GetComponent<HandSkinView>();
      if (oldSkin != null) oldSkin.enabled = false;
    }

    private Rig BuildRig(GameObject prefab, string rigName, bool isRightHandModel)
    {
      var holder = new GameObject(rigName).transform;
      var instance = Instantiate(prefab, holder, false);

      // Chi dung xuong de dieu khien, khong de animation co san tranh chanh nhau
      foreach (var a in instance.GetComponentsInChildren<Animation>(true)) Destroy(a);
      foreach (var a in instance.GetComponentsInChildren<Animator>(true)) Destroy(a);

      foreach (var r in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
      {
        var materials = new Material[r.sharedMaterials.Length];
        for (var i = 0; i < materials.Length; i++) materials[i] = _materialInstance;
        r.sharedMaterials = materials;
        r.updateWhenOffscreen = true; // mesh bi bien dang boi xuong, tranh bi an nham khi camera tinh sai vung bao
      }

      var all = instance.GetComponentsInChildren<Transform>(true);
      var wrist = Find(all, WristBone);
      var chains = new Transform[FingerBones.Length][];
      var missing = wrist == null;
      for (var f = 0; f < FingerBones.Length; f++)
      {
        chains[f] = new Transform[FingerBones[f].Length];
        for (var k = 0; k < FingerBones[f].Length; k++)
        {
          chains[f][k] = Find(all, FingerBones[f][k]);
          if (chains[f][k] == null) missing = true;
        }
      }
      if (missing)
      {
        Debug.LogError("CartoonHandView: model '" + prefab.name + "' khong co du cac xuong ten nhu mong doi (Hand_Base_02, Finger_Index1_04...). Hay gui anh cay Hierarchy cua model cho Claude.");
        Destroy(holder.gameObject);
        return null;
      }

      var rig = new Rig
      {
        Holder = holder,
        Chains = chains,
        AllBones = all,
        IsRightHandModel = isRightHandModel,
        // Model tay trai (lat guong) co phap tuyen nguoc voi model tay phai
        NormalPointsToPalm = isRightHandModel ? _modelNormalPointsToPalm : !_modelNormalPointsToPalm
      };
      rig.RestLocal = new Quaternion[all.Length];
      for (var i = 0; i < all.Length; i++) rig.RestLocal[i] = all[i].localRotation;

      // Khung "ban tay" luc nghi (holder o goc toa do, khong xoay, ti le 1): co tay -> khop giua, phap tuyen
      var wristPosition = wrist.position;
      var forward = chains[2][0].position - wristPosition;
      var normal = Vector3.Cross(chains[1][0].position - wristPosition, chains[4][0].position - wristPosition);
      rig.RestWristPosition = wristPosition;
      rig.RestLength = forward.magnitude;
      rig.RestFrameInverse = Quaternion.Inverse(Quaternion.LookRotation(forward, normal));

      holder.gameObject.SetActive(false);
      return rig;
    }

    private static Transform Find(Transform[] all, string boneName)
    {
      foreach (var t in all)
      {
        if (t.name == boneName) return t;
      }
      return null;
    }

    private void LateUpdate()
    {
      var imageMirrored = ImageIsMirrored;
      for (var h = 0; h < HandCount; h++)
      {
        var hand = _processor.GetHand(h);
        var state = _states[h];
        Rig shown = null;

        if (hand.IsTracked)
        {
          if (!state.WasTracked)
          {
            // Tay vua xuat hien: bat dau lai tu gia dinh theo o Left/Right
            ResetState(state, h, imageMirrored);
            state.WasTracked = true;
          }
          shown = ShowHand(h, hand.Positions, state, imageMirrored);
        }
        else
        {
          state.WasTracked = false;
        }

        SetVisible(_rightRigs[h], shown == _rightRigs[h]);
        SetVisible(_leftRigs[h], shown != null && shown == _leftRigs[h]);
      }
    }

    private static void SetVisible(Rig rig, bool visible)
    {
      if (rig == null || rig.Holder == null) return;
      if (rig.Holder.gameObject.activeSelf != visible) rig.Holder.gameObject.SetActive(visible);
    }

    // Gia dinh ban dau: o Left = tay trai that, o Right = tay phai that. Doi sang "loai tay trong du lieu"
    // (anh lat guong thi nguoc lai) roi doi thanh diem bang chung ban dau.
    private void ResetState(HandState state, int handIndex, bool imageMirrored)
    {
      var realIsRight = (handIndex == LandmarkProcessor.RightIndex) != _swapLeftRight;
      var dataLooksRight = realIsRight != imageMirrored;
      // Du lieu "trong nhu tay phai" thi phap tuyen chi ve long ban tay <=> model tay phai cung the
      var normalToPalm = dataLooksRight == _modelNormalPointsToPalm;
      state.Score = (normalToPalm ? 1f : -1f) * _slotPriorStrength;
      state.NormalPointsToPalm = normalToPalm;
      state.Roll = 0f;
      state.PinchBlend = 0f;
      state.ShownSide = 0;
    }

    // Cap nhat nhan biet, chon model, dat tay ao. Tra ve rig dang hien (hoac null neu khong ve duoc).
    private Rig ShowHand(int handIndex, Vector3[] source, HandState state, bool imageMirrored)
    {
      var rawNormal = Vector3.Cross(source[5] - source[0], source[17] - source[0]);
      if (rawNormal.sqrMagnitude < 1e-8f) return null;

      // Hoc: ngon dang gap cho biet phap tuyen chi ve long hay mu ban tay
      state.Score = Mathf.Clamp(state.Score + _voteGain * PalmVote(source, rawNormal.normalized), -MaxScore, MaxScore);
      // Hysteresis: chi doi quyet dinh khi bang chung vuot nguong ngoai o nguoc lai
      if (state.Score > _switchThreshold) state.NormalPointsToPalm = true;
      else if (state.Score < -_switchThreshold) state.NormalPointsToPalm = false;

      var dataLooksRight = state.NormalPointsToPalm == _modelNormalPointsToPalm;
      var realIsRight = (dataLooksRight != imageMirrored) != _swapLeftRight;

      // Chon model: co du 2 model thi dung model dung loai tay that, khong thi chi co model tay phai
      var rig = (_leftRigs[handIndex] != null && !realIsRight) ? _leftRigs[handIndex] : _rightRigs[handIndex];
      // Du lieu khac chieu voi model (vd tay trai that nhung anh lat guong) thi lat guong cac diem
      var mirrorPoints = dataLooksRight != rig.IsRightHandModel;

      if (!Apply(rig, source, state, mirrorPoints)) return null;

      var side = rig.IsRightHandModel ? 1 : 2;
      if (_logSideChanges && side != state.ShownSide)
      {
        Debug.Log("[CartoonHandView] Slot " + handIndex + " now shows " + (rig.IsRightHandModel ? "RIGHT" : "LEFT") +
                  " hand (score " + state.Score.ToString("0.00") + ", imageMirrored " + imageMirrored + ")");
      }
      state.ShownSide = side;
      return rig;
    }

    // Moi ngon dai dang gap cho biet "long ban tay nam o phia nao" cua phap tuyen. Cho diem: +1 = long ban tay.
    private static float PalmVote(Vector3[] p, Vector3 unitNormal)
    {
      var vote = 0f;
      for (var f = 1; f < FingerPoints.Length; f++)
      {
        var chain = FingerPoints[f]; // khop goc, khop giua, ..., dau ngon
        var mcp = p[chain[0]];
        var pip = p[chain[1]];
        var tip = p[chain[3]];
        var a = pip - mcp;
        var b = tip - pip;
        var reach = tip - mcp;
        if (a.sqrMagnitude < 1e-10f || b.sqrMagnitude < 1e-10f || reach.sqrMagnitude < 1e-10f) continue;

        var bend = 1f - Vector3.Dot(a.normalized, b.normalized); // 0 = thang, 1 = gap vuong goc
        if (bend < 0.4f) continue;                               // ngon thang: khong noi duoc gi
        var side = Vector3.Dot(reach.normalized, unitNormal);
        if (Mathf.Abs(side) < 0.15f) continue;
        vote += Mathf.Sign(side) * Mathf.Min(bend, 1f);
      }
      return vote;
    }

    private bool Apply(Rig rig, Vector3[] source, HandState state, bool mirrorPoints)
    {
      var q = rig.Points;
      if (mirrorPoints)
      {
        // Lat guong cac diem qua mat phang doc long ban tay (qua khop giua, phap tuyen = huong ngang cua tay)
        var across = source[17] - source[5];
        if (across.sqrMagnitude < 1e-8f) return false;
        across.Normalize();
        for (var i = 0; i < q.Length; i++)
        {
          q[i] = source[i] - 2f * Vector3.Dot(source[i] - source[9], across) * across;
        }
      }
      else
      {
        for (var i = 0; i < q.Length; i++) q[i] = source[i];
      }

      var forward = q[9] - q[0];
      var length = forward.magnitude;
      var normal = Vector3.Cross(q[5] - q[0], q[17] - q[0]);
      if (length < 1e-4f || normal.sqrMagnitude < 1e-8f) return false;

      // Khung ban tay cua DU LIEU. Moi vector (co tay -> khop) doi sang toa do trong khung nay roi dat vao
      // khung HIEN THI, nen hinh dang ngon van la cua tay that.
      var toLocal = Quaternion.Inverse(Quaternion.LookRotation(forward, normal));

      // Khung HIEN THI tinh trong he toa do CAMERA: ngon chi len tren man hinh, mu ban tay huong ve camera.
      var cameraRotation = _viewTransform.rotation;
      var viewDirection = _viewTransform.InverseTransformDirection(forward);

      // Goc nghieng trai/phai theo huong tay tren anh. Khi ngon tay chi thang vao/ra camera, huong tren mat phang anh
      // gan nhu bang 0 va goc nhay lung tung => giam dan ve 0 trong truong hop do.
      var planarRatio = new Vector2(viewDirection.x, viewDirection.y).magnitude / Mathf.Max(viewDirection.magnitude, 1e-5f);
      var targetRoll = Mathf.Clamp(Mathf.Atan2(viewDirection.x, viewDirection.y) * Mathf.Rad2Deg * _yawFollow, -_maxYaw, _maxYaw);
      targetRoll *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.45f, planarRatio));
      var blend = _rollSmoothing > 0f ? 1f - Mathf.Exp(-Time.deltaTime / _rollSmoothing) : 1f;
      state.Roll = Mathf.Lerp(state.Roll, targetRoll, blend);

      // Phap tuyen model chi ve mu ban tay -> mu quay ve camera. Chi ve long ban tay -> nguoc lai
      var normalToward = rig.NormalPointsToPalm ? Vector3.forward : Vector3.back;
      var display = cameraRotation
                    * Quaternion.Euler(0f, 0f, -state.Roll)
                    * Quaternion.Euler(_pitchDown, 0f, 0f)
                    * Quaternion.LookRotation(Vector3.up, normalToward);
      var dataToDisplay = display * toLocal;

      // Dua tung xuong ve tu the nghi truoc khi xoay lai (tranh xoan tich luy qua cac frame)
      for (var i = 0; i < rig.AllBones.Length; i++) rig.AllBones[i].localRotation = rig.RestLocal[i];

      var rotation = display * rig.RestFrameInverse;
      var scale = length / rig.RestLength * _sizeMultiplier;
      var holder = rig.Holder;
      holder.rotation = rotation;
      holder.localScale = Vector3.one * scale;
      holder.position = source[0] - rotation * (rig.RestWristPosition * scale);

      // Ngon tay: moi dot xoay sao cho huong tu khop nay den khop ke tiep trung voi huong (da dat vao khung hien thi)
      for (var f = 0; f < rig.Chains.Length; f++)
      {
        var bones = rig.Chains[f];
        var points = FingerPoints[f];
        for (var k = 0; k < bones.Length - 1; k++)
        {
          var current = bones[k + 1].position - bones[k].position;
          var target = dataToDisplay * (q[points[k + 1]] - q[points[k]]);
          if (current.sqrMagnitude < 1e-10f || target.sqrMagnitude < 1e-10f) continue;
          bones[k].rotation = Quaternion.FromToRotation(current, target) * bones[k].rotation;
        }
      }

      // Khi chum, dau ngon cai + tro cua tay ao phai nam dung cho con tro (diem chum); con lai (xoe, NAM) thi khop goc
      // ngon giua nam dung cho con tro. Chuyen muot theo muc do chum.
      // Luu y: khi NAM tay, dau ngon cai cung cham ngon tro nhung do KHONG phai chum. Neu tinh la chum thi diem neo
      // doi tu giua long ban tay sang dau ngon => tay ao bi nhay sang ben. Phan biet bang ngon tro: chum thi dau ngon
      // tro con vuon ra xa hon khop giua, nam thi dau ngon tro cuon vao trong.
      var palmLength = Mathf.Max(Vector3.Distance(source[0], source[9]), 1e-4f);
      var pinchTarget = Mathf.InverseLerp(0.8f, 0.35f, Vector3.Distance(source[4], source[8]) / palmLength);
      var indexReach = Vector3.Distance(source[0], source[8]) / Mathf.Max(Vector3.Distance(source[0], source[6]), 1e-4f);
      pinchTarget *= Mathf.InverseLerp(0.95f, 1.15f, indexReach);
      var pinchStep = 1f - Mathf.Exp(-Time.deltaTime / 0.1f); // doi tu tu, khong giat
      state.PinchBlend = Mathf.Lerp(state.PinchBlend, pinchTarget, pinchStep);
      var pinch = state.PinchBlend;

      var realAnchor = Vector3.Lerp(source[9], (source[4] + source[8]) * 0.5f, pinch);
      var shownAnchor = Vector3.Lerp(rig.Chains[2][0].position,
        (rig.Chains[0][3].position + rig.Chains[1][3].position) * 0.5f, pinch);
      holder.position += realAnchor - shownAnchor;
      return true;
    }

    private void OnDisable()
    {
      for (var h = 0; h < HandCount; h++)
      {
        SetVisible(_rightRigs[h], false);
        SetVisible(_leftRigs[h], false);
        _states[h].WasTracked = false;
      }
    }

    private void OnDestroy()
    {
      for (var h = 0; h < HandCount; h++)
      {
        if (_rightRigs[h] != null && _rightRigs[h].Holder != null) Destroy(_rightRigs[h].Holder.gameObject);
        if (_leftRigs[h] != null && _leftRigs[h].Holder != null) Destroy(_leftRigs[h].Holder.gameObject);
      }
      if (_materialInstance != null) Destroy(_materialInstance);
    }
  }
}