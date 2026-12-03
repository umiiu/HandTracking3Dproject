using HandTrackingProject.Gestures;
using HandTrackingProject.Processing;
using UnityEngine;

namespace HandTrackingProject.Interaction
{
  // Noi ban tay voi vat the: chon, cam, di chuyen, tha, day. Khong biet gi ve camera/MediaPipe.
  // Execution order 100: luon chay SAU GestureDetector/LandmarkProcessor (mac dinh 0) trong cung frame.
  [DefaultExecutionOrder(100)]
  public class HandController : MonoBehaviour
  {
    [Tooltip("Tay cach vat bao xa thi chon duoc.")]
    [SerializeField] private float _reach = 0.4f;
    [SerializeField] private float _pusherRadius = 0.35f;

    [Header("Hung vat bang long ban tay")]
    [Tooltip("Vat lech ngang toi da bao nhieu so voi giua ban tay thi van hung duoc.")]
    [SerializeField] private float _catchWidth = 0.6f;
    [Tooltip("Day vat cach long ban tay bao xa thi tinh la cham.")]
    [SerializeField] private float _catchMargin = 0.3f;
    [Tooltip("Day vat nam cao hon tam long ban tay bao nhieu. Giam neu con ho, tang neu vat lun vao tay.")]
    [SerializeField] private float _carryHeight = 0.08f;
    [Tooltip("Ha tay xuong nhanh hon toc do nay thi vat roi khoi tay.")]
    [SerializeField] private float _dropSpeed = 4f;

    // Co tay va cac goc ngon: vung long ban tay
    private static readonly int[] PalmLandmarks = { 0, 5, 9, 13, 17 };

    private class Hand
    {
      public HandInteractable Hover;
      public HandInteractable Held;
      public bool HeldUsesPinchPoint; // vat dang cam theo diem chum (true) hay long ban tay (false)
      public bool WasClosed;
      public Rigidbody Pusher; // qua cau vo hinh o long ban tay de day vat
      public Vector3 PalmPoint;
      public HandInteractable Carried; // vat dang nam tren tay
      public float PreviousPalmY;
      public float VerticalSpeed;
      public float CatchCooldown;
      public bool WasTracked;
    }

    private readonly Hand[] _hands = { new Hand(), new Hand() };
    private readonly Collider[] _found = new Collider[16];
    private LandmarkProcessor _processor;
    private GestureDetector _gestures;

    private void Awake()
    {
      _processor = GetComponent<LandmarkProcessor>();
      _gestures = GetComponent<GestureDetector>();
      if (_processor == null || _gestures == null)
      {
        Debug.LogError("HandController needs LandmarkProcessor and GestureDetector.");
        enabled = false;
        return;
      }

      for (var i = 0; i < _hands.Length; i++)
      {
        var pusher = new GameObject("HandPusher" + i);
        pusher.AddComponent<SphereCollider>().radius = _pusherRadius;
        _hands[i].Pusher = pusher.AddComponent<Rigidbody>();
        _hands[i].Pusher.isKinematic = true;
        pusher.SetActive(false);
      }
    }

    private void LateUpdate()
    {
      for (var i = 0; i < _hands.Length; i++) UpdateHand(i);
    }

    private void UpdateHand(int index)
    {
      var hand = _hands[index];
      var tracked = _processor.GetHand(index);
      var gesture = tracked.IsTracked ? _gestures.GetGesture(index) : HandGesture.None;
      var closed = gesture == HandGesture.Pinch || gesture == HandGesture.Fist;

      var point = Vector3.zero;
      if (tracked.IsTracked)
      {
        var p = tracked.Positions;
        hand.PalmPoint = ToPlayPlane(p[9]);
        // Chum: diem giua 2 dau ngon. Cac truong hop khac: giua long ban tay.
        point = gesture == HandGesture.Pinch ? ToPlayPlane((p[4] + p[8]) * 0.5f) : hand.PalmPoint;
      }

      UpdateSpeed(hand, tracked.IsTracked);
      var support = tracked.IsTracked ? SupportPoint(tracked) : Vector3.zero;
      UpdateCarry(hand, tracked.IsTracked, gesture, closed, support);

      // Chi day vat khi xoe tay, khong dang do vat nao va khong co vat ngay phia tren
      var push = gesture == HandGesture.OpenPalm && hand.Carried == null && !HasItemAbove(support);
      if (push && !hand.Pusher.gameObject.activeSelf)
      {
        hand.Pusher.transform.position = hand.PalmPoint;
        hand.Pusher.position = hand.PalmPoint;
      }
      hand.Pusher.gameObject.SetActive(push);

      if (hand.Held != null)
      {
        if (closed)
        {
          // Chum cam theo diem giua 2 dau ngon, nam cam theo long ban tay. Neu doi kieu giua chung
          // ma khong tinh lai offset thi vat bi keo vot mot doan => tinh lai (Rebase) o day.
          var usePinchPoint = gesture == HandGesture.Pinch;
          if (usePinchPoint != hand.HeldUsesPinchPoint)
          {
            hand.Held.Rebase(point);
            hand.HeldUsesPinchPoint = usePinchPoint;
          }
          hand.Held.MoveHold(point);
        }
        else
        {
          hand.Held.EndHold();
          hand.Held = null;
        }
      }
      else if (hand.Carried == null)
      {
        var nearest = tracked.IsTracked ? FindNearest(point) : null;
        if (nearest != hand.Hover)
        {
          if (hand.Hover != null) hand.Hover.SetHover(false);
          hand.Hover = nearest;
        }
        if (nearest != null) nearest.SetHover(true);

        // Chi cam khi VUA chum/nam, de khong "quet" tay dang nam ma hut vat
        if (closed && !hand.WasClosed && nearest != null)
        {
          hand.Held = nearest;
          hand.HeldUsesPinchPoint = gesture == HandGesture.Pinch;
          hand.Hover = null;
          nearest.BeginHold(point);
        }
      }

      hand.WasClosed = closed;
    }

