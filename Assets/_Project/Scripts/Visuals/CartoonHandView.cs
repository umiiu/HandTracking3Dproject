using HandTrackingProject.Processing;
using UnityEngine;

namespace HandTrackingProject.Visuals
{
  // Hien ban tay cartoon theo goc nhin cua NGUOI CHOI: mu ban tay quay ve phia nguoi choi, ngon chi len tren
  // man hinh va hoi nghieng vao trong. Tu the dat theo CAMERA (khong theo mat ban) nen luon thay ro ban tay.
  // Do cong cua tung ngon lay tu tay that. Tay trai dung model tay trai, tay phai dung model tay phai.
  [DefaultExecutionOrder(200)]
  public class CartoonHandView : MonoBehaviour
  {
    [Header("Model")]
    [Tooltip("Model tay PHAI (the_hand, da import).")]
    [SerializeField] private GameObject _handPrefab;
    [Tooltip("Model tay TRAI (the_hand_left, ban lat guong). De trong thi dung chung model tay phai.")]
    [SerializeField] private GameObject _mirroredHandPrefab;
    [Tooltip("Keo DebugMat vao day de phu mau cartoon len model (model goc khong co mau).")]
    [SerializeField] private Material _material;
    [SerializeField] private Color _color = new Color(1f, 0.92f, 0.8f);
    [Tooltip("Da do san tu file the_hand.glb (de TAT). Chi doi neu ban doi sang model tay khac.")]
    [SerializeField] private bool _modelNormalPointsToPalm = false;

    [Header("Goc nhin cua nguoi choi")]
    [Tooltip("Ngon tay nghieng vao trong man hinh bao nhieu do (0 = chi thang len tren man hinh, 90 = chi thang vao man hinh). Nen 30-45.")]
    [SerializeField] private float _pitchDown = 35f;
    [Tooltip("Tay ao nghieng trai/phai theo tay that bao nhieu. 0 = luon thang, 1 = theo het.")]
    [SerializeField, Range(0f, 1f)] private float _yawFollow = 0.6f;
    [Tooltip("Goc nghieng toi da sang trai/phai (do).")]
    [SerializeField] private float _maxYaw = 70f;
    [Tooltip("Tick neu tay trai that lai hien thanh tay phai (nhan trai/phai bi doi cho). Doi truoc khi bam Play.")]
    [SerializeField] private bool _swapLeftRight = false;

    [Header("Hien thi")]
    [Tooltip("Phong to / thu nho so voi ban tay that. Nho hon 1 thi tay ao nho hon tay that, do che vat.")]
    [SerializeField] private float _sizeMultiplier = 0.8f;
    [Tooltip("Tu tat HandSkinView (ban tay ong tron cu) khi dung tay cartoon.")]
    [SerializeField] private bool _hideOldSkin = true;

    private const int HandCount = 2;
    private const string WristBone = "Hand_Base_02";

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
      public bool NormalPointsToPalm; // phap tuyen (cong thuc) cua model nay chi ve long ban tay hay mu ban tay
      public readonly Vector3[] Points = new Vector3[21];
    }

    private LandmarkProcessor _processor;
    private readonly Rig[] _rigs = new Rig[HandCount];
    // Diem > 0: phap tuyen cua tay that chi ve long ban tay. < 0: chi ve mu ban tay. Cang xa 0 cang chac.
    private readonly float[] _palmScore = new float[HandCount];
    private Material _materialInstance;

    private void Awake()
    {
      _processor = GetComponent<LandmarkProcessor>();
      if (_processor == null || _handPrefab == null || _material == null)
      {
        Debug.LogError("CartoonHandView needs LandmarkProcessor on the same GameObject, plus Hand Prefab and Material assigned.");
        enabled = false;
        return;
      }
      if (_mirroredHandPrefab == null)
      {
        Debug.LogWarning("CartoonHandView: Mirrored Hand Prefab trong, tay trai se dung chung model tay phai.");
      }

      _materialInstance = new Material(_material) { color = _color };
      for (var h = 0; h < HandCount; h++)
      {
        var isLeftHand = (h == LandmarkProcessor.LeftIndex) != _swapLeftRight;
        var useMirrored = isLeftHand && _mirroredHandPrefab != null;
        _rigs[h] = BuildRig(useMirrored ? _mirroredHandPrefab : _handPrefab,
          isLeftHand ? "LeftCartoonHand" : "RightCartoonHand",
          useMirrored ? !_modelNormalPointsToPalm : _modelNormalPointsToPalm);
        if (_rigs[h] == null)
        {
          enabled = false;
          return;
        }

        // Gia thuyet ban dau (tu anh thuc te): du lieu tay trai la hinh "tay phai" va nguoc lai (anh bi soi guong).
        // Se tu sua khi tay that gap ngon.
        _palmScore[h] = h == LandmarkProcessor.LeftIndex ? -0.5f : 0.5f;
      }
    }

    private void Start()
    {
      if (!_hideOldSkin) return;
      var oldSkin = GetComponent<HandSkinView>();
      if (oldSkin != null) oldSkin.enabled = false;
    }

