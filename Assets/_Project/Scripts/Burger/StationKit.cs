using System.Collections.Generic;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Ham dung chung cho cac tram (khu chien, may nuoc).
  public static class StationKit
  {
    public static Transform Prim(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 size,
      Material material, bool solid = false, Vector3 euler = default, bool shadows = false)
    {
      var go = GameObject.CreatePrimitive(type);
      go.name = name;
      var t = go.transform;
      t.SetParent(parent, false);
      t.localPosition = position;
      t.localEulerAngles = euler;
      t.localScale = size;
      var r = go.GetComponent<Renderer>();
      r.sharedMaterial = material;
      if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      if (!solid)
      {
        var c = go.GetComponent<Collider>();
        if (c != null) Object.Destroy(c);
      }
      return t;
    }

    // diameter = duong kinh, height = chieu cao that
    public static Transform Cyl(Transform parent, string name, Vector3 position, float diameter, float height,
      Material material, bool solid = false)
      => Prim(parent, PrimitiveType.Cylinder, name, position, new Vector3(diameter, height * 0.5f, diameter), material, solid);

    // Ban sao vat lieu co phat sang (den man hinh, nut bam...). 'owned' de huy khi tram bi xoa.
    public static Material Glow(Material baseMaterial, Color color, float intensity, List<Material> owned)
    {
      var m = new Material(baseMaterial) { name = "Station glow" };
      m.color = color;
      if (m.HasProperty("_EmissionColor"))
      {
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", color * intensity);
      }
      owned.Add(m);
      return m;
    }

    // 0..1 -> nay nhe qua 1 roi ve 1 (hieu ung "bat ra")
    public static float EaseOutBack(float t)
    {
      const float c1 = 1.70158f;
      const float c3 = c1 + 1f;
      var u = t - 1f;
      return 1f + c3 * u * u * u + c1 * u * u;
    }

    // Chu nho bay len (SIZZLE!, CRISPY!...). Goi trong OnGUI sau khi da dat GUI.matrix theo scale.
    public static void DrawToast(Camera cam, string text, Vector3 world, float remaining, float total, Color color,
      GUIStyle style, float scale)
    {
      var p = cam.WorldToScreenPoint(world + Vector3.up * 0.5f);
      if (p.z <= 0f) return;

      var alpha = Mathf.Clamp01(remaining / 0.3f);
      var lift = (1f - remaining / total) * 22f;
      var rect = new Rect(p.x / scale - 62f, (Screen.height - p.y) / scale - 14f - lift, 124f, 26f);
      UiKit.Fill(rect, new Color(0.09f, 0.11f, 0.15f, 0.92f * alpha), 12f);
      color.a *= alpha;
      UiKit.Label(rect, text, style, color);
    }
  }
}