    private void UpdateSpeed(Hand hand, bool isTracked)
    {
      if (isTracked && hand.WasTracked && Time.deltaTime > 0f)
      {
        var speed = (hand.PalmPoint.y - hand.PreviousPalmY) / Time.deltaTime;
        hand.VerticalSpeed = Mathf.Lerp(hand.VerticalSpeed, speed, 1f - Mathf.Exp(-Time.deltaTime / 0.05f));
      }
      else hand.VerticalSpeed = 0f;

      hand.WasTracked = isTracked;
      hand.PreviousPalmY = hand.PalmPoint.y;
      hand.CatchCooldown -= Time.deltaTime;
    }

    // Diem do vat: giua long ban tay (khong tinh dau ngon, vi ngon cong len lam vat bi ho)
    private Vector3 SupportPoint(ProcessedHand tracked)
    {
      var sum = Vector3.zero;
      foreach (var index in PalmLandmarks) sum += ToPlayPlane(tracked.Positions[index]);
      var center = sum / PalmLandmarks.Length;
      center.y += _carryHeight;
      return center;
    }

    private void UpdateCarry(Hand hand, bool isTracked, HandGesture gesture, bool closed, Vector3 support)
    {
      if (hand.Carried != null)
      {
        // Roi khi: mat tay, chum/nam, hoac ha tay xuong that nhanh.
        // Gesture None (nhan chap chon) thi van giu.
        if (!isTracked || closed || hand.VerticalSpeed < -_dropSpeed)
        {
          var item = hand.Carried;
          hand.Carried = null;
          hand.CatchCooldown = 0.4f;
          item.EndHold();

          // Chum/nam khi dang do vat => chuyen sang cam vat do.
          // Ban dau cam theo long ban tay; neu dang chum thi doan Held o UpdateHand se Rebase sang diem chum.
          if (isTracked && closed)
          {
            hand.Held = item;
            hand.HeldUsesPinchPoint = false;
            item.BeginHold(hand.PalmPoint);
          }
        }
        else hand.Carried.MoveHold(support);
        return;
      }

      if (gesture != HandGesture.OpenPalm || hand.Held != null || hand.CatchCooldown > 0f) return;
      if (hand.VerticalSpeed < -0.5f) return; // tay dang di xuong thi khong hung

      var found = FindOnTop(support);
      if (found == null) return;

      if (hand.Hover != null) hand.Hover.SetHover(false);
      hand.Hover = null;
      hand.Carried = found;
      found.BeginCarry(support);
    }

    // Vat co day vua cham long ban tay (tu tren roi xuong, hoac tay nang len cham vao)
    private HandInteractable FindOnTop(Vector3 support)
    {
      var count = Physics.OverlapSphereNonAlloc(support, _catchWidth + _catchMargin, _found);
      for (var i = 0; i < count; i++)
      {
        var item = _found[i].GetComponent<HandInteractable>();
        if (item == null || item.IsHeld) continue;

        var bounds = _found[i].bounds;
        var gap = bounds.min.y - support.y;
        if (Mathf.Abs(bounds.center.x - support.x) <= _catchWidth &&
            bounds.center.y > support.y && Mathf.Abs(gap) <= _catchMargin)
        {
          return item;
        }
      }
      return null;
    }

    private bool HasItemAbove(Vector3 support)
    {
      var count = Physics.OverlapSphereNonAlloc(support, _catchWidth + 0.6f, _found);
      for (var i = 0; i < count; i++)
      {
        if (_found[i].GetComponent<HandInteractable>() != null &&
            _found[i].bounds.center.y > support.y &&
            Mathf.Abs(_found[i].bounds.center.x - support.x) <= _catchWidth)
        {
          return true;
        }
      }
      return false;
    }

    private void FixedUpdate()
    {
      foreach (var hand in _hands)
      {
        if (hand.Pusher.gameObject.activeSelf) hand.Pusher.MovePosition(hand.PalmPoint);
      }
    }

    // Tracking chua do duoc tay gan/xa that, nen dua diem ve cung mat phang voi vat
    private Vector3 ToPlayPlane(Vector3 world)
    {
      var view = _processor.ViewCamera.transform;
      var local = view.InverseTransformPoint(world);
      local *= _processor.Distance / Mathf.Max(local.z, 0.01f); // giu nguyen vi tri tren man hinh
      return view.TransformPoint(local);
    }

    private HandInteractable FindNearest(Vector3 point)
    {
      var count = Physics.OverlapSphereNonAlloc(point, _reach, _found);
      HandInteractable best = null;
      var bestDistance = float.MaxValue;

      for (var i = 0; i < count; i++)
      {
        var item = _found[i].GetComponent<HandInteractable>();
        if (item == null || item.IsHeld) continue;

        var distance = Vector3.Distance(point, item.transform.position);
        if (distance < bestDistance)
        {
          best = item;
          bestDistance = distance;
        }
      }
      return best;
    }

    private void OnDisable()
    {
      foreach (var hand in _hands)
      {
        if (hand.Held != null) hand.Held.EndHold();
        hand.Held = null;
        if (hand.Carried != null) hand.Carried.EndHold();
        hand.Carried = null;
        if (hand.Pusher != null) hand.Pusher.gameObject.SetActive(false);
      }
    }

    // Huy cac object "HandPusher" tu tao o Awake, tranh de lai rac trong scene
    private void OnDestroy()
    {
      foreach (var hand in _hands)
      {
        if (hand.Pusher != null) Destroy(hand.Pusher.gameObject);
        hand.Pusher = null;
      }
    }
  }
}