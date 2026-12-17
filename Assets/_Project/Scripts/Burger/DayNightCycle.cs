using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HandTrackingProject.Burger
{
  // Mot ngay ban hang: sang -> trua -> chieu -> hoang hon -> toi. Het gio thi bao "dong quan",
  // khong nhan khach moi, cho nguoi choi xong don cuoi roi hien "Day complete".
  // Dat tren cung GameObject voi OrderManager (BurgerSceneBuilder tu them). Tu them NightGlow (den, neon ban dem).
  public class DayNightCycle : MonoBehaviour
  {
    [Tooltip("Mot ngay dai bao nhieu giay choi that. Dat 30 de test nhanh.")]
    [SerializeField] private float _daySeconds = 180f;
    [SerializeField] private float _openHour = 7f;
    [SerializeField] private float _closeHour = 21f;

    [Header("Lop phu mau len man hinh")]
    [SerializeField] private bool _screenTint = true;
    [Range(0f, 2f)] [SerializeField] private float _tintStrength = 1f;

    [Header("Den ban dem")]
    [Tooltip("Den ngay giua tran trong quay. (Den cua so va den duong nam trong NightGlow.)")]
    [SerializeField] private float _truckLamp = 14f;
    [Tooltip("Mat quay kim loai chi phan chieu troi, nen ban dem ha do kim loai xuong de den chieu sang duoc. 1 = khong doi.")]
    [Range(0f, 1f)] [SerializeField] private float _counterNightMetallic = 0.25f;

    [Header("Debug")]
    [SerializeField] private bool _logHours = true;

    private struct Key
    {
      public float Hour, Intensity, Pitch, Lamp, Reflect;
      public Color Sun, Ambient, Sky, Tint; // Tint.a = do dam cua lop phu
      public Key(float hour, float intensity, float pitch, float lamp, Color sun, Color ambient, Color sky,
        float reflect, Color tint)
      {
        Hour = hour; Intensity = intensity; Pitch = pitch; Lamp = lamp;
        Sun = sun; Ambient = ambient; Sky = sky; Reflect = reflect; Tint = tint;
      }
    }

    private static readonly Key[] Keys =
    {
      new Key(7f,    1.1f, 20f, 0f,   new Color(1f, 0.78f, 0.55f),  new Color(0.45f, 0.42f, 0.48f), new Color(0.98f, 0.80f, 0.68f), 0.7f,  new Color(1f, 0.70f, 0.40f, 0.10f)),
      new Key(10f,   1.8f, 45f, 0f,   new Color(1f, 0.95f, 0.85f),  new Color(0.58f, 0.60f, 0.65f), new Color(0.75f, 0.87f, 0.97f), 1.0f,  new Color(1f, 1f, 1f, 0f)),
      new Key(13f,   2.2f, 65f, 0f,   new Color(1f, 1f, 0.95f),     new Color(0.62f, 0.64f, 0.68f), new Color(0.68f, 0.84f, 0.97f), 1.0f,  new Color(1f, 1f, 0.9f, 0f)),
      new Key(16.5f, 1.7f, 38f, 0f,   new Color(1f, 0.88f, 0.65f),  new Color(0.55f, 0.52f, 0.50f), new Color(0.88f, 0.82f, 0.78f), 0.85f, new Color(1f, 0.80f, 0.50f, 0.06f)),
      new Key(18.2f, 0.9f, 12f, 0.5f, new Color(1f, 0.50f, 0.25f),  new Color(0.42f, 0.30f, 0.34f), new Color(0.95f, 0.50f, 0.35f), 0.5f,  new Color(1f, 0.45f, 0.20f, 0.16f)),
      new Key(19.6f, 0.25f, 30f, 1f,  new Color(0.40f, 0.50f, 0.90f), new Color(0.16f, 0.18f, 0.32f), new Color(0.10f, 0.13f, 0.30f), 0.25f, new Color(0.10f, 0.15f, 0.45f, 0.20f)),
      new Key(21f,   0.15f, 45f, 1f,  new Color(0.35f, 0.45f, 0.85f), new Color(0.10f, 0.12f, 0.24f), new Color(0.04f, 0.06f, 0.15f), 0.15f, new Color(0.05f, 0.08f, 0.30f, 0.26f)),
    };

    private struct CounterMat
    {
      public Material Material;
      public float Metallic, Smoothness;
    }

    private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
    private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

    private OrderManager _orders;
    private Light _sun;
    private Light _truckLight;
    private readonly List<CounterMat> _counters = new List<CounterMat>();
    private float _elapsed;
    private float _nextSunSearch;
    private int _lastLoggedHour = -1;
    private Color _tint;
    private GUIStyle _style, _banner;

    // 0 = ban ngay (den tat), 1 = toi hoan toan (den sang het). NightGlow doc de bat neon, den, cua so...
    public float NightAmount { get; private set; }

    public float Hour => Mathf.Lerp(_openHour, _closeHour, _elapsed / Mathf.Max(1f, _daySeconds));

    private void Awake()
    {
      _orders = GetComponent<OrderManager>();
      if (_orders != null) _orders.GameStarted += ResetDay;
    }

    private void Start()
    {
      FindSun();

      // Den giua tran trong quay
      _truckLight = new GameObject("TruckLamp").AddComponent<Light>();
      _truckLight.transform.position = new Vector3(0f, 3f, 1f);
      _truckLight.type = LightType.Point;
      _truckLight.color = new Color(1f, 0.76f, 0.45f);
      _truckLight.range = 11f;
      _truckLight.shadows = LightShadows.None;
      _truckLight.intensity = 0f;

      // Mat quay (da duoc BurgerSceneBuilder tao truoc do)
      foreach (var counterName in new[] { "Counter", "CounterBack", "CounterFrontLeft", "CounterFrontRight" })
      {
        var go = GameObject.Find(counterName);
        if (go == null || !go.TryGetComponent<Renderer>(out var r)) continue;
        var m = r.sharedMaterial;
        if (m == null || !m.HasProperty(MetallicId)) continue;
        _counters.Add(new CounterMat
        {
          Material = m,
          Metallic = m.GetFloat(MetallicId),
          Smoothness = m.HasProperty(SmoothnessId) ? m.GetFloat(SmoothnessId) : 0.5f
        });
      }

      if (GetComponent<NightGlow>() == null) gameObject.AddComponent<NightGlow>();
    }

    private void FindSun()
    {
      foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
      {
        if (light.type == LightType.Directional) { _sun = light; break; }
      }
      Debug.Log("[DayNight] Sun light: " + (_sun != null ? _sun.name : "NOT FOUND"));
    }

    private void OnDestroy()
    {
      if (_orders != null) _orders.GameStarted -= ResetDay;
    }

    private void ResetDay()
    {
      _elapsed = 0f;
      _lastLoggedHour = -1;
    }

    private void Update()
    {
      if (_orders != null)
      {
        if (_orders.IsTitle) _elapsed = 0f;
        else if (_orders.IsRunning && !_orders.IsPaused && !_orders.IsTimerFrozenNoHand)
          _elapsed = Mathf.Min(_daySeconds, _elapsed + Time.deltaTime);

        // Het gio: bao dong quan. OrderManager lo phan con lai (xong don cuoi roi ket thuc ngay).
        if (_elapsed >= _daySeconds && _orders.IsRunning && !_orders.IsPaused && !_orders.IsClosing)
          _orders.BeginClosing();
      }

      if (_sun == null && Time.unscaledTime >= _nextSunSearch)
      {
        _nextSunSearch = Time.unscaledTime + 0.5f;
        FindSun();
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

      var intensity = Mathf.Lerp(a.Intensity, b.Intensity, t);
      if (_sun != null)
      {
        _sun.useColorTemperature = false;
        _sun.color = Color.Lerp(a.Sun, b.Sun, t);
        _sun.intensity = intensity;
        var yaw = Mathf.Lerp(-60f, 50f, _elapsed / Mathf.Max(1f, _daySeconds));
        _sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(a.Pitch, b.Pitch, t), yaw, 0f);
      }

      var ambient = Color.Lerp(a.Ambient, b.Ambient, t);
      var sky = Color.Lerp(a.Sky, b.Sky, t);
      RenderSettings.ambientMode = AmbientMode.Flat;
      RenderSettings.ambientLight = ambient;
      RenderSettings.fogColor = sky;
      RenderSettings.reflectionIntensity = Mathf.Lerp(a.Reflect, b.Reflect, t);

      var camera = Camera.main;
      if (camera != null)
      {
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = sky;
      }

      var night = Mathf.Lerp(a.Lamp, b.Lamp, t);
      NightAmount = night;

      if (_truckLight != null)
      {
        _truckLight.intensity = _truckLamp * night;
        _truckLight.enabled = night > 0.01f;
      }

      for (var n = 0; n < _counters.Count; n++)
      {
        var c = _counters[n];
        if (c.Material == null) continue;
        c.Material.SetFloat(MetallicId, Mathf.Lerp(c.Metallic, Mathf.Min(c.Metallic, _counterNightMetallic), night));
        if (c.Material.HasProperty(SmoothnessId))
          c.Material.SetFloat(SmoothnessId, Mathf.Lerp(c.Smoothness, Mathf.Min(c.Smoothness, 0.6f), night));
      }

      _tint = Color.Lerp(a.Tint, b.Tint, t);

      var wholeHour = Mathf.FloorToInt(hour);
      if (_logHours && wholeHour != _lastLoggedHour)
      {
        _lastLoggedHour = wholeHour;
        Debug.Log("[DayNight] " + wholeHour.ToString("00") + ":00  sun " + intensity.ToString("0.00") +
                  ", night " + night.ToString("0.00"));
      }
    }

    private void OnGUI()
    {
      if (_orders == null) return;

      // Lop phu mau: ve DUOI moi bang HUD khac
      if (_screenTint && Event.current.type == EventType.Repaint && _orders.IsRunning && _tint.a > 0.001f)
      {
        GUI.depth = 50;
        var saved = GUI.color;
        GUI.color = new Color(_tint.r, _tint.g, _tint.b, Mathf.Clamp01(_tint.a * _tintStrength));
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = saved;
      }

      if (!_orders.IsRunning || _orders.IsPaused) return;
      GUI.depth = 0;

      if (_style == null)
      {
        _style = new GUIStyle(GUI.skin.box) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        _style.normal.textColor = Color.white;
        _banner = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        _banner.normal.textColor = Color.white;
      }

      var scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 3f);
      var savedMatrix = GUI.matrix;
      GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
      var safe = Screen.safeArea;

      // Dong ho nho goc duoi phai
      var x = safe.xMax / scale - 138f;
      var y = (Screen.height - safe.yMin) / scale - 48f;
      var minutes = Mathf.FloorToInt(Hour * 60f) / 10 * 10;
      GUI.Box(new Rect(x, y, 126f, 36f), $"TIME {minutes / 60:00}:{minutes % 60:00}", _style);

      // Dai bao dong quan (duoi thanh tieu de / thanh level)
      if (_orders.IsClosing && Event.current.type == EventType.Repaint)
      {
        var centerX = (safe.xMin + safe.xMax) * 0.5f / scale;
        var top = (Screen.height - safe.yMax) / scale;
        var rect = new Rect(centerX - 190f, top + 104f, 380f, 32f);
        var pulse = 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 5f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
          new Color(0.85f, 0.2f, 0.17f, 0.95f * pulse), 0f, 16f);
        GUI.Label(rect, "CLOSING TIME - LAST ORDER!", _banner);
      }

      GUI.matrix = savedMatrix;
    }
  }
}