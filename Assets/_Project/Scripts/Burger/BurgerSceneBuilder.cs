using System.Collections.Generic;
using HandTrackingProject.Gestures;
using HandTrackingProject.Interaction;
using HandTrackingProject.Processing;
using UnityEngine;
using UnityEngine.Serialization;

namespace HandTrackingProject.Burger
{
  // Dung can bep food truck nhin nghieng xuong ban khi bam Play: camera, ban, san, 6 khay nguyen lieu, dia, chuong, bep nuong.
  // Khong gian truck ben ngoai (tuong, cua so, mai che, duong, cay...) do FoodTruckEnvironment dung.
  // Co the gan model 3D (khay, hop burger, chuong...) va texture be mat (tuong, ban, ...). De trong = khoi mau tam.
  // Dat tren cung GameObject voi LandmarkProcessor, GestureDetector, OrderManager, GameHUD.
  // Toa do: mat ban la y = 0; x sang phai; z ra xa camera.
  //
  // Camera TU CAN KHUNG: tinh khoang cach va do cao sao cho thay du (dia, chuong, hang hop, mep tren bang hieu,
  // dau khach hang) voi moi ti le man hinh (16:9, 20:9...). Tu tinh lai khi doi ti le man hinh hoac khi sua so trong Inspector.
  public class BurgerSceneBuilder : MonoBehaviour
  {
    [Tooltip("Keo DebugMat (Assets/_Project/Materials) vao day, neu khong ban build se bi mau hong.")]
    [SerializeField] private Material _material;
    [Tooltip("Font cho chu tren bang hieu (keo LilitaOne-Regular vao). De trong = font mac dinh cua Unity.")]
    [SerializeField] private Font _signFont;

    [Header("Camera (tu can khung)")]
    [Tooltip("Goc cui xuong (do). Lon = nhin tu tren xuong nhieu hon.")]
    [SerializeField] private float _cameraPitch = 22f;
    [Tooltip("Vi tri doc cua canh: 0 = day len sat tren, 1 = day xuong sat duoi. Giam de thay ro tay o phia tren.")]
    [Range(0f, 1f)] [SerializeField] private float _framePlacement = 0.5f;
    [Tooltip("Chua bao nhieu chieu ngang man hinh cho canh (0.95 = chua 5% le moi ben).")]
    [Range(0.5f, 1f)] [SerializeField] private float _fitHorizontal = 0.95f;
    [Tooltip("Gioi han tren cua canh (1 = sat mep tren man hinh). De thap hon de chua cho thanh thong tin.")]
    [Range(0.3f, 1f)] [SerializeField] private float _fitTopEdge = 0.98f;
    [Tooltip("Gioi han duoi cua canh (1 = sat mep duoi man hinh).")]
    [Range(0.3f, 1f)] [SerializeField] private float _fitBottom = 0.96f;
    [Tooltip("Do cao (y) tren tuong cua so phai nam trong khung (mep tren bang hieu khoang 4.1). Giam = camera zoom gan hon.")]
    [SerializeField] private float _viewTopHeight = 4.1f;

    [Header("Bo cuc tren ban")]
    [SerializeField] private float _itemWidth = 0.9f;
    [Tooltip("Khoang cach tam giua 2 hop nguyen lieu.")]
    [SerializeField] private float _binPitch = 1.3f;
    [Tooltip("Vi tri hang hop theo chieu xa/gan (z). Lon = hang hop o xa hon, cach dia nhieu hon.")]
    [SerializeField] private float _binRowPositionZ = 1.7f;
    [Tooltip("Chieu sau (xa/gan) cua moi khay. Khay model se duoc keo gian cho vua be sau nay.")]
    [SerializeField] private float _binDepth = 1f;
    [SerializeField] private float _plateSize = 1.9f;
    [Tooltip("Vi tri dia theo chieu xa/gan (z).")]
    [FormerlySerializedAs("_boardZ")]
    [SerializeField] private float _plateZ = -0.6f;
    [Tooltip("Do cao vat bay len khi cam. Phai cao hon chong burger.")]
    [SerializeField] private float _carryHeight = 1.1f;

    [Header("Ban va san")]
    [Tooltip("Be ngang mat ban. Nho hon thi de lo gach san hai ben; phai lon hon hang khay va chuong.")]
    [SerializeField] private float _counterWidth = 11f;

