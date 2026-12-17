using HandTrackingProject.Core;
using HandTrackingProject.Processing;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // O CAMERA NHO o goc trai: nguoi choi thay minh trong khung hinh.
  // Vien xanh = camera dang thay tay, vien do = khong thay. Bam chuot vao o de an / hien.
  // Ve them cac CHAM va NET XUONG tren tay (21 diem moi tay) de nguoi choi tu theo doi thao tac tay.
  // Chi doc ICameraPreview + IHandTrackingProvider, khong phu thuoc MediaPipe. BurgerSceneBuilder tu them.
  public class CameraPreviewHUD : MonoBehaviour
  {
    [Tooltip("Be ngang o camera (tinh tren man hinh cao 720).")]
    [SerializeField] private float _width = 168f;
    [Tooltip("Khoang cach tu mep tren man hinh (tinh tren man hinh cao 720). Mac dinh nam ngay duoi 2 chip trang thai tay.")]
    [SerializeField] private float _top = 92f;

    private static readonly Color Good = new Color(0.4f, 0.9f, 0.35f);
    private static readonly Color Bad = new Color(1f, 0.38f, 0.35f);
    private static readonly Color Ink = new Color(0.09f, 0.11f, 0.15f, 0.92f);

    [Header("Cham tren tay")]
    [SerializeField] private bool _showHandDots = true;
    [Tooltip("Ve them cac net noi giua cac khop (bo xuong ban tay).")]
    [SerializeField] private bool _showHandBones = true;
    [Tooltip("Duong kinh cham tren khop (tinh tren man hinh cao 720).")]
    [SerializeField] private float _dotSize = 2.5f;

    private static readonly Color[] HandColors =
    {
      new Color(0.25f, 0.9f, 1f),   // tay thu nhat: xanh ngoc
      new Color(1f, 0.45f, 0.85f)   // tay thu hai: hong
    };
    private static readonly Color TipColor = new Color(1f, 0.92f, 0.3f);

    private ICameraPreview _preview;
    private IHandTrackingProvider _provider;
    private LandmarkProcessor _processor;
    private OrderManager _orders;
    private GUIStyle _label;
    private bool _hidden;

    private void Awake()
    {
      _preview = GetComponent<ICameraPreview>();
      _provider = GetComponent<IHandTrackingProvider>();
      _processor = GetComponent<LandmarkProcessor>();
      _orders = GetComponent<OrderManager>();
      if (_preview == null)
      {
        Debug.LogWarning("CameraPreviewHUD: no ICameraPreview on this GameObject, preview disabled.");
        enabled = false;
      }
    }

    private void OnGUI()
    {
      var title = false;
      if (_orders != null)
      {
        title = _orders.IsTitle;
        if (_orders.IsGameOver || _orders.IsPaused) return;
        if (!_orders.IsRunning && !title) return;
      }

      var texture = _preview.PreviewTexture;
      if (texture == null) return;

      // Man hinh Start co tam phu toi o depth -1000: ve phia tren no, giong HandStatusHUD
      GUI.depth = title ? -1001 : 0;

      if (_label == null)
      {
        _label = new GUIStyle(GUI.skin.label)
        {
          fontSize = 12,
          fontStyle = FontStyle.Bold,
          alignment = TextAnchor.MiddleCenter
        };
        _label.normal.textColor = Color.white;
        _label.hover.textColor = Color.white;
      }

      var scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 3f);
      var savedMatrix = GUI.matrix;
      var savedColor = GUI.color;
      GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

      var safe = Screen.safeArea;
      var x = safe.xMin / scale + 8f;
      var y = (Screen.height - safe.yMax) / scale + _top;

      Rect area;
      if (_hidden)
      {
        area = new Rect(x, y, 98f, 26f);
        Fill(area, Ink);
        GUI.color = Color.white;
        GUI.Label(area, "Show camera", _label);
      }
      else
      {
        var height = _width * texture.height / Mathf.Max(1, texture.width);
        area = new Rect(x, y, _width, height);

        var seen = _processor == null || _processor.GetHand(0).IsTracked || _processor.GetHand(1).IsTracked;
        Fill(new Rect(area.x, area.y, area.width, area.height), seen ? Good : Bad);
        var inner = new Rect(area.x + 3f, area.y + 3f, area.width - 6f, area.height - 6f);
        GUI.color = Color.white;
        var h = _preview.PreviewFlipHorizontally;
        var v = _preview.PreviewFlipVertically;
        GUI.DrawTextureWithTexCoords(inner, texture, new Rect(h ? 1 : 0, v ? 1 : 0, h ? -1 : 1, v ? -1 : 1));
        if (_showHandDots) DrawHands(inner);
      }

      if (GUI.Button(area, GUIContent.none, GUIStyle.none)) _hidden = !_hidden;

      GUI.matrix = savedMatrix;
      GUI.color = savedColor;
    }

    // Toa do landmark (x, y tu 0 den 1, goc tren-trai) khop voi anh preview da lat/xoay dung chieu.
    private void DrawHands(Rect inner)
    {
      if (_provider == null) return;
      var data = _provider.GetTrackingData();
      var count = Mathf.Min(data.HandCount, HandTrackingData.MaxHands);

      for (var h = 0; h < count; h++)
      {
        var points = data.Hands[h].Landmarks;
        var color = HandColors[h % HandColors.Length];

        if (_showHandBones)
        {
          var bones = HandSkeleton.Connections;
          for (var i = 0; i + 1 < bones.Length; i += 2)
          {
            Line(ToRect(inner, points[bones[i]]), ToRect(inner, points[bones[i + 1]]), color, 1f);
          }
        }

        for (var i = 0; i < HandData.LandmarkCount; i++)
        {
          // Dau ngon (4, 8, 12, 16, 20) to hon va mau vang de thay ro ngon nao dang cham nhau
          var tip = i > 0 && i % 4 == 0;
          var size = tip ? _dotSize * 1.5f : (i == 0 ? _dotSize * 1.3f : _dotSize);
          Dot(ToRect(inner, points[i]), size, tip ? TipColor : color);
        }
      }
    }

    private static Vector2 ToRect(Rect inner, Vector3 landmark)
    {
      return new Vector2(inner.x + Mathf.Clamp01(landmark.x) * inner.width,
                         inner.y + Mathf.Clamp01(landmark.y) * inner.height);
    }

    // Cham tron co vien den mong cho de thay tren nen anh sang
    private static void Dot(Vector2 center, float size, Color color)
    {
      var outer = new Rect(center.x - size * 0.5f - 1f, center.y - size * 0.5f - 1f, size + 2f, size + 2f);
      GUI.color = Color.white;
      GUI.DrawTexture(outer, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
        new Color(0f, 0f, 0f, 0.7f), 0f, (size + 2f) * 0.5f);
      var inside = new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size);
      GUI.DrawTexture(inside, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, size * 0.5f);
    }

    private static void Line(Vector2 a, Vector2 b, Color color, float width)
    {
      var delta = b - a;
      var length = delta.magnitude;
      if (length < 0.5f) return;

      // Xoay quanh diem a nhung giu nguyen phep phong to theo man hinh (RotateAroundPivot se dat diem xoay sai khi dang co matrix phong to)
      var saved = GUI.matrix;
      GUI.matrix = saved * Matrix4x4.TRS(new Vector3(a.x, a.y, 0f),
        Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg), Vector3.one);
      GUI.color = new Color(color.r, color.g, color.b, 0.85f);
      GUI.DrawTexture(new Rect(0f, -width * 0.5f, length, width), Texture2D.whiteTexture);
      GUI.matrix = saved;
      GUI.color = Color.white;
    }

    private static void Fill(Rect rect, Color color)
    {
      GUI.color = Color.white;
      GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 8f);
    }
  }
}