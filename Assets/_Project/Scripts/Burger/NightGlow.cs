using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Anh sang ban dem. Nguon sang chinh la TRONG quay chieu ra ngoai (neon, den cua so, vet sang tren via he),
  // cong them den cua cot den duong (dung model cot den co san), cua so + bien neon cua toa nha nen.
  // Chi la hinh anh + vai den; khong va cham. Do sang theo DayNightCycle.NightAmount (0 = ban ngay, 1 = toi hoan toan).
  // DayNightCycle tu them component nay.
  public class NightGlow : MonoBehaviour
  {
    private const float SidewalkTopY = -1.5f;
    private const int Smooth = 0;
    private const int Flicker = 1;
    private const int Steady = 2;

    [Header("Toa nha nen")]
    [SerializeField] private bool _buildingWindows = true;
    [Tooltip("Ti le cua so sang den (0..1).")]
    [Range(0f, 1f)] [SerializeField] private float _windowChance = 0.65f;
    [SerializeField] private bool _neonSigns = true;
    [SerializeField] private float _neonBlinkSpeed = 2.2f;

    [Header("Den duong (dung model cot den co san)")]
    [SerializeField] private bool _streetLamps = true;
    [Tooltip("Do lech cua nguon sang so voi DINH model cot den (x, y, z). Neu den sang khong dung cho bong den, chinh o day. " +
             "Vi du Y = -0.5 de ha xuong, X/Z de day ra phia cai tay den.")]
    [SerializeField] private Vector3 _streetHeadOffset = new Vector3(0f, -0.3f, 0f);
    [SerializeField] private float _streetLampLight = 14f;
    [SerializeField] private float _streetLampRange = 9f;

    [Header("Anh sang tu TRONG quay chieu ra")]
    [SerializeField] private bool _truckGlow = true;
    [Tooltip("Do sang cua den cua so chieu ra khach va via he.")]
    [SerializeField] private float _spillLight = 12f;
    [SerializeField] private float _spillRange = 12f;
    [Tooltip("Bat neon tren khung cua so, vien bang hieu, chu OPEN / FRESH.")]
    [SerializeField] private bool _truckNeon = true;
    [Tooltip("Nua be ngang cua so (khop FoodTruckEnvironment).")]
    [SerializeField] private float _windowHalfWidth = 7.7f;
    [Tooltip("Do cao mep tren cua so (khop FoodTruckEnvironment).")]
    [SerializeField] private float _windowTop = 3.3f;

    [Header("Day den bong trong xe")]
    [SerializeField] private bool _bulbHalos = true;
    [Tooltip("Nen bang toc do nhap nhay cua StreetLife.")]
    [SerializeField] private float _bulbBlinkSpeed = 3f;

    [Header("Do sang chung")]
    [Range(0.5f, 3f)] [SerializeField] private float _strength = 1.4f;

    private static readonly Color[] NeonPalette =
    {
      new Color(1f, 0.25f, 0.6f),   // hong
      new Color(0.2f, 0.95f, 1f),   // xanh ngoc
      new Color(0.45f, 1f, 0.45f),  // xanh la
      new Color(1f, 0.62f, 0.15f)   // cam
    };

    private static readonly Color[] BulbColors =
    {
      new Color(1f, 0.8f, 0.3f), new Color(1f, 0.3f, 0.25f),
      new Color(0.4f, 0.9f, 0.4f), new Color(0.35f, 0.65f, 1f)
    };

    private static readonly Color Pink = new Color(1f, 0.25f, 0.6f);
    private static readonly Color Cyan = new Color(0.2f, 0.95f, 1f);
    private static readonly Color Yellow = new Color(1f, 0.85f, 0.3f);
    private static readonly Color Orange = new Color(1f, 0.55f, 0.15f);
    private static readonly Color Warm = new Color(1f, 0.72f, 0.38f);

    // Mot "kenh" neon: cung mot nhip nhay. Co the co mesh (ong neon) hoac chu (TextMesh).
    private class Neon
    {
      public Material Material;
      public TextMesh Text;
      public Color TextColor;
      public float Phase;
      public int Mode;
      public float Level;
    }

    private class Halo
    {
      public SpriteRenderer Renderer;
      public Color Color;
      public float Alpha;
      public int Kind;     // 0 = sang deu, 1 = bong den nhap nhay
      public int Index;
      public Neon Neon;    // neu co: sang theo nhip cua kenh neon nay
    }

    private readonly List<Halo> _halos = new List<Halo>();
    private readonly List<Neon> _neons = new List<Neon>();
    private readonly List<Light> _streetLights = new List<Light>();
    private readonly List<Mesh> _meshes = new List<Mesh>();
    private readonly List<Material> _materials = new List<Material>();
    private Material _windowMaterial;
    private Light _spill;
    private Shader _spriteShader;
    private Font _font;
    private Transform _container;
    private DayNightCycle _day;
    private Quaternion _faceCamera = Quaternion.identity;
    private bool _ready;
    private bool _shown = true;

    private IEnumerator Start()
    {
      _day = GetComponent<DayNightCycle>();

      FoodTruckEnvironment env = null;
      var waited = 0f;
      while (env == null || !env.IsBuilt || env.OrderSlot == null)
      {
        env = FindFirstObjectByType<FoodTruckEnvironment>();
        waited += Time.unscaledDeltaTime;
        if (waited > 10f)
        {
          Debug.LogWarning("NightGlow: FoodTruckEnvironment was not built, disabling.");
          enabled = false;
          yield break;
        }
        yield return null;
      }
      yield return null;

      _spriteShader = Shader.Find("Sprites/Default");
      if (_spriteShader == null)
      {
        Debug.LogWarning("NightGlow: shader Sprites/Default not found, disabling.");
        enabled = false;
        yield break;
      }
      _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

      var camera = Camera.main;
      if (camera != null) _faceCamera = camera.transform.rotation;

      _container = new GameObject("NightGlow").transform;
      var root = env.OrderSlot.root;

      if (_buildingWindows || _neonSigns) BuildBuildings(root.Find("Backdrop"), new System.Random(11));
      if (_streetLamps) BuildStreetLamps(root.Find("Outdoor"));
      if (_truckGlow) BuildTruckGlow();
      if (_truckNeon) BuildTruckNeon();
      if (_bulbHalos) BuildBulbHalos(root.Find("Interior"));

      _ready = true;
    }

    // ---------------- Toa nha nen: cua so + bien neon ----------------

    private void BuildBuildings(Transform backdrop, System.Random rng)
    {
      if (backdrop == null) return;

      var windowVerts = new List<Vector3>();
      var windowColors = new List<Color>();
      var windowTris = new List<int>();

      var groupNeons = new Neon[NeonPalette.Length];
      var neonVerts = new List<Vector3>[NeonPalette.Length];
      var neonColors = new List<Color>[NeonPalette.Length];
      var neonTris = new List<int>[NeonPalette.Length];
      for (var g = 0; g < NeonPalette.Length; g++)
      {
        groupNeons[g] = NewNeon(g * 1.7f, g == 2 ? Flicker : Smooth);
        neonVerts[g] = new List<Vector3>();
        neonColors[g] = new List<Color>();
        neonTris[g] = new List<int>();
      }

      var buildingIndex = 0;
      foreach (Transform building in backdrop)
      {
        if (!TryBounds(building, out var b)) continue;
        if (b.size.y < 4f || b.size.x < 3f) continue; // bo qua cua ra vao, mai che...

        var frontZ = b.min.z - 0.05f;

        if (_buildingWindows)
        {
          var top = Mathf.Min(b.max.y - 0.8f, SidewalkTopY + 7.5f);
          for (var y = SidewalkTopY + 1.4f; y < top; y += 1.8f)
          {
            for (var x = b.min.x + 1.3f; x < b.max.x - 1.0f; x += 1.9f)
            {
              if (rng.NextDouble() > _windowChance) continue;
              Quad(windowVerts, windowColors, windowTris, new Vector3(x, y, frontZ), 0.8f, 1.0f, WindowColor(rng));
            }
          }
        }

        if (_neonSigns)
        {
          var g = buildingIndex % NeonPalette.Length;
          var cx = b.center.x + (float)(rng.NextDouble() - 0.5) * b.size.x * 0.4f;
          var cy = SidewalkTopY + 2.7f;
          var color = NeonPalette[g];
          var inner = Color.Lerp(color, Color.white, 0.55f);
          Quad(neonVerts[g], neonColors[g], neonTris[g], new Vector3(cx, cy, frontZ - 0.03f), 2.4f, 0.6f, color);
          Quad(neonVerts[g], neonColors[g], neonTris[g], new Vector3(cx, cy, frontZ - 0.04f), 2.0f, 0.28f, inner);
          AddHalo(new Vector3(cx, cy, frontZ - 0.1f), new Vector2(4.6f, 2.0f), color, 0.55f, 0, 0, groupNeons[g], false);
        }
        buildingIndex++;
      }

      if (windowVerts.Count > 0)
      {
        MakeRenderer("Windows", MakeMesh(windowVerts, windowColors, windowTris), 4, out _windowMaterial);
      }

      for (var g = 0; g < NeonPalette.Length; g++)
      {
        if (neonVerts[g].Count == 0) continue;
        Finish(groupNeons[g], "BuildingNeon" + g, neonVerts[g], neonColors[g], neonTris[g]);
      }
    }

    private static Color WindowColor(System.Random rng)
    {
      var r = rng.NextDouble();
      if (r < 0.6) return new Color(1f, 0.82f, 0.45f, 0.95f);
      if (r < 0.85) return new Color(1f, 0.95f, 0.8f, 0.95f);
      return new Color(0.55f, 0.75f, 1f, 0.95f);
    }

    // ---------------- Den duong: gan vao model cot den co san ----------------

    private void BuildStreetLamps(Transform outdoor)
    {
      var heads = new List<Vector3>();

      // FoodTruckEnvironment dat cot den o x = +-4.6, z = 10.8 tren via he
      if (outdoor != null)
      {
        foreach (Transform child in outdoor)
        {
          var p = child.position;
          if (Mathf.Abs(Mathf.Abs(p.x) - 4.6f) > 0.3f || Mathf.Abs(p.z - 10.8f) > 0.3f ||
              Mathf.Abs(p.y - SidewalkTopY) > 0.3f) continue;
          if (!TryBounds(child, out var b)) continue;
          heads.Add(new Vector3(b.center.x, b.max.y, b.center.z) + _streetHeadOffset);
        }
      }

      if (heads.Count == 0)
      {
        Debug.LogWarning("NightGlow: khong tim thay model cot den duong (Environment Models > Street Light). Dung vi tri mac dinh.");
        heads.Add(new Vector3(-4.6f, SidewalkTopY + 4.2f, 10.8f));
        heads.Add(new Vector3(4.6f, SidewalkTopY + 4.2f, 10.8f));
      }

      var warm = new Color(1f, 0.8f, 0.45f);
      foreach (var head in heads)
      {
        Debug.Log("[NightGlow] Street lamp light at " + head);
        _streetLights.Add(MakeLight("StreetLight", head, _streetLampRange, new Color(1f, 0.85f, 0.55f)));

        var glowPoint = head + Vector3.back * 0.15f;
        AddHalo(glowPoint, new Vector2(0.8f, 0.8f), new Color(1f, 0.95f, 0.8f), 1f, 0, 0, null, false);
        AddHalo(glowPoint, new Vector2(4f, 4f), warm, 0.55f, 0, 0, null, false);
        // Vet sang tren via he duoi chan cot den
        AddHalo(new Vector3(head.x, SidewalkTopY + 0.03f, head.z), new Vector2(5.5f, 4f), warm, 0.35f, 0, 0, null, true);
      }
    }

    // ---------------- Anh sang tu trong quay chieu ra ----------------

    private void BuildTruckGlow()
    {
      // Den cua so: chieu len khach dung o quay va via he
      _spill = MakeLight("WindowSpill", new Vector3(0f, 1.8f, FoodTruckEnvironment.WallZ + 0.6f), _spillRange, Warm);

      // Vet sang cam tren via he truoc quay (nam ngang tren mat dat)
      AddHalo(new Vector3(0f, SidewalkTopY + 0.03f, 6.4f), new Vector2(17f, 6.5f), Warm, 0.32f, 0, 0, null, true);
    }

    private void BuildTruckNeon()
    {
      var z = FoodTruckEnvironment.WallZ - 0.4f;   // ben trong quay, sat cua so
      var w = _windowHalfWidth;
      var cycle = new[] { Pink, Cyan, Yellow };

      // 1) Ong neon chay ngang mep tren cua so, doi mau xen ke
      var header = NewNeon(0f, Smooth);
      var hv = new List<Vector3>(); var hc = new List<Color>(); var ht = new List<int>();
      var x = -w + 0.5f;
      var index = 0;
      while (x < w - 0.5f)
      {
        var length = Mathf.Min(1.6f, w - 0.5f - x);
        Tube(hv, hc, ht, new Vector3(x + length * 0.5f, _windowTop - 0.03f, z), length - 0.12f, 0.07f, cycle[index % cycle.Length]);
        x += length;
        index++;
      }
      Finish(header, "TruckHeaderNeon", hv, hc, ht);
      AddHalo(new Vector3(0f, _windowTop - 0.03f, z + 0.05f), new Vector2(w * 2.2f, 1.4f), Pink, 0.45f, 0, 0, header, false);

      // 2) Hai ong neon cam dung hai ben cua so
      var jambs = NewNeon(0f, Steady);
      var jv = new List<Vector3>(); var jc = new List<Color>(); var jt = new List<int>();
      var jambHeight = _windowTop - 0.25f;
      for (var side = -1; side <= 1; side += 2)
      {
        var jx = side * (w - 0.3f);
        Tube(jv, jc, jt, new Vector3(jx, 0.1f + jambHeight * 0.5f, z), 0.07f, jambHeight, Orange);
        AddHalo(new Vector3(jx, 0.1f + jambHeight * 0.5f, z + 0.05f), new Vector2(1.5f, jambHeight + 1f), Orange, 0.35f, 0, 0, jambs, false);
      }
      Finish(jambs, "TruckJambNeon", jv, jc, jt);

      // 3) Bang hieu BURGER TRUCK: nen do sang len + vien neon vang + quang sang phia sau
      // (bang hieu nam o y = 3.75, z = 2.82 trong FoodTruckEnvironment)
      var sign = NewNeon(1.3f, Smooth);
      var sv = new List<Vector3>(); var sc = new List<Color>(); var st = new List<int>();
      Quad(sv, sc, st, new Vector3(0f, 3.75f, 2.75f), 6.1f, 0.62f, new Color(1f, 0.3f, 0.2f, 0.4f));
      Tube(sv, sc, st, new Vector3(0f, 3.75f + 0.43f, 2.72f), 6.5f, 0.06f, Yellow);
      Tube(sv, sc, st, new Vector3(0f, 3.75f - 0.43f, 2.72f), 6.5f, 0.06f, Yellow);
      Tube(sv, sc, st, new Vector3(-3.25f, 3.75f, 2.72f), 0.06f, 0.92f, Yellow);
      Tube(sv, sc, st, new Vector3(3.25f, 3.75f, 2.72f), 0.06f, 0.92f, Yellow);
      Finish(sign, "SignNeon", sv, sc, st);
      AddHalo(new Vector3(0f, 3.75f, 2.88f), new Vector2(10f, 2.6f), new Color(1f, 0.55f, 0.25f), 0.6f, 0, 0, sign, false);

      // 4) Chu neon OPEN (nhap nhay nhu neon hong) va FRESH o hai goc cua so
      var open = AddText("OPEN", new Vector3(-6.1f, 2.75f, z), 0.045f, Pink, Flicker, 0.4f);
      AddHalo(new Vector3(-6.1f, 2.75f, z + 0.06f), new Vector2(3.4f, 1.5f), Pink, 0.5f, 0, 0, open, false);
      var fresh = AddText("FRESH", new Vector3(6.1f, 2.75f, z), 0.04f, Cyan, Steady, 2.2f);
      AddHalo(new Vector3(6.1f, 2.75f, z + 0.06f), new Vector2(3.4f, 1.5f), Cyan, 0.5f, 0, 0, fresh, false);
    }

    private void BuildBulbHalos(Transform interior)
    {
      if (interior == null) return;

      var bulbs = new List<Transform>();
      foreach (Transform child in interior)
      {
        if (child.name == "Bulb") bulbs.Add(child);
      }
      bulbs.Sort((a, b) => a.position.x.CompareTo(b.position.x)); // cung thu tu voi StreetLife

      for (var i = 0; i < bulbs.Count; i++)
      {
        var position = bulbs[i].position + Vector3.back * 0.12f;
        AddHalo(position, new Vector2(1.2f, 1.2f), BulbColors[i % BulbColors.Length], 0.9f, 1, i, null, false);
        AddHalo(position, new Vector2(0.35f, 0.35f), Color.white, 1f, 1, i, null, false);
      }
    }

    // ---------------- Cap nhat moi frame ----------------

    private void LateUpdate()
    {
      if (!_ready) return;

      var night = _day != null ? _day.NightAmount : 0f;
      var on = night > 0.01f;
      if (on != _shown)
      {
        _shown = on;
        _container.gameObject.SetActive(on);
      }
      if (!on) return;

      var t = Time.time;
      var strength = night * _strength;

      if (_windowMaterial != null) _windowMaterial.color = new Color(1f, 1f, 1f, Mathf.Clamp01(night * 0.95f));

      for (var i = 0; i < _neons.Count; i++)
      {
        var neon = _neons[i];
        switch (neon.Mode)
        {
          case Flicker:
            neon.Level = Mathf.PerlinNoise(t * 2.5f, neon.Phase) > 0.22f ? 1f : 0.2f;
            break;
          case Steady:
            neon.Level = 1f;
            break;
          default:
            neon.Level = 0.7f + 0.3f * Mathf.Sin(t * _neonBlinkSpeed + neon.Phase);
            break;
        }

        var alpha = Mathf.Clamp01(night * neon.Level);
        if (neon.Material != null) neon.Material.color = new Color(1f, 1f, 1f, alpha);
        if (neon.Text != null)
        {
          var c = neon.TextColor;
          neon.Text.color = new Color(c.r, c.g, c.b, alpha);
        }
      }

      for (var i = 0; i < _halos.Count; i++)
      {
        var h = _halos[i];
        var k = 1f;
        if (h.Kind == 1)
        {
          k = 0.5f + 0.5f * Mathf.Sin(t * _bulbBlinkSpeed - h.Index * 1.2f);
          k = Mathf.Lerp(0.3f, 1f, k * k);
        }
        else if (h.Neon != null)
        {
          k = h.Neon.Level;
        }
        var c = h.Color;
        c.a = Mathf.Clamp01(h.Alpha * k * strength);
        h.Renderer.color = c;
      }

      if (_spill != null) _spill.intensity = _spillLight * night;
      for (var i = 0; i < _streetLights.Count; i++)
      {
        if (_streetLights[i] != null) _streetLights[i].intensity = _streetLampLight * night;
      }
    }

    // ---------------- Ham ho tro ----------------

    private Light MakeLight(string lightName, Vector3 position, float range, Color color)
    {
      var light = new GameObject(lightName).AddComponent<Light>();
      light.transform.SetParent(_container, false);
      light.transform.position = position;
      light.type = LightType.Point;
      light.color = color;
      light.range = range;
      light.shadows = LightShadows.None;
      light.intensity = 0f;
      return light;
    }

    private Neon NewNeon(float phase, int mode)
    {
      var neon = new Neon { Phase = phase, Mode = mode, Level = 1f };
      _neons.Add(neon);
      return neon;
    }

    private Neon AddText(string text, Vector3 position, float size, Color color, int mode, float phase)
    {
      var neon = NewNeon(phase, mode);
      neon.TextColor = color;

      var go = new GameObject("Neon " + text);
      go.transform.SetParent(_container, false);
      go.transform.position = position;

      var mesh = go.AddComponent<TextMesh>();
      mesh.font = _font;
      mesh.text = text;
      mesh.fontSize = 100;
      mesh.characterSize = size;
      mesh.anchor = TextAnchor.MiddleCenter;
      mesh.alignment = TextAlignment.Center;
      mesh.color = new Color(color.r, color.g, color.b, 0f);

      var r = go.GetComponent<MeshRenderer>();
      r.sharedMaterial = _font.material;
      r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      r.receiveShadows = false;
      r.sortingOrder = 8;

      neon.Text = mesh;
      return neon;
    }

    private void AddHalo(Vector3 position, Vector2 size, Color color, float alpha, int kind, int index, Neon neon, bool flat)
    {
      var rotation = flat ? Quaternion.Euler(90f, 0f, 0f) : _faceCamera;
      var renderer = GlowSprites.Create(_container, "Glow", position, size, new Color(color.r, color.g, color.b, 0f), rotation);
      _halos.Add(new Halo { Renderer = renderer, Color = color, Alpha = alpha, Kind = kind, Index = index, Neon = neon });
    }

    // Ong neon: mot thanh mau + loi trang hep o giua
    private static void Tube(List<Vector3> v, List<Color> c, List<int> t, Vector3 center, float w, float h, Color color)
    {
      Quad(v, c, t, center, w, h, color);
      var core = Color.Lerp(color, Color.white, 0.6f);
      var coreCenter = center + Vector3.back * 0.003f;
      if (w >= h) Quad(v, c, t, coreCenter, w * 0.98f, h * 0.4f, core);
      else Quad(v, c, t, coreCenter, w * 0.4f, h * 0.98f, core);
    }

    private static void Quad(List<Vector3> v, List<Color> c, List<int> t, Vector3 center, float w, float h, Color color)
    {
      var i = v.Count;
      v.Add(center + new Vector3(-w * 0.5f, -h * 0.5f, 0f));
      v.Add(center + new Vector3(-w * 0.5f, h * 0.5f, 0f));
      v.Add(center + new Vector3(w * 0.5f, h * 0.5f, 0f));
      v.Add(center + new Vector3(w * 0.5f, -h * 0.5f, 0f));
      c.Add(color); c.Add(color); c.Add(color); c.Add(color);
      t.Add(i); t.Add(i + 1); t.Add(i + 2);
      t.Add(i); t.Add(i + 2); t.Add(i + 3);
    }

    // Tao mesh + renderer cho mot kenh neon
    private void Finish(Neon neon, string objectName, List<Vector3> v, List<Color> c, List<int> t)
    {
      MakeRenderer(objectName, MakeMesh(v, c, t), 8, out var material);
      neon.Material = material;
    }

    private Mesh MakeMesh(List<Vector3> v, List<Color> c, List<int> t)
    {
      var mesh = new Mesh { name = "NightGlowMesh" };
      mesh.SetVertices(v);
      mesh.SetColors(c);
      mesh.SetTriangles(t, 0);
      mesh.RecalculateBounds();
      _meshes.Add(mesh);
      return mesh;
    }

    private void MakeRenderer(string objectName, Mesh mesh, int sortingOrder, out Material material)
    {
      var go = new GameObject(objectName);
      go.transform.SetParent(_container, false);
      go.AddComponent<MeshFilter>().sharedMesh = mesh;
      var r = go.AddComponent<MeshRenderer>();
      material = new Material(_spriteShader) { name = "NightGlow " + objectName };
      _materials.Add(material);
      r.sharedMaterial = material;
      r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      r.receiveShadows = false;
      r.sortingOrder = sortingOrder;
    }

    private static bool TryBounds(Transform model, out Bounds bounds)
    {
      var renderers = model.GetComponentsInChildren<Renderer>();
      bounds = new Bounds();
      if (renderers.Length == 0) return false;
      bounds = renderers[0].bounds;
      for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
      return true;
    }

    private void OnDestroy()
    {
      foreach (var m in _meshes) if (m != null) Destroy(m);
      foreach (var m in _materials) if (m != null) Destroy(m);
      if (_container != null) Destroy(_container.gameObject);
    }
  }
}