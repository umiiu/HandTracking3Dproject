using System;
using System.Collections.Generic;
using HandTrackingProject.Interaction;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Ve hop khoai / ly nuoc bang khoi hinh (khong can model). Goc toa do o DAY vat.
  //  - Build():     ban ICON (bong bong khach, the): khoai vang, ly day nuoc co nap + ong hut.
  //  - BuildItem(): ban MON THAT cam duoc: khoai (Fryable, bat dau SONG) / ly RONG (SodaCup).
  public static class SideVisuals
  {
    private static readonly Color Cola = new Color(0.35f, 0.17f, 0.08f);

    public static Transform Build(SideType type, Transform parent, Func<Color, float, Material> material,
      float scale, bool castShadows)
      => Core(type, parent, material, scale, castShadows, true, out _);

    public static Transform BuildItem(SideType type, Transform parent, Func<Color, float, Material> material,
      float scale, bool castShadows, out Vector3 size)
      => Core(type, parent, material, scale, castShadows, false, out size);

    // Gan Fryable (khoai) / SodaCup (nuoc) vao mon that vua ve xong
    public static void SetupItem(SideType type, GameObject root, Transform visual)
    {
      if (type == SideType.Fries)
      {
        var sticks = new List<Renderer>();
        foreach (Transform child in visual)
        {
          if (child.name == "Stick") sticks.Add(child.GetComponent<Renderer>());
        }
        root.AddComponent<Fryable>().Setup(sticks.ToArray());
        return;
      }

      var lid = visual.Find("Lid");
      var straw = visual.Find("Straw");
      root.AddComponent<SodaCup>().Setup(visual.Find("Liquid"), lid != null ? lid.gameObject : null,
        straw != null ? straw.gameObject : null);
    }

    private static Transform Core(SideType type, Transform parent, Func<Color, float, Material> material,
      float scale, bool shadows, bool icon, out Vector3 size)
    {
      var root = new GameObject("Visual").transform;
      root.SetParent(parent, false);
      root.localScale = Vector3.one * scale;

      var red = material(new Color(0.85f, 0.15f, 0.12f), 0.3f);
      var white = material(new Color(0.97f, 0.97f, 0.97f), 0.3f);

      if (type == SideType.Fries)
      {
        var yellow = material(new Color(1f, 0.82f, 0.2f), 0.3f);
        Prim("Carton", PrimitiveType.Cube, root, new Vector3(0f, 0.17f, 0f), new Vector3(0.5f, 0.34f, 0.3f), Vector3.zero, red, shadows);
        Prim("Label", PrimitiveType.Cube, root, new Vector3(0f, 0.17f, -0.152f), new Vector3(0.28f, 0.16f, 0.01f), Vector3.zero, white, false);
        for (var i = 0; i < 7; i++)
        {
          var h = 0.18f + (i % 3) * 0.05f;
          Prim("Stick", PrimitiveType.Cube, root, new Vector3(-0.18f + i * 0.06f, 0.32f + h * 0.5f, (i % 2) * 0.05f - 0.02f),
            new Vector3(0.05f, h, 0.05f), new Vector3(0f, 0f, (i - 3) * 3f), yellow, shadows);
        }
        size = new Vector3(0.5f, 0.62f, 0.3f) * scale;
        return root;
      }

      // Nuoc ngot: coc nhua trong + lop nuoc (dang tu day len) + vien do + nap + ong hut
      var plastic = material(new Color(0.88f, 0.92f, 0.97f), 0.7f);
      var liquidHeight = icon ? SodaCup.MaxLiquid * 0.9f : 0.001f;
      Prim("Cup", PrimitiveType.Cylinder, root, new Vector3(0f, 0.25f, 0f), new Vector3(0.38f, 0.25f, 0.38f), Vector3.zero, plastic, shadows);
      var liquid = Prim("Liquid", PrimitiveType.Cylinder, root, new Vector3(0f, 0.04f + liquidHeight * 0.5f, 0f),
        new Vector3(0.395f, liquidHeight * 0.5f, 0.395f), Vector3.zero, material(Cola, 0.85f), false);
      Prim("Band", PrimitiveType.Cylinder, root, new Vector3(0f, 0.47f, 0f), new Vector3(0.385f, 0.03f, 0.385f), Vector3.zero, red, false);
      var lid = Prim("Lid", PrimitiveType.Cylinder, root, new Vector3(0f, 0.53f, 0f), new Vector3(0.42f, 0.02f, 0.42f), Vector3.zero, white, shadows);
      var straw = Prim("Straw", PrimitiveType.Cube, root, new Vector3(0.06f, 0.74f, 0f), new Vector3(0.035f, 0.42f, 0.035f),
        new Vector3(0f, 0f, -10f), material(new Color(0.3f, 0.6f, 0.95f), 0.3f), false);

      if (!icon)
      {
        // Ly that bat dau RONG: chua co nuoc, nap, ong hut (SodaCup bat khi day)
        liquid.gameObject.SetActive(false);
        lid.gameObject.SetActive(false);
        straw.gameObject.SetActive(false);
      }
      size = new Vector3(0.42f, 0.62f, 0.42f) * scale;
      return root;
    }

    private static Transform Prim(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 size,
      Vector3 euler, Material material, bool shadows)
    {
      var go = GameObject.CreatePrimitive(type);
      go.name = name;
      var collider = go.GetComponent<Collider>();
      if (collider != null) UnityEngine.Object.Destroy(collider);
      var t = go.transform;
      t.SetParent(parent, false);
      t.localPosition = position;
      t.localEulerAngles = euler;
      t.localScale = size;
      var r = go.GetComponent<Renderer>();
      r.sharedMaterial = material;
      if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      return t;
    }
  }

  // Mot "khay" mon phu: luon co san mot mon o do (khoai SONG hoac ly RONG). Lay di xa thi tu sinh mon moi.
  // ShopSystem tao khi nguoi choi da mua mon (khay khoai song canh may chien, khay ly canh may nuoc).
  public class SideSpawner : MonoBehaviour
  {
    private const float FloorTop = 0.1f;

    [SerializeField] private float _respawnDistance = 1.1f;

    private SideType _type;
    private FoodTruckEnvironment _env;
    private SideItem _current;

    public SideType Type => _type;

    public void Configure(SideType type, FoodTruckEnvironment env, float width = 1.2f, float depth = 1f,
      string label = null)
    {
      _type = type;
      _env = env;
      BuildTray(width, depth, label ?? (type == SideType.Fries ? "FRIES" : "SODA"));
      Spawn();
    }

    private void BuildTray(float width, float depth, string label)
    {
      var steel = _env.SharedMaterial(new Color(0.14f, 0.15f, 0.18f), 0.4f);
      Part("TrayFloor", new Vector3(0f, FloorTop * 0.5f, 0f), new Vector3(width, FloorTop, depth), steel, true);
      Part("TrayBack", new Vector3(0f, FloorTop + 0.2f, depth * 0.5f), new Vector3(width, 0.4f, 0.06f), steel, false);
      Part("TrayFront", new Vector3(0f, FloorTop + 0.1f, -depth * 0.5f), new Vector3(width, 0.2f, 0.06f), steel, false);
      Part("TrayLeft", new Vector3(-width * 0.5f, FloorTop + 0.2f, 0f), new Vector3(0.06f, 0.4f, depth), steel, false);
      Part("TrayRight", new Vector3(width * 0.5f, FloorTop + 0.2f, 0f), new Vector3(0.06f, 0.4f, depth), steel, false);

      // Nhan nho tren mep truoc khay
      _env.AddWorldText(transform, label, new Vector3(0f, FloorTop + 0.1f, -depth * 0.5f - 0.04f), 0.012f, Color.white);
    }

    private void Part(string partName, Vector3 localPosition, Vector3 size, Material material, bool solid)
    {
      var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
      go.name = partName;
      go.transform.SetParent(transform, false);
      go.transform.localPosition = localPosition;
      go.transform.localScale = size;
      go.GetComponent<Renderer>().sharedMaterial = material;
      if (!solid)
      {
        Destroy(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      }
    }

    private void Update()
    {
      if (_env == null) return;
      if (_current == null)
      {
        Spawn();
        return;
      }
      if ((_current.transform.position - transform.position).sqrMagnitude > _respawnDistance * _respawnDistance) Spawn();
    }

    private void Spawn()
    {
      var root = new GameObject("Side " + _type);
      var visual = SideVisuals.BuildItem(_type, root.transform, _env.SharedMaterial, 1f, true, out var size);
      root.transform.position = transform.position + Vector3.up * (FloorTop + 0.03f);

      var box = root.AddComponent<BoxCollider>();
      box.size = size;
      box.center = new Vector3(0f, size.y * 0.5f, 0f);

      var item = root.AddComponent<SideItem>(); // tu keo theo HandInteractable va Rigidbody
      item.Setup(_type);
      item.GetComponent<HandInteractable>().SetFeedbackTarget(visual);
      SideVisuals.SetupItem(_type, root, visual);

      var body = root.GetComponent<Rigidbody>();
      body.constraints = RigidbodyConstraints.FreezeRotation;
      body.interpolation = RigidbodyInterpolation.Interpolate;
      body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

      _current = item;
    }
  }
}