    [Header("Hop burger (chi de trang tri, sau nay dung de giao don)")]
    [Tooltip("Vi tri hop tren ban (X ngang, Y = xa gan theo truc z). Chi dung khi da gan model hop.")]
    [SerializeField] private Vector2 _burgerBoxPosition = new Vector2(-2.7f, -0.3f);
    [SerializeField] private float _burgerBoxWidth = 1.3f;

    [Header("Chuong giao don (cham tay vao la keu)")]
    [Tooltip("Vi tri chuong tren ban (X ngang, Y = xa gan theo truc z). De trong tam voi cua tay.")]
    [SerializeField] private Vector2 _bellPosition = new Vector2(2.4f, -0.2f);
    [SerializeField] private float _bellWidth = 0.8f;

    [Header("Texture be mat (de trong = mau tron). Keo file _Color va _NormalGL vao.")]
    [Tooltip("Tuong truck (Tiles011). De TRONG de giu mau son cam thuong hieu.")]
    [SerializeField] private SurfaceSlot _wallSurface = new SurfaceSlot
      { Tint = new Color(1f, 0.9f, 0.74f), UnitSize = 5f, Smoothness = 0.3f };
    [Tooltip("Gach lot san (Tiles111). San nam duoi mat ban, lo ra hai ben ban.")]
    [SerializeField] private SurfaceSlot _floorSurface = new SurfaceSlot
      { Tint = Color.white, UnitSize = 3f, Smoothness = 0.4f };
    [Tooltip("Mat ban (Metal009).")]
    [SerializeField] private SurfaceSlot _counterSurface = new SurfaceSlot
      { Tint = new Color(0.9f, 0.92f, 0.95f), UnitSize = 3f, Smoothness = 0.4f, Metallic = 0.1f };

    [Header("Model 3D (de trong = khoi mau tam). Keo file .glb da import vao o 'Prefab'.")]
    [Tooltip("Khay dung nguyen lieu (food_warming_tray). Xoay Y = 90 de khay nam ngang.")]
    [SerializeField] private ModelSlot _trayModel = new ModelSlot { Rotation = new Vector3(0f, 90f, 0f) };
    [Tooltip("Do cao day khay / tong chieu cao khay. 0.26 cho model food_warming_tray; doi neu doi model khay khac.")]
    [Range(0f, 0.6f)] [SerializeField] private float _trayFloorFraction = 0.26f;
    [SerializeField] private ModelSlot _burgerBoxModel = new ModelSlot();
    [SerializeField] private ModelSlot _plateModel = new ModelSlot();
    [SerializeField] private ModelSlot _bellModel = new ModelSlot();
    [SerializeField] private ModelSlot _bottomBunModel = new ModelSlot();
    [SerializeField] private ModelSlot _pattyModel = new ModelSlot();
    [SerializeField] private ModelSlot _cheeseModel = new ModelSlot();
    [SerializeField] private ModelSlot _lettuceModel = new ModelSlot();
    [SerializeField] private ModelSlot _tomatoModel = new ModelSlot();
    [SerializeField] private ModelSlot _topBunModel = new ModelSlot();

    [Header("Model khach hang (de trong = khach ghep khoi)")]
    [Tooltip("Keo file model nhan vat (FBX/glb) vao. Them nhieu o de khach khac nhau.")]
    [SerializeField] private ModelSlot[] _customerModels = new ModelSlot[0];

    [Header("Model canh ben ngoai (de trong = khoi mau tam)")]
    [SerializeField] private EnvironmentModels _environmentModels = new EnvironmentModels();

    private const float FloorY = -0.8f;         // mat san (day mat ban)
    private const float CounterBackZ = -5f;     // mep ban phia nguoi choi
    private const float BinFloor = 0.1f;        // mat tren day khay
    private const int FitPointCount = 8;        // 4 diem moi ben x 2 ben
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

    // Khong gian truck ben ngoai; cac he thong khach hang o buoc sau se lay slot / khay phuc vu tu day
    public FoodTruckEnvironment TruckEnvironment { get; private set; }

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
      CreateBurgerBox();

