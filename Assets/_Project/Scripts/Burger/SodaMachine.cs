using System.Collections.Generic;
using HandTrackingProject.Interaction;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // MAY NUOC NGOT: 3 voi (Cola / Lime / Orange). Tha ly RONG xuong duoi mot voi thi ly bi HUT vao khay hung,
  // nuoc chay xuong thanh tia, day nuoc dang len trong ly (~2.6 giay), day thi co nap + ong hut va "ting".
  // Cam ly len lai thi nha ra. Ly phai DAY moi tinh la dung khi giao. ShopSystem tao khi nguoi choi da mua nuoc ngot.
  public class SodaMachine : MonoBehaviour, IDropTarget
  {
    private const int SlotCount = 3;
    private const float FillSeconds = 2.6f;
    private const float NozzleTipY = 0.63f;
    private const float CupBaseY = 0.085f;

    private static readonly Color[] Flavors =
    {
      new Color(0.35f, 0.17f, 0.08f), new Color(0.55f, 0.9f, 0.3f), new Color(1f, 0.58f, 0.15f)
    };
    private static readonly string[] FlavorNames = { "COLA", "LIME", "ORANGE" };

    private class Slot
    {
      public Vector3 Local;
      public Color Flavor;
      public SideItem Item;
      public SodaCup Cup;
      public bool Filling;
      public Transform Stream;
      public Renderer StreamRenderer;
      public Transform[] Drops;
      public SpriteRenderer Splash;
      public Material ButtonMaterial;
    }

    private readonly Slot[] _slots = { new Slot(), new Slot(), new Slot() };
    private readonly List<Material> _owned = new List<Material>();
    private readonly Collider[] _hits = new Collider[16];
    private FoodTruckEnvironment _env;
    private AudioSource _audio, _pour;
    private Camera _cam;
    private GUIStyle _label, _toastStyle;
    private float _appear = 1f;
    private string _toast = "";
    private Color _toastColor = Color.white;
    private Vector3 _toastAt;
    private float _toastUntil;

    public void Build(FoodTruckEnvironment env, bool animate)
    {
      _env = env;
      transform.position = StationLayout.SodaMachine;
      _audio = StationSfx.AddSource(gameObject);
      _pour = StationSfx.AddSource(gameObject);
      _pour.clip = StationSfx.Get("pour");
      _pour.loop = true;
      _pour.volume = 0.3f;

      var steel = env.SharedMaterial(new Color(0.62f, 0.65f, 0.7f), 0.6f);
      var charcoal = env.SharedMaterial(new Color(0.2f, 0.21f, 0.25f), 0.5f);
      var head = env.SharedMaterial(new Color(0.28f, 0.3f, 0.35f), 0.55f);
      var dark = env.SharedMaterial(new Color(0.12f, 0.13f, 0.16f), 0.4f);
      var red = env.SharedMaterial(new Color(0.85f, 0.2f, 0.17f), 0.4f);
      var accent = StationKit.Glow(env.SharedMaterial(new Color(1f, 0.8f, 0.2f), 0.3f), new Color(1f, 0.8f, 0.2f), 1.8f, _owned);
      var camRotation = Camera.main != null ? Camera.main.transform.rotation : Quaternion.identity;

      var t = transform;
      // Khay hung (co va cham de ly dat len duoc) + khe thoat nuoc
      StationKit.Prim(t, PrimitiveType.Cube, "DripTray", new Vector3(0f, 0.04f, -0.28f), new Vector3(1.7f, 0.08f, 0.7f), dark, true);
      for (var i = 0; i < 6; i++)
        StationKit.Prim(t, PrimitiveType.Cube, "DripSlot", new Vector3(0f, 0.086f, -0.28f + (i - 2.5f) * 0.09f), new Vector3(1.5f, 0.012f, 0.03f), steel);

      // Than may (thap co va cham) + dau may nhua ra phia truoc (khong va cham de ly bay qua)
      StationKit.Prim(t, PrimitiveType.Cube, "Body", new Vector3(0f, 0.625f, 0.3f), new Vector3(1.7f, 1.25f, 0.55f), charcoal, true, Vector3.zero, true);
      StationKit.Prim(t, PrimitiveType.Cube, "Head", new Vector3(0f, 1.0f, -0.25f), new Vector3(1.7f, 0.5f, 0.55f), head, false, Vector3.zero, true);
      StationKit.Prim(t, PrimitiveType.Cube, "AccentStrip", new Vector3(0f, 0.76f, -0.53f), new Vector3(1.7f, 0.03f, 0.02f), accent);

      // Bang hieu SODA tren dinh
      StationKit.Cyl(t, "SignPost", new Vector3(-0.5f, 1.33f, 0.3f), 0.05f, 0.16f, steel);
      StationKit.Cyl(t, "SignPost", new Vector3(0.5f, 1.33f, 0.3f), 0.05f, 0.16f, steel);
      StationKit.Prim(t, PrimitiveType.Cube, "Sign", new Vector3(0f, 1.42f, 0.3f), new Vector3(1.2f, 0.2f, 0.06f), red);
      env.AddWorldText(t, "SODA", new Vector3(0f, 1.42f, 0.26f), 0.02f, new Color(1f, 0.95f, 0.8f));

      for (var s = 0; s < SlotCount; s++)
      {
        var x = (s - 1) * 0.55f;
        var slot = _slots[s];
        slot.Local = new Vector3(x, CupBaseY, -0.3f);
        slot.Flavor = Flavors[s];

        // Voi + nut bam phat sang theo vi
        StationKit.Cyl(t, "Nozzle", new Vector3(x, 0.69f, -0.3f), 0.1f, 0.12f, dark);
        StationKit.Cyl(t, "NozzleTip", new Vector3(x, NozzleTipY, -0.3f), 0.125f, 0.025f,
          env.SharedMaterial(Flavors[s], 0.6f));
        slot.ButtonMaterial = StationKit.Glow(env.SharedMaterial(Flavors[s], 0.4f), Flavors[s], 0.8f, _owned);
        StationKit.Prim(t, PrimitiveType.Sphere, "Button", new Vector3(x, 1.05f, -0.53f), new Vector3(0.16f, 0.16f, 0.05f), slot.ButtonMaterial);
        env.AddWorldText(t, FlavorNames[s], new Vector3(x, 1.18f, -0.54f), 0.01f, new Color(1f, 0.95f, 0.8f));

        // Tia nuoc + giot + gon
        var streamMaterial = env.SharedMaterial(Flavors[s], 0.9f);
        slot.Stream = StationKit.Prim(t, PrimitiveType.Cylinder, "Stream", new Vector3(x, 0.4f, -0.3f), new Vector3(0.045f, 0.1f, 0.045f), streamMaterial);
        slot.StreamRenderer = slot.Stream.GetComponent<Renderer>();
        slot.StreamRenderer.enabled = false;
        slot.Drops = new Transform[4];
        for (var d = 0; d < 4; d++)
          slot.Drops[d] = StationKit.Prim(t, PrimitiveType.Sphere, "Drop", new Vector3(x, 0.5f, -0.3f), Vector3.zero, streamMaterial);
        slot.Splash = GlowSprites.Create(t, "Splash", transform.position + slot.Local, new Vector2(0.45f, 0.45f),
          new Color(Flavors[s].r, Flavors[s].g, Flavors[s].b, 0f), Quaternion.Euler(90f, 0f, 0f), 6);
      }
      _ = camRotation;

      if (animate)
      {
        _appear = 0f;
        transform.localScale = Vector3.one * 0.01f;
        StationSfx.Play(_audio, "pop", 0.7f);
      }
    }

    private void OnEnable() => DropTargets.All.Add(this);

    private void OnDisable()
    {
      DropTargets.All.Remove(this);
      if (_pour != null) _pour.Stop();
    }

    private Vector3 SlotWorld(int i) => transform.position + _slots[i].Local;

    private int SlotOf(SideItem item)
    {
      for (var i = 0; i < SlotCount; i++)
      {
        if (_slots[i].Item == item) return i;
      }
      return -1;
    }

    private int NearestFreeSlot(Vector3 world)
    {
      var best = -1;
      var bestDistance = float.MaxValue;
      for (var i = 0; i < SlotCount; i++)
      {
        if (_slots[i].Item != null) continue;
        var d = SlotWorld(i) - world;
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

      FreeSlots();
      Scan();
      Fill(dt);
      Animate();
    }

    private void FreeSlots()
    {
      for (var i = 0; i < SlotCount; i++)
      {
        var slot = _slots[i];
        if (slot.Item == null)
        {
          slot.Cup = null;
          continue;
        }
        var hand = slot.Item.GetComponent<HandInteractable>();
        if (!slot.Item.IsLocked || (hand != null && hand.IsHeld))
        {
          slot.Item = null;
          slot.Cup = null;
        }
      }
    }

    // Ly rong tha gan may thi bi hut vao khay hung gan nhat con trong
    private void Scan()
    {
      var center = transform.position + new Vector3(0f, 0.7f, -0.3f);
      var n = Physics.OverlapBoxNonAlloc(center, new Vector3(0.95f, 0.8f, 0.5f), _hits, Quaternion.identity, ~0,
        QueryTriggerInteraction.Ignore);

      for (var i = 0; i < n; i++)
      {
        var item = _hits[i].GetComponent<SideItem>();
        var cup = _hits[i].GetComponent<SodaCup>();
        if (item == null || cup == null || item.IsLocked || cup.IsFull) continue;
        var hand = item.GetComponent<HandInteractable>();
        if (hand != null && hand.IsHeld) continue;
        if (item.transform.position.y > 1.0f) continue;

        var free = NearestFreeSlot(item.transform.position);
        if (free < 0) continue;

        item.SnapTo(SlotWorld(free));
        _slots[free].Item = item;
        _slots[free].Cup = cup;
        if (cup.Fill < 0.01f) cup.SetFlavor(_slots[free].Flavor);
        StationSfx.Play(_audio, "pop", 0.6f);
      }
    }

    private void Fill(float dt)
    {
      var anyFilling = false;
      for (var i = 0; i < SlotCount; i++)
      {
        var slot = _slots[i];
        slot.Filling = false;
        if (slot.Cup == null || slot.Cup.IsFull) continue;

        slot.Filling = true;
        anyFilling = true;
        slot.Cup.AddFill(dt / FillSeconds);
        if (!slot.Cup.IsFull) continue;

        slot.Filling = false;
        Flash("SODA READY!", new Color(0.4f, 0.9f, 0.35f), slot.Cup.transform.position);
        StationSfx.Play(_audio, "ding", 0.7f);
      }

      if (anyFilling && !_pour.isPlaying) _pour.Play();
      else if (!anyFilling && _pour.isPlaying) _pour.Stop();
    }

    private void Flash(string text, Color color, Vector3 at)
    {
      _toast = text;
      _toastColor = color;
      _toastAt = at;
      _toastUntil = Time.unscaledTime + 1.2f;
    }

    // Tia nuoc cham mat nuoc trong ly, giot roi, gon sui bot, nut voi nhap nhay
    private void Animate()
    {
      var t = Time.time;
      for (var i = 0; i < SlotCount; i++)
      {
        var slot = _slots[i];
        var emission = slot.Flavor * (slot.Filling ? 2.6f + Mathf.Sin(t * 8f) * 0.8f : 0.8f);
        if (slot.ButtonMaterial.HasProperty("_EmissionColor")) slot.ButtonMaterial.SetColor("_EmissionColor", emission);

        slot.StreamRenderer.enabled = slot.Filling;
        var splashAlpha = 0f;

        if (slot.Filling)
        {
          var bottom = slot.Cup.SurfaceY - transform.position.y;
          var length = Mathf.Max(0.02f, NozzleTipY - bottom);
          slot.Stream.localPosition = new Vector3(slot.Local.x, bottom + length * 0.5f, slot.Local.z);
          slot.Stream.localScale = new Vector3(0.045f, length * 0.5f, 0.045f);
          splashAlpha = 0.45f + Mathf.Sin(t * 14f) * 0.15f;
          slot.Splash.transform.position = new Vector3(SlotWorld(i).x, slot.Cup.SurfaceY + 0.01f, SlotWorld(i).z);

          for (var d = 0; d < slot.Drops.Length; d++)
          {
            var k = Mathf.Repeat(t * 2.4f + d * 0.25f, 1f);
            slot.Drops[d].localPosition = new Vector3(slot.Local.x, Mathf.Lerp(NozzleTipY, bottom, k), slot.Local.z);
            slot.Drops[d].localScale = Vector3.one * 0.05f;
          }
        }
        else
        {
          for (var d = 0; d < slot.Drops.Length; d++) slot.Drops[d].localScale = Vector3.zero;
        }

        slot.Splash.color = new Color(slot.Flavor.r, slot.Flavor.g, slot.Flavor.b, splashAlpha);
      }
    }

    public bool WillCatch(Component item, Bounds bounds, out Vector3 landing, out float radius)
    {
      landing = transform.position;
      radius = 0.3f;
      if (_env == null) return false;
      var cup = item.GetComponent<SodaCup>();
      if (cup == null || cup.IsFull) return false;

      var d = bounds.center - (transform.position + new Vector3(0f, 0f, -0.3f));
      if (Mathf.Abs(d.x) > 0.95f + bounds.extents.x || Mathf.Abs(d.z) > 0.55f + bounds.extents.z) return false;
      if (bounds.center.y < 0.3f) return false;

      var free = NearestFreeSlot(bounds.center);
      if (free < 0) return false;
      landing = SlotWorld(free);
      return true;
    }

    // ---------------- Ve thanh dang rot nuoc ----------------

    private void OnGUI()
    {
      if (_env == null || Event.current.type != EventType.Repaint) return;
      if (_cam == null) _cam = Camera.main;
      if (_cam == null) return;

      var anyFilling = false;
      for (var i = 0; i < SlotCount; i++) anyFilling |= _slots[i].Cup != null && !_slots[i].Cup.IsFull;
      var toast = Time.unscaledTime < _toastUntil;
      if (!anyFilling && !toast) return;

      if (_label == null)
      {
        _label = UiKit.Style(12, TextAnchor.MiddleCenter);
        _toastStyle = UiKit.Style(15, TextAnchor.MiddleCenter);
      }

      GUI.depth = 5;
      var scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 3f);
      var saved = GUI.matrix;
      GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

      for (var i = 0; i < SlotCount; i++)
      {
        var slot = _slots[i];
        if (slot.Cup == null || slot.Cup.IsFull) continue;
        var p = _cam.WorldToScreenPoint(slot.Cup.transform.position + Vector3.up * 0.85f);
        if (p.z <= 0f) continue;

        var bar = new Rect(p.x / scale - 32f, (Screen.height - p.y) / scale - 5f, 64f, 9f);
        UiKit.Fill(new Rect(bar.x - 3f, bar.y - 3f, bar.width + 6f, bar.height + 6f), new Color(0.09f, 0.11f, 0.15f, 0.92f), 6f);
        UiKit.Fill(new Rect(bar.x, bar.y, Mathf.Max(4f, bar.width * slot.Cup.Fill), bar.height), slot.Flavor, 4f);
        UiKit.Label(new Rect(bar.x - 20f, bar.y - 20f, bar.width + 40f, 16f), "FILLING...", _label, Color.white);
      }
      if (toast)
        StationKit.DrawToast(_cam, _toast, _toastAt, _toastUntil - Time.unscaledTime, 1.2f, _toastColor, _toastStyle, scale);

      GUI.matrix = saved;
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