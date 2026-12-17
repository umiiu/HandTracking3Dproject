using System.Collections;
using System.Collections.Generic;
using HandTrackingProject.Burger;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Tang cam giac chieu sau cho food truck. Chi la hinh anh, khong dung vao gameplay.
// PHAI dat trong folder khong co file .asmdef (vd Assets/_Project/Scripts/Polish) de dung duoc API cua URP.
[DefaultExecutionOrder(500)]
public class DepthLook : MonoBehaviour
{
  [Header("Mo hau canh")]
  [SerializeField] private bool _blurBackground = true;
  [SerializeField] private bool _blurOnMobile = false;
  [Tooltip("Bat dau mo tu cho cach khach bao xa.")]
  [SerializeField] private float _blurStartBehind = 2.5f;
  [Tooltip("Mo het co tai cho cach khach bao xa.")]
  [SerializeField] private float _blurFullBehind = 11f;
  [SerializeField, Range(0.5f, 1.5f)] private float _blurAmount = 1f;

  [Header("Trong xe toi hon")]
  [SerializeField] private bool _darkenInterior = true;
  [SerializeField, Range(0.3f, 1f)] private float _wallBrightness = 0.6f;
  [SerializeField, Range(0.3f, 1f)] private float _counterBrightness = 0.82f;
  [SerializeField, Range(0f, 0.6f)] private float _vignette = 0.32f;

  [Header("Bong duoi do vat")]
  [SerializeField] private bool _contactShadows = true;
  [SerializeField, Range(0f, 1f)] private float _shadowStrength = 0.5f;
  [SerializeField] private float _shadowSize = 1.35f;

  [Header("Khach dung truoc sau")]
  [SerializeField] private bool _staggerCustomers = true;
  [SerializeField] private float _frontX = -2.85f;
  [SerializeField] private float _backX = 3.15f;
  [Tooltip("Nguoi cuoi hang lui ra sau bao xa.")]
  [SerializeField] private float _backOffset = 1.4f;

  private Camera _camera;
  private VolumeProfile _profile;
  private DepthOfField _dof;
  private Vignette _vig;
  private Texture2D _shadowTexture;
  private Sprite _shadowSprite;
  private readonly List<SpriteRenderer> _shadows = new List<SpriteRenderer>();
  private readonly List<Renderer> _walls = new List<Renderer>();
  private readonly List<Renderer> _counters = new List<Renderer>();
  private CustomerView[] _customers = new CustomerView[0];
  private float _nextCustomerScan;
  private MaterialPropertyBlock _block;
  private bool _ready;
  private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

  private IEnumerator Start()
  {
    _block = new MaterialPropertyBlock();

    FoodTruckEnvironment env = null;
    var waited = 0f;
    while (env == null || !env.IsBuilt || env.OrderSlot == null)
    {
      env = FindFirstObjectByType<FoodTruckEnvironment>();
      waited += Time.unscaledDeltaTime;
      if (waited > 10f)
      {
        Debug.LogWarning("DepthLook: FoodTruckEnvironment was not built, disabling.");
        enabled = false;
        yield break;
      }
      yield return null;
    }
    yield return null; // doi them 1 frame cho dia, chuong, camera xong han

    _camera = Camera.main;
    if (_camera == null)
    {
      Debug.LogWarning("DepthLook: no Main Camera found, disabling.");
      enabled = false;
      yield break;
    }

    SetupVolume();
    var root = env.OrderSlot.root;
    Collect(root.Find("Truck"), _walls);
    foreach (var n in new[] { "Counter", "CounterBack", "CounterFrontLeft", "CounterFrontRight" })
    {
      var go = GameObject.Find(n);
      if (go != null && go.TryGetComponent<Renderer>(out var r)) _counters.Add(r);
    }
    SetupShadows(root.Find("Interior"));
    _ready = true;
  }

  private static void Collect(Transform parent, List<Renderer> list)
  {
    if (parent != null) list.AddRange(parent.GetComponentsInChildren<Renderer>());
  }

  private void SetupVolume()
  {
    _camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

    _profile = ScriptableObject.CreateInstance<VolumeProfile>();
    _dof = _profile.Add<DepthOfField>();
    _dof.mode.Override(DepthOfFieldMode.Gaussian);
    _dof.highQualitySampling.Override(true);
    _vig = _profile.Add<Vignette>();

    var volume = gameObject.AddComponent<Volume>();
    volume.isGlobal = true;
    volume.priority = 10f;
    volume.profile = _profile;
  }

