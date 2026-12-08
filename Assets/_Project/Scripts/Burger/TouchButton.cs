using System;
using HandTrackingProject.Gestures;
using HandTrackingProject.Interaction;
using HandTrackingProject.Processing;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Chuong: CHAM tay vao la bam. Dau ngon tay hoac long ban tay (chieu len mat ban) di vao vung chuong.
  // Tay dang chum/nam (dang cam do) thi khong tinh.
  [DefaultExecutionOrder(150)]
  public class TouchButton : MonoBehaviour
  {
    [Tooltip("Ban kinh vung cham (don vi Unity, tren mat ban).")]
    [SerializeField] private float _radius = 0.15f;
    [SerializeField] private float _cooldown = 0.8f;
    [SerializeField] private float _hoverScale = 1.12f;
    [SerializeField] private float _pressScale = 0.85f;
    [SerializeField] private float _pressDuration = 0.15f;

    // 4,8,12,16,20 = dau 5 ngon tay; 9 = long ban tay
    private static readonly int[] TouchPoints = { 4, 8, 12, 16, 20, 9 };

    public event Action Pressed;
    public bool IsHovered { get; private set; }

    private LandmarkProcessor _processor;
    private GestureDetector _gestures;
    private PlayField _field;
    private float _touchHeight;
    private Transform _visual;
    private Vector3 _visualBaseScale = Vector3.one;
    private Renderer[] _tintRenderers = new Renderer[0];
    private Color _normalColor = Color.white;
    private Color _hoverColor = Color.yellow;
    private bool _shownHover;
    private readonly bool[] _wasTouching = new bool[2];
    private float _cooldownUntil;
    private float _pressUntil;
    private bool _ready;

    public void Initialize(LandmarkProcessor processor, GestureDetector gestures, PlayField field,
      Transform visual, Renderer[] tintRenderers, Color normalColor, Color hoverColor)
    {
      _processor = processor;
      _gestures = gestures;
      _field = field;
      _touchHeight = transform.position.y - (field != null ? field.TableY : 0f);
      _visual = visual;
      _visualBaseScale = visual != null ? visual.localScale : Vector3.one;
      _tintRenderers = tintRenderers ?? new Renderer[0];
      _normalColor = normalColor;
      _hoverColor = hoverColor;
      _ready = processor != null && gestures != null && field != null;
    }

    private void LateUpdate()
    {
      if (!_ready) return;

      var center = transform.position;
      var radiusSqr = _radius * _radius;
      var hovered = false;

      for (var i = 0; i < _wasTouching.Length; i++)
      {
        var hand = _processor.GetHand(i);
        if (!hand.IsTracked)
        {
          _wasTouching[i] = false;
          continue;
        }

        var gesture = _gestures.GetGesture(i);
        var carrying = gesture == HandGesture.Pinch || gesture == HandGesture.Fist;

        var touching = false;
        if (!carrying)
        {
          var p = hand.Positions;
          for (var k = 0; k < TouchPoints.Length; k++)
          {
            var onTable = _field.Project(_processor.ViewCamera, p[TouchPoints[k]], _touchHeight);
            if ((onTable - center).sqrMagnitude <= radiusSqr)
            {
              touching = true;
              break;
            }
          }
        }

        if (touching) hovered = true;
        if (touching && !_wasTouching[i] && Time.time >= _cooldownUntil)
        {
          _cooldownUntil = Time.time + _cooldown;
          _pressUntil = Time.time + _pressDuration;
          Pressed?.Invoke();
        }
        _wasTouching[i] = touching;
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
  }
}