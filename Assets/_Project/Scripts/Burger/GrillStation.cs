using HandTrackingProject.Interaction;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // BEP NUONG: vat co Cookable (patty) THA len mat vi nuong thi tu chin dan. Dang cam tren tay thi khong nuong.
  // Chay xong: Cooked (xanh) -> neu de qua lau se Burnt (do) va tu bi bo di sau vai giay (tinh la that bai, phai lay patty moi).
  // Ve thanh tien do (raw / chin / sap chay) + chu "COOKED!" "BURNT!" noi tren vi nuong bang IMGUI.
  // Khong biet gi ve tay, don hang hay khach: chi dung Physics + Cookable. Dat tai TAM MAT vi nuong (y = mat tren).
  // BurgerSceneBuilder tu tao (xem PATCHES.md).
  public class GrillStation : MonoBehaviour
  {
    private const int MaxTracked = 6;

    private static readonly Color Ink = new Color(0.09f, 0.11f, 0.15f, 0.92f);
    private static readonly Color Good = new Color(0.4f, 0.9f, 0.35f);
    private static readonly Color Bad = new Color(1f, 0.38f, 0.35f);

    [Tooltip("Kich thuoc mat vi nuong (rong x sau), don vi Unity.")]
    [SerializeField] private Vector2 _size = new Vector2(1.7f, 1.1f);
    [Tooltip("Vat nam cao hon mat vi nuong toi da bao nhieu van tinh la dang tren vi.")]
    [SerializeField] private float _reach = 0.25f;
    [Tooltip("Patty chay se bi bo di sau bao nhieu giay.")]
    [SerializeField] private float _burntVanishSeconds = 2.5f;
    [SerializeField] private float _toastSeconds = 1.1f;

    private readonly Collider[] _found = new Collider[12];
    private readonly Cookable[] _active = new Cookable[MaxTracked];
    private int _activeCount;
    private Camera _camera;
    private Font _font;

    private string _toastText = "";
    private Color _toastColor = Color.white;
    private Vector3 _toastPosition;
    private float _toastUntil;

    private GUIStyle _label;
    private Texture2D _white;

    public void Configure(Camera camera, Vector2 size, Font font)
    {
      _camera = camera;
      _size = size;
      _font = font;
    }

    private void OnEnable() => Cookable.StateChanged += OnStateChanged;
    private void OnDisable() => Cookable.StateChanged -= OnStateChanged;

    private void OnDestroy()
    {
      if (_white != null) Destroy(_white);
    }

    private void OnStateChanged(Cookable cookable)
    {
      if (cookable == null || !IsOverGrill(cookable.transform.position)) return;
      if (cookable.State == CookState.Cooked) Flash(cookable.transform.position, "COOKED!", Good);
      else if (cookable.State == CookState.Burnt) Flash(cookable.transform.position, "BURNT!", Bad);
    }

    private bool IsOverGrill(Vector3 world)
    {
      var d = world - transform.position;
      return Mathf.Abs(d.x) <= _size.x * 0.5f + 0.2f && Mathf.Abs(d.z) <= _size.y * 0.5f + 0.2f
             && d.y > -0.3f && d.y <= _reach + 0.3f;
    }

    private void Flash(Vector3 position, string text, Color color)
    {
      _toastText = text;
      _toastColor = color;
      _toastPosition = position;
      _toastUntil = Time.unscaledTime + _toastSeconds;
    }

    private void Update()
    {
      _activeCount = 0;

      var center = transform.position + Vector3.up * (_reach * 0.5f);
      var half = new Vector3(_size.x * 0.5f, _reach * 0.5f, _size.y * 0.5f);
      var count = Physics.OverlapBoxNonAlloc(center, half, _found, Quaternion.identity, ~0,
        QueryTriggerInteraction.Ignore);

      for (var i = 0; i < count; i++)
      {
        var cookable = _found[i].GetComponent<Cookable>();
        if (cookable == null) continue;

        // Dang cam tren tay thi khong nuong
        var hand = cookable.GetComponent<HandInteractable>();
        if (hand != null && hand.IsHeld) continue;

        cookable.Heat(Time.deltaTime);

        if (cookable.State == CookState.Burnt && cookable.BurntTime >= _burntVanishSeconds)
        {
          Destroy(cookable.gameObject); // khay tu sinh patty moi (IngredientSpawner thay vat cu da mat)
          continue;
        }
        if (_activeCount < MaxTracked) _active[_activeCount++] = cookable;
      }
    }

    // ---------------- Ve ----------------

    private void OnGUI()
    {
      if (_camera == null || Event.current.type != EventType.Repaint) return;
      var showToast = Time.unscaledTime < _toastUntil;
      if (_activeCount == 0 && !showToast) return;

      EnsureResources();
      var scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 3f);
      var savedColor = GUI.color;

      for (var i = 0; i < _activeCount; i++)
      {
        if (_active[i] != null) DrawBar(_active[i], scale);
      }
      if (showToast) DrawToast(scale);

      GUI.color = savedColor;
    }

    // Thanh tren dau patty: xam hong = chua chin, xanh = chin, do = sap chay. Vach trang = hien tai.
    private void DrawBar(Cookable cookable, float scale)
    {
      var screen = _camera.WorldToScreenPoint(cookable.transform.position + Vector3.up * 0.55f);
      if (screen.z <= 0f) return;

      var width = 84f * scale;
      var height = 10f * scale;
      var bar = new Rect(screen.x - width * 0.5f, Screen.height - screen.y - height * 0.5f, width, height);

      var pad = 3f * scale;
      Rounded(new Rect(bar.x - pad, bar.y - pad, bar.width + pad * 2f, bar.height + pad * 2f), Ink, 6f * scale);

      var cookedAt = cookable.CookedAt;
      var dangerAt = cookedAt + (1f - cookedAt) * 0.6f;
      Segment(bar, 0f, cookedAt, new Color(0.75f, 0.45f, 0.4f));
      Segment(bar, cookedAt, dangerAt, Good);
      Segment(bar, dangerAt, 1f, Bad);

      var markerWidth = Mathf.Max(2f, 3f * scale);
      GUI.color = Color.white;
      GUI.DrawTexture(new Rect(bar.x + bar.width * cookable.Progress - markerWidth * 0.5f,
        bar.y - 3f * scale, markerWidth, bar.height + 6f * scale), _white);

      string text;
      Color color;
      if (cookable.State == CookState.Raw) { text = "RAW"; color = new Color(1f, 0.7f, 0.65f); }
      else if (cookable.State == CookState.Cooked) { text = "COOKED"; color = Good; }
      else { text = "BURNT"; color = Bad; }
      Text(new Rect(bar.x - 20f * scale, bar.y - 22f * scale, bar.width + 40f * scale, 18f * scale), text, 12, scale, color, 1f);
    }

    private void DrawToast(float scale)
    {
      var screen = _camera.WorldToScreenPoint(_toastPosition + Vector3.up * 0.9f);
      if (screen.z <= 0f) return;

      var remaining = _toastUntil - Time.unscaledTime;
      var alpha = Mathf.Clamp01(remaining / 0.3f);
      var lift = (1f - remaining / _toastSeconds) * 22f * scale;
      var rect = new Rect(screen.x - 60f * scale, Screen.height - screen.y - 14f * scale - lift, 120f * scale, 28f * scale);

      var ink = Ink;
      ink.a *= alpha;
      Rounded(rect, ink, 12f * scale);
      Text(rect, _toastText, 16, scale, _toastColor, alpha);
    }

    private void Segment(Rect bar, float from, float to, Color color)
    {
      GUI.color = color;
      GUI.DrawTexture(new Rect(bar.x + bar.width * from, bar.y, bar.width * Mathf.Max(0f, to - from), bar.height), _white);
    }

    private void Rounded(Rect rect, Color color, float radius)
    {
      GUI.color = Color.white;
      GUI.DrawTexture(rect, _white, ScaleMode.StretchToFill, true, 0f, color, Vector4.zero,
        new Vector4(radius, radius, radius, radius));
    }

    private void Text(Rect rect, string text, int baseSize, float scale, Color color, float alpha)
    {
      _label.fontSize = Mathf.RoundToInt(baseSize * scale);
      GUI.color = Color.white;
      var saved = GUI.contentColor;
      GUI.contentColor = new Color(0f, 0f, 0f, 0.5f * alpha);
      GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), text, _label);
      color.a *= alpha;
      GUI.contentColor = color;
      GUI.Label(rect, text, _label);
      GUI.contentColor = saved;
    }

    private void EnsureResources()
    {
      if (_white == null)
      {
        _white = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
        _white.SetPixel(0, 0, Color.white);
        _white.Apply();
      }
      if (_label != null) return;

      _label = new GUIStyle(GUI.skin.label)
      {
        fontStyle = _font == null ? FontStyle.Bold : FontStyle.Normal,
        alignment = TextAnchor.MiddleCenter,
        wordWrap = false,
        clipping = TextClipping.Overflow
      };
      if (_font != null) _label.font = _font;
    }
  }
}