using HandTrackingProject.Core;
using HandTrackingProject.Gestures;
using HandTrackingProject.Processing;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Feedback cho tay (spec 5.3): 2 chip trang thai L/R, toast nho canh tay khi Pinch/Grab/Release,
  // toast tren dia khi dat nguyen lieu (dung/sai lop), goi y "show your hand" khi mat tay.
  // Dat tren cung GameObject voi LandmarkProcessor + GestureDetector (+ OrderManager). Khong sua logic gesture.
  [DefaultExecutionOrder(300)]
  public class HandStatusHUD : MonoBehaviour
  {
    private const int Radius = 10;
    private const int PlateToast = 2;

    [SerializeField] private float _toastSeconds = 0.7f;
    [Tooltip("Tay phai tha ra va van nam trong khung hinh lau hon muc nay (giay) moi hien chu Release, tranh nhay chu khi camera chap chon.")]
    [SerializeField] private float _releaseToastDelay = 0.25f;
    [Tooltip("Mat tay bao lau thi hien goi y (giay).")]
    [SerializeField] private float _noHandHintDelay = 1.5f;
    [Tooltip("Font tuy chon (vd Lilita One). De trong = font mac dinh.")]
    [SerializeField] private Font _font;

    private static readonly Color Ink = new Color(0.09f, 0.11f, 0.15f, 0.92f);
    private static readonly Color Good = new Color(0.4f, 0.9f, 0.35f);
    private static readonly Color Bad = new Color(1f, 0.38f, 0.35f);
    private static readonly Color Accent = new Color(1f, 0.72f, 0.2f);
    private static readonly Color Idle = new Color(0.45f, 0.47f, 0.52f);
    private static readonly Color Orange = new Color(1f, 0.55f, 0.15f);

    private static readonly string[] GestureNames = { "ready", "open", "grab", "pinch" }; // theo thu tu enum HandGesture

    private class Toast
    {
      public string Text = "";
      public Color Color = Color.white;
      public float Until;
    }

    private readonly Toast[] _toasts = { new Toast(), new Toast(), new Toast() };
    private readonly Vector3[] _anchors = new Vector3[3];
    private readonly bool[] _tracked = new bool[2];
    private readonly float[] _releaseAt = new float[2];                 // 0 = khong co chu Release nao dang cho
    private readonly float[] _lostAt = { -10f, -10f };                  // lan cuoi tay bi mat
    private readonly string[,] _chipText = new string[2, 5];

    private LandmarkProcessor _processor;
    private GestureDetector _gestures;
    private IHandSideSource _handView;
    private OrderManager _orders;
    private BurgerPlate _plate;
    private float _lastHandTime;
    private int _lastStack;
    private bool _placementCheck;

    private GUIStyle _chipStyle, _toastStyle, _hintStyle;
    private GUIStyle _round;
    private Texture2D _roundTexture;

    private void Awake()
    {
      _processor = GetComponent<LandmarkProcessor>();
      _gestures = GetComponent<GestureDetector>();
      _handView = GetComponent<IHandSideSource>();
      _orders = GetComponent<OrderManager>();
      if (_processor == null || _gestures == null)
      {
        Debug.LogError("HandStatusHUD needs LandmarkProcessor and GestureDetector on the same GameObject.");
        enabled = false;
        return;
      }

      for (var h = 0; h < 2; h++)
      {
        var side = h == 0 ? "L" : "R";
        _chipText[h, 0] = side + "  --";
        for (var g = 0; g < GestureNames.Length; g++) _chipText[h, g + 1] = side + "  " + GestureNames[g];
      }
      _lastHandTime = Time.unscaledTime;
    }

    private void OnEnable()
    {
      if (_gestures == null) return;
      _gestures.GrabStarted += OnGrab;
      _gestures.Released += OnRelease;
      _gestures.PinchStarted += OnPinch;
      _gestures.PinchEnded += OnRelease;
    }

    private void OnDisable()
    {
      if (_gestures != null)
      {
        _gestures.GrabStarted -= OnGrab;
        _gestures.Released -= OnRelease;
        _gestures.PinchStarted -= OnPinch;
        _gestures.PinchEnded -= OnRelease;
      }
      if (_plate != null) _plate.StackChanged -= OnStackChanged;
      _plate = null;
    }

    private void OnDestroy()
    {
      if (_roundTexture != null) Destroy(_roundTexture);
    }

    private void OnGrab(int hand) => OnClosed(hand, "Grab", Orange);
    private void OnPinch(int hand) => OnClosed(hand, "Pinch", Accent);

    private void OnClosed(int hand, string text, Color color)
    {
      _releaseAt[hand] = 0f;
      if (Time.unscaledTime - _lostAt[hand] < 0.6f) return; // tay vua chap chon roi hien lai: khong phai cam moi
      Flash(hand, text, color);
    }

    // Chua hien ngay: LateUpdate doi xem day la tha that hay chi la camera mat tay mot nhip
    private void OnRelease(int hand) => _releaseAt[hand] = Time.unscaledTime + _releaseToastDelay;

    private void UpdateReleaseToast(int hand, bool tracked)
    {
      if (!tracked)
      {
        if (_releaseAt[hand] > 0f) _lostAt[hand] = Time.unscaledTime;
        _releaseAt[hand] = 0f;
        return;
      }
      if (_releaseAt[hand] <= 0f || Time.unscaledTime < _releaseAt[hand]) return;
      _releaseAt[hand] = 0f;
      Flash(hand, "Release", Color.white);
    }

    private void Flash(int slot, string text, Color color)
    {
      var toast = _toasts[slot];
      toast.Text = text;
      toast.Color = color;
      toast.Until = Time.unscaledTime + _toastSeconds;
    }

    private void OnStackChanged() => _placementCheck = true;

    private void LateUpdate()
    {
      var any = false;
      for (var i = 0; i < 2; i++)
      {
        var hand = _processor.GetHand(i);
        _tracked[i] = hand.IsTracked;
        UpdateReleaseToast(i, hand.IsTracked);
        if (!hand.IsTracked) continue;
        any = true;
        _anchors[i] = hand.Positions[9]; // giua long ban tay
      }
      if (any) _lastHandTime = Time.unscaledTime;

      // Cai dia do BurgerSceneBuilder tao luc Start nen tim sau
      if (_plate == null)
      {
        _plate = FindFirstObjectByType<BurgerPlate>();
        if (_plate != null)
        {
          _plate.StackChanged += OnStackChanged;
          _lastStack = _plate.Stack.Count;
        }
      }

      // Kiem tra o frame SAU su kien, khi OrderManager da cap nhat MatchedCount / WrongIndex
      if (_placementCheck && _plate != null)
      {
        _placementCheck = false;
        var count = _plate.Stack.Count;
        if (count > _lastStack && _orders != null && _orders.IsRunning && !_orders.IsWaiting)
        {
          var wrong = _orders.WrongIndex >= 0;
          _anchors[PlateToast] = _plate.transform.position + Vector3.up * 1.2f;
          Flash(PlateToast, wrong ? "Wrong layer" : "Placed", wrong ? Bad : Good);
        }
        _lastStack = count;
      }
    }

    private void OnGUI()
    {
      // Man hinh Start: GameFlowUI ve tam phu toi o depth -1000, nen day ve phia tren (-1001)
      // de nguoi choi van thay camera co thay tay chua.
      var title = _orders != null && _orders.IsTitle;
      GUI.depth = title ? -1001 : 0;

      if (Event.current.type != EventType.Repaint) return;
      if (_orders != null && !_orders.IsRunning && !title) return; // game over: de GameHUD ve

      EnsureStyles();
      var scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 3f);
      var savedMatrix = GUI.matrix;
      var savedColor = GUI.color;
      GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

      var safe = Screen.safeArea;
      var left = safe.xMin / scale;
      var right = safe.xMax / scale;
      var top = (Screen.height - safe.yMax) / scale;
      var height = Screen.height / scale;

      DrawChips(left + 8f, top + 56f);
      DrawToasts(scale);

      if (Time.unscaledTime - _lastHandTime > _noHandHintDelay)
      {
        var rect = new Rect((left + right) * 0.5f - 190f, height - 52f, 380f, 34f);
        Fill(rect, Ink);
        Label(rect, "Show your hand to the camera", _hintStyle, Accent);
      }

      GUI.matrix = savedMatrix;
      GUI.color = savedColor;
    }

    // So o (0/1) cua LandmarkProcessor khong phai la trai/phai that. Hoi CartoonHandView xem moi o dang ve tay nao,
    // neu nguoc thi trao 2 chip. Hai o cung bao mot ben (hiem) thi giu nguyen, de khong mat chip nao.
    private bool ChipsSwapped()
    {
      if (_handView == null) return false;
      var a = _handView.GetShownSide(0);
      var b = _handView.GetShownSide(1);
      if (_tracked[0] && _tracked[1])
        return (a == HandSide.Right && b != HandSide.Right) || (b == HandSide.Left && a != HandSide.Left);
      if (_tracked[0]) return a == HandSide.Right;
      if (_tracked[1]) return b == HandSide.Left;
      return false;
    }

    private void DrawChips(float x, float y)
    {
      var swapped = ChipsSwapped();
      for (var h = 0; h < 2; h++)
      {
        var rect = new Rect(x + h * 104f, y, 98f, 28f);
        Fill(rect, Ink);

        Color dot;
        var text = _chipText[h, 0];
        var slot = swapped ? 1 - h : h; // h = chip (0 = L, 1 = R), slot = o chua tay do
        if (_tracked[slot])
        {
          var gesture = _gestures.GetGesture(slot);
          text = _chipText[h, 1 + (int)gesture];
          dot = gesture == HandGesture.Pinch ? Accent : gesture == HandGesture.Fist ? Orange : Good;
        }
        else
        {
          dot = Idle;
        }

        Fill(new Rect(rect.x + 9f, rect.y + 9f, 10f, 10f), dot);
        Label(new Rect(rect.x + 26f, rect.y, rect.width - 30f, rect.height), text, _chipStyle, Color.white);
      }
    }

    private void DrawToasts(float scale)
    {
      var cam = _processor.ViewCamera;
      if (cam == null) return;

      for (var i = 0; i < _toasts.Length; i++)
      {
        var toast = _toasts[i];
        var remaining = toast.Until - Time.unscaledTime;
        if (remaining <= 0f) continue;

        var screen = cam.WorldToScreenPoint(_anchors[i]);
        if (screen.z <= 0f) continue;

        var alpha = Mathf.Clamp01(remaining / 0.25f);
        var lift = (1f - remaining / _toastSeconds) * 14f; // troi len nhe
        var x = screen.x / scale;
        var y = (Screen.height - screen.y) / scale - 56f - lift;
        var rect = new Rect(x - 52f, y, 104f, 26f);

        var ink = Ink;
        ink.a *= alpha;
        Fill(rect, ink);
        var color = toast.Color;
        color.a = alpha;
        Label(rect, toast.Text, _toastStyle, color);
      }
    }

    // ---------------- Ve hinh bo goc + chu ----------------

    private void EnsureStyles()
    {
      if (_chipStyle != null) return;
      _chipStyle = MakeText(13, TextAnchor.MiddleLeft);
      _toastStyle = MakeText(14, TextAnchor.MiddleCenter);
      _hintStyle = MakeText(15, TextAnchor.MiddleCenter);

      var size = Radius * 2 + 2;
      _roundTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
      {
        filterMode = FilterMode.Bilinear,
        wrapMode = TextureWrapMode.Clamp,
        hideFlags = HideFlags.HideAndDontSave
      };
      var pixels = new Color32[size * size];
      for (var py = 0; py < size; py++)
      {
        for (var px = 0; px < size; px++)
        {
          var cx = Mathf.Clamp(px + 0.5f, Radius, size - Radius);
          var cy = Mathf.Clamp(py + 0.5f, Radius, size - Radius);
          var dx = px + 0.5f - cx;
          var dy = py + 0.5f - cy;
          var alpha = Mathf.Clamp01(Radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
          pixels[py * size + px] = new Color32(255, 255, 255, (byte)(alpha * 255f));
        }
      }
      _roundTexture.SetPixels32(pixels);
      _roundTexture.Apply(false, true);

      _round = new GUIStyle { border = new RectOffset(Radius, Radius, Radius, Radius) };
      _round.normal.background = _roundTexture;
    }

    private GUIStyle MakeText(int size, TextAnchor anchor)
    {
      var style = new GUIStyle(GUI.skin.label)
      {
        fontSize = size,
        fontStyle = FontStyle.Bold,
        alignment = anchor,
        padding = new RectOffset(0, 0, 0, 0),
        wordWrap = false,
        clipping = TextClipping.Overflow
      };
      if (_font != null) style.font = _font;
      style.normal.textColor = Color.white;
      return style;
    }

    private void Fill(Rect rect, Color color)
    {
      var saved = GUI.color;
      GUI.color = color;
      GUI.Box(rect, GUIContent.none, _round);
      GUI.color = saved;
    }

    private static void Label(Rect rect, string text, GUIStyle style, Color color)
    {
      var saved = GUI.contentColor;
      GUI.contentColor = new Color(0f, 0f, 0f, 0.45f * color.a);
      GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), text, style);
      GUI.contentColor = color;
      GUI.Label(rect, text, style);
      GUI.contentColor = saved;
    }
  }
}