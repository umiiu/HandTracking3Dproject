using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Nut SHOP (man hinh Title / Game over) + cua so Shop. Bam bang chuot hoac cham man hinh.
  // ShopSystem tu them component nay.
  public class ShopUI : MonoBehaviour
  {
    private const float RefHeight = 720f;

    private static readonly Color Paper = new Color(1f, 0.96f, 0.86f, 0.98f);
    private static readonly Color PaperInk = new Color(0.25f, 0.15f, 0.08f);
    private static readonly Color Orange = new Color(0.93f, 0.36f, 0.16f);
    private static readonly Color Green = new Color(0.18f, 0.7f, 0.3f);
    private static readonly Color Gold = new Color(1f, 0.78f, 0.15f);
    private static readonly Color Ink = new Color(0.09f, 0.11f, 0.15f, 0.95f);

    private OrderManager _orders;
    private RewardSystem _rewards;
    private bool _open;
    private string _toast = "";
    private Color _toastColor = Color.white;
    private float _toastUntil;
    private GUIStyle _title, _name, _desc, _btn, _small;

    private void Awake()
    {
      _orders = GetComponent<OrderManager>();
      _rewards = GetComponent<RewardSystem>();
    }

    private void OnGUI()
    {
      if (_orders == null) return;
      if (_rewards == null) _rewards = GetComponent<RewardSystem>();

      var canShow = _orders.IsTitle || _orders.IsGameOver;
      if (!canShow)
      {
        _open = false;
        return;
      }

      if (_title == null)
      {
        _title = UiKit.Style(36, TextAnchor.MiddleLeft);
        _name = UiKit.Style(18, TextAnchor.MiddleLeft);
        _desc = UiKit.Style(12, TextAnchor.UpperLeft, true);
        _desc.fontStyle = FontStyle.Normal;
        _btn = UiKit.Style(16, TextAnchor.MiddleCenter);
        _small = UiKit.Style(13, TextAnchor.MiddleCenter);
      }

      GUI.depth = -1003; // tren man hinh Title (-1000) va cac chip (-1001)

      var e = Event.current;
      if (_open && e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
      {
        _open = false;
        e.Use();
      }

      var scale = Screen.height / RefHeight;
      var screen = new Vector2(Screen.width / scale, RefHeight);
      var savedMatrix = GUI.matrix;
      GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

      if (_open) DrawShop(screen);
      else DrawOpenButton(screen);

      GUI.matrix = savedMatrix;
    }

    private void DrawOpenButton(Vector2 screen)
    {
      // Title: ngay duoi the START (the cao 400 o giua man hinh). Game over: duoi the tong ket.
      var y = _orders.IsTitle ? 574f : 496f;
      var rect = new Rect(screen.x * 0.5f - 110f, y, 220f, 48f);
      UiKit.Fill(rect, Orange, 14f);
      var coins = _rewards != null ? _rewards.TotalCoins : 0;
      UiKit.Label(rect, "SHOP  (" + coins + ")", _btn, Color.white);
      if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) _open = true;
    }

    private void DrawShop(Vector2 screen)
    {
      UiKit.Fill(new Rect(0f, 0f, screen.x, screen.y), new Color(0f, 0f, 0f, 0.72f), 0f);

      const float w = 700f, h = 580f;
      var card = new Rect((screen.x - w) * 0.5f, (screen.y - h) * 0.5f, w, h);
      UiKit.Fill(card, Paper, 18f);
      UiKit.Fill(new Rect(card.x, card.y, w, 8f), Orange, 4f);

      UiKit.Label(new Rect(card.x + 24f, card.y + 14f, 200f, 50f), "SHOP", _title, new Color(0.78f, 0.24f, 0.08f));

      // So xu
      var coins = _rewards != null ? _rewards.TotalCoins : 0;
      var pill = new Rect(card.xMax - 220f, card.y + 22f, 120f, 34f);
      UiKit.Fill(pill, Ink, 17f);
      UiKit.Fill(new Rect(pill.x + 10f, pill.y + 9f, 16f, 16f), Gold, 8f);
      UiKit.Label(new Rect(pill.x + 32f, pill.y, pill.width - 38f, pill.height), coins.ToString(), _name, Gold);

      // Nut dong
      var close = new Rect(card.xMax - 84f, card.y + 20f, 64f, 38f);
      UiKit.Fill(close, new Color(0.8f, 0.3f, 0.25f), 12f);
      UiKit.Label(close, "CLOSE", _small, Color.white);
      if (GUI.Button(close, GUIContent.none, GUIStyle.none)) _open = false;

      // Luoi 2 cot x 4 hang
      const float cellW = 320f, cellH = 104f, gap = 12f;
      var startX = card.x + (w - (cellW * 2f + gap)) * 0.5f;
      var startY = card.y + 76f;
      for (var i = 0; i < ShopCatalog.Items.Length; i++)
      {
        var cell = new Rect(startX + (i % 2) * (cellW + gap), startY + (i / 2) * (cellH + gap), cellW, cellH);
        DrawItem(cell, ShopCatalog.Items[i], coins);
      }

      if (Time.unscaledTime < _toastUntil)
      {
        UiKit.Label(new Rect(card.x, card.yMax - 34f, w, 26f), _toast, _name, _toastColor);
      }

      // Tam chan: bam ra ngoai khong lam gi, khong cho bam xuyen xuong nut START phia sau.
      // PHAI nam CUOI CUNG de cac nut o tren duoc xu ly truoc.
      GUI.Button(new Rect(0f, 0f, screen.x, screen.y), GUIContent.none, GUIStyle.none);
    }

    private void DrawItem(Rect cell, ShopItem item, int coins)
    {
      var owned = ShopCatalog.Owns(item.Id);
      UiKit.Fill(cell, new Color(1f, 1f, 1f, 0.7f), 12f);

      // Nhan loai
      var chip = new Rect(cell.x + 12f, cell.y + 8f, 54f, 18f);
      UiKit.Fill(chip, item.Category == ShopCategory.Menu ? Orange : new Color(0.3f, 0.55f, 0.85f), 9f);
      UiKit.Label(chip, item.Category == ShopCategory.Menu ? "MENU" : "DECOR", _small, Color.white);

      UiKit.Label(new Rect(cell.x + 74f, cell.y + 5f, cell.width - 86f, 24f), item.Name, _name, PaperInk);
      UiKit.Label(new Rect(cell.x + 12f, cell.y + 34f, cell.width - 130f, 62f), item.Description, _desc, PaperInk);

      var button = new Rect(cell.xMax - 108f, cell.yMax - 46f, 96f, 34f);
      if (owned)
      {
        UiKit.Fill(button, new Color(0.45f, 0.47f, 0.52f), 12f);
        UiKit.Label(button, "OWNED", _btn, Color.white);
        return;
      }

      var affordable = coins >= item.Cost;
      UiKit.Fill(button, affordable ? Green : new Color(0.6f, 0.4f, 0.35f), 12f);
      UiKit.Label(button, "BUY " + item.Cost, _btn, Color.white);
      if (GUI.Button(button, GUIContent.none, GUIStyle.none))
      {
        var ok = ShopCatalog.TryBuy(item, _rewards, out var message);
        _toast = message;
        _toastColor = ok ? new Color(0.15f, 0.55f, 0.15f) : new Color(0.8f, 0.18f, 0.15f);
        _toastUntil = Time.unscaledTime + 2f;
      }
    }
  }
}