      for (var i = 0; i < Bins.Length; i++)
      {
        CreateBin(Bins[i], (i - (Bins.Length - 1) * 0.5f) * _binPitch);
      }

      CreateBell(processor, field);
      CreateGrill(processor);
      CreateCustomers();

      // Banner loi camera (RETRY / OPEN SETTINGS) va nhac nen: tu them neu scene chua gan tay
      if (GetComponent<CameraStatusBanner>() == null)
        gameObject.AddComponent<CameraStatusBanner>().SetFont(_signFont);
      if (GetComponent<GameMusic>() == null) gameObject.AddComponent<GameMusic>();

      // Level + phan thuong (coins, banner len level, tong ket cuoi van)
      if (GetComponent<RewardSystem>() == null)
        gameObject.AddComponent<RewardSystem>().SetFont(_signFont);
    }

    // Khach hang: can OrderManager de biet khi nao bat dau / ket thuc don
    private void CreateCustomers()
    {
      var orders = GetComponent<OrderManager>();
      if (orders == null || TruckEnvironment == null || !TruckEnvironment.IsBuilt) return;

      var queue = GetComponent<CustomerQueueManager>();
      if (queue == null) queue = gameObject.AddComponent<CustomerQueueManager>();
      queue.Initialize(TruckEnvironment, orders, _customerModels, ModelFor);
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

    // Cac diem BAT BUOC phai nam trong khung hinh: mep truoc dia, goc hang hop, mep tren cua so + bang hieu, dau khach hang.
    private void BuildFitPoints()
    {
      var binsHalfWidth = Bins.Length * _binPitch * 0.5f;
      var halfWidth = Mathf.Max(binsHalfWidth, _bellPosition.x + _bellWidth) + FitSideMargin;
      var boardFrontZ = _plateZ - _plateSize * 0.5f - 0.15f; // mep truoc cua dia
      var binBackZ = _binRowPositionZ + _binDepth * 0.5f + 0.1f;

      // Cap phat (hoac cap phat lai neu sai kich thuoc, vd sau khi sua code luc dang Play)
      if (_fitPoints == null || _fitPoints.Length != FitPointCount || _fitLocal == null || _fitLocal.Length != FitPointCount)
      {
        _fitPoints = new Vector3[FitPointCount];
        _fitLocal = new Vector3[FitPointCount];
      }
      var index = 0;
      for (var side = -1; side <= 1; side += 2)
      {
        _fitPoints[index++] = new Vector3(side * halfWidth, 0f, boardFrontZ);
        _fitPoints[index++] = new Vector3(side * halfWidth, 0.7f, binBackZ);
        _fitPoints[index++] = new Vector3(side * halfWidth, _viewTopHeight, FoodTruckEnvironment.WallZ);
        // Dau khach hang o hai dau hang cho: khach luon nam trong khung o moi ti le man hinh
        _fitPoints[index++] = new Vector3(side * FoodTruckEnvironment.QueueHalfSpan,
          FoodTruckEnvironment.CustomerHeadY, FoodTruckEnvironment.CustomerZ);
      }
    }

    // Tim khoang cach nho nhat sao cho moi diem nam trong khung, roi dat camera.
    // Camera nhin theo huong pitch co dinh, doi xung quanh tam cac diem; do cao dieu chinh bang _framePlacement.
    private void FitCamera()
    {
      if (_camera == null || _fitPoints == null) return;
      _fittedAspect = _camera.aspect;

      var aspect = Mathf.Max(_camera.aspect, 0.5f);
      var tanHalf = Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
      var rotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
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

        lower = Mathf.Max(lower, p.y - tanHalf * _fitTopEdge * depth);
        upper = Mathf.Min(upper, p.y + tanHalf * _fitBottom * depth);
      }

      if (lower > upper) return false;
      shift = Mathf.Lerp(lower, upper, _framePlacement);
      return true;
    }

    // Anh nang ban ngay: huong nghieng + mau am nhe. Khong them den realtime nao.
    private static void SetupLight()
    {
      foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
      {
        if (light.type != LightType.Directional) continue;
        light.transform.rotation = Quaternion.Euler(55f, -25f, 0f);
        light.color = new Color(1f, 0.95f, 0.84f);
        light.shadowStrength = 0.55f;
        break;
      }
    }

