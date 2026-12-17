using HandTrackingProject.Interaction;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // BEP NUONG: vat co Cookable (patty) THA gan vi nuong thi bi HUT vao mot o (snap), khoa cung tai cho,
  // roi tu chin dan. Cam len lai thi nhả ra. Dang cam tren tay thi khong nuong.
  //  - O trong hien vong tron vang; khi dang cam thit lai gan (trong tam ~1.4 phia tren mat vi), vong nhap nhay + phinh nhe.
  //  - Snap: bay vao o trong ~0.14s, nay nhe, chu "SIZZLE!".
  //  - Chin (xanh) -> neu de qua lau se Burnt (do) va tu bi bo di.
  //  - Thanh tien do (raw / chin / sap chay) + chu "COOKED!" "BURNT!" ve bang IMGUI.
  //  - (Tuy chon) Vung "bat" vat roi: nguyen lieu khong bi cam roi xuong khe canh vi nuong BBQ bi huy de khay sinh vat moi.
  // Khong biet gi ve tay, don hang hay khach: chi dung Physics + Cookable + HandInteractable.IsHeld.
  // Dat tai TAM MAT vi nuong (y = mat tren). BurgerSceneBuilder tu tao.
  public class GrillStation : MonoBehaviour
  {
    private const int MaxSlots = 3;
    private const int MaxTracked = 6;

    private static readonly Color Ink = new Color(0.09f, 0.11f, 0.15f, 0.92f);
    private static readonly Color Good = new Color(0.4f, 0.9f, 0.35f);
    private static readonly Color Bad = new Color(1f, 0.38f, 0.35f);
    private static readonly Color Orange = new Color(1f, 0.6f, 0.2f);
    private static readonly Color RingIdle = new Color(1f, 0.78f, 0.25f);

    [Tooltip("Vung hut (rong x sau), don vi Unity. Nen to hon mat vi mot chut de tha lech van duoc hut.")]
    [SerializeField] private Vector2 _size = new Vector2(1.7f, 1.1f);
    [Tooltip("So o dat thit (1..3). Vi tron nho = 1, vi hop dai = 2.")]
    [SerializeField] private int _slotCount = 2;
    [SerializeField] private float _slotDiameter = 0.8f;
    [Tooltip("Vat nam cao hon mat vi toi da bao nhieu van tinh la dang NUONG (khi khong co o trong).")]
    [SerializeField] private float _reach = 0.25f;
    [Tooltip("Tha trong khoang nay phia tren mat vi la bi HUT vao o (magnet).")]
    [SerializeField] private float _snapReach = 0.7f;
    [Tooltip("Dang CAM thit trong khoang nay phia tren mat vi thi vong tron o trong nhap nhay chi cho tha. Phai cao hon do cao vat bay khi cam.")]
    [SerializeField] private float _hoverReach = 1.4f;
    [Tooltip("Thoi gian bay vao o (giay).")]
    [SerializeField] private float _snapSeconds = 0.14f;
    [Tooltip("Do nay (phong to) khi vua vao o.")]
    [SerializeField] private float _snapPunch = 0.15f;
    [Tooltip("Patty chay se bi bo di sau bao nhieu giay.")]
    [SerializeField] private float _burntVanishSeconds = 2.5f;
    [SerializeField] private float _toastSeconds = 1.1f;

    private readonly Collider[] _found = new Collider[16];
    private readonly Collider[] _caught = new Collider[16];
    private readonly Cookable[] _active = new Cookable[MaxTracked];
    private int _activeCount;

    // Trang thai tung o
    private readonly Cookable[] _slotItem = new Cookable[MaxSlots];
    private readonly Vector3[] _slotFrom = new Vector3[MaxSlots];
    private readonly Vector3[] _slotTarget = new Vector3[MaxSlots];
    private readonly Vector3[] _slotBaseScale = new Vector3[MaxSlots];
    private readonly float[] _slotAge = new float[MaxSlots];
    private readonly Transform[] _ringOuter = new Transform[MaxSlots];
    private readonly Transform[] _ringInner = new Transform[MaxSlots];
    private readonly Renderer[] _ringRenderer = new Renderer[MaxSlots];
    private int _hoverSlot = -1;

    // Vung bat vat roi (the gioi). Tat neu khong goi SetCatchZone.
    private bool _hasCatchZone;
    private Vector3 _catchCenter;
    private Vector3 _catchHalf;

    private Camera _camera;
    private Font _font;
    private Material _ringMaterial; // vat lieu mau (DebugMat): primitive mac dinh bi hong khi build
    private OrderManager _orders; // de biet khi nao dong ho dang dung vi mat tay

    private string _toastText = "";
    private Color _toastColor = Color.white;
    private Vector3 _toastPosition;
    private float _toastUntil;

    private GUIStyle _label;
    private Texture2D _white;

    public void Configure(Camera camera, Vector2 size, Font font, int slotCount = 2, float slotDiameter = 0.8f,
      Material ringMaterial = null)
    {
      _camera = camera;
      _ringMaterial = ringMaterial;
      _size = size;
      _font = font;
      _slotCount = Mathf.Clamp(slotCount, 1, MaxSlots);
      _slotDiameter = slotDiameter;
      EnsureMarkers();
    }

    // Nguyen lieu khong bi cam ma roi vao vung nay (vd khe tren ban canh vi nuong) se bi huy.
    // Khay nguyen lieu tu sinh vat moi nen nguoi choi chi viec lay cai khac.
    public void SetCatchZone(Vector3 center, Vector3 halfExtents)
    {
      _catchCenter = center;
      _catchHalf = halfExtents;
      _hasCatchZone = true;
    }

    private void OnEnable() => Cookable.StateChanged += OnStateChanged;
    private void OnDisable() => Cookable.StateChanged -= OnStateChanged;

    private void OnDestroy()
    {
      if (_white != null) Destroy(_white);
      for (var i = 0; i < MaxSlots; i++)
      {
        if (_ringRenderer[i] != null) Destroy(_ringRenderer[i].material);
      }
    }

    // Vi tri tam o i (the gioi), tren mat vi nuong. Cac o xep hang ngang, chia deu be rong vung hut.
    private Vector3 SlotPosition(int i)
    {
      var spacing = _size.x / _slotCount;
      return transform.position + new Vector3((i - (_slotCount - 1) * 0.5f) * spacing, 0f, 0f);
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
             && d.y > -0.3f && d.y <= _snapReach + 0.3f;
    }

    private void Flash(Vector3 position, string text, Color color)
    {
      _toastText = text;
      _toastColor = color;
      _toastPosition = position;
      _toastUntil = Time.unscaledTime + _toastSeconds;
    }

    // ---------------- Logic ----------------

    private void Update()
    {
      _activeCount = 0;
      UpdateSlots();
      CatchFallen();

      var height = Mathf.Max(_reach, Mathf.Max(_snapReach, _hoverReach));
      var center = transform.position + Vector3.up * (height * 0.5f);
      var half = new Vector3(_size.x * 0.5f, height * 0.5f, _size.y * 0.5f);
      var count = Physics.OverlapBoxNonAlloc(center, half, _found, Quaternion.identity, ~0,
        QueryTriggerInteraction.Ignore);

      _hoverSlot = -1;
      for (var i = 0; i < count; i++)
      {
        var cookable = _found[i].GetComponent<Cookable>();
        if (cookable == null || IsTracked(cookable)) continue;

        var hand = cookable.GetComponent<HandInteractable>();
        if (hand != null && hand.IsHeld)
        {
          // Dang cam thit tren vi: chi dan duong, bao o nao se nhan
          var freeSlot = NearestFreeSlot(cookable.transform.position);
          if (freeSlot >= 0) _hoverSlot = freeSlot;
          continue;
        }

        var slot = SlotOf(cookable);
        if (slot < 0)
        {
          // Vat tha ra: chi hut khi da vao tam hut (vat con lo lung o cao hon thi cho no roi xuong)
          var rise = cookable.transform.position.y - transform.position.y;
          if (rise > _snapReach) continue;

          var free = NearestFreeSlot(cookable.transform.position);
          if (free >= 0) Snap(free, cookable);
          else if (rise > _reach) continue; // het o va chua cham vi: khong nuong
        }

        // Dong ho don hang dang dung vi mat tay thi bep cung dung, khong de thit chay oan
        if (_orders == null) _orders = FindFirstObjectByType<OrderManager>();
        if (_orders == null || !_orders.IsTimerFrozenNoHand) cookable.Heat(Time.deltaTime);

        if (cookable.State == CookState.Burnt && cookable.BurntTime >= _burntVanishSeconds)
        {
          ClearSlotOf(cookable);
          Destroy(cookable.gameObject); // khay tu sinh patty moi
          continue;
        }
        if (_activeCount < MaxTracked) _active[_activeCount++] = cookable;
      }

      UpdateMarkers();
    }

    // Mot vat co the co nhieu collider: chi xu ly mot lan moi frame
    private bool IsTracked(Cookable cookable)
    {
      for (var i = 0; i < _activeCount; i++)
      {
        if (_active[i] == cookable) return true;
      }
      return false;
    }

    // Nguyen lieu roi xuong khe canh vi nuong => huy (khay se sinh cai moi)
    private void CatchFallen()
    {
      if (!_hasCatchZone) return;

      var count = Physics.OverlapBoxNonAlloc(_catchCenter, _catchHalf, _caught, Quaternion.identity, ~0,
        QueryTriggerInteraction.Ignore);
      for (var i = 0; i < count; i++)
      {
        var item = _caught[i].GetComponent<Ingredient>();
        if (item == null) continue;

        var hand = item.GetComponent<HandInteractable>();
        if (hand != null && hand.IsHeld) continue;

        var cookable = item.GetComponent<Cookable>();
        if (cookable != null) ClearSlotOf(cookable);
        Destroy(item.gameObject);
      }
    }

    // Tha mot vat co khung bao 'bounds' ngay luc nay thi vi nuong co hut khong? (dung cho vong bao cho tha)
    public bool WillCatch(Bounds bounds, out Vector3 landing, out float radius)
    {
      landing = transform.position;
      radius = _slotDiameter * 0.5f;
      var d = bounds.center - transform.position;
      if (Mathf.Abs(d.x) > _size.x * 0.5f + bounds.extents.x) return false;
      if (Mathf.Abs(d.z) > _size.y * 0.5f + bounds.extents.z) return false;
      if (d.y < 0f) return false;
      var free = NearestFreeSlot(bounds.center);
      if (free < 0) return false;
      landing = SlotPosition(free);
      return true;
    }

    private int SlotOf(Cookable c)
    {
      for (var i = 0; i < _slotCount; i++)
      {
        if (_slotItem[i] == c) return i;
      }
      return -1;
    }

    private void ClearSlotOf(Cookable c)
    {
      var i = SlotOf(c);
      if (i >= 0) _slotItem[i] = null;
    }

    private int NearestFreeSlot(Vector3 world)
    {
      var best = -1;
      var bestDistance = float.MaxValue;
      for (var i = 0; i < _slotCount; i++)
      {
        if (_slotItem[i] != null) continue;
        var delta = SlotPosition(i) - world;
        delta.y = 0f;
        var d = delta.sqrMagnitude;
        if (d < bestDistance)
        {
          best = i;
          bestDistance = d;
        }
      }
      return best;
    }

    // Hut vat vao o: khoa cung (kinematic), bay vao, nay nhe
    private void Snap(int slot, Cookable cookable)
    {
      var body = cookable.GetComponent<Rigidbody>();
      if (body != null)
      {
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.isKinematic = true;
      }

      var collider = cookable.GetComponent<Collider>();
      var halfHeight = collider != null ? collider.bounds.extents.y : 0.05f;

      _slotItem[slot] = cookable;
      _slotAge[slot] = 0f;
      _slotFrom[slot] = cookable.transform.position;
      _slotTarget[slot] = SlotPosition(slot) + Vector3.up * (halfHeight + 0.004f);
      _slotBaseScale[slot] = cookable.transform.localScale;

      Flash(_slotTarget[slot], "SIZZLE!", Orange);
    }

    // Cap nhat cac vat dang o trong o: bay vao, nay, nha ra khi bi cam
    private void UpdateSlots()
    {
      for (var i = 0; i < _slotCount; i++)
      {
        var item = _slotItem[i];
        if (item == null)
        {
          _slotItem[i] = null; // (Unity null) vat da bi huy
          continue;
        }

        var hand = item.GetComponent<HandInteractable>();
        if (hand != null && hand.IsHeld)
        {
          Release(i);
          continue;
        }

        _slotAge[i] += Time.deltaTime;
        var t = Mathf.Clamp01(_slotAge[i] / Mathf.Max(0.01f, _snapSeconds));
        var eased = 1f - (1f - t) * (1f - t) * (1f - t);
        item.transform.position = Vector3.Lerp(_slotFrom[i], _slotTarget[i], eased);

        var punch = Mathf.Sin(Mathf.PI * Mathf.Clamp01(_slotAge[i] / (_snapSeconds * 2.2f))) * _snapPunch;
        item.transform.localScale = _slotBaseScale[i] * (1f + punch);
      }
    }

    private void Release(int slot)
    {
      var item = _slotItem[slot];
      if (item != null)
      {
        item.transform.localScale = _slotBaseScale[slot];
        var body = item.GetComponent<Rigidbody>();
        if (body != null) body.isKinematic = false;
      }
      _slotItem[slot] = null;
    }

    // ---------------- Vong tron chi cho tha ----------------

    private void EnsureMarkers()
    {
      for (var i = 0; i < _slotCount; i++)
      {
        if (_ringOuter[i] != null) continue;

        var local = SlotPosition(i) - transform.position;
        _ringOuter[i] = MakeDisc("SlotRing" + i, _slotDiameter, RingIdle, local + Vector3.up * 0.03f, out _ringRenderer[i]);
        _ringInner[i] = MakeDisc("SlotInner" + i, _slotDiameter * 0.88f, new Color(0.12f, 0.13f, 0.15f),
          local + Vector3.up * 0.032f, out _);
      }
    }

    private Transform MakeDisc(string discName, float diameter, Color color, Vector3 localPosition, out Renderer discRenderer)
    {
      var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
      go.name = discName;
      Destroy(go.GetComponent<Collider>());
      go.transform.SetParent(transform, false);
      go.transform.localPosition = localPosition;
      go.transform.localScale = new Vector3(diameter, 0.004f, diameter);

      discRenderer = go.GetComponent<Renderer>();
      // Vat lieu mac dinh cua primitive dung shader bi cat khi build => hien mau hong. Dung vat lieu da keo vao Builder.
      if (_ringMaterial != null) discRenderer.sharedMaterial = _ringMaterial;
      else Debug.LogWarning("GrillStation: no material given, grill rings may turn pink in a build.");
      discRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      discRenderer.receiveShadows = false;
      discRenderer.material.color = color;
      return go.transform;
    }

    private void UpdateMarkers()
    {
      EnsureMarkers();
      var pulse = Mathf.PingPong(Time.unscaledTime * 3f, 1f);
      for (var i = 0; i < _slotCount; i++)
      {
        var free = _slotItem[i] == null;
        _ringOuter[i].gameObject.SetActive(free);
        _ringInner[i].gameObject.SetActive(free);
        if (!free) continue;

        var hover = i == _hoverSlot;
        _ringRenderer[i].material.color = hover ? Color.Lerp(RingIdle, Color.white, pulse) : RingIdle;
        var scale = _slotDiameter * (hover ? 1.08f : 1f);
        _ringOuter[i].localScale = new Vector3(scale, 0.004f, scale);
        _ringInner[i].localScale = new Vector3(scale * 0.88f, 0.004f, scale * 0.88f);
      }
    }

    // ---------------- Ve chu / thanh ----------------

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

    // Thanh tren dau patty: hong = chua chin, xanh = chin, do = sap chay. Vach trang = hien tai.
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
      Segment(bar, 0f, cookedAt, new Color(0.95f, 0.5f, 0.55f));
      Segment(bar, cookedAt, dangerAt, Good);
      Segment(bar, dangerAt, 1f, Bad);

      var markerWidth = Mathf.Max(2f, 3f * scale);
      GUI.color = Color.white;
      GUI.DrawTexture(new Rect(bar.x + bar.width * cookable.Progress - markerWidth * 0.5f,
        bar.y - 3f * scale, markerWidth, bar.height + 6f * scale), _white);

      string text;
      Color color;
      if (cookable.State == CookState.Raw) { text = "RAW"; color = new Color(1f, 0.7f, 0.75f); }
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