  private void SetupShadows(Transform interior)
  {
    const int size = 64;
    _shadowTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
    {
      wrapMode = TextureWrapMode.Clamp
    };
    for (var y = 0; y < size; y++)
    {
      for (var x = 0; x < size; x++)
      {
        var d = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f).magnitude;
        var a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1f, d));
        _shadowTexture.SetPixel(x, y, new Color(0f, 0f, 0f, a));
      }
    }
    _shadowTexture.Apply();
    _shadowSprite = Sprite.Create(_shadowTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);

    AddShadow(Visual(GameObject.Find("Plate")));
    AddShadow(Visual(GameObject.Find("Bell")));
    AddShadow(GameObject.Find("TrashBin"));
    AddShadow(GameObject.Find("BurgerBox"));

    if (interior == null) return;
    foreach (Transform child in interior)
    {
      var n = child.name.ToLowerInvariant();
      if (n.Contains("soda") || n.Contains("ketchup") || n.Contains("mustard") ||
          n == "registerbase" || n == "napkinholder")
      {
        if (!n.Contains("cap")) AddShadow(child.gameObject);
      }
    }
  }

  private static GameObject Visual(GameObject root)
  {
    if (root == null) return null;
    var visual = root.transform.Find("Visual");
    return visual != null ? visual.gameObject : root;
  }

  private void AddShadow(GameObject target)
  {
    if (target == null) return;
    var renderers = target.GetComponentsInChildren<Renderer>();
    if (renderers.Length == 0) return;
    var b = renderers[0].bounds;
    for (var i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

    var shadow = new GameObject("ContactShadow " + target.name);
    shadow.transform.position = new Vector3(b.center.x + 0.06f, 0.03f, b.center.z - 0.06f);
    shadow.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    // Sprite goc rong 1 don vi nen scale = kich thuoc that
    shadow.transform.localScale = new Vector3(b.size.x * _shadowSize, b.size.z * _shadowSize, 1f);
    var sr = shadow.AddComponent<SpriteRenderer>();
    sr.sprite = _shadowSprite;
    _shadows.Add(sr);
  }

  private void LateUpdate()
  {
    if (!_ready) return;

    // Doc lai moi frame de keo thanh truot trong Inspector luc Play la thay ngay
    var customerPoint = new Vector3(0f, 1f, FoodTruckEnvironment.CustomerZ);
    var depth = Vector3.Dot(customerPoint - _camera.transform.position, _camera.transform.forward);
    _dof.active = _blurBackground && (_blurOnMobile || !Application.isMobilePlatform);
    _dof.gaussianStart.Override(depth + _blurStartBehind);
    _dof.gaussianEnd.Override(depth + Mathf.Max(_blurFullBehind, _blurStartBehind + 0.1f));
    _dof.gaussianMaxRadius.Override(_blurAmount);

    _vig.active = _darkenInterior;
    _vig.intensity.Override(_vignette);
    _vig.smoothness.Override(0.55f);

    Shade(_walls, _darkenInterior ? _wallBrightness : 1f);
    Shade(_counters, _darkenInterior ? _counterBrightness : 1f);

    foreach (var s in _shadows)
    {
      if (s == null) continue;
      s.enabled = _contactShadows;
      s.color = new Color(1f, 1f, 1f, _shadowStrength);
    }

    PlaceCustomers();
  }

  private void Shade(List<Renderer> renderers, float brightness)
  {
    foreach (var r in renderers)
    {
      if (r == null || r.sharedMaterial == null || !r.sharedMaterial.HasProperty(BaseColorId)) continue;
      var c = r.sharedMaterial.GetColor(BaseColorId);
      r.GetPropertyBlock(_block);
      _block.SetColor(BaseColorId, new Color(c.r * brightness, c.g * brightness, c.b * brightness, c.a));
      r.SetPropertyBlock(_block);
    }
  }

  private void PlaceCustomers()
  {
    if (Time.unscaledTime >= _nextCustomerScan)
    {
      _nextCustomerScan = Time.unscaledTime + 0.25f;
      _customers = FindObjectsByType<CustomerView>(FindObjectsSortMode.None);
    }

    // CustomerView chi tu doi x, nen o day chi can doi z theo x
    foreach (var c in _customers)
    {
      if (c == null) continue;
      var p = c.transform.position;
      var t = Mathf.InverseLerp(_frontX, _backX, p.x);
      p.z = FoodTruckEnvironment.CustomerZ + (_staggerCustomers ? t * _backOffset : 0f);
      c.transform.position = p;
    }
  }

  private void OnDestroy()
  {
    if (_profile != null) Destroy(_profile);
    if (_shadowSprite != null) Destroy(_shadowSprite);
    if (_shadowTexture != null) Destroy(_shadowTexture);
  }
}