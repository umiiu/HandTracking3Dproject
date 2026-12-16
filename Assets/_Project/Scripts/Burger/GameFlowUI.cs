using UnityEngine;

namespace HandTrackingProject.Burger
{
  // MAN HINH TIEU DE + PAUSE + AM LUONG.
  // - Luc moi vao game: hien bang "BURGER TRUCK" huong dan 3 buoc + nut START.
  // - Trong luc choi: nut pause nho goc duoi-trai (hoac phim Esc / P).
  // - Pause: RESUME / RESTART / MAIN MENU + thanh keo am luong.
  // Gan component nay vao GameObject "HandTracking" (cung cho voi OrderManager). Khong can gan gi them.
  // Ve bang IMGUI giong GameHUD nen khong can Canvas. Dung chuot/touch HOAC phim.
  [DefaultExecutionOrder(400)]
  public class GameFlowUI : MonoBehaviour
  {
    [Tooltip("Font tuy chon, vi du Lilita One. De trong = font mac dinh.")]
    [SerializeField] private Font _font;

    private const float RefHeight = 720f;
    private const string VolumeKey = "HandBurger.Volume";

    private OrderManager _orders;
    private TouchButton _bell;
    private float _nextBellSearch;
    private GUIStyle _title, _sub, _body, _btn, _small;
    private Texture2D _white;
    private float _volume = 1f;
    private bool _draggingVolume;

    private void Awake()
    {
      _volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
      AudioListener.volume = _volume;
    }

    private void Update()
    {
      if (_orders == null) _orders = FindFirstObjectByType<OrderManager>();

      // Chuong do BurgerSceneBuilder tao luc Start. Tim nua giay mot lan cho den khi thay (khong quet scene moi frame).
      if (_bell == null && Time.unscaledTime >= _nextBellSearch)
      {
        _nextBellSearch = Time.unscaledTime + 0.5f;
        _bell = FindFirstObjectByType<TouchButton>();
      }
    }

    private void OnGUI()
    {
      if (_orders == null) return;
      GUI.depth = -1000; // ve len tren cung

      var scale = Screen.height / RefHeight;
      var inv = new Vector2(Screen.width / scale, RefHeight);
      var oldMatrix = GUI.matrix;
      GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
      EnsureResources();

      var sa = Screen.safeArea;
      var left = sa.xMin / scale;
      var bottomInset = Mathf.Max(0f, sa.yMin / scale); // vien an toan phia duoi (tai tho/thanh dieu huong)

      HandleKeys();

      if (_orders.IsTitle) DrawTitle(inv);
      else
      {
        if (_orders.IsRunning && !_orders.IsPaused) DrawPauseButton(left + 14f, inv.y - bottomInset - 58f);
        if (_orders.IsPaused) DrawPauseMenu(inv);
      }

      GUI.matrix = oldMatrix;
    }