    private Rig BuildRig(GameObject prefab, string rigName, bool normalPointsToPalm)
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

      var rig = new Rig { Holder = holder, Chains = chains, AllBones = all, NormalPointsToPalm = normalPointsToPalm };
      rig.RestLocal = new Quaternion[all.Length];
      for (var i = 0; i < all.Length; i++) rig.RestLocal[i] = all[i].localRotation;

      // Khung "ban tay" luc nghi (holder dang o goc toa do, khong xoay, ti le 1): co tay -> khop giua, phap tuyen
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
      for (var h = 0; h < HandCount; h++)
      {
        var hand = _processor.GetHand(h);
        var shown = hand.IsTracked && Apply(_rigs[h], hand.Positions, h);
        _rigs[h].Holder.gameObject.SetActive(shown);
      }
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

    private bool Apply(Rig rig, Vector3[] source, int handIndex)
    {
      var rawNormal = Vector3.Cross(source[5] - source[0], source[17] - source[0]);
      var across = source[17] - source[5];
      if (rawNormal.sqrMagnitude < 1e-8f || across.sqrMagnitude < 1e-8f) return false;
      across.Normalize();

      // Hoc xem du lieu tay that co phap tuyen chi ve long hay mu ban tay (tu cac ngon dang gap)
      _palmScore[handIndex] = Mathf.Clamp(_palmScore[handIndex] + 0.15f * PalmVote(source, rawNormal.normalized), -3f, 3f);
      var trackedPointsToPalm = _palmScore[handIndex] > 0f;

      // Du lieu khac chieu voi model (anh bi soi guong): lat guong cac diem qua mat phang doc long ban tay
      var mirror = trackedPointsToPalm != rig.NormalPointsToPalm;
      var q = rig.Points;
      for (var i = 0; i < q.Length; i++)
      {
        q[i] = mirror ? source[i] - 2f * Vector3.Dot(source[i] - source[9], across) * across : source[i];
      }

      var forward = q[9] - q[0];
      var length = forward.magnitude;
      var normal = Vector3.Cross(q[5] - q[0], q[17] - q[0]);
      if (length < 1e-4f || normal.sqrMagnitude < 1e-8f) return false;

      // Khung ban tay cua DU LIEU. Moi vector (co tay -> khop) doi sang toa do trong khung nay roi dat vao
      // khung HIEN THI, nen hinh dang ngon van la cua tay that.
      var toLocal = Quaternion.Inverse(Quaternion.LookRotation(forward, normal));

      // Khung HIEN THI tinh trong he toa do CAMERA: ngon chi len tren man hinh, mu ban tay huong ve camera.
      // 1) base: forward = len tren (camera up), phap tuyen mu ban tay = ve phia camera (Vector3.back)
      // 2) nghieng ngon vao trong man hinh (quanh truc ngang cua camera) -> thay duoc ca mu va ngon
      // 3) nghieng trai/phai (quanh truc nhin cua camera) theo huong tay that tren anh webcam
      var cameraRotation = _processor.ViewCamera.transform.rotation;
      var viewDirection = _processor.ViewCamera.transform.InverseTransformDirection(forward);
      var roll = Mathf.Clamp(Mathf.Atan2(viewDirection.x, viewDirection.y) * Mathf.Rad2Deg * _yawFollow, -_maxYaw, _maxYaw);
      // Phap tuyen model chi ve mu ban tay -> mu quay ve camera. Chi ve long ban tay -> nguoc lai
      var normalToward = rig.NormalPointsToPalm ? Vector3.forward : Vector3.back;
      var display = cameraRotation
                    * Quaternion.Euler(0f, 0f, -roll)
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

      // Khi chum, dau ngon cai + tro cua tay ao phai nam dung cho con tro (diem chum); khi xoe, khop goc ngon giua
      // nam dung cho con tro (giua long ban tay). Chuyen muot theo muc do chum.
      var palmLength = Mathf.Max(Vector3.Distance(source[0], source[9]), 1e-4f);
      var pinch = Mathf.InverseLerp(0.8f, 0.35f, Vector3.Distance(source[4], source[8]) / palmLength);
      var realAnchor = Vector3.Lerp(source[9], (source[4] + source[8]) * 0.5f, pinch);
      var shownAnchor = Vector3.Lerp(rig.Chains[2][0].position,
        (rig.Chains[0][3].position + rig.Chains[1][3].position) * 0.5f, pinch);
      holder.position += realAnchor - shownAnchor;
      return true;
    }

    private void OnDisable()
    {
      foreach (var rig in _rigs)
      {
        if (rig != null && rig.Holder != null) rig.Holder.gameObject.SetActive(false);
      }
    }

    private void OnDestroy()
    {
      foreach (var rig in _rigs)
      {
        if (rig != null && rig.Holder != null) Destroy(rig.Holder.gameObject);
      }
      if (_materialInstance != null) Destroy(_materialInstance);
    }
  }
}