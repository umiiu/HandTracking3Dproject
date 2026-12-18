using System.Collections.Generic;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Lam nhan vat (model 3D) di bo:
  //  1. Neu model co clip di bo (Animation hoac Animator) thi phat clip do.
  //  2. Khong co thi tim xuong tay / chan theo ten va vung theo nhip buoc (ha tay xuong, vung tay chan nguoc nhau).
  //  3. Khong co xuong thi chi nghieng nguoi + lac nhe.
  // Chu nhan (CustomerView / StreetLife) chi can dat Walking va Speed.
  public class WalkAnimator : MonoBehaviour
  {
    private const float ArmSwing = 38f;
    private const float LegSwing = 32f;
    private static readonly HashSet<string> Logged = new HashSet<string>();

    private class Limb
    {
      public Transform Bone;
      public Quaternion RestLocal;
      public Quaternion Drop = Quaternion.identity;
      public int Side;
      public bool IsArm;
    }

    public bool Walking { get; set; }
    public float Speed { get; set; } = 3f;

    private readonly List<Limb> _limbs = new List<Limb>();
    private Transform _frame;
    private Transform _visual;
    private Quaternion _visualRest;
    private float _lean, _sway, _leanSign, _swingSign;
    private float _phase, _amp;

    private bool _hasClips;
    private Animation _legacy;
    private string _walkClip, _idleClip, _currentClip;
    private Animator _animator;
    private string _mecanimBool, _mecanimFloat, _walkState, _idleState;

    // visual = model; frame = vat cha cua model (than nhan vat, xoay theo huong di);
    // facesMinusZ = model sau khi dat nhin ve phia -z (khach o quay: true; nguoi di bo: false)
    public void Initialize(Transform visual, Transform frame, string label, float leanDegrees, float swayDegrees,
      bool facesMinusZ)
    {
      _visual = visual;
      _frame = frame;
      _visualRest = visual.localRotation;
      _lean = leanDegrees;
      _sway = swayDegrees;
      _leanSign = facesMinusZ ? -1f : 1f;
      _swingSign = facesMinusZ ? 1f : -1f;
      _phase = Random.Range(0f, 6.28f);

      var info = SetupClips();
      if (!_hasClips) FindLimbs();

      if (Logged.Add(label))
      {
        var text = "[WalkAnimator] " + label + ": " + info;
        if (_hasClips) text += "-> dung clip co san.";
        else if (_limbs.Count == 4) text += "-> khong co clip, vung tay chan theo xuong.";
        else
        {
          text += "-> khong thay du xuong tay/chan (tim thay " + _limbs.Count + "/4), chi nghieng nguoi. Ten cac node: ";
          var names = new List<string>();
          foreach (var t in _visual.GetComponentsInChildren<Transform>(true))
          {
            names.Add(t.name);
            if (names.Count >= 40) break;
          }
          text += string.Join(", ", names);
        }
        Debug.Log(text);
      }
    }

    // ---------------- Clip co san ----------------

    private string SetupClips()
    {
      var info = "";
      _legacy = _visual.GetComponentInChildren<Animation>(true);
      if (_legacy != null)
      {
        var names = new List<string>();
        foreach (AnimationState state in _legacy) names.Add(state.name);
        info += "Animation clips [" + string.Join(", ", names) + "] ";
        _walkClip = Pick(names, "walk", "run");
        _idleClip = Pick(names, "idle", "stand", "breath");
        if (_walkClip != null)
        {
          _legacy[_walkClip].wrapMode = WrapMode.Loop;
          if (_idleClip != null) _legacy[_idleClip].wrapMode = WrapMode.Loop;
          _legacy.playAutomatically = false;
          _legacy.Stop();
          _hasClips = true;
        }
        else
        {
          _legacy.enabled = false; // clip khac (khong phai di bo): tat de khong tranh quyen
        }
      }

      if (!_hasClips)
      {
        _animator = _visual.GetComponentInChildren<Animator>(true);
        if (_animator != null && _animator.runtimeAnimatorController != null)
        {
          _animator.applyRootMotion = false;
          var parameters = new List<string>();
          foreach (var p in _animator.parameters)
          {
            parameters.Add(p.name);
            var n = p.name.ToLowerInvariant();
            if (p.type == AnimatorControllerParameterType.Bool && (n.Contains("walk") || n.Contains("move")))
              _mecanimBool = p.name;
            else if (p.type == AnimatorControllerParameterType.Float &&
                     (n.Contains("speed") || n.Contains("walk") || n.Contains("move")))
              _mecanimFloat = p.name;
          }
          info += "Animator params [" + string.Join(", ", parameters) + "] ";

          if (_mecanimBool == null && _mecanimFloat == null)
          {
            if (_animator.HasState(0, Animator.StringToHash("Walk"))) _walkState = "Walk";
            if (_animator.HasState(0, Animator.StringToHash("Idle"))) _idleState = "Idle";
          }
          _hasClips = _mecanimBool != null || _mecanimFloat != null || _walkState != null;
        }
        if (_animator != null && !_hasClips) _animator.enabled = false;
      }
      return info;
    }

    private static string Pick(List<string> names, params string[] tokens)
    {
      foreach (var name in names)
      {
        var lower = name.ToLowerInvariant();
        foreach (var token in tokens)
        {
          if (lower.Contains(token)) return name;
        }
      }
      return null;
    }

    private void UpdateClips()
    {
      if (_legacy != null && _walkClip != null)
      {
        var want = Walking ? _walkClip : _idleClip;
        if (want != _currentClip)
        {
          _currentClip = want;
          if (want != null) _legacy.CrossFade(want, 0.2f);
          else
          {
            // Khong co clip dung yen: dua clip di bo ve khung dau tien
            _legacy.Stop();
            var s = _legacy[_walkClip];
            s.enabled = true;
            s.weight = 1f;
            s.normalizedTime = 0f;
            _legacy.Sample();
            s.enabled = false;
          }
        }
        if (Walking) _legacy[_walkClip].speed = Mathf.Clamp(Speed / 2.5f, 0.5f, 2f);
        return;
      }

      if (_animator == null) return;
      if (_mecanimBool != null) _animator.SetBool(_mecanimBool, Walking);
      if (_mecanimFloat != null) _animator.SetFloat(_mecanimFloat, Walking ? Speed : 0f);
      if (_walkState != null)
      {
        var want = Walking ? _walkState : (_idleState ?? _walkState);
        if (want != _currentClip)
        {
          _currentClip = want;
          _animator.CrossFade(want, 0.2f);
        }
      }
    }

    // ---------------- Tim xuong tay / chan ----------------

    private static bool IsArm(string n) =>
      n.Contains("arm") && !n.Contains("armature") && !n.Contains("fore") && !n.Contains("lower") && !n.Contains("hand");

    private static bool IsLeg(string n) =>
      n.Contains("leg") && !n.Contains("legging") && !n.Contains("lower") && !n.Contains("foot");

    private void FindLimbs()
    {
      var renderers = _visual.GetComponentsInChildren<Renderer>(true);
      if (renderers.Length == 0) return;
      var bounds = renderers[0].bounds;
      for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
      var centerX = _frame.InverseTransformPoint(bounds.center).x;

      var arms = new List<Transform>();
      var legs = new List<Transform>();
      foreach (var t in _visual.GetComponentsInChildren<Transform>(true))
      {
        if (t == _visual) continue;
        var name = t.name.ToLowerInvariant();
        var parentName = t.parent != null ? t.parent.name.ToLowerInvariant() : "";
        if (IsArm(name) && !IsArm(parentName)) arms.Add(t);
        else if (IsLeg(name) && !IsLeg(parentName)) legs.Add(t);
      }
      AddPair(arms, true, centerX);
      AddPair(legs, false, centerX);
    }

    private int SideOf(Transform t, float centerX) =>
      _frame.InverseTransformPoint(t.position).x - centerX >= 0f ? 1 : -1;

    private void AddPair(List<Transform> bones, bool isArm, float centerX)
    {
      if (bones.Count != 2) return;
      if (SideOf(bones[0], centerX) == SideOf(bones[1], centerX)) return;

      foreach (var bone in bones)
      {
        var limb = new Limb { Bone = bone, RestLocal = bone.localRotation, Side = SideOf(bone, centerX), IsArm = isArm };
        if (isArm) limb.Drop = ComputeDrop(bone, limb.Side);
        _limbs.Add(limb);
      }
    }

    // Goc xoay de ha canh tay (dang dang ngang kieu chu T) xuong thang, hoi lech ra ngoai
    private Quaternion ComputeDrop(Transform bone, int side)
    {
      var dir = Vector3.zero;
      if (bone.childCount > 0) dir = _frame.InverseTransformDirection(bone.GetChild(0).position - bone.position);
      if (dir.sqrMagnitude < 1e-4f)
      {
        var r = bone.GetComponentInChildren<Renderer>();
        if (r == null) return Quaternion.identity;
        dir = _frame.InverseTransformDirection(r.bounds.center - bone.position);
      }
      if (dir.sqrMagnitude < 1e-6f) return Quaternion.identity;

      var target = new Vector3(side * 0.12f, -1f, 0f).normalized;
      var q = Quaternion.FromToRotation(dir.normalized, target);
      return Quaternion.Angle(Quaternion.identity, q) > 100f ? Quaternion.identity : q;
    }

    // Xoay xuong theo he truc cua vat cha (frame), khong phu thuoc truc cuc bo cua xuong
    private static void RotateInFrame(Transform bone, Quaternion frame, Quaternion q)
    {
      bone.rotation = frame * q * Quaternion.Inverse(frame) * bone.rotation;
    }

    private void LateUpdate()
    {
      if (_visual == null || _frame == null) return;

      _amp = Mathf.MoveTowards(_amp, Walking ? 1f : 0f, Time.deltaTime * 5f);
      _phase += Time.deltaTime * Mathf.Max(0.5f, Speed) * 3.2f;

      if (_hasClips)
      {
        UpdateClips();
        return;
      }

      _visual.localRotation = Quaternion.Euler(_lean * _leanSign * _amp, 0f, _sway * Mathf.Sin(_phase * 0.5f) * _amp) *
                              _visualRest;

      var frame = _frame.rotation;
      for (var i = 0; i < _limbs.Count; i++)
      {
        var limb = _limbs[i];
        if (limb.Bone == null) continue;

        limb.Bone.localRotation = limb.RestLocal;
        RotateInFrame(limb.Bone, frame, limb.Drop);

        var swing = Mathf.Sin(_phase) * (limb.IsArm ? ArmSwing : LegSwing) * _amp * _swingSign *
                    (limb.IsArm ? limb.Side : -limb.Side);
        if (Mathf.Abs(swing) > 0.01f) RotateInFrame(limb.Bone, frame, Quaternion.AngleAxis(swing, Vector3.right));
      }
    }
  }
}