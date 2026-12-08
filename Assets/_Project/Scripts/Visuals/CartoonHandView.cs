using HandTrackingProject.Processing;
using UnityEngine;

namespace HandTrackingProject.Visuals
{
  // Hien ban tay cartoon bang model 3D co rig. Than ban tay xoay theo co tay, tung dot ngon xoay theo cac diem
  // da lam muot cua LandmarkProcessor. Thay cho HandSkinView (tu tat HandSkinView khi chay).
  //
  // Dung 2 model: the_hand (tay phai) va the_hand_left (ban lat guong cua no). Code tu nhan ra tay that la
  // loai nao (tu cac ngon dang gap) roi chon model cung loai, nen KHONG can lat guong cac diem nua.
  // Neu o Mirrored Hand Prefab de trong thi quay ve cach cu (lat diem, ca 2 tay deu ra hinh tay cua model).
  [DefaultExecutionOrder(200)]
  public class CartoonHandView : MonoBehaviour
  {
    [Tooltip("Model tay goc (the_hand, da import).")]
    [SerializeField] private GameObject _handPrefab;
    [Tooltip("Model lat guong (the_hand_left, da import). De trong = lat diem nhu truoc.")]
    [SerializeField] private GameObject _mirroredHandPrefab;
    [Tooltip("Keo DebugMat vao day de phu mau cartoon len model (model goc khong co mau).")]
    [SerializeField] private Material _material;
    [SerializeField] private Color _color = new Color(1f, 0.92f, 0.8f);
    [Tooltip("Da do san tu file the_hand.glb (de TAT). Chi doi neu ban thay model khac va thay long/mu ban tay bi nguoc.")]
    [SerializeField] private bool _modelNormalPointsToPalm = false;
    [Tooltip("Phong to / thu nho so voi ban tay that.")]
    [SerializeField] private float _sizeMultiplier = 1.15f;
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
      public readonly Vector3[] Points = new Vector3[21];
    }

    private LandmarkProcessor _processor;
    // [tay trai/phai cua game][0 = model goc, 1 = model lat guong]
    private readonly Rig[][] _rigs = new Rig[HandCount][];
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

      _materialInstance = new Material(_material) { color = _color };
      for (var h = 0; h < HandCount; h++)
      {
        // Luc dau chua biet: gia su giong model. Se tu sua sau khi tay that gap ngon lan dau.
        _palmScore[h] = _modelNormalPointsToPalm ? 0.5f : -0.5f;
        var side = h == LandmarkProcessor.LeftIndex ? "Left" : "Right";
        _rigs[h] = new Rig[2];
        _rigs[h][0] = BuildRig(_handPrefab, side + "CartoonHand");
        if (_rigs[h][0] == null) { enabled = false; return; }

        if (_mirroredHandPrefab != null)
        {
          _rigs[h][1] = BuildRig(_mirroredHandPrefab, side + "CartoonHandMirrored");
          if (_rigs[h][1] == null) { enabled = false; return; }
        }
      }
    }

    private void Start()
    {
      if (!_hideOldSkin) return;
      var oldSkin = GetComponent<HandSkinView>();
      if (oldSkin != null) oldSkin.enabled = false;
    }

    private Rig BuildRig(GameObject prefab, string rigName)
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

      var rig = new Rig { Holder = holder, Chains = chains, AllBones = all };
      rig.RestLocal = new Quaternion[all.Length];
      for (var i = 0; i < all.Length; i++) rig.RestLocal[i] = all[i].localRotation;

      // Khung "ban tay" luc nghi (holder dang o goc toa do, khong xoay, ti le 1): co tay -> khop giua, phap tuyen.
      // Tinh rieng cho tung model, nen model lat guong tu co phap tuyen nguoc lai.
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
        var original = _rigs[h][0];
        var mirrored = _rigs[h][1];

        var shown = 0; // 0 = khong hien, 1 = model goc, 2 = model lat guong
        if (hand.IsTracked && IsSameTypeAsModel(h, hand.Positions, out var sameType))
        {
          if (mirrored != null)
          {
            // Co ca 2 model: chon model cung loai voi tay that, khong lat diem
            var rig = sameType ? original : mirrored;
            if (Apply(rig, hand.Positions, false)) shown = sameType ? 1 : 2;
          }
          else if (Apply(original, hand.Positions, !sameType))
          {
            shown = 1; // cach cu: chi co 1 model, lat diem khi khac loai
          }
        }

        original.Holder.gameObject.SetActive(shown == 1);
        if (mirrored != null) mirrored.Holder.gameObject.SetActive(shown == 2);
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

    // Tay that co cung loai (trai/phai) voi model goc khong? Hoc dan tu cac ngon dang gap.
    private bool IsSameTypeAsModel(int handIndex, Vector3[] source, out bool sameType)
    {
      sameType = true;
      var rawNormal = Vector3.Cross(source[5] - source[0], source[17] - source[0]);
      if (rawNormal.sqrMagnitude < 1e-8f) return false;

      _palmScore[handIndex] = Mathf.Clamp(_palmScore[handIndex] + 0.15f * PalmVote(source, rawNormal.normalized), -3f, 3f);
      var trackedPointsToPalm = _palmScore[handIndex] > 0f;
      sameType = trackedPointsToPalm == _modelNormalPointsToPalm;
      return true;
    }

    private bool Apply(Rig rig, Vector3[] source, bool mirrorPoints)
    {
      var q = rig.Points;
      if (mirrorPoints)
      {
        // Chi dung khi khong co model lat guong: lat cac diem qua mat phang doc long ban tay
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

      // Dua tung xuong ve tu the nghi truoc khi xoay lai (tranh xoan tich luy qua cac frame)
      for (var i = 0; i < rig.AllBones.Length; i++) rig.AllBones[i].localRotation = rig.RestLocal[i];

      // Than ban tay: xoay theo khung co tay, phong theo chieu dai long ban tay
      var rotation = Quaternion.LookRotation(forward, normal) * rig.RestFrameInverse;
      var scale = length / rig.RestLength * _sizeMultiplier;
      var holder = rig.Holder;
      holder.rotation = rotation;
      holder.localScale = Vector3.one * scale;
      holder.position = q[0] - rotation * (rig.RestWristPosition * scale);

      // Ngon tay: moi dot xoay sao cho huong tu khop nay den khop ke tiep trung voi huong cua tay that
      for (var f = 0; f < rig.Chains.Length; f++)
      {
        var bones = rig.Chains[f];
        var points = FingerPoints[f];
        for (var k = 0; k < bones.Length - 1; k++)
        {
          var current = bones[k + 1].position - bones[k].position;
          var target = q[points[k + 1]] - q[points[k]];
          if (current.sqrMagnitude < 1e-10f || target.sqrMagnitude < 1e-10f) continue;
          bones[k].rotation = Quaternion.FromToRotation(current, target) * bones[k].rotation;
        }
      }
      return true;
    }

    private void OnDisable()
    {
      foreach (var pair in _rigs)
      {
        if (pair == null) continue;
        foreach (var rig in pair)
        {
          if (rig != null && rig.Holder != null) rig.Holder.gameObject.SetActive(false);
        }
      }
    }

    private void OnDestroy()
    {
      foreach (var pair in _rigs)
      {
        if (pair == null) continue;
        foreach (var rig in pair)
        {
          if (rig != null && rig.Holder != null) Destroy(rig.Holder.gameObject);
        }
      }
      if (_materialInstance != null) Destroy(_materialInstance);
    }
  }
}