    // Phim tat (chi doc qua IMGUI vi project dung Input System moi)
    private void HandleKeys()
    {
      var e = Event.current;
      if (e == null || e.type != EventType.KeyDown) return;

      if (_orders.IsTitle)
      {
        if (e.keyCode == KeyCode.Space || e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
        {
          _orders.StartFromTitle();
          e.Use();
        }
        return;
      }

      if (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.P)
      {
        _orders.TogglePause();
        e.Use();
      }
    }

    // ---------------- TITLE ----------------
    private void DrawTitle(Vector2 screen)
    {
      Fill(new Rect(0, 0, screen.x, screen.y), new Color(0.05f, 0.03f, 0.02f, 0.55f));

      const float w = 580f, h = 400f;
      var card = new Rect((screen.x - w) / 2f, (screen.y - h) / 2f, w, h);
      Rounded(card, new Color(1f, 0.96f, 0.86f, 0.97f));
      Rounded(new Rect(card.x, card.y, w, 8f), new Color(0.93f, 0.36f, 0.16f, 1f));

      Label(new Rect(card.x, card.y + 24f, w, 60f), "BURGER TRUCK", _title, new Color(0.78f, 0.24f, 0.08f));
      Label(new Rect(card.x, card.y + 84f, w, 28f), "Make burgers with your real hands!", _sub, new Color(0.35f, 0.22f, 0.12f));

      var y = card.y + 126f;
      Row(card.x + 40f, y, 1, "PINCH or make a FIST to pick up food");
      Row(card.x + 40f, y + 46f, 2, "Stack it in the SAME order as the ticket");
      Row(card.x + 40f, y + 92f, 3, "Hold an OPEN HAND over the bell to serve");

      if (_orders.BestScore > 0)
        Label(new Rect(card.x, y + 142f, w, 24f), "Best score: " + _orders.BestScore, _small, new Color(0.35f, 0.22f, 0.12f));

      var btn = new Rect(card.x + (w - 260f) / 2f, card.yMax - 82f, 260f, 58f);
      Rounded(btn, new Color(0.18f, 0.7f, 0.3f, 1f));

      // Dang giu tay tren chuong: nut START day dan mau vang (giong nhan duoi chuong luc dang choi)
      var hold = _bell != null ? _bell.HoldProgress : 0f;
      if (hold > 0f) Rounded(new Rect(btn.x, btn.y, Mathf.Max(28f, btn.width * hold), btn.height), new Color(1f, 0.72f, 0.2f));
      Label(btn, hold > 0f ? "HOLD..." : "START", _btn, hold > 0.5f ? Color.black : Color.white);
      if (GUI.Button(btn, GUIContent.none, GUIStyle.none)) _orders.StartFromTitle();

      Label(new Rect(card.x, card.yMax - 22f, w, 20f), "Click / tap START, press Space, or hold your hand over the bell", _small,
        new Color(0.45f, 0.32f, 0.2f));
    }

    private void Row(float x, float y, int n, string text)
    {
      var dot = new Rect(x, y, 34f, 34f);
      Rounded(dot, new Color(0.93f, 0.36f, 0.16f, 1f));
      Label(dot, n.ToString(), _btn, Color.white);
      Label(new Rect(x + 48f, y, 460f, 34f), text, _body, new Color(0.25f, 0.15f, 0.08f), TextAnchor.MiddleLeft);
    }

    // ---------------- PAUSE ----------------
    private void DrawPauseButton(float x, float y)
    {
      var r = new Rect(x, y, 44f, 44f);
      Rounded(r, new Color(0f, 0f, 0f, 0.45f));
      Fill(new Rect(r.x + 14f, r.y + 11f, 6f, 22f), Color.white);
      Fill(new Rect(r.x + 24f, r.y + 11f, 6f, 22f), Color.white);
      if (GUI.Button(r, GUIContent.none, GUIStyle.none)) _orders.SetPaused(true);
    }

    private void DrawPauseMenu(Vector2 screen)
    {
      Fill(new Rect(0, 0, screen.x, screen.y), new Color(0f, 0f, 0f, 0.55f));
      const float w = 400f, h = 380f;
      var card = new Rect((screen.x - w) / 2f, (screen.y - h) / 2f, w, h);
      Rounded(card, new Color(1f, 0.96f, 0.86f, 0.98f));
      Label(new Rect(card.x, card.y + 14f, w, 50f), "PAUSED", _title, new Color(0.78f, 0.24f, 0.08f));

      var bx = card.x + 50f;
      if (MenuButton(new Rect(bx, card.y + 76f, 300f, 52f), "RESUME", new Color(0.18f, 0.7f, 0.3f)))
        _orders.SetPaused(false);
      if (MenuButton(new Rect(bx, card.y + 138f, 300f, 52f), "RESTART", new Color(0.95f, 0.6f, 0.1f)))
      {
        _orders.SetPaused(false);
        _orders.Restart();
      }
      if (MenuButton(new Rect(bx, card.y + 200f, 300f, 52f), "MAIN MENU", new Color(0.8f, 0.3f, 0.25f)))
        _orders.ReturnToTitle();

      DrawVolume(new Rect(bx, card.y + 290f, 300f, 28f));
    }

    private bool MenuButton(Rect r, string text, Color color)
    {
      Rounded(r, color);
      Label(r, text, _btn, Color.white);
      return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    // Thanh keo am luong tu ve (de khong phu thuoc skin cua IMGUI)
    private void DrawVolume(Rect r)
    {
      Label(new Rect(r.x, r.y - 24f, r.width, 22f), "Volume " + Mathf.RoundToInt(_volume * 100f) + "%", _small,
        new Color(0.35f, 0.22f, 0.12f));
      var bar = new Rect(r.x, r.y + 8f, r.width, 12f);
      Rounded(bar, new Color(0.35f, 0.22f, 0.12f, 0.35f));
      Rounded(new Rect(bar.x, bar.y, Mathf.Max(12f, bar.width * _volume), bar.height), new Color(0.93f, 0.36f, 0.16f));
      var knobX = bar.x + bar.width * _volume;
      Rounded(new Rect(knobX - 10f, bar.y - 4f, 20f, 20f), Color.white);

      var e = Event.current;
      var hit = new Rect(r.x - 10f, r.y - 4f, r.width + 20f, r.height + 8f);
      if (e.type == EventType.MouseDown && hit.Contains(e.mousePosition))
      {
        _draggingVolume = true;
        SetVolume(Mathf.InverseLerp(bar.x, bar.xMax, e.mousePosition.x));
        e.Use();
      }
      else if (e.type == EventType.MouseDrag && _draggingVolume)
      {
        SetVolume(Mathf.InverseLerp(bar.x, bar.xMax, e.mousePosition.x));
        e.Use();
      }
      else if (e.type == EventType.MouseUp && _draggingVolume)
      {
        _draggingVolume = false;
        PlayerPrefs.SetFloat(VolumeKey, _volume);
        PlayerPrefs.Save();
        e.Use();
      }
    }

    private void SetVolume(float v)
    {
      _volume = Mathf.Clamp01(v);
      AudioListener.volume = _volume;
    }

    // ---------------- Ve co ban ----------------
    private void EnsureResources()
    {
      if (_white == null)
      {
        _white = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
        _white.SetPixel(0, 0, Color.white);
        _white.Apply();
      }
      if (_title != null) return;

      _title = MakeStyle(46, TextAnchor.MiddleCenter);
      _sub = MakeStyle(20, TextAnchor.MiddleCenter);
      _body = MakeStyle(20, TextAnchor.MiddleLeft);
      _btn = MakeStyle(26, TextAnchor.MiddleCenter);
      _small = MakeStyle(15, TextAnchor.MiddleCenter);
    }

    private GUIStyle MakeStyle(int size, TextAnchor anchor)
    {
      var s = new GUIStyle(GUI.skin.label)
      {
        fontSize = size,
        alignment = anchor,
        fontStyle = _font == null ? FontStyle.Bold : FontStyle.Normal,
        wordWrap = false
      };
      if (_font != null) s.font = _font;
      return s;
    }

    private void Fill(Rect r, Color c)
    {
      var old = GUI.color;
      GUI.color = c;
      GUI.DrawTexture(r, _white);
      GUI.color = old;
    }

    private void Rounded(Rect r, Color c)
    {
      // Overload co borderRadiuses: Unity tu bo goc, khong can texture rieng
      GUI.DrawTexture(r, _white, ScaleMode.StretchToFill, true, 0f, c, Vector4.zero, new Vector4(12, 12, 12, 12));
    }

    private void Label(Rect r, string text, GUIStyle style, Color color, TextAnchor? anchor = null)
    {
      var old = style.alignment;
      if (anchor.HasValue) style.alignment = anchor.Value;
      // bong do nhe cho de doc
      style.normal.textColor = new Color(0f, 0f, 0f, 0.25f);
      GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, style);
      style.normal.textColor = color;
      GUI.Label(r, text, style);
      style.alignment = old;
    }

    private void OnDestroy()
    {
      if (_white != null) Destroy(_white);
    }
  }
}