using System.Collections.Generic;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Do trang tri mua trong Shop: bay ra khi nguoi choi da mua. Tat ca bang khoi hinh, khong can model.
  // Vi tri (toa do the gioi) nam het trong cac ham Build... ben duoi: sua so o do neu muon doi cho.
  // Quy uoc: mat quay y = 0, x sang phai, z ra xa nguoi choi; cua so phuc vu o z ~ 3.
  public class ShopDecorations : MonoBehaviour
  {
    private FoodTruckEnvironment _env;
    private Transform _root;
    private readonly HashSet<string> _built = new HashSet<string>();
    private readonly List<Material> _owned = new List<Material>();
    private readonly List<Transform> _lanterns = new List<Transform>();
    private Transform _catArm;

    public void Initialize(FoodTruckEnvironment env)
    {
      _env = env;
      _root = new GameObject("ShopDecorations").transform;
      Refresh();
    }

    // Goi lai moi khi mua them: chi tao nhung mon chua co
    public void Refresh()
    {
      if (_env == null) return;
      Make("plant", BuildPlant);
      Make("tipjar", BuildTipJar);
      Make("flowers", BuildFlowers);
      Make("radio", BuildRadio);
      Make("lanterns", BuildLanterns);
      Make("cat", BuildCat);
    }

    private void Make(string id, System.Action build)
    {
      if (_built.Contains(id) || !ShopCatalog.Owns(id)) return;
      _built.Add(id);
      build();
    }

    // ---------------- Tren be cua so trong quay (y = 0.08, z = 2.7) ----------------

    private void BuildPlant()
    {
      var g = Group("PotPlant", new Vector3(-5.3f, 0.08f, 2.7f));
      var clay = Mat(new Color(0.78f, 0.42f, 0.25f));
      var leaf = Mat(new Color(0.3f, 0.7f, 0.28f));
      Cyl(g, new Vector3(0f, 0.17f, 0f), 0.4f, 0.34f, clay);
      Cyl(g, new Vector3(0f, 0.35f, 0f), 0.46f, 0.06f, Mat(new Color(0.65f, 0.34f, 0.2f)));
      Ball(g, new Vector3(0f, 0.62f, 0f), new Vector3(0.38f, 0.4f, 0.38f), leaf);
      Ball(g, new Vector3(-0.15f, 0.55f, 0f), new Vector3(0.28f, 0.3f, 0.28f), Mat(new Color(0.4f, 0.78f, 0.3f)));
      Ball(g, new Vector3(0.15f, 0.58f, 0.02f), new Vector3(0.3f, 0.34f, 0.3f), Mat(new Color(0.25f, 0.62f, 0.25f)));
    }

    private void BuildTipJar()
    {
      var g = Group("TipJar", new Vector3(5.7f, 0.08f, 2.7f));
      Cyl(g, new Vector3(0f, 0.2f, 0f), 0.34f, 0.4f, Mat(new Color(0.78f, 0.9f, 0.95f)));
      Cyl(g, new Vector3(0f, 0.2f, -0.001f), 0.345f, 0.1f, Mat(new Color(0.85f, 0.2f, 0.17f)));
      Cyl(g, new Vector3(0f, 0.42f, 0f), 0.36f, 0.04f, Mat(new Color(0.5f, 0.52f, 0.56f)));
      var gold = Mat(new Color(1f, 0.8f, 0.2f));
      for (var i = 0; i < 4; i++)
      {
        Prim(g, PrimitiveType.Cylinder, new Vector3(-0.16f + i * 0.1f, 0.5f + (i % 2) * 0.04f, 0f),
          new Vector3(0.12f, 0.012f, 0.12f), new Vector3(70f, 0f, 0f), gold);
      }
    }

    private void BuildRadio()
    {
      var g = Group("RetroRadio", new Vector3(-6.2f, 0.08f, 2.7f));
      var cream = Mat(new Color(0.95f, 0.88f, 0.7f));
      var dark = Mat(new Color(0.2f, 0.18f, 0.18f));
      Prim(g, PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), new Vector3(0.8f, 0.44f, 0.3f), Vector3.zero, cream);
      Prim(g, PrimitiveType.Cylinder, new Vector3(-0.2f, 0.22f, -0.152f), new Vector3(0.3f, 0.01f, 0.3f), new Vector3(90f, 0f, 0f), dark);
      Prim(g, PrimitiveType.Cube, new Vector3(0.22f, 0.3f, -0.152f), new Vector3(0.25f, 0.1f, 0.01f), Vector3.zero, Mat(new Color(0.85f, 0.75f, 0.4f)));
      Prim(g, PrimitiveType.Cylinder, new Vector3(0.14f, 0.12f, -0.16f), new Vector3(0.09f, 0.02f, 0.09f), new Vector3(90f, 0f, 0f), Mat(new Color(0.85f, 0.2f, 0.17f)));
      Prim(g, PrimitiveType.Cylinder, new Vector3(0.3f, 0.12f, -0.16f), new Vector3(0.09f, 0.02f, 0.09f), new Vector3(90f, 0f, 0f), dark);
      Prim(g, PrimitiveType.Cylinder, new Vector3(0.3f, 0.65f, 0.05f), new Vector3(0.02f, 0.25f, 0.02f), new Vector3(0f, 0f, -20f), Mat(new Color(0.6f, 0.62f, 0.66f)));
    }

    private void BuildCat()
    {
      var g = Group("LuckyCat", new Vector3(4.5f, 0.08f, 2.7f));
      var white = Mat(new Color(0.98f, 0.97f, 0.95f));
      var pink = Mat(new Color(1f, 0.6f, 0.65f));
      var dark = Mat(new Color(0.12f, 0.12f, 0.14f));
      var red = Mat(new Color(0.85f, 0.15f, 0.12f));
      var gold = Mat(new Color(1f, 0.8f, 0.2f));

      Ball(g, new Vector3(0f, 0.28f, 0f), new Vector3(0.38f, 0.44f, 0.32f), white);
      Ball(g, new Vector3(0f, 0.6f, -0.02f), new Vector3(0.36f, 0.3f, 0.3f), white);
      for (var side = -1; side <= 1; side += 2)
      {
        Ball(g, new Vector3(side * 0.12f, 0.76f, 0f), new Vector3(0.1f, 0.13f, 0.06f), white);
        Ball(g, new Vector3(side * 0.12f, 0.76f, -0.03f), new Vector3(0.05f, 0.08f, 0.03f), pink);
        Ball(g, new Vector3(side * 0.07f, 0.63f, -0.14f), new Vector3(0.045f, 0.055f, 0.03f), dark);
      }
      Ball(g, new Vector3(0f, 0.585f, -0.15f), new Vector3(0.05f, 0.035f, 0.03f), pink);
      Ball(g, new Vector3(0f, 0.43f, -0.02f), new Vector3(0.34f, 0.07f, 0.3f), red);
      Ball(g, new Vector3(0f, 0.39f, -0.15f), new Vector3(0.08f, 0.08f, 0.06f), gold);

      // Chan vay: xoay quanh vai
      _catArm = new GameObject("CatArm").transform;
      _catArm.SetParent(g, false);
      _catArm.localPosition = new Vector3(0.18f, 0.4f, -0.1f);
      Prim(_catArm, PrimitiveType.Cube, new Vector3(0f, 0.14f, 0f), new Vector3(0.09f, 0.28f, 0.09f), Vector3.zero, white);
      Ball(_catArm, new Vector3(0f, 0.3f, 0f), new Vector3(0.12f, 0.12f, 0.1f), white);
    }

    // ---------------- Be cua so phia ngoai (y = 0, z ~ 3.6) ----------------

    private void BuildFlowers()
    {
      var wood = Mat(new Color(0.5f, 0.32f, 0.18f));
      var leaf = Mat(new Color(0.3f, 0.65f, 0.28f));
      var colors = new[]
      {
        Mat(new Color(1f, 0.45f, 0.6f)), Mat(new Color(1f, 0.85f, 0.25f)),
        Mat(new Color(0.95f, 0.3f, 0.3f)), Mat(new Color(0.95f, 0.95f, 1f))
      };

      for (var side = -1; side <= 1; side += 2)
      {
        var g = Group("FlowerBox", new Vector3(side * 6.3f, 0f, 3.6f));
        Prim(g, PrimitiveType.Cube, new Vector3(0f, 0.14f, 0f), new Vector3(1.5f, 0.28f, 0.4f), Vector3.zero, wood);
        Prim(g, PrimitiveType.Cube, new Vector3(0f, 0.3f, 0f), new Vector3(1.42f, 0.06f, 0.34f), Vector3.zero, leaf);
        for (var i = 0; i < 6; i++)
        {
          var x = -0.6f + i * 0.24f;
          Ball(g, new Vector3(x, 0.4f + (i % 2) * 0.05f, 0f), Vector3.one * 0.2f, colors[(i + (side > 0 ? 1 : 0)) % colors.Length]);
          Prim(g, PrimitiveType.Cylinder, new Vector3(x, 0.33f, 0f), new Vector3(0.025f, 0.05f, 0.025f), Vector3.zero, leaf);
        }
      }
    }

    // ---------------- Den long treo duoi mai che (y ~ 2.5 - 3.1) ----------------

    private void BuildLanterns()
    {
      var body = GlowMaterial(new Color(0.9f, 0.18f, 0.12f), 0.9f);
      var gold = Mat(new Color(1f, 0.8f, 0.2f));
      var string_ = Mat(new Color(0.2f, 0.18f, 0.18f));
      var x = new[] { 4.9f, 5.7f, 6.5f };

      for (var side = -1; side <= 1; side += 2)
      {
        for (var i = 0; i < x.Length; i++)
        {
          // Goc xoay nam o diem treo (tren cung) de long lac nhe
          var g = Group("Lantern", new Vector3(side * x[i], 3.12f - (i % 2) * 0.1f, 3.5f));
          Prim(g, PrimitiveType.Cylinder, new Vector3(0f, -0.2f, 0f), new Vector3(0.02f, 0.2f, 0.02f), Vector3.zero, string_);
          Ball(g, new Vector3(0f, -0.62f, 0f), new Vector3(0.42f, 0.5f, 0.42f), body);
          Cyl(g, new Vector3(0f, -0.38f, 0f), 0.2f, 0.05f, gold);
          Cyl(g, new Vector3(0f, -0.86f, 0f), 0.2f, 0.05f, gold);
          _lanterns.Add(g);
        }
      }
    }

    private void Update()
    {
      if (_catArm != null) _catArm.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 4f) * 22f);

      for (var i = 0; i < _lanterns.Count; i++)
      {
        if (_lanterns[i] == null) continue;
        _lanterns[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.3f + i * 0.9f) * 4f);
      }
    }

    // ---------------- Ham ho tro ----------------

    private Transform Group(string groupName, Vector3 position)
    {
      var t = new GameObject(groupName).transform;
      t.SetParent(_root, false);
      t.position = position;
      return t;
    }

    private Material Mat(Color color) => _env.SharedMaterial(color, 0.3f);

    // Vat lieu tu phat sang (den long)
    private Material GlowMaterial(Color color, float glow)
    {
      var m = new Material(_env.SharedMaterial(color, 0.3f)) { name = "Shop glow" };
      m.color = color;
      if (m.HasProperty("_EmissionColor"))
      {
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", color * glow);
      }
      _owned.Add(m);
      return m;
    }

    private static void Prim(Transform parent, PrimitiveType type, Vector3 position, Vector3 size, Vector3 euler, Material material)
    {
      var go = GameObject.CreatePrimitive(type);
      var collider = go.GetComponent<Collider>();
      if (collider != null) Destroy(collider);
      var t = go.transform;
      t.SetParent(parent, false);
      t.localPosition = position;
      t.localEulerAngles = euler;
      t.localScale = size;
      var r = go.GetComponent<Renderer>();
      r.sharedMaterial = material;
      r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static void Ball(Transform parent, Vector3 position, Vector3 size, Material material)
      => Prim(parent, PrimitiveType.Sphere, position, size, Vector3.zero, material);

    // diameter = duong kinh, height = chieu cao that
    private static void Cyl(Transform parent, Vector3 position, float diameter, float height, Material material)
      => Prim(parent, PrimitiveType.Cylinder, position, new Vector3(diameter, height * 0.5f, diameter), Vector3.zero, material);

    private void OnDestroy()
    {
      foreach (var m in _owned)
      {
        if (m != null) Destroy(m);
      }
      if (_root != null) Destroy(_root.gameObject);
    }
  }
}