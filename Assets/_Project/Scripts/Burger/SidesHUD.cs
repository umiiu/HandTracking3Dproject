using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Huong dan mon phu:
  //  - Nhan noi ngay duoi moi vong tron tren khay: "PUT FRIES" (nhap nhay vang) khi don can ma chua co,
  //    "NOT READY" (cam) khi co mon nhung khoai chua vang / ly chua day, "FRIES OK" (xanh) khi da dung,
  //    ten thuong khi don khong can.
  //  - The nho canh phieu don liet ke mon phu can lam.
  public class SidesHUD : MonoBehaviour
  {
    private static readonly Color Paper = new Color(0.98f, 0.95f, 0.86f);
    private static readonly Color PaperInk = new Color(0.22f, 0.16f, 0.1f);
    private static readonly Color Good = new Color(0.3f, 0.75f, 0.25f);
    private static readonly Color Warn = new Color(1f, 0.5f, 0.15f);
    private static readonly Color Ink = new Color(0.09f, 0.11f, 0.15f, 0.92f);
    private static readonly Color Accent = new Color(1f, 0.72f, 0.2f);

    private OrderManager _orders;
    private SideTray _tray;
    private GUIStyle _title, _name, _pill;

    public void Setup(SideTray tray) => _tray = tray;

    private void Awake() => _orders = GetComponent<OrderManager>();

    private bool IsRequired(SideType type)
    {
      if (_orders.IsWaiting) return false;
      var sides = _orders.CurrentSides;
      for (var i = 0; i < sides.Count; i++)
      {
        if (sides[i] == type) return true;
      }
      return false;
    }

    private void OnGUI()
    {
      if (Event.current.type != EventType.Repaint || _orders == null || _tray == null) return;
      if (!_orders.IsRunning || _orders.IsPaused) return;

      if (_title == null)
      {
        _title = UiKit.Style(15, TextAnchor.MiddleCenter);
        _name = UiKit.Style(14, TextAnchor.MiddleLeft);
        _pill = UiKit.Style(13, TextAnchor.MiddleLeft);
      }

      GUI.depth = 0;
      var scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 3f);
      var savedMatrix = GUI.matrix;
      GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

      DrawSlotLabels(scale);
      if (!_orders.IsWaiting && _orders.CurrentSides.Count > 0) DrawCard(scale);

      GUI.matrix = savedMatrix;
    }

    // Nhan duoi tung vong tron tren khay
    private void DrawSlotLabels(float scale)
    {
      var cam = Camera.main;
      if (cam == null) return;

      foreach (SideType type in System.Enum.GetValues(typeof(SideType)))
      {
        if (!_tray.HasSlot(type)) continue;

        var p = cam.WorldToScreenPoint(_tray.SlotPosition(type) + Vector3.back * 0.62f);
        if (p.z <= 0f) continue;

        var needed = IsRequired(type);
        var present = _tray.Count(type) >= 1;
        var ready = _tray.IsReady(type);
        var name = type == SideType.Fries ? "FRIES" : "SODA";

        string text;
        Color back, ink;
        if (needed && !present)
        {
          var pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
          text = "PUT " + name;
          back = new Color(Accent.r, Accent.g, Accent.b, pulse);
          ink = Color.black;
        }
        else if (needed && !ready)
        {
          text = "NOT READY";
          back = Warn;
          ink = Color.white;
        }
        else if (needed)
        {
          text = name + " OK";
          back = Good;
          ink = Color.white;
        }
        else
        {
          text = name;
          back = Ink;
          ink = new Color(0.85f, 0.85f, 0.9f);
        }

        var rect = new Rect(p.x / scale - 52f, (Screen.height - p.y) / scale - 12f, 104f, 24f);
        UiKit.Fill(rect, back, 12f);
        DrawIcon(new Rect(rect.x + 3f, rect.y + 2f, 20f, 20f), type);
        UiKit.Label(new Rect(rect.x + 28f, rect.y, rect.width - 30f, rect.height), text, _pill, ink);
      }
    }

    // The nho canh phieu don (nam ngay ben trai phieu don cua GameHUD: rong 230, cach le phai 8)
    private void DrawCard(float scale)
    {
      var sides = _orders.CurrentSides;
      var safe = Screen.safeArea;
      var right = safe.xMax / scale;
      var top = (Screen.height - safe.yMax) / scale;

      const float width = 118f;
      var height = 40f + sides.Count * 34f;
      var rect = new Rect(right - 8f - 230f - 8f - width, top + 58f, width, height);
      UiKit.Fill(new Rect(rect.x + 3f, rect.y + 5f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.28f), 14f);
      UiKit.Fill(rect, Paper, 14f);
      UiKit.Label(new Rect(rect.x, rect.y + 6f, rect.width, 22f), "SIDES", _title, PaperInk);

      for (var i = 0; i < sides.Count; i++)
      {
        var type = sides[i];
        var y = rect.y + 34f + i * 34f;
        var dot = _tray.IsReady(type) ? Good : _tray.Count(type) >= 1 ? Warn : new Color(0f, 0f, 0f, 0.18f);

        DrawIcon(new Rect(rect.x + 10f, y, 26f, 26f), type);
        UiKit.Label(new Rect(rect.x + 42f, y, 50f, 26f), type == SideType.Fries ? "Fries" : "Soda", _name, PaperInk);
        UiKit.Fill(new Rect(rect.xMax - 24f, y + 6f, 14f, 14f), dot, 7f);
      }
    }

    private static void DrawIcon(Rect r, SideType type)
    {
      UiKit.Fill(r, new Color(1f, 1f, 1f, 0.9f), r.width * 0.5f);
      var red = new Color(0.85f, 0.15f, 0.12f);
      var k = r.width / 26f;
      if (type == SideType.Fries)
      {
        var yellow = new Color(1f, 0.82f, 0.2f);
        for (var i = 0; i < 4; i++)
          UiKit.Fill(new Rect(r.x + (6f + i * 4f) * k, r.y + (3f + (i % 2) * 2f) * k, 3f * k, 11f * k), yellow, 1f);
        UiKit.Fill(new Rect(r.x + 5f * k, r.y + 12f * k, 16f * k, 11f * k), red, 2f);
      }
      else
      {
        UiKit.Fill(new Rect(r.x + 15f * k, r.y + 2f * k, 3f * k, 9f * k), new Color(0.3f, 0.6f, 0.95f), 1f);
        UiKit.Fill(new Rect(r.x + 6f * k, r.y + 8f * k, 14f * k, 3f * k), Color.white, 1f);
        UiKit.Fill(new Rect(r.x + 7f * k, r.y + 11f * k, 12f * k, 12f * k), red, 2f);
      }
    }
  }
}