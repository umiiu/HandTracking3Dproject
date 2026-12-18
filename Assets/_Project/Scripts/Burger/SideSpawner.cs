using System;
using HandTrackingProject.Interaction;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Ve hinh hop khoai / ly nuoc bang khoi hinh (khong can model). Goc toa do o DAY vat.
  public static class SideVisuals
  {
    public static Transform Build(SideType type, Transform parent, Func<Color, float, Material> material,
      float scale, bool castShadows)
    {
      return Build(type, parent, material, scale, castShadows, out _);
    }

    public static Transform Build(SideType type, Transform parent, Func<Color, float, Material> material,
      float scale, bool castShadows, out Vector3 size)
    {
      var root = new GameObject("Visual").transform;
      root.SetParent(parent, false);
      root.localScale = Vector3.one * scale;

      var red = material(new Color(0.85f, 0.15f, 0.12f), 0.3f);
      var white = material(new Color(0.97f, 0.97f, 0.97f), 0.3f);

      if (type == SideType.Fries)
      {
        var yellow = material(new Color(1f, 0.82f, 0.2f), 0.3f);
        Prim(PrimitiveType.Cube, root, new Vector3(0f, 0.17f, 0f), new Vector3(0.5f, 0.34f, 0.3f), Vector3.zero, red, castShadows);
        Prim(PrimitiveType.Cube, root, new Vector3(0f, 0.17f, -0.152f), new Vector3(0.28f, 0.16f, 0.01f), Vector3.zero, white, false);
        for (var i = 0; i < 7; i++)
        {
          var h = 0.18f + (i % 3) * 0.05f;
          Prim(PrimitiveType.Cube, root, new Vector3(-0.18f + i * 0.06f, 0.32f + h * 0.5f, (i % 2) * 0.05f - 0.02f),
            new Vector3(0.05f, h, 0.05f), new Vector3(0f, 0f, (i - 3) * 3f), yellow, castShadows);
        }
        size = new Vector3(0.5f, 0.62f, 0.3f) * scale;
      }
      else
      {
        Prim(PrimitiveType.Cylinder, root, new Vector3(0f, 0.3f, 0f), new Vector3(0.38f, 0.3f, 0.38f), Vector3.zero, red, castShadows);
        Prim(PrimitiveType.Cylinder, root, new Vector3(0f, 0.3f, 0f), new Vector3(0.39f, 0.07f, 0.39f), Vector3.zero, white, false);
        Prim(PrimitiveType.Cylinder, root, new Vector3(0f, 0.62f, 0f), new Vector3(0.42f, 0.025f, 0.42f), Vector3.zero, white, castShadows);
        Prim(PrimitiveType.Cube, root, new Vector3(0.07f, 0.8f, 0f), new Vector3(0.04f, 0.4f, 0.04f), new Vector3(0f, 0f, -12f),
          material(new Color(0.3f, 0.6f, 0.95f), 0.3f), false);
        size = new Vector3(0.42f, 0.95f, 0.42f) * scale;
      }
      return root;
    }

    private static void Prim(PrimitiveType type, Transform parent, Vector3 position, Vector3 size, Vector3 euler,
      Material material, bool shadows)
    {
      var go = GameObject.CreatePrimitive(type);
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
    }
  }

  // Mot "khay" mon phu: luon co san mot mon o do. Lay di xa thi tu sinh mon moi.
  // ShopSystem tao khi nguoi choi da mua mon (khoai / nuoc ngot).
  public class SideSpawner : MonoBehaviour
  {
    private const float FloorTop = 0.1f;

    [SerializeField] private float _respawnDistance = 1.1f;

    private SideType _type;
    private FoodTruckEnvironment _env;
    private SideItem _current;

    public SideType Type => _type;

    public void Configure(SideType type, FoodTruckEnvironment env, float width = 1.2f, float depth = 1f)
    {
      _type = type;
      _env = env;
      BuildTray(width, depth);
      Spawn();
    }

    private void BuildTray(float width, float depth)
    {
      var steel = _env.SharedMaterial(new Color(0.14f, 0.15f, 0.18f), 0.4f);
      Part("TrayFloor", new Vector3(0f, FloorTop * 0.5f, 0f), new Vector3(width, FloorTop, depth), steel, true);
      Part("TrayBack", new Vector3(0f, FloorTop + 0.2f, depth * 0.5f), new Vector3(width, 0.4f, 0.06f), steel, false);
      Part("TrayFront", new Vector3(0f, FloorTop + 0.1f, -depth * 0.5f), new Vector3(width, 0.2f, 0.06f), steel, false);
      Part("TrayLeft", new Vector3(-width * 0.5f, FloorTop + 0.2f, 0f), new Vector3(0.06f, 0.4f, depth), steel, false);
      Part("TrayRight", new Vector3(width * 0.5f, FloorTop + 0.2f, 0f), new Vector3(0.06f, 0.4f, depth), steel, false);

      // Nhan nho tren mep truoc khay
      _env.AddWorldText(transform, _type == SideType.Fries ? "FRIES" : "SODA",
        new Vector3(0f, FloorTop + 0.1f, -depth * 0.5f - 0.04f), 0.012f, Color.white);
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
      var visual = SideVisuals.Build(_type, root.transform, _env.SharedMaterial, 1f, true, out var size);
      root.transform.position = transform.position + Vector3.up * (FloorTop + 0.03f);

      var box = root.AddComponent<BoxCollider>();
      box.size = size;
      box.center = new Vector3(0f, size.y * 0.5f, 0f);

      var item = root.AddComponent<SideItem>(); // tu keo theo HandInteractable va Rigidbody
      item.Setup(_type);
      item.GetComponent<HandInteractable>().SetFeedbackTarget(visual);

      var body = root.GetComponent<Rigidbody>();
      body.constraints = RigidbodyConstraints.FreezeRotation;
      body.interpolation = RigidbodyInterpolation.Interpolate;
      body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

      _current = item;
    }
  }
}