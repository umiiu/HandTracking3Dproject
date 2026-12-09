using System.Collections.Generic;
using HandTrackingProject.Gestures;
using HandTrackingProject.Interaction;
using HandTrackingProject.Processing;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Dung can bep nhin nghieng xuong ban khi bam Play: camera, ban, tuong + ke, 6 hop nguyen lieu, thot + dia, chuong.
  // Dat tren cung GameObject voi LandmarkProcessor, GestureDetector, OrderManager, GameHUD.
  // Toa do: mat ban la y = 0; x sang phai; z ra xa camera.
  //
  // Camera TU CAN KHUNG: tinh khoang cach va do cao sao cho thay du (dia, chuong, hang hop, ke tren tuong)
  // voi moi ti le man hinh (16:9, 20:9...). Tu tinh lai khi doi ti le man hinh hoac khi sua so trong Inspector.
  public class BurgerSceneBuilder : MonoBehaviour
  {
    [Tooltip("Keo DebugMat (Assets/_Project/Materials) vao day, neu khong ban build se bi mau hong.")]
    [SerializeField] private Material _material;

    [Header("Camera (tu can khung)")]
    [Tooltip("Goc cui xuong (do). Lon = nhin tu tren xuong nhieu hon.")]
    [SerializeField] private float _pitchDegrees = 36f;
    [Tooltip("Vi tri doc cua canh: 0 = day len sat tren, 1 = day xuong sat duoi. Giam de thay ro tay o phia tren.")]
    [Range(0f, 1f)] [SerializeField] private float _verticalPlacement = 0.5f;
    [Tooltip("Chua bao nhieu chieu ngang man hinh cho canh (0.95 = chua 5% le moi ben).")]
    [Range(0.5f, 1f)] [SerializeField] private float _fitHorizontal = 0.95f;
    [Tooltip("Gioi han tren cua canh (1 = sat mep tren man hinh). De thap hon de chua cho thanh thong tin.")]
    [Range(0.3f, 1f)] [SerializeField] private float _fitTop = 0.9f;
    [Tooltip("Gioi han duoi cua canh (1 = sat mep duoi man hinh).")]
    [Range(0.3f, 1f)] [SerializeField] private float _fitBottom = 0.96f;

    [Header("Bo cuc tren ban")]
    [SerializeField] private float _itemWidth = 0.9f;
    [Tooltip("Khoang cach tam giua 2 hop nguyen lieu.")]
    [SerializeField] private float _binPitch = 1.3f;
    [Tooltip("Vi tri hang hop theo chieu xa/gan (z). Lon = hang hop o xa hon, cach thot nhieu hon.")]
    [SerializeField] private float _binRowPositionZ = 1.7f;
    [SerializeField] private float _plateSize = 1.9f;
    [SerializeField] private float _boardZ = -0.6f;
    [Tooltip("Do cao vat bay len khi cam. Phai cao hon chong burger.")]
    [SerializeField] private float _carryHeight = 1.1f;

    [Header("Tuong va ke")]
    [Tooltip("Do cao tang ke thap nhat.")]
    [SerializeField] private float _shelfBaseHeight = 1.9f;
    [Tooltip("Khoang cach doc giua 2 tang ke.")]
    [SerializeField] private float _shelfSpacing = 1.4f;

    [Header("Chuong giao don (cham tay vao la keu)")]
    [Tooltip("Vi tri chuong tren ban (X ngang, Y = xa gan theo truc z). De trong tam voi cua tay.")]
    [SerializeField] private Vector2 _bellPosition = new Vector2(2.4f, -0.2f);
    [SerializeField] private float _bellWidth = 0.8f;

    [Header("Model 3D (de trong = khoi mau tam). Keo file .glb da import vao o 'Prefab'.")]
    [SerializeField] private ModelSlot _plateModel = new ModelSlot();
    [SerializeField] private ModelSlot _bellModel = new ModelSlot();
    [SerializeField] private ModelSlot _bottomBunModel = new ModelSlot();
    [SerializeField] private ModelSlot _pattyModel = new ModelSlot();
    [SerializeField] private ModelSlot _cheeseModel = new ModelSlot();
    [SerializeField] private ModelSlot _lettuceModel = new ModelSlot();
    [SerializeField] private ModelSlot _tomatoModel = new ModelSlot();
    [SerializeField] private ModelSlot _topBunModel = new ModelSlot();

    private const float BoardTop = 0.08f;       // mat tren thot
    private const float BinFloor = 0.1f;        // mat tren day hop
    private const float BinDepth = 0.9f;
    private const float WallZ = 3.7f;           // tuong sau
    private const float ShelfZ = 3.4f;          // ke nam sat tuong sau
    private const float FitSideMargin = 0.5f;   // le ben ngoai hang hop / chuong khi can khung

    private struct Recipe
    {
      public IngredientType Type;
      public float Thickness;
      public Color Color;
      public Recipe(IngredientType type, float thickness, Color color)
      {
        Type = type; Thickness = thickness; Color = color;
      }
    }

    // Thu tu tu TRAI sang PHAI tren hang hop
    private static readonly Recipe[] Bins =
    {
      new Recipe(IngredientType.BottomBun, 0.16f, new Color(0.87f, 0.62f, 0.28f)),
      new Recipe(IngredientType.Patty,     0.13f, new Color(0.33f, 0.16f, 0.08f)),
      new Recipe(IngredientType.Cheese,    0.08f, new Color(1.00f, 0.80f, 0.10f)),
      new Recipe(IngredientType.Lettuce,   0.06f, new Color(0.30f, 0.75f, 0.20f)),
      new Recipe(IngredientType.Tomato,    0.06f, new Color(0.85f, 0.15f, 0.10f)),
      new Recipe(IngredientType.TopBun,    0.18f, new Color(0.95f, 0.70f, 0.32f)),
    };

    // Du lieu can khung camera: cap phat mot lan, dung lai moi lan tinh
    private Camera _camera;
    private Vector3[] _fitPoints;
    private Vector3[] _fitLocal;
    private float _fittedAspect = -1f;

    private void Start()
    {
      var processor = GetComponent<LandmarkProcessor>();
      if (processor == null || processor.ViewCamera == null)
      {
        Debug.LogError("BurgerSceneBuilder needs LandmarkProcessor on the same GameObject.");
        return;
      }
      if (_material == null)
      {
        Debug.LogError("BurgerSceneBuilder: Material is not assigned.");
        return;
      }

      var field = GetComponent<PlayField>();
      if (field == null) field = gameObject.AddComponent<PlayField>();
      field.Configure(0f, _carryHeight);

      _camera = processor.ViewCamera;
      BuildFitPoints();
      FitCamera();
      SetupLight();
      BuildKitchen();
      CreatePlate();

      for (var i = 0; i < Bins.Length; i++)
      {
        CreateBin(Bins[i], (i - (Bins.Length - 1) * 0.5f) * _binPitch);
      }

      CreateBell(processor, field);
    }

    // Tinh lai camera khi doi ti le man hinh (xoay dien thoai, doi cua so) hoac khi sua so trong Inspector luc Play
    private void Update()
    {
      if (_camera == null || _fitPoints == null) return;
      if (Mathf.Abs(_camera.aspect - _fittedAspect) > 0.005f) FitCamera();
    }

    private void OnValidate()
    {
      _fittedAspect = -1f; // bao Update tinh lai camera o frame sau
      if (_fitPoints != null) BuildFitPoints();
    }

    // Cac diem BAT BUOC phai nam trong khung hinh: goc truoc thot, goc hang hop, ke tren tuong, o hai ben.
    private void BuildFitPoints()
    {
      var binsHalfWidth = Bins.Length * _binPitch * 0.5f;
      var halfWidth = Mathf.Max(binsHalfWidth, _bellPosition.x + _bellWidth) + FitSideMargin;
      var boardFrontZ = _boardZ - (_plateSize + 0.7f) * 0.5f - 0.1f;
      var binBackZ = _binRowPositionZ + BinDepth * 0.5f + 0.1f;
      var shelfTopY = _shelfBaseHeight + 0.4f;

      if (_fitPoints == null)
      {
        _fitPoints = new Vector3[6];
        _fitLocal = new Vector3[6];
      }
      var index = 0;
      for (var side = -1; side <= 1; side += 2)
      {
        _fitPoints[index++] = new Vector3(side * halfWidth, 0f, boardFrontZ);
        _fitPoints[index++] = new Vector3(side * halfWidth, 0.7f, binBackZ);
        _fitPoints[index++] = new Vector3(side * halfWidth, shelfTopY, ShelfZ);
      }
    }

    // Tim khoang cach nho nhat sao cho moi diem nam trong khung, roi dat camera.
    // Camera nhin theo huong pitch co dinh, doi xung quanh tam cac diem; do cao dieu chinh bang _verticalPlacement.
    private void FitCamera()
    {
      if (_camera == null || _fitPoints == null) return;
      _fittedAspect = _camera.aspect;

      var aspect = Mathf.Max(_camera.aspect, 0.5f);
      var tanHalf = Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
      var rotation = Quaternion.Euler(_pitchDegrees, 0f, 0f);
      var right = rotation * Vector3.right;
      var up = rotation * Vector3.up;
      var forward = rotation * Vector3.forward;

      var pivot = Vector3.zero;
      for (var i = 0; i < _fitPoints.Length; i++) pivot += _fitPoints[i];
      pivot /= _fitPoints.Length;

      // Toa do cac diem trong he truc cua camera, goc tai tam
      for (var i = 0; i < _fitPoints.Length; i++)
      {
        var v = _fitPoints[i] - pivot;
        _fitLocal[i] = new Vector3(Vector3.Dot(v, right), Vector3.Dot(v, up), Vector3.Dot(v, forward));
      }

      // Tim kiem nhi phan: d cang lon cang de vua khung
      var low = 1f;
      var high = 200f;
      for (var iteration = 0; iteration < 40; iteration++)
      {
        var mid = (low + high) * 0.5f;
        if (TryFit(mid, tanHalf, aspect, out _)) high = mid;
        else low = mid;
      }

      if (!TryFit(high, tanHalf, aspect, out var shift))
      {
        Debug.LogWarning("BurgerSceneBuilder: khong can khung duoc camera, giu vi tri hien tai.");
        return;
      }

      _camera.transform.rotation = rotation;
      _camera.transform.position = pivot + up * shift - forward * high;
    }

    // Voi khoang cach d: co ton tai do dich doc (shift) de moi diem nam trong khung khong?
    private bool TryFit(float distance, float tanHalf, float aspect, out float shift)
    {
      shift = 0f;
      var lower = float.NegativeInfinity;
      var upper = float.PositiveInfinity;

      for (var i = 0; i < _fitLocal.Length; i++)
      {
        var p = _fitLocal[i];
        var depth = p.z + distance;
        if (depth < 0.5f) return false; // diem nam sau lung / sat camera
        if (Mathf.Abs(p.x) > _fitHorizontal * depth * tanHalf * aspect) return false;

        lower = Mathf.Max(lower, p.y - tanHalf * _fitTop * depth);
        upper = Mathf.Min(upper, p.y + tanHalf * _fitBottom * depth);
      }

      if (lower > upper) return false;
      shift = Mathf.Lerp(lower, upper, _verticalPlacement);
      return true;
    }

    private static void SetupLight()
    {
      foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
      {
        if (light.type != LightType.Directional) continue;
        light.transform.rotation = Quaternion.Euler(55f, -25f, 0f);
        light.shadowStrength = 0.55f;
        break;
      }
    }

    // Mat ban, tuong sau, 2 tang ke co do vat (chi de trang tri, khong do bong, khong va cham)
    private void BuildKitchen()
    {
      Box("Counter", new Vector3(0f, -0.4f, -0.7f), new Vector3(40f, 0.8f, 8.6f), new Color(0.66f, 0.68f, 0.72f), true);
      Box("BackWall", new Vector3(0f, 3f, WallZ), new Vector3(40f, 6.4f, 0.2f), new Color(0.95f, 0.83f, 0.62f), false);
      Box("Backsplash", new Vector3(0f, 0.9f, WallZ - 0.12f), new Vector3(40f, 1.8f, 0.05f), new Color(0.86f, 0.88f, 0.9f), false);

      var shelfColor = new Color(0.52f, 0.55f, 0.62f);
      var bottle = new Color[] { new Color(0.85f, 0.15f, 0.12f), new Color(1f, 0.8f, 0.15f), Color.white };
      var crate = new Color[] { new Color(0.6f, 0.4f, 0.22f), new Color(0.25f, 0.45f, 0.8f) };
      for (var row = 0; row < 2; row++)
      {
        var shelfY = _shelfBaseHeight + row * _shelfSpacing;
        Box("Shelf" + row, new Vector3(0f, shelfY, ShelfZ), new Vector3(30f, 0.08f, 0.8f), shelfColor, false);
        for (var i = 0; i < 16; i++)
        {
          var x = -7.5f + i * 1.0f + (row * 0.5f);
          if (i % 3 == 2)
            Box("Crate", new Vector3(x, shelfY + 0.3f, ShelfZ), new Vector3(0.75f, 0.5f, 0.55f), crate[(i + row) % 2], false);
          else
            Box("Bottle", new Vector3(x, shelfY + 0.27f, ShelfZ), new Vector3(0.22f, 0.46f, 0.22f), bottle[(i + row) % 3], false, PrimitiveType.Cylinder);
        }
      }
    }

    private static bool Has(ModelSlot slot) => slot != null && slot.HasModel;

    private ModelSlot ModelFor(IngredientType type)
    {
      switch (type)
      {
        case IngredientType.BottomBun: return _bottomBunModel;
        case IngredientType.Patty: return _pattyModel;
        case IngredientType.Cheese: return _cheeseModel;
        case IngredientType.Lettuce: return _lettuceModel;
        case IngredientType.Tomato: return _tomatoModel;
        default: return _topBunModel;
      }
    }

    // Thot go + cai dia nam tren thot
    private void CreatePlate()
    {
      Box("Board", new Vector3(0f, BoardTop * 0.5f, _boardZ),
        new Vector3(_plateSize + 0.9f, BoardTop, _plateSize + 0.7f), new Color(0.78f, 0.58f, 0.36f), true);

      GameObject plate = null;
      if (Has(_plateModel))
      {
        var root = new GameObject("Plate");
        var visual = ModelFit.Fit(_plateModel, root.transform, _plateSize, out var size);
        if (visual != null)
        {
          root.transform.position = new Vector3(0f, BoardTop + size.y * 0.5f, _boardZ);
          root.AddComponent<BoxCollider>().size = size;
          plate = root;
        }
        else
        {
          Destroy(root);
        }
      }

      if (plate == null)
      {
        plate = Box("Plate", new Vector3(0f, BoardTop + 0.05f, _boardZ),
          new Vector3(_plateSize, 0.1f, _plateSize), Color.white, true);
      }
      plate.AddComponent<BurgerPlate>();
    }

    // Mot hop chua kieu khay inox: day co va cham, thanh hop chi de nhin (keo vat ra ngang khong bi ket)
    private void CreateBin(Recipe recipe, float x)
    {
      var width = _binPitch - 0.12f;
      var steel = new Color(0.14f, 0.15f, 0.18f);
      var z = _binRowPositionZ;

      Box("BinFloor " + recipe.Type, new Vector3(x, BinFloor * 0.5f, z), new Vector3(width, BinFloor, BinDepth), steel, true);
      Box("BinBack", new Vector3(x, BinFloor + 0.275f, z + BinDepth * 0.5f), new Vector3(width, 0.55f, 0.06f), steel, false);
      Box("BinFront", new Vector3(x, BinFloor + 0.14f, z - BinDepth * 0.5f), new Vector3(width, 0.28f, 0.06f), steel, false);
      Box("BinLeft", new Vector3(x - width * 0.5f, BinFloor + 0.275f, z), new Vector3(0.06f, 0.55f, BinDepth), steel, false);
      Box("BinRight", new Vector3(x + width * 0.5f, BinFloor + 0.275f, z), new Vector3(0.06f, 0.55f, BinDepth), steel, false);

      var go = new GameObject("Spawner " + recipe.Type);
      go.transform.position = new Vector3(x, BinFloor + recipe.Thickness * 0.5f + 0.05f, z);

      var spawner = go.AddComponent<IngredientSpawner>();
      spawner.Configure(recipe.Type, _material, recipe.Color,
        new Vector3(_itemWidth, recipe.Thickness, _itemWidth), ModelFor(recipe.Type), BinFloor);
    }

    // Cai chuong tren ban: cham tay vao la giao (hoac choi lai khi het mang)
    private void CreateBell(LandmarkProcessor processor, PlayField field)
    {
      var gestures = GetComponent<GestureDetector>();
      if (gestures == null)
      {
        Debug.LogError("BurgerSceneBuilder: GestureDetector not found on the same GameObject. Bell not created.");
        return;
      }

      var root = new GameObject("Bell");
      root.transform.position = new Vector3(_bellPosition.x, _bellWidth * 0.4f, _bellPosition.y);

      var normal = new Color(1f, 0.78f, 0.15f);
      var hover = new Color(1f, 0.95f, 0.5f);
      var tint = new List<Renderer>();

      var visual = Has(_bellModel) ? ModelFit.Fit(_bellModel, root.transform, _bellWidth, out _) : null;
      if (visual == null)
      {
        visual = new GameObject("Visual").transform;
        visual.SetParent(root.transform, false);
        visual.localScale = Vector3.one * _bellWidth;
        tint.Add(Part(PrimitiveType.Sphere, visual, new Vector3(0f, 0.05f, 0f), new Vector3(0.8f, 0.55f, 0.8f), normal));
        tint.Add(Part(PrimitiveType.Sphere, visual, new Vector3(0f, 0.38f, 0f), Vector3.one * 0.16f, normal));
        Part(PrimitiveType.Cylinder, visual, new Vector3(0f, -0.2f, 0f), new Vector3(1f, 0.04f, 1f),
          new Color(0.45f, 0.28f, 0.12f));
      }

      var button = root.AddComponent<TouchButton>();
      button.Initialize(processor, gestures, field, visual, tint.ToArray(), normal, hover);

      var orders = GetComponent<OrderManager>();
      if (orders != null) button.Pressed += orders.OnBellPressed;
      else Debug.LogWarning("BurgerSceneBuilder: OrderManager not found on this GameObject. The bell will do nothing.");

      var hud = GetComponent<GameHUD>();
      if (hud != null) hud.SetBell(button, processor.ViewCamera);
    }

    private Renderer Part(PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 localScale, Color color)
    {
      var part = GameObject.CreatePrimitive(type);
      part.transform.SetParent(parent, false);
      part.transform.localPosition = localPosition;
      part.transform.localScale = localScale;
      Destroy(part.GetComponent<Collider>());

      var partRenderer = part.GetComponent<Renderer>();
      partRenderer.sharedMaterial = _material;
      partRenderer.material.color = color;
      return partRenderer;
    }

    // Hop/tru dat o toa do the gioi. solid = co va cham (do roi vao); trang tri thi khong va cham va khong do bong.
    private GameObject Box(string boxName, Vector3 center, Vector3 size, Color color, bool solid,
      PrimitiveType type = PrimitiveType.Cube)
    {
      var box = GameObject.CreatePrimitive(type);
      box.name = boxName;
      box.transform.position = center;
      box.transform.localScale = size;

      var boxRenderer = box.GetComponent<Renderer>();
      boxRenderer.sharedMaterial = _material;
      boxRenderer.material.color = color;
      if (!solid)
      {
        Destroy(box.GetComponent<Collider>());
        boxRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      }
      return box;
    }
  }
}