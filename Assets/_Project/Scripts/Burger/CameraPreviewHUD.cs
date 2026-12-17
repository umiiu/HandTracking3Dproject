using HandTrackingProject.Core;
using HandTrackingProject.Processing;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // O CAMERA NHO o goc trai: nguoi choi thay minh trong khung hinh.
  // Vien xanh = camera dang thay tay, vien do = khong thay. Bam chuot vao o de an / hien.
  // Chi doc ICameraPreview, khong phu thuoc MediaPipe. BurgerSceneBuilder tu them.
  public class CameraPreviewHUD : MonoBehaviour
  {
    [Tooltip("Be ngang o camera (tinh tren man hinh cao 720).")]
    [SerializeField] private float _width = 168f;
    [Tooltip("Khoang cach tu mep tren man hinh (tinh tren man hinh cao 720). Mac dinh nam ngay duoi 2 chip trang thai tay.")]
    [SerializeField] private float _top = 92f;

    private static readonly Color Good = new Color(0.4f, 0.9f, 0.35f);
    private static readonly Color Bad = new Color(1f, 0.38f, 0.35f);
    private static readonly Color Ink = new Color(0.09f, 0.11f, 0.15f, 0.92f);

    private ICameraPreview _preview;
    private LandmarkProcessor _processor;
    private OrderManager _orders;
    private GUIStyle _label;
    private bool _hidden;

    private void Awake()
    {
      _preview = GetComponent<ICameraPreview>();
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
      }

      if (GUI.Button(area, GUIContent.none, GUIStyle.none)) _hidden = !_hidden;

      GUI.matrix = savedMatrix;
      GUI.color = savedColor;
    }

    private static void Fill(Rect rect, Color color)
    {
      GUI.color = Color.white;
      GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 8f);
    }
  }
}