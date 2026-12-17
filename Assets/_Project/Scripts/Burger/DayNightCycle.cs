using UnityEngine;
using UnityEngine.Rendering;

namespace HandTrackingProject.Burger
{
  // Mot ngay ban hang: sang -> trua -> chieu -> toi. Het gio thi dong quan (cho xong don dang lam).
  // Dat tren cung GameObject voi OrderManager (BurgerSceneBuilder tu them).
  public class DayNightCycle : MonoBehaviour
  {
    [Tooltip("Mot ngay dai bao nhieu giay choi that.")]
    [SerializeField] private float _daySeconds = 240f;
    [SerializeField] private float _openHour = 7f;
    [SerializeField] private float _closeHour = 21f;

    private struct Key
    {
      public float Hour, Intensity, Pitch, Lamp;
      public Color Sun, Ambient, Sky;
      public Key(float hour, float intensity, float pitch, float lamp, Color sun, Color ambient, Color sky)
      {
        Hour = hour; Intensity = intensity; Pitch = pitch; Lamp = lamp;
        Sun = sun; Ambient = ambient; Sky = sky;
      }
    }

    private static readonly Key[] Keys =
    {
      new Key(7f,  1.3f, 25f, 0f,   new Color(1f, 0.82f, 0.62f), new Color(0.52f, 0.5f, 0.55f),  new Color(0.95f, 0.82f, 0.74f)),
      new Key(12f, 2.0f, 60f, 0f,   new Color(1f, 0.96f, 0.88f), new Color(0.58f, 0.6f, 0.65f),  new Color(0.72f, 0.85f, 0.95f)),
      new Key(16f, 1.6f, 40f, 0f,   new Color(1f, 0.88f, 0.66f), new Color(0.55f, 0.52f, 0.52f), new Color(0.85f, 0.82f, 0.82f)),
      new Key(18f, 1.0f, 14f, 0.5f, new Color(1f, 0.52f, 0.28f), new Color(0.42f, 0.32f, 0.38f), new Color(0.93f, 0.55f, 0.4f)),
      new Key(19.5f, 0.3f, 35f, 1f, new Color(0.45f, 0.55f, 0.9f), new Color(0.2f, 0.22f, 0.36f), new Color(0.1f, 0.13f, 0.28f)),
      new Key(21f, 0.25f, 45f, 1f,  new Color(0.4f, 0.5f, 0.85f), new Color(0.16f, 0.18f, 0.3f), new Color(0.05f, 0.07f, 0.16f)),
    };

    private OrderManager _orders;
    private Light _sun;
    private Light[] _lamps;
    private float[] _lampIntensity;
    private float _elapsed;
    private GUIStyle _style;

    public float Hour => Mathf.Lerp(_openHour, _closeHour, _elapsed / Mathf.Max(1f, _daySeconds));

    private void Awake()
    {
      _orders = GetComponent<OrderManager>();
      if (_orders != null) _orders.GameStarted += ResetDay;
      _orders?.GetType(); // OrderManager co the thieu khi test canh
    }

    private void Start()
    {
      foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
      {
        if (light.type == LightType.Directional) { _sun = light; break; }
      }

      // Den am trong xe (de ban toi van thay do an) + 2 den duong
      _lamps = new[]
      {
        MakeLamp("TruckLamp", new Vector3(0f, 3f, 0f), 9f),
        MakeLamp("StreetLampL", new Vector3(-4.6f, 2.8f, 10.5f), 8f),
        MakeLamp("StreetLampR", new Vector3(4.6f, 2.8f, 10.5f), 8f),
      };
      _lampIntensity = new[] { 7f, 10f, 10f };
    }

    private static Light MakeLamp(string lampName, Vector3 position, float range)
    {
      var light = new GameObject(lampName).AddComponent<Light>();
      light.transform.position = position;
      light.type = LightType.Point;
      light.color = new Color(1f, 0.76f, 0.45f);
      light.range = range;
      light.shadows = LightShadows.None;
      return light;
    }

    private void OnDestroy()
    {
      if (_orders != null) _orders.GameStarted -= ResetDay;
    }

    private void ResetDay() => _elapsed = 0f;

    private void Update()
    {
      if (_orders != null)
      {
        if (_orders.IsTitle) _elapsed = 0f;
        else if (_orders.IsRunning && !_orders.IsPaused && !_orders.IsTimerFrozenNoHand)
          _elapsed = Mathf.Min(_daySeconds, _elapsed + Time.deltaTime);

        // Het gio: cho giao xong don va xem xong ket qua roi moi dong quan
        if (_elapsed >= _daySeconds && _orders.IsRunning && _orders.IsWaiting && !_orders.IsReviewing)
          _orders.CloseShop();
      }
      Apply(Hour);
    }

    private void Apply(float hour)
    {
      var i = 0;
      while (i < Keys.Length - 2 && hour > Keys[i + 1].Hour) i++;
      var a = Keys[i];
      var b = Keys[i + 1];
      var t = Mathf.InverseLerp(a.Hour, b.Hour, hour);

      if (_sun != null)
      {
        _sun.useColorTemperature = false;
        _sun.color = Color.Lerp(a.Sun, b.Sun, t);
        _sun.intensity = Mathf.Lerp(a.Intensity, b.Intensity, t);
        var yaw = Mathf.Lerp(-60f, 50f, _elapsed / Mathf.Max(1f, _daySeconds));
        _sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(a.Pitch, b.Pitch, t), yaw, 0f);
      }

      var ambient = Color.Lerp(a.Ambient, b.Ambient, t);
      var sky = Color.Lerp(a.Sky, b.Sky, t);
      RenderSettings.ambientMode = AmbientMode.Flat;
      RenderSettings.ambientLight = ambient;
      RenderSettings.fogColor = sky;
      RenderSettings.reflectionIntensity = Mathf.Clamp01(ambient.grayscale * 1.8f);

      var camera = Camera.main;
      if (camera != null)
      {
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = sky;
      }

      var lamp = Mathf.Lerp(a.Lamp, b.Lamp, t);
      for (var n = 0; n < _lamps.Length; n++)
      {
        _lamps[n].intensity = _lampIntensity[n] * lamp;
        _lamps[n].enabled = lamp > 0.01f;
      }
    }

    // Dong ho nho goc duoi phai
    private void OnGUI()
    {
      if (_orders == null || !_orders.IsRunning || _orders.IsPaused) return;
      if (_style == null)
      {
        _style = new GUIStyle(GUI.skin.box) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        _style.normal.textColor = Color.white;
      }

      var scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 3f);
      var saved = GUI.matrix;
      GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
      var safe = Screen.safeArea;
      var x = safe.xMax / scale - 138f;
      var y = (Screen.height - safe.yMin) / scale - 48f;
      var minutes = Mathf.FloorToInt(Hour * 60f) / 10 * 10;
      GUI.Box(new Rect(x, y, 126f, 36f), $"TIME {minutes / 60:00}:{minutes % 60:00}", _style);
      GUI.matrix = saved;
    }
  }
}