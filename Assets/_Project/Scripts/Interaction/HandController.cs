using HandTrackingProject.Gestures;
using HandTrackingProject.Processing;
using UnityEngine;

namespace HandTrackingProject.Interaction
{
  // Noi ban tay voi vat the: chon, cam, di chuyen, tha. Chi tuong tac bang CHUM hoac NAM.
  // Tay chi vao dau tren ban thi chon vat o do (tia tu camera qua tay). Execution order 100: chay SAU GestureDetector.
  [DefaultExecutionOrder(100)]
  public class HandController : MonoBehaviour
  {
    [Tooltip("Ban kinh vung chon quanh tia cua tay (don vi Unity). Lon hon = de nhat hon.")]
    [SerializeField] private float _pickRadius = 0.3f;
    [SerializeField] private float _maxPickDistance = 60f;

    private class Hand
    {
      public HandInteractable Hover;
      public HandInteractable Held;
      public bool WasClosed;
    }

    private readonly Hand[] _hands = { new Hand(), new Hand() };
    private readonly RaycastHit[] _hits = new RaycastHit[32];
    private LandmarkProcessor _processor;
    private GestureDetector _gestures;
    private PlayField _field;

    private void Awake()
    {
      _processor = GetComponent<LandmarkProcessor>();
      _gestures = GetComponent<GestureDetector>();
      if (_processor == null || _gestures == null)
      {
        Debug.LogError("HandController needs LandmarkProcessor and GestureDetector.");
        enabled = false;
      }
    }

    private void LateUpdate()
    {
      if (_field == null) _field = GetComponent<PlayField>(); // do BurgerSceneBuilder them vao luc Start
      if (_field == null) return;
      for (var i = 0; i < _hands.Length; i++) UpdateHand(i);
    }

    private void UpdateHand(int index)
    {
      var hand = _hands[index];
      var tracked = _processor.GetHand(index);
      var gesture = tracked.IsTracked ? _gestures.GetGesture(index) : HandGesture.None;
      var closed = gesture == HandGesture.Pinch || gesture == HandGesture.Fist;

      var camera = _processor.ViewCamera;
      var ray = default(Ray);
      var carryPoint = Vector3.zero;
      if (tracked.IsTracked)
      {
        var p = tracked.Positions;
        // Chum: diem giua 2 dau ngon. Nam: giua long ban tay.
        var anchor = gesture == HandGesture.Pinch ? (p[4] + p[8]) * 0.5f : p[9];
        ray = _field.RayThrough(camera, anchor);
        carryPoint = _field.Project(camera, anchor, _field.CarryHeight);
      }

      if (hand.Held != null)
      {
        if (closed)
        {
          hand.Held.MoveHold(carryPoint);
        }
        else
        {
          hand.Held.EndHold();
          hand.Held = null;
        }
      }
      else
      {
        var nearest = tracked.IsTracked ? FindNearest(ray) : null;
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
          hand.Hover = null;
          // Offset = 0: vat luon nam ngay duoi con tro, bay len do cao cam tay
          nearest.BeginHold(nearest.transform.position);
        }
      }

      hand.WasClosed = closed;
    }

    // Vat gan camera nhat nam trong vung tia cua tay (= vat tren cung nhin thay)
    private HandInteractable FindNearest(Ray ray)
    {
      var count = Physics.SphereCastNonAlloc(ray, _pickRadius, _hits, _maxPickDistance,
        ~0, QueryTriggerInteraction.Ignore);
      HandInteractable best = null;
      var bestDistance = float.MaxValue;

      for (var i = 0; i < count; i++)
      {
        var item = _hits[i].collider.GetComponent<HandInteractable>();
        if (item == null || item.IsHeld) continue;
        if (_hits[i].distance < bestDistance)
        {
          best = item;
          bestDistance = _hits[i].distance;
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
      }
    }
  }
}