using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace HandTrackingProject.Burger
{
  // Lam duong pho song dong: xe chay 2 chieu, nguoi di bo, day den nhap nhay.
  // Chi la trang tri: khong co va cham, khong dung vao gameplay.
  // Cho FoodTruckEnvironment dung xong roi "muon" xe va bong den da co san trong canh.
  // MOI: nguoi di bo dung model co WalkAnimator (clip co san hoac vung tay chan theo xuong).
  public class StreetLife : MonoBehaviour
  {
    [Header("Xe")]
    [SerializeField] private bool _enableCars = true;
    [SerializeField, Range(1, 5)] private int _carsPerLane = 3;
    [SerializeField] private float _nearLaneZ = 12.8f;
    [SerializeField] private float _farLaneZ = 15.3f;
    [SerializeField] private float _nearLaneSpeed = 6f;
    [SerializeField] private float _farLaneSpeed = 5f;
    [Tooltip("Xe nao chay lui thi dat o tuong ung = 180. Xe chay ngang nhu cua thi dat 90. Thu tu: Car1, Car2, Car3.")]
    [SerializeField] private float[] _carYawFix = { 0f, 0f, 0f };

    [Header("Nguoi di bo")]
    [SerializeField] private bool _enablePeople = true;
    [Tooltip("Keo model nguoi vao day. De trong = dung model khach hang cua BurgerSceneBuilder.")]
    [SerializeField] private GameObject[] _peopleModels = new GameObject[0];
    [SerializeField] private float _personHeight = 3.2f;
    [SerializeField, Range(0, 6)] private int _peoplePerLane = 3;
    [Tooltip("Cac lan di bo (vi tri z).")]
    [SerializeField] private float[] _walkLaneZ = { 6.3f, 10.2f, 17.6f };
    [Tooltip("Toc do tung lan. So am = di sang trai.")]
    [SerializeField] private float[] _walkLaneSpeed = { 1.5f, -1.8f, 1.3f };
    [Tooltip("Model di giat lui thi dat = 180.")]
    [SerializeField] private float _personYawFix = 0f;

    [Header("Day den")]
    [SerializeField] private bool _enableLights = true;
    [SerializeField] private float _blinkSpeed = 3f;
    [SerializeField, Range(0f, 1f)] private float _dimLevel = 0.3f;
    [SerializeField] private float _glow = 2.5f;
    [SerializeField] private Color[] _bulbColors =
    {
      new Color(1f, 0.8f, 0.3f), new Color(1f, 0.3f, 0.25f),
      new Color(0.4f, 0.9f, 0.4f), new Color(0.35f, 0.65f, 1f)
    };

    private const float SidewalkY = -1.5f;
    private const float Range_ = 38f; // ra khoi x = +-38 thi vong lai dau kia

    private class Mover
    {
      public Transform Root, Body, LeftLeg, RightLeg;
      public float Speed, Phase;
      public bool IsPerson;
      public WalkAnimator Walker;
    }

    private readonly List<Mover> _movers = new List<Mover>();
    private readonly List<Renderer> _bulbs = new List<Renderer>();
    private MaterialPropertyBlock _block;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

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
          Debug.LogWarning("StreetLife: FoodTruckEnvironment was not built, disabling.");
          enabled = false;
          yield break;
        }
        yield return null;
      }

      var root = env.OrderSlot.root;
      if (_enableCars) SetupCars(root.Find("Outdoor"));
      if (_enablePeople) SetupPeople(root, env);
      if (_enableLights) SetupBulbs(root.Find("Interior"));
    }

    private void SetupCars(Transform outdoor)
    {
      if (outdoor == null) return;

      var originals = new List<Transform>();
      foreach (Transform child in outdoor)
      {
        if (child.name.StartsWith("Car", StringComparison.OrdinalIgnoreCase)) originals.Add(child);
      }
      if (originals.Count == 0)
      {
        Debug.LogWarning("StreetLife: no car models found (check Environment Models > Cars).");
        return;
      }
      originals.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

      // Tao du ban sao TRUOC khi xoay, de ban sao nao cung bat dau tu huong goc
      var total = _carsPerLane * 2;
      var cars = new Transform[total];
      for (var i = 0; i < total; i++)
      {
        cars[i] = i < originals.Count
          ? originals[i]
          : Instantiate(originals[i % originals.Count].gameObject, outdoor).transform;
      }
      for (var i = total; i < originals.Count; i++) originals[i].gameObject.SetActive(false);

      var spacing = 2f * Range_ / _carsPerLane;
      for (var i = 0; i < total; i++)
      {
        var near = i % 2 == 0;
        var source = i % originals.Count;
        var fix = _carYawFix != null && source < _carYawFix.Length ? _carYawFix[source] : 0f;
        var car = cars[i];
        // Viet Nam chay ben phai: lan gan sang phai, lan xa sang trai
        car.localRotation = Quaternion.Euler(0f, fix + (near ? 0f : 180f), 0f);
        car.localPosition = new Vector3(-Range_ + spacing * (i / 2) + (near ? 0f : spacing * 0.5f),
          -1.7f, near ? _nearLaneZ : _farLaneZ);
        _movers.Add(new Mover { Root = car, Speed = near ? _nearLaneSpeed : -_farLaneSpeed });
      }
    }

    private void SetupPeople(Transform root, FoodTruckEnvironment env)
    {
      if (_peoplePerLane == 0) return;

      // Chua gan model rieng thi muon model khach hang
      if (_peopleModels == null || _peopleModels.Length == 0)
      {
        var builder = GetComponent<BurgerSceneBuilder>();
        if (builder != null) _peopleModels = builder.CustomerPrefabs;
      }

      var group = new GameObject("StreetLife").transform;
      group.SetParent(root, false);

      var index = 0;
      var spacing = 2f * Range_ / _peoplePerLane;
      for (var lane = 0; lane < _walkLaneZ.Length; lane++)
      {
        var speed = _walkLaneSpeed != null && lane < _walkLaneSpeed.Length ? _walkLaneSpeed[lane] : 1.5f;
        var offset = Random.Range(0f, spacing);
        for (var n = 0; n < _peoplePerLane; n++, index++)
        {
          var holder = new GameObject("Pedestrian " + index).transform;
          holder.SetParent(group, false);
          var body = new GameObject("Body").transform;
          body.SetParent(holder, false);

          var mover = new Mover
          {
            Root = holder, Body = body, Speed = speed,
            Phase = Random.Range(0f, 6f), IsPerson = true
          };
          if (!TryBuildModel(body, index, mover)) BuildBlocks(mover, env, index);

          var x = -Range_ + Mathf.Repeat(offset + spacing * n, 2f * Range_);
          holder.localPosition = new Vector3(x, SidewalkY, _walkLaneZ[lane]);
          holder.localRotation = Quaternion.Euler(0f, (speed >= 0f ? 90f : -90f) + _personYawFix, 0f);
          _movers.Add(mover);
        }
      }
    }

    private bool TryBuildModel(Transform body, int index, Mover mover)
    {
      if (_peopleModels == null || _peopleModels.Length == 0) return false;
      var prefab = _peopleModels[index % _peopleModels.Length];
      if (prefab == null) return false;

      // Luc nay holder van o goc toa do, chua xoay, nen bounds do duoc la kich thuoc that
      var model = Instantiate(prefab, body, false).transform;
      model.localPosition = Vector3.zero;
      foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);

      if (!TryBounds(model, out var bounds) || bounds.size.y < 1e-5f)
      {
        Destroy(model.gameObject);
        return false;
      }
      model.localScale *= _personHeight / bounds.size.y;
      TryBounds(model, out bounds);
      model.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) - body.position;

      foreach (var r in model.GetComponentsInChildren<Renderer>())
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

      // Di bo that. Model nguoi di duong nhin ve +z (khong xoay them), holder xoay theo huong di.
      // Body da tu nhun + nghieng trai/phai (Update) nen o day chi can nghieng ve phia truoc 5 do, khong lac them.
      mover.Walker = model.gameObject.AddComponent<WalkAnimator>();
      mover.Walker.Initialize(model, body, prefab.name, 5f, 0f, false);
      mover.Walker.Walking = true;
      mover.Walker.Speed = Mathf.Abs(mover.Speed);
      return true;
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

    private void BuildBlocks(Mover mover, FoodTruckEnvironment env, int index)
    {
      var shirts = new[]
      {
        new Color(0.25f, 0.5f, 0.75f), new Color(0.9f, 0.45f, 0.3f),
        new Color(0.35f, 0.65f, 0.45f), new Color(0.9f, 0.75f, 0.3f)
      };
      var shirt = env.SharedMaterial(shirts[index % shirts.Length], 0.2f);
      var skin = env.SharedMaterial(new Color(0.92f, 0.7f, 0.54f), 0.2f);
      var pants = env.SharedMaterial(new Color(0.2f, 0.22f, 0.28f), 0.2f);
      var s = _personHeight / 3.2f;

      Part(PrimitiveType.Cube, mover.Body, new Vector3(0f, 1.9f, 0f) * s, new Vector3(0.75f, 1.2f, 0.42f) * s, shirt);
      Part(PrimitiveType.Sphere, mover.Body, new Vector3(0f, 2.85f, 0f) * s, Vector3.one * 0.7f * s, skin);
      mover.LeftLeg = Leg(mover.Body, -0.2f, s, pants);
      mover.RightLeg = Leg(mover.Body, 0.2f, s, pants);
    }

    private static Transform Leg(Transform body, float x, float s, Material material)
    {
      var hip = new GameObject("Hip").transform;
      hip.SetParent(body, false);
      hip.localPosition = new Vector3(x, 1.3f, 0f) * s;
      Part(PrimitiveType.Cube, hip, new Vector3(0f, -0.65f, 0f) * s, new Vector3(0.28f, 1.3f, 0.32f) * s, material);
      return hip;
    }

    private static void Part(PrimitiveType type, Transform parent, Vector3 position, Vector3 size, Material material)
    {
      var go = GameObject.CreatePrimitive(type);
      var collider = go.GetComponent<Collider>();
      if (collider != null) Destroy(collider);
      go.transform.SetParent(parent, false);
      go.transform.localPosition = position;
      go.transform.localScale = size;
      var r = go.GetComponent<Renderer>();
      r.sharedMaterial = material;
      r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private void SetupBulbs(Transform interior)
    {
      if (interior == null) return;
      foreach (Transform child in interior)
      {
        if (child.name != "Bulb") continue;
        var r = child.GetComponent<Renderer>();
        if (r != null) _bulbs.Add(r);
      }
      _bulbs.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
    }

    private void Update()
    {
      var dt = Time.deltaTime;
      var t = Time.time;

      for (var i = 0; i < _movers.Count; i++)
      {
        var m = _movers[i];
        if (m.Root == null) continue;

        var p = m.Root.localPosition;
        p.x += m.Speed * dt;
        if (p.x > Range_) p.x -= 2f * Range_;
        else if (p.x < -Range_) p.x += 2f * Range_;
        m.Root.localPosition = p;

        if (!m.IsPerson) continue;
        var step = Mathf.Sin(t * 7f + m.Phase);
        m.Body.localPosition = new Vector3(0f, Mathf.Abs(step) * 0.08f, 0f);
        m.Body.localRotation = Quaternion.Euler(0f, 0f, step * 3f);
        if (m.LeftLeg != null)
        {
          m.LeftLeg.localRotation = Quaternion.Euler(step * 28f, 0f, 0f);
          m.RightLeg.localRotation = Quaternion.Euler(-step * 28f, 0f, 0f);
        }
      }

      if (_bulbColors == null || _bulbColors.Length == 0) return;
      for (var i = 0; i < _bulbs.Count; i++)
      {
        var r = _bulbs[i];
        if (r == null) continue;

        // Moi bong lech pha mot chut => anh sang "chay" doc theo day
        var k = 0.5f + 0.5f * Mathf.Sin(t * _blinkSpeed - i * 1.2f);
        k *= k;
        var color = _bulbColors[i % _bulbColors.Length];
        r.GetPropertyBlock(_block);
        _block.SetColor(BaseColorId, color * Mathf.Lerp(_dimLevel, 1f, k));
        _block.SetColor(EmissionId, color * (_glow * k));
        r.SetPropertyBlock(_block);
      }
    }
  }
}