    // San + mat ban (co va cham) la cua bep; phan con lai cua food truck do FoodTruckEnvironment dung.
    private void BuildKitchen()
    {
      // Co texture thi dung texture (kich thuoc be mat = kich thuoc mat nhin thay), khong thi dung mau tron
      // San nam duoi mat ban, hai ben ban se lo gach san. San co va cham de vat roi khong roi mai.
      var floorDepth = FoodTruckEnvironment.WallZ + 11.6f;                  // tu z = -11.6 den tuong truoc
      // Mat ban phai phu het be ngang man hinh: trong xe khong nhin thay san hai ben
      var counterWidth = Mathf.Max(_counterWidth, FoodTruckEnvironment.InteriorWidth);
      var counterDepth = FoodTruckEnvironment.WallZ - 0.1f - CounterBackZ;  // ban dung sat mat trong cua tuong
      Box("Floor", new Vector3(0f, FloorY - 0.05f, FoodTruckEnvironment.WallZ - floorDepth * 0.5f), new Vector3(60f, 0.1f, floorDepth), new Color(0.75f, 0.55f, 0.4f), true,
        PrimitiveType.Cube, _floorSurface.CreateMaterial(_material, 60f, floorDepth));
      Box("Counter", new Vector3(0f, -0.4f, CounterBackZ + counterDepth * 0.5f), new Vector3(counterWidth, 0.8f, counterDepth), new Color(0.66f, 0.68f, 0.72f), true,
        PrimitiveType.Cube, _counterSurface.CreateMaterial(_material, counterWidth, counterDepth));

      var environment = new GameObject("FoodTruckEnvironment");
      TruckEnvironment = environment.AddComponent<FoodTruckEnvironment>();
      TruckEnvironment.Build(_material, _signFont, _wallSurface, _plateZ, _plateSize, _environmentModels);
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

    // Cai dia nam thang tren mat ban (khong con thot)
    private void CreatePlate()
    {
      GameObject plate = null;
      if (Has(_plateModel))
      {
        var root = new GameObject("Plate");
        var visual = ModelFit.Fit(_plateModel, root.transform, _plateSize, out var size);
        if (visual != null)
        {
          root.transform.position = new Vector3(0f, size.y * 0.5f, _plateZ);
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
        plate = Box("Plate", new Vector3(0f, 0.05f, _plateZ),
          new Vector3(_plateSize, 0.1f, _plateSize), Color.white, true);
      }
      plate.AddComponent<BurgerPlate>();
    }

    // Hop burger dat canh dia, chi de trang tri (khong va cham)
    private void CreateBurgerBox()
    {
      if (!Has(_burgerBoxModel)) return;

      var root = new GameObject("BurgerBox");
      var visual = ModelFit.Fit(_burgerBoxModel, root.transform, _burgerBoxWidth, out var size);
      if (visual == null)
      {
        Destroy(root);
        return;
      }
      root.transform.position = new Vector3(_burgerBoxPosition.x, size.y * 0.5f, _burgerBoxPosition.y);
    }

    // Mot khay nguyen lieu: day co va cham (vat nam o day); thanh khay la model 3D, hoac khoi inox neu chua gan model.
    private void CreateBin(Recipe recipe, float x)
    {
      var width = _binPitch - 0.12f;
      var steel = new Color(0.14f, 0.15f, 0.18f);
      var z = _binRowPositionZ;

      var floor = Box("BinFloor " + recipe.Type, new Vector3(x, BinFloor * 0.5f, z), new Vector3(width, BinFloor, _binDepth), steel, true);
      if (CreateTrayModel(x, z))
      {
        floor.GetComponent<Renderer>().enabled = false; // model khay da co day, chi giu lai va cham
      }
      else
      {
        Box("BinBack", new Vector3(x, BinFloor + 0.275f, z + _binDepth * 0.5f), new Vector3(width, 0.55f, 0.06f), steel, false);
        Box("BinFront", new Vector3(x, BinFloor + 0.14f, z - _binDepth * 0.5f), new Vector3(width, 0.28f, 0.06f), steel, false);
        Box("BinLeft", new Vector3(x - width * 0.5f, BinFloor + 0.275f, z), new Vector3(0.06f, 0.55f, _binDepth), steel, false);
        Box("BinRight", new Vector3(x + width * 0.5f, BinFloor + 0.275f, z), new Vector3(0.06f, 0.55f, _binDepth), steel, false);
      }

      var go = new GameObject("Spawner " + recipe.Type);
      go.transform.position = new Vector3(x, BinFloor + recipe.Thickness * 0.5f + 0.05f, z);

      var spawner = go.AddComponent<IngredientSpawner>();
      spawner.Configure(recipe.Type, _material, recipe.Color,
        new Vector3(_itemWidth, recipe.Thickness, _itemWidth), ModelFor(recipe.Type), BinFloor);
    }

    // Khay model 3D: vua be ngang khay, keo gian cho vua be sau, ha xuong de mat day trong khay ngang BinFloor
    private bool CreateTrayModel(float x, float z)
    {
      if (!Has(_trayModel)) return false;

      var root = new GameObject("Tray");
      var visual = ModelFit.Fit(_trayModel, root.transform, _binPitch - 0.06f, out var size);
      if (visual == null)
      {
        Destroy(root);
        return false;
      }

      // Chi keo gian theo truc z (xa/gan). Model chi xoay boi goc 90 do nen khong bi meo.
      root.transform.localScale = new Vector3(1f, 1f, _binDepth / Mathf.Max(size.z, 0.01f));
      root.transform.position = new Vector3(x, BinFloor + size.y * (0.5f - _trayFloorFraction), z);
      return true;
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

      // Khu vuc phuc vu: bang tron dat duoi chuong (chi de trang tri, khong va cham, khong thuoc "visual"
      // nen khong bi phong to khi tay re vao).
      var pad = Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, -_bellWidth * 0.4f + 0.01f, 0f),
        new Vector3(_bellWidth * 2.2f, 0.01f, _bellWidth * 2.2f), new Color(0.85f, 0.2f, 0.15f));
      pad.name = "ServingPad";
      Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, -_bellWidth * 0.4f + 0.02f, 0f),
        new Vector3(_bellWidth * 1.7f, 0.01f, _bellWidth * 1.7f), new Color(1f, 0.85f, 0.3f)).name = "ServingPadInner";

      var button = root.AddComponent<TouchButton>();
      button.Initialize(processor, gestures, field, visual, tint.ToArray(), normal, hover);

      var orders = GetComponent<OrderManager>();
      // Am thanh dang ky TRUOC OrderManager de tieng chuong keu truoc tieng ket qua
      if (orders != null)
      {
        var audio = GetComponent<GameAudio>();
        if (audio == null) audio = gameObject.AddComponent<GameAudio>();
        audio.Initialize(orders, button);
      }

      if (orders != null) button.Pressed += orders.OnBellPressed;
      else Debug.LogWarning("BurgerSceneBuilder: OrderManager not found on this GameObject. The bell will do nothing.");

      var hud = GetComponent<GameHUD>();
      if (hud != null) hud.SetBell(button, processor.ViewCamera);
    }

    // Bep nuong: vung "nuong" nam tren mat vi nuong ma FoodTruckEnvironment da dung (co va cham)
    private void CreateGrill(LandmarkProcessor processor)
    {
      var go = new GameObject("GrillStation");
      go.transform.position = new Vector3(FoodTruckEnvironment.GrillX, FoodTruckEnvironment.GrillTopY,
        FoodTruckEnvironment.GrillZ);
      go.AddComponent<GrillStation>().Configure(processor.ViewCamera,
        new Vector2(FoodTruckEnvironment.GrillWidth, FoodTruckEnvironment.GrillDepth), _signFont);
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
      PrimitiveType type = PrimitiveType.Cube, Material materialOverride = null)
    {
      var box = GameObject.CreatePrimitive(type);
      box.name = boxName;
      box.transform.position = center;
      box.transform.localScale = size;

      var boxRenderer = box.GetComponent<Renderer>();
      if (materialOverride != null)
      {
        boxRenderer.sharedMaterial = materialOverride; // vat lieu co texture, mau da nam trong vat lieu
      }
      else
      {
        boxRenderer.sharedMaterial = _material;
        boxRenderer.material.color = color;
      }
      if (!solid)
      {
        Destroy(box.GetComponent<Collider>());
        boxRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      }
      return box;
    }
  }
}