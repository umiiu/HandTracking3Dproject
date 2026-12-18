using UnityEngine;

namespace HandTrackingProject.Burger
{
  // The nho canh phieu don: mon phu can lam (khoai / nuoc) va da dat len tham chua.
  // Them goi y "SIDES GO HERE" duoi cai tham quanh chuong khi con thieu.
  public class SidesHUD : MonoBehaviour
  {
    private static readonly Color Paper = new Color(0.98f, 0.95f, 0.86f);
    private static readonly Color PaperInk = new Color(0.22f, 0.16f, 0.1f);
    private static readonly Color Good = new Color(0.3f, 0.75f, 0.25f);
    private static readonly Color Ink = new Color(0.09f, 0.11f, 0.15f, 0.92f);
    private static readonly Color Accent = new Color(1f, 0.72f, 0.2f);

    private OrderManager _orders;
    private SideTray _tray;
    private GUIStyle _title, _name, _hint;

    public void Setup(SideTray tray) => _tray = tray;

    private void Awake() => _orders = GetComponent<OrderManager>();

    private void OnGUI()
    {
      if (Event.current.type != EventType.Repaint || _orders == null || _tray == null) return;
      if (!_orders.IsRunning || _orders.IsPaused || _orders.IsWaiting) return;
      var sides = _orders.CurrentSides;
      if (sides.Count == 0) return;

      if (_title == null)
      {
        _title = UiKit.Style(15, TextAnchor.MiddleCenter);
        _name = UiKit.Style(14, TextAnchor.MiddleLeft);
        _hint = UiKit.Style(13, TextAnchor.MiddleCenter);
      }

      GUI.depth = 0;
      var scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 3f);
      var savedMatrix = GUI.matrix;
      GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

      var safe = Screen.safeArea;
      var right = safe.xMax / scale;
      var top = (Screen.height - safe.yMax) / scale;

      // Nam ngay ben trai phieu don cua GameHUD (rong 230, cach le phai 8)
      const float width = 118f;
      var height = 40f + sides.Count * 34f;
      var rect = new Rect(right - 8f - 230f - 8f - width, top + 58f, width, height);
      UiKit.Fill(new Rect(rect.x + 3f, rect.y + 5f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.28f), 14f);
      UiKit.Fill(rect, Paper, 14f);
      UiKit.Label(new Rect(rect.x, rect.y + 6f, rect.width, 22f), "SIDES", _title, PaperInk);

      var allDone = true;
      for (var i = 0; i < sides.Count; i++)
      {
        var type = sides[i];
        var y = rect.y + 34f + i * 34f;
        var done = _tray.Count(type) >= 1;
        if (!done) allDone = false;

        DrawIcon(new Rect(rect.x + 10f, y, 26f, 26f), type);
        UiKit.Label(new Rect(rect.x + 42f, y, 50f, 26f), type == SideType.Fries ? "Fries" : "Soda", _name, PaperInk);
        UiKit.Fill(new Rect(rect.xMax - 24f, y + 6f, 14f, 14f), done ? Good : new Color(0f, 0f, 0f, 0.18f), 7f);
      }

      // Goi y: dat mon phu len tham quanh chuong
      var cam = Camera.main;
      if (!allDone && cam != null)
      {
        var p = cam.WorldToScreenPoint(_tray.transform.position + Vector3.back * 1.3f);
        if (p.z > 0f)
        {
          var hint = new Rect(p.x / scale - 70f, (Screen.height - p.y) / scale + 4f, 140f, 24f);
          UiKit.Fill(hint, Ink, 12f);
          UiKit.Label(hint, "SIDES GO HERE", _hint, Accent);
        }
      }

      GUI.matrix = savedMatrix;
    }

    private static void DrawIcon(Rect r, SideType type)
    {
      UiKit.Fill(r, new Color(1f, 1f, 1f, 0.9f), 13f);
      var red = new Color(0.85f, 0.15f, 0.12f);
      if (type == SideType.Fries)
      {
        var yellow = new Color(1f, 0.82f, 0.2f);
        for (var i = 0; i < 4; i++) UiKit.Fill(new Rect(r.x + 6f + i * 4f, r.y + 3f + (i % 2) * 2f, 3f, 11f), yellow, 1f);
        UiKit.Fill(new Rect(r.x + 5f, r.y + 12f, 16f, 11f), red, 2f);
      }
      else
      {
        UiKit.Fill(new Rect(r.x + 15f, r.y + 2f, 3f, 9f), new Color(0.3f, 0.6f, 0.95f), 1f);
        UiKit.Fill(new Rect(r.x + 6f, r.y + 8f, 14f, 3f), Color.white, 1f);
        UiKit.Fill(new Rect(r.x + 7f, r.y + 11f, 12f, 12f), red, 2f);
      }
    }
  }
}