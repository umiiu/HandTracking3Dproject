using UnityEngine;

namespace HandTrackingProject.Burger
{
  // NHAN TREN KHAY: icon + ten nguyen lieu o mep truoc moi khay, de nhin la biet khay nao la pho mai.
  // Chi ve (IMGUI), vi tri tu lay theo cac IngredientSpawner. BurgerSceneBuilder tu them.
  public class BinLabelsHUD : MonoBehaviour
  {
    [Tooltip("Do lech cua nhan so voi tam khay (don vi Unity). Z am = ve phia nguoi choi.")]
    [SerializeField] private Vector3 _offset = new Vector3(0f, 0f, -0.62f);
    [Tooltip("Font tuy chon (vd Lilita One). De trong = font mac dinh.")]
    [SerializeField] private Font _font;

    // Thu tu PHAI giong enum IngredientType
    private static readonly string[] Names = { "Bottom", "Patty", "Cheese", "Lettuce", "Tomato", "Top" };

    private OrderManager _orders;
    private Camera _camera;
    private IngredientSpawner[] _spawners;
    private IngredientIcons _icons;
    private GUIStyle _label;

    public void SetFont(Font font) => _font = font;

    private void Awake()
    {
      _orders = GetComponent<OrderManager>();
      _icons = new IngredientIcons();
    }

    private void OnDestroy() => _icons?.Dispose();

    private void LateUpdate()
    {
      if (_spawners == null || _spawners.Length == 0)
        _spawners = FindObjectsByType<IngredientSpawner>(FindObjectsSortMode.None);
      if (_camera == null)
      {
        var processor = GetComponent<HandTrackingProject.Processing.LandmarkProcessor>();
        _camera = processor != null ? processor.ViewCamera : Camera.main;
      }
    }

    private void OnGUI()
    {
      if (Event.current.type != EventType.Repaint || _camera == null || _spawners == null) return;
      if (_orders != null && (!_orders.IsRunning || _orders.IsPaused)) return;

      if (_label == null)
      {
        _label = new GUIStyle(GUI.skin.label)
        {
          fontSize = 13,
          fontStyle = FontStyle.Bold,
          alignment = TextAnchor.MiddleLeft,
          wordWrap = false,
          clipping = TextClipping.Overflow,
          padding = new RectOffset(0, 0, 0, 0)
        };
        if (_font != null) _label.font = _font;
        _label.normal.textColor = Color.white;
        _label.hover.textColor = Color.white;
      }

      GUI.depth = 5; // duoi cac bang HUD, tren canh game
      var scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 3f);
      var savedMatrix = GUI.matrix;
      var savedColor = GUI.color;
      GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

      for (var i = 0; i < _spawners.Length; i++)
      {
        var spawner = _spawners[i];
        if (spawner == null) continue;

        var screen = _camera.WorldToScreenPoint(spawner.transform.position + _offset);
        if (screen.z <= 0f) continue;

        var rect = new Rect(screen.x / scale - 49f, (Screen.height - screen.y) / scale - 12f, 98f, 24f);
        GUI.color = Color.white;
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
          new Color(0.09f, 0.11f, 0.15f, 0.82f), 0f, 12f);
        var badge = new Rect(rect.x + 2f, rect.y + 1f, 22f, 22f);
        GUI.DrawTexture(badge, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
          new Color(1f, 1f, 1f, 0.9f), 0f, 11f);
        _icons.Draw(badge, spawner.Type);
        GUI.Label(new Rect(rect.x + 29f, rect.y, 68f, 24f), Names[(int)spawner.Type], _label);
      }

      GUI.matrix = savedMatrix;
      GUI.color = savedColor;
    }
  }
}