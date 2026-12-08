using System;
using HandTrackingProject.Gestures;
using HandTrackingProject.Processing;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Nut bam bang cu chi CHUM, dat tren mat phang choi. Chum BAT DAU trong vung nut thi tinh la bam.
  // (Dang chum san roi dua tay vao thi khong tinh, de cam do bay qua nut khong bam nham.)
  // Khong biet gi ve game: chi phat su kien Pressed. Chay sau HandController (execution order 100).
  [DefaultExecutionOrder(150)]
  public class PinchButton : MonoBehaviour
  {
    [Tooltip("Ban kinh vung bam (don vi Unity, tren mat phang choi).")]
    [SerializeField] private float _radius = 0.55f;
    [Tooltip("Sau moi lan bam, doi bao lau moi bam lai duoc (giay).")]
    [SerializeField] private float _cooldown = 0.6f;
    [SerializeField] private float _hoverScale = 1.12f;
    [SerializeField] private float _pressScale = 0.85f;
    [SerializeField] private float _pressDuration = 0.15f;

    public event Action Pressed;
    public bool IsHovered { get; private set; }

    private LandmarkProcessor _processor;
    private GestureDetector _gestures;
    private Transform _visual;
    private Vector3 _visualBaseScale = Vector3.one;
    private Renderer[] _tintRenderers = new Renderer[0];
    private Color _normalColor = Color.white;
    private Color _hoverColor = Color.yellow;
    private bool _shownHover;
    private readonly bool[] _wasPinching = new bool[2];
    private float _cooldownUntil;
    private float _pressUntil;
    private bool _ready;

    public void Initialize(LandmarkProcessor processor, GestureDetector gestures, Transform visual,
      Renderer[] tintRenderers, Color normalColor, Color hoverColor)
    {
      _processor = processor;
      _gestures = gestures;
      _visual = visual;
      _visualBaseScale = visual != null ? visual.localScale : Vector3.one;
      _tintRenderers = tintRenderers ?? new Renderer[0];
      _normalColor = normalColor;
      _hoverColor = hoverColor;
      _ready = processor != null && gestures != null;
    }

    private void LateUpdate()
    {
      if (!_ready) return;

      var center = transform.position;
      var radiusSqr = _radius * _radius;
      var hovered = false;

      for (var i = 0; i < _wasPinching.Length; i++)
      {
        var hand = _processor.GetHand(i);
        if (!hand.IsTracked)
        {
          _wasPinching[i] = false;
          continue;
        }

        var p = hand.Positions;
        var pinchPoint = ToPlayPlane((p[4] + p[8]) * 0.5f); // giua dau ngon cai va ngon tro
        var indexTip = ToPlayPlane(p[8]);
        var pinchInside = (pinchPoint - center).sqrMagnitude <= radiusSqr;
        if (pinchInside || (indexTip - center).sqrMagnitude <= radiusSqr) hovered = true;

        var pinching = _gestures.GetGesture(i) == HandGesture.Pinch;
        if (pinching && !_wasPinching[i] && pinchInside && Time.time >= _cooldownUntil)
        {
          _cooldownUntil = Time.time + _cooldown;
          _pressUntil = Time.time + _pressDuration;
          Pressed?.Invoke();
        }
        _wasPinching[i] = pinching;
      }

      IsHovered = hovered;
      UpdateVisual();
    }

    private void UpdateVisual()
    {
      if (IsHovered != _shownHover)
      {
        _shownHover = IsHovered;
        var color = IsHovered ? _hoverColor : _normalColor;
        foreach (var r in _tintRenderers)
        {
          if (r != null) r.material.color = color;
        }
      }

      if (_visual == null) return;
      var factor = Time.time < _pressUntil ? _pressScale : (IsHovered ? _hoverScale : 1f);
      var goal = _visualBaseScale * factor;
      _visual.localScale = Vector3.Lerp(_visual.localScale, goal, 1f - Mathf.Exp(-Time.deltaTime / 0.04f));
    }

    // Giong HandController: tracking chua do duoc tay gan/xa that, nen dua diem ve cung mat phang voi vat
    private Vector3 ToPlayPlane(Vector3 world)
    {
      var view = _processor.ViewCamera.transform;
      var local = view.InverseTransformPoint(world);
      local *= _processor.Distance / Mathf.Max(local.z, 0.01f);
      return view.TransformPoint(local);
    }
  }
}