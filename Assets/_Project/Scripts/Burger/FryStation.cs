using System.Collections.Generic;
using HandTrackingProject.Interaction;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // KHU CHIEN KHOAI: may chien doi inox, hai be dau. Tha hop khoai SONG (SideItem + Fryable) vao be thi bi HUT vao,
  // nhun dau, chien dan: nhat -> VANG GION -> CHAY. Cam len lai thi nha ra. Chay qua lau thi bi bo.
  // Khoai vang moi tinh la dung khi giao (SideTray kiem tra). ShopSystem tao khi nguoi choi da mua khoai.
  public class FryStation : MonoBehaviour, IDropTarget
  {
    private const int WellCount = 2;
    private const float DeckY = 0.68f;
    private const float OilY = 0.728f;
    private const float Sink = 0.06f;               // hop nhun xuong dau bao nhieu
    private const float BurntVanishSeconds = 3f;

    private class Well
    {
      public Vector3 Local;
      public SideItem Item;
      public Fryable Fry;
      public Transform[] Bubbles;
      public Vector2[] BubbleSpot;
      public SpriteRenderer[] Steam;
    }

    private readonly Well[] _wells = { new Well(), new Well() };
    private readonly List<Material> _owned = new List<Material>();
    private readonly Collider[] _hits = new Collider[16];
    private FoodTruckEnvironment _env;
    private Material _heatMaterial;
    private AudioSource _audio;
    private Camera _cam;
    private GUIStyle _label, _toastStyle;
    private float _appear = 1f;
    private string _toast = "";
    private Color _toastColor = Color.white;
    private Vector3 _toastAt;
    private float _toastUntil;

    // animate = true: may "bat ra" voi hieu ung nay (khi vua mua trong Shop)
    public void Build(FoodTruckEnvironment env, bool animate)
    {
      _env = env;
      transform.position = StationLayout.Fryer;
      _audio = StationSfx.AddSource(gameObject);

      var steel = env.SharedMaterial(new Color(0.66f, 0.69f, 0.74f), 0.6f);
      var dark = env.SharedMaterial(new Color(0.13f, 0.14f, 0.17f), 0.4f);
      var panel = env.SharedMaterial(new Color(0.22f, 0.24f, 0.29f), 0.5f);
      var red = env.SharedMaterial(new Color(0.85f, 0.2f, 0.17f), 0.4f);
      var oil = env.SharedMaterial(new Color(1f, 0.68f, 0.1f), 0.95f);
      var bubble = env.SharedMaterial(new Color(1f, 0.93f, 0.6f), 0.5f);
      var screen = Glow(new Color(0.3f, 1f, 0.5f), 2f);
      _heatMaterial = Glow(new Color(1f, 0.45f, 0.1f), 2f);

      var t = transform;
      StationKit.Prim(t, PrimitiveType.Cube, "Plinth", new Vector3(0f, 0.03f, 0f), new Vector3(1.56f, 0.06f, 1f), dark);
      StationKit.Prim(t, PrimitiveType.Cube, "Cabinet", new Vector3(0f, 0.36f, 0f), new Vector3(1.5f, 0.6f, 0.95f), steel,
        true, Vector3.zero, true);
      StationKit.Prim(t, PrimitiveType.Cube, "Deck", new Vector3(0f, 0.67f, 0f), new Vector3(1.52f, 0.02f, 0.97f), steel);

      // Hood phia sau + vach do + bang hieu
      StationKit.Prim(t, PrimitiveType.Cube, "Hood", new Vector3(0f, 0.95f, 0.42f), new Vector3(1.5f, 0.55f, 0.08f), panel,
        false, Vector3.zero, true);
      StationKit.Prim(t, PrimitiveType.Cube, "HoodStrip", new Vector3(0f, 1.25f, 0.42f), new Vector3(1.5f, 0.06f, 0.1f), red);
      env.AddWorldText(t, "FRIES", new Vector3(0f, 0.98f, 0.36f), 0.02f, new Color(1f, 0.95f, 0.8f));

      // Bang dieu khien phia truoc: man hinh xanh + nut xoay + vach nhiet
      StationKit.Prim(t, PrimitiveType.Cube, "Console", new Vector3(0f, 0.46f, -0.486f), new Vector3(1.4f, 0.24f, 0.03f), panel);
      StationKit.Prim(t, PrimitiveType.Cube, "HeatStrip", new Vector3(0f, 0.14f, -0.49f), new Vector3(1.3f, 0.03f, 0.02f), _heatMaterial);
      var camRotation = Camera.main != null ? Camera.main.transform.rotation : Quaternion.identity;

      for (var w = 0; w < WellCount; w++)
      {
        var x = w == 0 ? -0.37f : 0.37f;
        var well = _wells[w];
        well.Local = new Vector3(x, OilY, -0.04f);

        StationKit.Prim(t, PrimitiveType.Cube, "ScreenFrame", new Vector3(x, 0.5f, -0.504f), new Vector3(0.34f, 0.13f, 0.01f), dark);
        StationKit.Prim(t, PrimitiveType.Cube, "Screen", new Vector3(x, 0.5f, -0.51f), new Vector3(0.3f, 0.09f, 0.01f), screen);
        StationKit.Prim(t, PrimitiveType.Sphere, "Knob", new Vector3(x, 0.38f, -0.5f), new Vector3(0.08f, 0.08f, 0.05f), steel);

        StationKit.Prim(t, PrimitiveType.Cube, "Pan", new Vector3(x, 0.7f, -0.04f), new Vector3(0.72f, 0.05f, 0.64f), dark);
        StationKit.Prim(t, PrimitiveType.Cube, "Oil", new Vector3(x, OilY, -0.04f), new Vector3(0.64f, 0.008f, 0.56f), oil);
        for (var side = -1; side <= 1; side += 2)
        {
          StationKit.Prim(t, PrimitiveType.Cube, "FrameSide", new Vector3(x + side * 0.37f, 0.72f, -0.04f), new Vector3(0.04f, 0.06f, 0.72f), steel);
          StationKit.Prim(t, PrimitiveType.Cube, "FrameEnd", new Vector3(x, 0.72f, -0.04f + side * 0.34f), new Vector3(0.78f, 0.06f, 0.04f), steel);
        }

        // Bot dau (xep san, chi doi kich thuoc)
        well.Bubbles = new Transform[5];
        well.BubbleSpot = new Vector2[5];
        for (var b = 0; b < 5; b++)
        {
          well.BubbleSpot[b] = new Vector2(Random.Range(-0.24f, 0.24f), Random.Range(-0.2f, 0.2f));
          well.Bubbles[b] = StationKit.Prim(t, PrimitiveType.Sphere, "Bubble",
            new Vector3(x + well.BubbleSpot[b].x, OilY + 0.01f, -0.04f + well.BubbleSpot[b].y), Vector3.zero, bubble);
        }

        // Hoi nuoc bay len
        well.Steam = new SpriteRenderer[3];
        for (var s = 0; s < 3; s++)
        {
          well.Steam[s] = GlowSprites.Create(t, "Steam", transform.position + well.Local + Vector3.up * 0.3f,
            new Vector2(0.4f, 0.4f), new Color(1f, 1f, 1f, 0f), camRotation, 7);
        }
      }

      if (animate)
      {
        _appear = 0f;
        transform.localScale = Vector3.one * 0.01f;
        StationSfx.Play(_audio, "pop", 0.7f);
      }
    }

    private Material Glow(Color color, float intensity)
      => StationKit.Glow(_env.SharedMaterial(color, 0.3f), color, intensity, _owned);

    private void OnEnable()
    {
      Fryable.StateChanged += OnState;
      DropTargets.All.Add(this);
    }

    private void OnDisable()
    {
      Fryable.StateChanged -= OnState;
      DropTargets.All.Remove(this);
    }

    private Vector3 WellWorld(int i) => transform.position + _wells[i].Local;

    private int WellOf(SideItem item)
    {
      for (var i = 0; i < WellCount; i++)
      {
        if (_wells[i].Item == item) return i;
      }
      return -1;
    }

    private int NearestFreeWell(Vector3 world)
    {
      var best = -1;
      var bestDistance = float.MaxValue;
      for (var i = 0; i < WellCount; i++)
      {
        if (_wells[i].Item != null) continue;
        var d = WellWorld(i) - world;
        d.y = 0f;
        if (d.sqrMagnitude < bestDistance)
        {
          best = i;
          bestDistance = d.sqrMagnitude;
        }
      }
      return best;
    }

    private void Update()
    {
      if (_env == null) return;
      var dt = Time.deltaTime;

      if (_appear < 1f)
      {
        _appear = Mathf.Min(1f, _appear + dt / 0.6f);
        transform.localScale = Vector3.one * Mathf.Max(0.01f, StationKit.EaseOutBack(_appear));
      }

      FreeWells();
      Scan(dt);
      Animate();
    }

    // Be nao co hop bi cam di / bi xoa thi tro lai trong
    private void FreeWells()
    {
      for (var i = 0; i < WellCount; i++)
      {
        var well = _wells[i];
        if (well.Item == null)
        {
          well.Fry = null;
          continue;
        }
        var hand = well.Item.GetComponent<HandInteractable>();
        if (!well.Item.IsLocked || (hand != null && hand.IsHeld))
        {
          well.Item = null;
          well.Fry = null;
        }
      }
    }

    private void Scan(float dt)
    {
      var center = transform.position + new Vector3(0f, 1.0f, -0.04f);
      var n = Physics.OverlapBoxNonAlloc(center, new Vector3(0.85f, 0.55f, 0.55f), _hits, Quaternion.identity, ~0,
        QueryTriggerInteraction.Ignore);

      for (var i = 0; i < n; i++)
      {
        var item = _hits[i].GetComponent<SideItem>();
        var fry = _hits[i].GetComponent<Fryable>();
        if (item == null || fry == null) continue;
        var hand = item.GetComponent<HandInteractable>();
        if (hand != null && hand.IsHeld) continue;

        var slot = WellOf(item);
        if (slot >= 0)
        {
          fry.Heat(dt);
          if (fry.State == FryState.Burnt && fry.BurntTime >= BurntVanishSeconds)
          {
            Destroy(item.gameObject);     // khay khoai song tu sinh hop moi
            _wells[slot].Item = null;
            _wells[slot].Fry = null;
          }
          continue;
        }

        if (item.IsLocked) continue;
        var free = NearestFreeWell(item.transform.position);
        if (free < 0) continue;

        item.SnapTo(WellWorld(free) + Vector3.down * Sink);
        _wells[free].Item = item;
        _wells[free].Fry = fry;
        Flash("SIZZLE!", new Color(1f, 0.6f, 0.2f), item.transform.position);
        StationSfx.Play(_audio, "sizzle", 0.6f);
      }
    }

    private void OnState(Fryable fry)
    {
      for (var i = 0; i < WellCount; i++)
      {
        if (_wells[i].Fry != fry || _wells[i].Item == null) continue;
        var at = _wells[i].Item.transform.position;
        if (fry.State == FryState.Golden)
        {
          Flash("CRISPY!", new Color(0.4f, 0.9f, 0.35f), at);
          StationSfx.Play(_audio, "ding", 0.7f);
        }
        else if (fry.State == FryState.Burnt)
        {
          Flash("BURNT!", new Color(1f, 0.38f, 0.35f), at);
          StationSfx.Play(_audio, "burnt", 0.6f);
        }
      }
    }

    private void Flash(string text, Color color, Vector3 at)
    {
      _toast = text;
      _toastColor = color;
      _toastAt = at;
      _toastUntil = Time.unscaledTime + 1.1f;
    }

    // Bot dau soi (manh khi dang chien), hoi nuoc, vach nhiet nhap nhay
    private void Animate()
    {
      var t = Time.time;
      var cooking = false;
      for (var w = 0; w < WellCount; w++)
      {
        var well = _wells[w];
        var active = well.Item != null;
        cooking |= active;

        var rate = active ? 2.4f : 0.5f;
        for (var b = 0; b < well.Bubbles.Length; b++)
        {
          var k = Mathf.Repeat(t * rate + b * 0.37f, 1f);
          var on = active || b < 2;
          well.Bubbles[b].localScale = Vector3.one * (on ? Mathf.Sin(k * Mathf.PI) * 0.085f : 0f);
        }

        for (var s = 0; s < well.Steam.Length; s++)
        {
          var k = Mathf.Repeat(t * 0.45f + s / 3f, 1f);
          var sprite = well.Steam[s];
          sprite.transform.position = WellWorld(w) + new Vector3(Mathf.Sin(s * 2.1f + t) * 0.06f, 0.2f + k * 0.7f, -0.05f);
          sprite.transform.localScale = Vector3.one * (0.3f + k * 0.4f);
          sprite.color = new Color(1f, 1f, 1f, active ? Mathf.Sin(k * Mathf.PI) * 0.3f : 0f);
        }
      }

      if (_heatMaterial != null && _heatMaterial.HasProperty("_EmissionColor"))
        _heatMaterial.SetColor("_EmissionColor", new Color(1f, 0.45f, 0.1f) * (cooking ? 2.5f + Mathf.Sin(t * 5f) * 0.6f : 1f));
    }

    // Tha mon dang cam xuong thi may chien co nhan khong? (vong chi cho tha)
    public bool WillCatch(Component item, Bounds bounds, out Vector3 landing, out float radius)
    {
      landing = transform.position;
      radius = 0.38f;
      if (_env == null || item.GetComponent<Fryable>() == null) return false;

      var d = bounds.center - (transform.position + new Vector3(0f, 0f, -0.04f));
      if (Mathf.Abs(d.x) > 0.85f + bounds.extents.x || Mathf.Abs(d.z) > 0.55f + bounds.extents.z) return false;
      if (bounds.center.y < 0.6f) return false;

      var free = NearestFreeWell(bounds.center);
      if (free < 0) return false;
      landing = WellWorld(free);
      return true;
    }

    // ---------------- Ve thanh tien do chien ----------------

    private void OnGUI()
    {
      if (_env == null || Event.current.type != EventType.Repaint) return;
      if (_cam == null) _cam = Camera.main;
      if (_cam == null) return;

      var anyItem = false;
      for (var i = 0; i < WellCount; i++) anyItem |= _wells[i].Item != null;
      var toast = Time.unscaledTime < _toastUntil;
      if (!anyItem && !toast) return;

      if (_label == null)
      {
        _label = UiKit.Style(12, TextAnchor.MiddleCenter);
        _toastStyle = UiKit.Style(15, TextAnchor.MiddleCenter);
      }

      GUI.depth = 5;
      var scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 3f);
      var saved = GUI.matrix;
      GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

      for (var i = 0; i < WellCount; i++)
      {
        if (_wells[i].Item != null && _wells[i].Fry != null) DrawBar(_wells[i], scale);
      }
      if (toast)
        StationKit.DrawToast(_cam, _toast, _toastAt, _toastUntil - Time.unscaledTime, 1.1f, _toastColor, _toastStyle, scale);

      GUI.matrix = saved;
    }

    // Thanh: nhat = chua chin, vang = gion, do = sap chay. Vach trang = hien tai.
    private void DrawBar(Well well, float scale)
    {
      var p = _cam.WorldToScreenPoint(well.Item.transform.position + Vector3.up * 0.95f);
      if (p.z <= 0f) return;

      var fry = well.Fry;
      var bar = new Rect(p.x / scale - 42f, (Screen.height - p.y) / scale - 5f, 84f, 10f);
      UiKit.Fill(new Rect(bar.x - 3f, bar.y - 3f, bar.width + 6f, bar.height + 6f), new Color(0.09f, 0.11f, 0.15f, 0.92f), 6f);

      var goldenAt = fry.GoldenAt;
      var dangerAt = goldenAt + (1f - goldenAt) * 0.6f;
      Segment(bar, 0f, goldenAt, new Color(0.96f, 0.92f, 0.66f));
      Segment(bar, goldenAt, dangerAt, new Color(1f, 0.78f, 0.15f));
      Segment(bar, dangerAt, 1f, new Color(1f, 0.38f, 0.35f));
      UiKit.Fill(new Rect(bar.x + bar.width * fry.Progress - 1.5f, bar.y - 3f, 3f, bar.height + 6f), Color.white, 0f);

      string text;
      Color color;
      if (fry.State == FryState.Raw) { text = "FRYING..."; color = new Color(0.96f, 0.92f, 0.66f); }
      else if (fry.State == FryState.Golden) { text = "GOLDEN!"; color = new Color(0.4f, 0.9f, 0.35f); }
      else { text = "BURNT"; color = new Color(1f, 0.38f, 0.35f); }
      UiKit.Label(new Rect(bar.x - 20f, bar.y - 22f, bar.width + 40f, 18f), text, _label, color);
    }

    private static void Segment(Rect bar, float from, float to, Color color)
    {
      UiKit.Fill(new Rect(bar.x + bar.width * from, bar.y, bar.width * Mathf.Max(0f, to - from), bar.height), color, 0f);
    }

    private void OnDestroy()
    {
      foreach (var m in _owned)
      {
        if (m != null) Destroy(m);
      }
    }
  }
}