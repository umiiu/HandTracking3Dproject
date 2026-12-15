using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Icon cam xuc nho (mat tron) noi canh dau khach: vui / binh thuong / sot ruot / buc.
  // Ghep tu khoi hinh nen dung duoc cho ca khach model lan khach ghep khoi. Khong biet gi ve don hang.
  // Mat huong ve -z (phia nguoi choi). Mood Waiting = an icon.
  public class MoodIcon
  {
    private const float IconScale = 0.6f;

    private readonly Transform _root;
    private readonly Renderer _face;
    private readonly FoodTruckEnvironment _env;
    private readonly Transform[] _groups = new Transform[5]; // theo thu tu enum CustomerMood

    public static MoodIcon Create(Transform parent, FoodTruckEnvironment env, Vector3 localPosition)
      => new MoodIcon(parent, env, localPosition);

    private MoodIcon(Transform parent, FoodTruckEnvironment env, Vector3 localPosition)
    {
      _env = env;
      _root = new GameObject("MoodIcon").transform;
      _root.SetParent(parent, false);
      _root.localPosition = localPosition;
      _root.localScale = Vector3.one * IconScale;

      var dark = env.SharedMaterial(new Color(0.16f, 0.17f, 0.2f), 0.3f);

      _face = Part(PrimitiveType.Sphere, "Face", _root, Vector3.zero, new Vector3(1f, 1f, 0.3f), Vector3.zero,
        env.SharedMaterial(MoodColor(CustomerMood.Neutral), 0.3f)).GetComponent<Renderer>();

      for (var side = -1; side <= 1; side += 2)
      {
        Part(PrimitiveType.Sphere, "Eye", _root, new Vector3(side * 0.2f, 0.12f, -0.12f),
          new Vector3(0.14f, 0.19f, 0.08f), Vector3.zero, dark);
      }

      // Happy: mieng cong len
      var happy = Group("Happy");
      Part(PrimitiveType.Cube, "Mouth", happy, new Vector3(0f, -0.26f, -0.14f), new Vector3(0.24f, 0.07f, 0.05f), Vector3.zero, dark);
      Part(PrimitiveType.Cube, "MouthL", happy, new Vector3(-0.19f, -0.2f, -0.14f), new Vector3(0.18f, 0.07f, 0.05f), new Vector3(0f, 0f, -35f), dark);
      Part(PrimitiveType.Cube, "MouthR", happy, new Vector3(0.19f, -0.2f, -0.14f), new Vector3(0.18f, 0.07f, 0.05f), new Vector3(0f, 0f, 35f), dark);
      _groups[(int)CustomerMood.Happy] = happy;

      // Neutral: mieng phang
      var neutral = Group("Neutral");
      Part(PrimitiveType.Cube, "Mouth", neutral, new Vector3(0f, -0.24f, -0.14f), new Vector3(0.32f, 0.06f, 0.05f), Vector3.zero, dark);
      _groups[(int)CustomerMood.Neutral] = neutral;

      // Unhappy: mieng cong xuong + long may buon
      var unhappy = Group("Unhappy");
      Part(PrimitiveType.Cube, "Mouth", unhappy, new Vector3(0f, -0.2f, -0.14f), new Vector3(0.22f, 0.07f, 0.05f), Vector3.zero, dark);
      Part(PrimitiveType.Cube, "MouthL", unhappy, new Vector3(-0.18f, -0.26f, -0.14f), new Vector3(0.18f, 0.07f, 0.05f), new Vector3(0f, 0f, 35f), dark);
      Part(PrimitiveType.Cube, "MouthR", unhappy, new Vector3(0.18f, -0.26f, -0.14f), new Vector3(0.18f, 0.07f, 0.05f), new Vector3(0f, 0f, -35f), dark);
      Part(PrimitiveType.Cube, "BrowL", unhappy, new Vector3(-0.2f, 0.32f, -0.13f), new Vector3(0.2f, 0.05f, 0.04f), new Vector3(0f, 0f, 20f), dark);
      Part(PrimitiveType.Cube, "BrowR", unhappy, new Vector3(0.2f, 0.32f, -0.13f), new Vector3(0.2f, 0.05f, 0.04f), new Vector3(0f, 0f, -20f), dark);
      _groups[(int)CustomerMood.Unhappy] = unhappy;

      // Impatient: mieng phang nho + long may cau co
      var impatient = Group("Impatient");
      Part(PrimitiveType.Cube, "Mouth", impatient, new Vector3(0f, -0.24f, -0.14f), new Vector3(0.2f, 0.06f, 0.05f), Vector3.zero, dark);
      Part(PrimitiveType.Cube, "BrowL", impatient, new Vector3(-0.2f, 0.34f, -0.13f), new Vector3(0.22f, 0.05f, 0.04f), new Vector3(0f, 0f, -25f), dark);
      Part(PrimitiveType.Cube, "BrowR", impatient, new Vector3(0.2f, 0.34f, -0.13f), new Vector3(0.22f, 0.05f, 0.04f), new Vector3(0f, 0f, 25f), dark);
      _groups[(int)CustomerMood.Impatient] = impatient;

      SetMood(CustomerMood.Waiting);
    }

    public void SetMood(CustomerMood mood)
    {
      _root.gameObject.SetActive(mood != CustomerMood.Waiting);
      for (var i = 0; i < _groups.Length; i++)
      {
        if (_groups[i] != null) _groups[i].gameObject.SetActive(i == (int)mood);
      }
      _face.sharedMaterial = _env.SharedMaterial(MoodColor(mood), 0.3f);
    }

    private static Color MoodColor(CustomerMood mood)
    {
      switch (mood)
      {
        case CustomerMood.Happy: return new Color(1f, 0.85f, 0.2f);
        case CustomerMood.Impatient: return new Color(1f, 0.6f, 0.15f);
        case CustomerMood.Unhappy: return new Color(0.95f, 0.35f, 0.3f);
        default: return new Color(0.98f, 0.9f, 0.5f);
      }
    }

    private Transform Group(string name)
    {
      var t = new GameObject(name).transform;
      t.SetParent(_root, false);
      return t;
    }

    private static Transform Part(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 size,
      Vector3 euler, Material material)
    {
      var go = GameObject.CreatePrimitive(type);
      go.name = name;
      var collider = go.GetComponent<Collider>();
      if (collider != null) Object.Destroy(collider);

      var t = go.transform;
      t.SetParent(parent, false);
      t.localPosition = position;
      t.localEulerAngles = euler;
      t.localScale = size;

      var r = go.GetComponent<Renderer>();
      r.sharedMaterial = material;
      r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      return t;
    }
  }
}