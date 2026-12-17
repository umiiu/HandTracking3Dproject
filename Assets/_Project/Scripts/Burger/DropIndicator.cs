using HandTrackingProject.Interaction;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // VONG BAO CHO THA: khi dang cam do, ve mot vong tron o cho mon do se roi xuong.
  //  - Trang: se roi xuong ban.  Xanh: dia / vi nuong se nhan.  Do: se vao thung rac.
  // Chi ve (IMGUI), khong dung vao vat ly hay luat choi. BurgerSceneBuilder tu them.
  [DefaultExecutionOrder(350)]
  public class DropIndicator : MonoBehaviour
  {
    [Tooltip("Ban kinh vong khi tha xuong ban (don vi Unity).")]
    [SerializeField] private float _tableRadius = 0.5f;
    [SerializeField] private Color _tableColor = new Color(1f, 1f, 1f, 0.75f);
    [SerializeField] private Color _acceptColor = new Color(0.4f, 1f, 0.35f, 0.95f);
    [SerializeField] private Color _trashColor = new Color(1f, 0.33f, 0.3f, 0.95f);

    private const int TextureSize = 128;

    private HandController _hands;
    private HandTrackingProject.Processing.LandmarkProcessor _processor;
    private OrderManager _orders;
    private PlayField _field;
    private BurgerPlate _plate;
    private GrillStation _grill;
    private TrashBin _trash;
    private readonly RaycastHit[] _hits = new RaycastHit[16];
    private readonly bool[] _show = new bool[2];
    private readonly Vector3[] _point = new Vector3[2];
    private readonly float[] _radius = new float[2];
    private readonly Color[] _color = new Color[2];
    private Camera _camera;
    private Texture2D _ring;

    private void Awake()
    {
      _hands = GetComponent<HandController>();
      _orders = GetComponent<OrderManager>();
      _processor = GetComponent<HandTrackingProject.Processing.LandmarkProcessor>();
      if (_hands == null)
      {
        Debug.LogError("DropIndicator needs HandController on the same GameObject.");
        enabled = false;
      }
    }

    private void OnDestroy()
    {
      if (_ring != null) Destroy(_ring);
    }

    private void LateUpdate()
    {
      if (_plate == null) _plate = FindFirstObjectByType<BurgerPlate>();
      if (_grill == null) _grill = FindFirstObjectByType<GrillStation>();
      if (_trash == null) _trash = FindFirstObjectByType<TrashBin>();
      if (_field == null) _field = GetComponent<PlayField>();
      _camera = _processor != null ? _processor.ViewCamera : Camera.main;

      for (var i = 0; i < 2; i++)
      {
        var held = _hands.GetHeld(i);
        _show[i] = held != null && Resolve(i, held);
      }
    }

    private bool Resolve(int i, HandInteractable held)
    {
      var body = held.GetComponent<Collider>();
      if (body == null) return false;
      var bounds = body.bounds;

      if (_trash != null && _trash.WillCatch(bounds, out _point[i], out _radius[i]))
      {
        _color[i] = _trashColor;
        return true;
      }
      if (_grill != null && held.GetComponent<Cookable>() != null &&
          _grill.WillCatch(bounds, out _point[i], out _radius[i]))
      {
        _color[i] = _acceptColor;
        return true;
      }
      if (_plate != null && held.GetComponent<Ingredient>() != null &&
          _plate.WillCatch(bounds, out _point[i], out _radius[i]))
      {
        _color[i] = _acceptColor;
        return true;
      }

      // Khong trung cho nao dac biet: ban tia thang xuong, lay mat dau tien khong phai chinh mon do
      var count = Physics.RaycastNonAlloc(bounds.center, Vector3.down, _hits, 20f, ~0,
        QueryTriggerInteraction.Ignore);
      var best = float.MaxValue;
      var point = new Vector3(bounds.center.x, _field != null ? _field.TableY : 0f, bounds.center.z);
      for (var h = 0; h < count; h++)
      {
        if (_hits[h].collider.transform.IsChildOf(held.transform)) continue;
        if (_hits[h].distance >= best) continue;
        best = _hits[h].distance;
        point = _hits[h].point;
      }

      _point[i] = point;
      _radius[i] = _tableRadius;
      _color[i] = _tableColor;
      return true;
    }

    private void OnGUI()
    {
      if (Event.current.type != EventType.Repaint || _camera == null) return;
      if (_orders != null && (_orders.IsPaused || _orders.IsGameOver)) return;
      if (!_show[0] && !_show[1]) return;

      if (_ring == null) _ring = MakeRing();
      GUI.depth = 10; // nam duoi cac bang HUD

      var saved = GUI.color;
      var pulse = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 6f);
      for (var i = 0; i < 2; i++)
      {
        if (!_show[i]) continue;

        // Chieu 4 diem cua vong tron nam ngang len man hinh => duoc hinh elip dung phoi canh
        var r = _radius[i] * pulse;
        var p = _point[i] + Vector3.up * 0.02f;
        var center = _camera.WorldToScreenPoint(p);
        if (center.z <= 0f) continue;
        var left = _camera.WorldToScreenPoint(p + Vector3.left * r);
        var right = _camera.WorldToScreenPoint(p + Vector3.right * r);
        var near = _camera.WorldToScreenPoint(p + Vector3.back * r);
        var far = _camera.WorldToScreenPoint(p + Vector3.forward * r);

        // GUI tinh Y tu tren xuong, man hinh tinh Y tu duoi len
        var top = Screen.height - Mathf.Max(far.y, near.y);
        var bottom = Screen.height - Mathf.Min(far.y, near.y);
        GUI.color = _color[i];
        GUI.DrawTexture(Rect.MinMaxRect(left.x, top, right.x, bottom), _ring);
      }
      GUI.color = saved;
    }

    // Anh vong tron trang: vien dam, ruot mo nhe. Tao bang code, khong can file anh.
    private static Texture2D MakeRing()
    {
      var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
      {
        filterMode = FilterMode.Bilinear,
        wrapMode = TextureWrapMode.Clamp,
        hideFlags = HideFlags.HideAndDontSave
      };
      var pixels = new Color32[TextureSize * TextureSize];
      var half = TextureSize * 0.5f;
      for (var y = 0; y < TextureSize; y++)
      {
        for (var x = 0; x < TextureSize; x++)
        {
          var dx = (x + 0.5f - half) / half;
          var dy = (y + 0.5f - half) / half;
          var d = Mathf.Sqrt(dx * dx + dy * dy);
          var outside = Mathf.Clamp01((1f - d) * half);
          var edge = Mathf.Clamp01((d - 0.84f) * half);
          var alpha = outside * Mathf.Lerp(0.28f, 1f, edge);
          pixels[y * TextureSize + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
        }
      }
      texture.SetPixels32(pixels);
      texture.Apply(false, true);
      return texture;
    }
  }
}