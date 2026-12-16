using System.Collections.Generic;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Moi truong food truck ngoai troi: vo xe, cua so phuc vu, mai che, bang hieu, duong pho, cay, ban ghe, toa nha nen.
  // CHI TAO HINH + vai diem neo (anchor) cho he thong khach hang. Khong co logic game, khong biet gi ve hand tracking.
  // Dat tren cung GameObject voi BurgerSceneBuilder: builder se goi Build() thay cho BuildKitchen() cu.
  // Quy uoc toa do giu nguyen cua builder: mat ban y = 0, x sang phai, z ra xa nguoi choi.
  public class FoodTruckEnvironment : MonoBehaviour
  {
    [Header("Kich thuoc truck")]
    [Tooltip("Nua be ngang than xe (tinh tu giua).")]
    [SerializeField] private float _truckHalfWidth = 13f;
    [Tooltip("Nua be ngang cua so phuc vu. Khach dung o x = -3.2..3.2 phai nam trong khoang nay.")]
    [SerializeField] private float _windowHalfWidth = 7.7f;
    [Tooltip("Do cao mep tren cua so. Thanh ngang phia tren che mat canh phia ngoai: " +
             "cao hon = thay duoc nhieu duong pho/cay hon, thap hon = thay ro bang hieu hon.")]
    [SerializeField] private float _windowTop = 3.3f;
    [Tooltip("Do cao dinh tuong truoc (phan tren bang hieu).")]
    [SerializeField] private float _wallTop = 6.5f;

    [Header("Ngoai troi")]
    [Tooltip("Vi tri (z) mat truoc day toa nha nen phia doi dien duong.")]
    [SerializeField] private float _backdropZ = 19f;
    [SerializeField] private SurfaceSlot _streetSurface = new SurfaceSlot
      { Tint = new Color(0.85f, 0.85f, 0.9f), UnitSize = 4f, Smoothness = 0.15f };
    [SerializeField] private SurfaceSlot _sidewalkSurface = new SurfaceSlot
      { Tint = Color.white, UnitSize = 3f, Smoothness = 0.25f };

    // ---- Hang so hinh hoc (phai khop voi BurgerSceneBuilder) ----
    private const float FloorY = -0.8f;          // mat san trong xe
    private const float StreetY = -1.7f;         // mat duong
    private const float SidewalkTopY = -1.5f;    // mat via he (khach dung o day)
    public const float InteriorWidth = 26f;      // be ngang mat ban trong xe
    public const float WallZ = 3.0f;             // tuong truoc (co cua so phuc vu)
    private const float WallThickness = 0.2f;
    public const float CustomerZ = 4.15f;        // khach dung sat cua so
    public const float QueueHalfSpan = 4.0f;     // nua be ngang hang cho (khach ngoai cung x=3.2 + nua than khach)
    public const float CustomerHeadY = 2.55f;    // dinh dau khach (dung de can khung camera)
    private const float LedgeZ = 3.45f;          // bo cua so phia ngoai
    private const float SlotSpacing = 3.2f;      // khoang cach giua 2 khach

    // Vi nuong (BurgerSceneBuilder dat GrillStation dung cho nay)
    public const float GrillX = -4.5f;
    public const float GrillZ = -0.4f;
    // Che do vi nuong hop (khi CHUA gan model BBQ): than vi nam tren mat ban
    public const float GrillWidth = 1.7f;
    public const float GrillDepth = 1.1f;
    public const float GrillTopY = 0.3f;
    // Che do model BBQ: mat ban bi cat mot "khe" de vi dung duoi san, mat vi nho len ngang tam tay.
    // Khe chay tu mep ban phia nguoi choi toi GrillGapBackZ (phia sau la dai ban cho khay nguyen lieu, may tinh tien).
    public const float GrillGapWidth = 1.7f;
    public const float GrillGapBackZ = 0.9f;

    // ---- Bang mau ----
    private static readonly Color BrandOrange = new Color(0.96f, 0.52f, 0.14f);
    private static readonly Color BrandRed = new Color(0.85f, 0.2f, 0.17f);
    private static readonly Color BrandYellow = new Color(1f, 0.78f, 0.2f);
    private static readonly Color Cream = new Color(0.98f, 0.93f, 0.82f);
    private static readonly Color Wood = new Color(0.62f, 0.4f, 0.22f);
    private static readonly Color DarkWood = new Color(0.38f, 0.24f, 0.14f);
    private static readonly Color Steel = new Color(0.62f, 0.64f, 0.68f);
    private static readonly Color Charcoal = new Color(0.16f, 0.17f, 0.2f);
    private static readonly Color PanelColor = new Color(0.24f, 0.34f, 0.32f); // son trong xe

    private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
    private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    // ---- Diem neo cho he thong khach hang (Buoc 4). Huong (forward) cua anchor = huong khach nhin vao xe. ----
    public Transform SpawnPoint { get; private set; }
    public Transform ExitPoint { get; private set; }
    public Transform OrderSlot { get; private set; }
    public Transform[] QueueSlots { get; private set; }   // gan quay nhat truoc
    public Transform ServingTray { get; private set; }    // khay phuc vu tren mat ban (ben trong xe)
    public Transform ServiceLedge { get; private set; }   // bo cua so phia ngoai (khach nhan mon o day)
    public bool IsBuilt => _root != null;

    private Transform _root;
    private Material _template;
    private Font _font;
    private Mesh _flagMesh;
    private bool _grillIsModel;   // true: vi nuong la model BBQ do BurgerSceneBuilder dat, khong ve than vi hop
    private EnvironmentModels _models = new EnvironmentModels();
    private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();
    private readonly List<Material> _owned = new List<Material>();

    // Goi tu BurgerSceneBuilder.BuildKitchen(): Build(_material, _signFont, _wallSurface).
    // San + mat ban van do BurgerSceneBuilder tao (co va cham); o day chi la phan con lai cua food truck.
    // plateZ / plateSize: tuy chon, de tham "Preparation" khop voi cai dia (mac dinh khop gia tri mac dinh cua builder).
    // grillIsModel: true khi vi nuong la model BBQ (builder tu dat model + khoet khe tren ban), khi do khong ve than vi hop.
    public void Build(Material template, Font signFont, SurfaceSlot wall, float plateZ = -0.6f, float plateSize = 1.9f,
      EnvironmentModels models = null, bool grillIsModel = false)
    {
      if (_root != null) return;
      _grillIsModel = grillIsModel;
      if (template == null)
      {
        Debug.LogError("FoodTruckEnvironment: Material is not assigned (check BurgerSceneBuilder > Material).");
        return;
      }

      _template = template;
      if (models != null) _models = models;
      _font = signFont != null ? signFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
      _root = new GameObject("FoodTruckEnvironment").transform;

      BuildStreet();
      BuildTruckShell(wall);
      BuildWindowFrame();
      BuildAwning();
      BuildSign();
      BuildCounterDetails(plateZ, plateSize);
      BuildInterior();
      BuildOutdoorProps();
      BuildStreetFood();
      BuildBackdrop();
      BuildAnchors();
      BuildLighting();
    }

    // ------------------------------------------------------------------
    // Duong pho
    // ------------------------------------------------------------------
    private void BuildStreet()
    {
      var g = Group("Street");

      AddBox("Road", new Vector3(0f, StreetY - 0.05f, 5.5f), new Vector3(120f, 0.1f, 51f),
        Surface(_streetSurface, 120f, 51f, new Color(0.27f, 0.28f, 0.31f), 0.15f), g, false, false);

      AddBox("SidewalkNear", new Vector3(0f, SidewalkTopY - 0.1f, 7.65f), new Vector3(120f, 0.2f, 7.7f),
        Surface(_sidewalkSurface, 120f, 7.7f, new Color(0.78f, 0.74f, 0.68f), 0.2f), g, false, false);
      AddBox("SidewalkFar", new Vector3(0f, SidewalkTopY - 0.1f, 17.75f), new Vector3(120f, 0.2f, 2.5f),
        Surface(_sidewalkSurface, 120f, 2.5f, new Color(0.78f, 0.74f, 0.68f), 0.2f), g, false, false);

      // Vach ke duong
      var paint = Mat(new Color(0.95f, 0.93f, 0.85f), 0.1f);
      for (var x = -45f; x <= 45f; x += 5f)
      {
        AddBox("LaneMark", new Vector3(x, StreetY + 0.01f, 14f), new Vector3(2.2f, 0.02f, 0.18f), paint, g, false, false);
      }
    }

    // ------------------------------------------------------------------
    // Vo xe: tuong truoc co cua so, hai dau xe (san + mat ban do BurgerSceneBuilder tao)
    // ------------------------------------------------------------------
    private void BuildTruckShell(SurfaceSlot wall)
    {
      var g = Group("Truck");
      var panel = Mat(PanelColor, 0.35f);
      var ceiling = Mat(DarkWood, 0.25f);

      // Tuong truoc: hai tru ben + thanh ngang tren + phan duoi cua so
      var wallBottom = StreetY;
      var wallHeight = _wallTop - wallBottom;
      var wallCenterY = (_wallTop + wallBottom) * 0.5f;
      var pillarWidth = Mathf.Max(0.5f, _truckHalfWidth - _windowHalfWidth);
      var pillarCenter = (_truckHalfWidth + _windowHalfWidth) * 0.5f;

      for (var side = -1; side <= 1; side += 2)
      {
        AddBox("Pillar", new Vector3(side * pillarCenter, wallCenterY, WallZ),
          new Vector3(pillarWidth, wallHeight, WallThickness),
          panel, g, true);

        // Hai dau xe (mat trong), khong do bong de khong toi san
        AddBox("EndWall", new Vector3(side * (_truckHalfWidth + 0.15f), wallCenterY, -3.8f),
          new Vector3(0.3f, wallHeight, 15.4f), panel, g, true, false);
      }

      var windowWidth = _windowHalfWidth * 2f;
      AddBox("Lintel", new Vector3(0f, (_windowTop + _wallTop) * 0.5f, WallZ),
        new Vector3(windowWidth, _wallTop - _windowTop, WallThickness), ceiling, g, true);
      AddBox("UnderWindow", new Vector3(0f, (0f + wallBottom) * 0.5f, WallZ),
        new Vector3(windowWidth, 0f - wallBottom, WallThickness), panel, g, true);
    }

    // Khung cua so + bo cua so phia ngoai + "tam chan" vo hinh (vat nem ra khong bay mat ra duong)
    private void BuildWindowFrame()
    {
      var g = Group("WindowFrame");
      var wood = Mat(Wood, 0.3f);
      var darkWood = Mat(DarkWood, 0.3f);
      var steel = ShinySteel();
      var w = _windowHalfWidth;

      AddBox("ServiceLedge", new Vector3(0f, -0.05f, LedgeZ), new Vector3(w * 2f + 0.4f, 0.1f, 0.9f),
        Mat(DarkWood, 0.3f), g);
      AddBox("JambLeft", new Vector3(-w, _windowTop * 0.5f, WallZ), new Vector3(0.35f, _windowTop, 0.4f), darkWood, g);
      AddBox("JambRight", new Vector3(w, _windowTop * 0.5f, WallZ), new Vector3(0.35f, _windowTop, 0.4f), darkWood, g);
      AddBox("Header", new Vector3(0f, _windowTop, WallZ - 0.15f), new Vector3(w * 2f + 0.4f, 0.16f, 0.5f), darkWood, g);
      // Be cua so inox phia trong: cho cam giac dung sau quay ban hang
      AddBox("SillSteel", new Vector3(0f, 0.04f, WallZ - 0.25f), new Vector3(w * 2f, 0.08f, 0.3f), steel, g, false, false);

      // Hai cot chong mai nghieng o hai ben
      for (var side = -1; side <= 1; side += 2)
      {
        AddBox("Strut", new Vector3(side * (w - 0.75f), _windowTop * 0.5f, WallZ - 0.2f),
          new Vector3(0.22f, _windowTop + 0.2f, 0.18f), wood, g, false, false, new Vector3(0f, 0f, side * 11f));
      }

      var guard = new GameObject("WindowGuard");
      guard.transform.SetParent(g, false);
      var guardHeight = _windowTop - FloorY;
      guard.transform.localPosition = new Vector3(0f, FloorY + guardHeight * 0.5f, WallZ);
      guard.AddComponent<BoxCollider>().size = new Vector3(w * 2f, guardHeight, WallThickness);
    }

    // Mai che soc do - kem, doc xuong ve phia ngoai. Du doc de nguoi choi (nhin tu tren xuong) van thay duoc.
    private void BuildAwning()
    {
      var g = Group("Awning");
      var red = Mat(BrandRed, 0.3f);
      var cream = Mat(Cream, 0.3f);

      const float depth = 0.8f;   // mai ngan va it doc de khong che mat khach
      const float angle = 18f;
      var width = _windowHalfWidth * 2f + 0.8f;
      var count = Mathf.CeilToInt(width / 0.6f);
      var stripe = width / count;
      var rad = angle * Mathf.Deg2Rad;
      var attachY = _windowTop + 0.05f;
      var centerZ = WallZ + WallThickness * 0.5f + depth * 0.5f * Mathf.Cos(rad);
      var centerY = attachY - depth * 0.5f * Mathf.Sin(rad);

      for (var i = 0; i < count; i++)
      {
        var x = -width * 0.5f + stripe * (i + 0.5f);
        AddBox("Stripe", new Vector3(x, centerY, centerZ), new Vector3(stripe, 0.06f, depth),
          i % 2 == 0 ? red : cream, g, false, true, new Vector3(angle, 0f, 0f));
      }
    }

    // Bang hieu tren cua so, mat huong ve nguoi choi. Mep tren ~4.1 (khop _viewTopHeight cua camera)
    private void BuildSign()
    {
      var g = Group("Sign");
      const float z = WallZ - WallThickness * 0.5f - 0.08f;
      const float y = 3.75f;
      var red = Mat(BrandRed, 0.3f);
      var yellow = Mat(BrandYellow, 0.3f);
      var bun = Mat(new Color(0.95f, 0.7f, 0.32f), 0.3f);
      var patty = Mat(new Color(0.33f, 0.16f, 0.08f), 0.3f);
      var lettuce = Mat(new Color(0.3f, 0.75f, 0.2f), 0.3f);

      AddBox("SignTrim", new Vector3(0f, y, z + 0.02f), new Vector3(6.3f, 0.76f, 0.1f), yellow, g, false, false);
      AddBox("SignBoard", new Vector3(0f, y, z), new Vector3(6.1f, 0.62f, 0.1f), red, g, false, false);

      // Icon burger nho
      var icon = new Vector3(-2.55f, y, z - 0.08f);
      AddBall("IconTopBun", icon + new Vector3(0f, 0.14f, 0f), new Vector3(0.5f, 0.24f, 0.2f), bun, g, false);
      AddBox("IconPatty", icon, new Vector3(0.52f, 0.08f, 0.2f), patty, g, false, false);
      AddBox("IconLettuce", icon + new Vector3(0f, -0.07f, 0f), new Vector3(0.56f, 0.05f, 0.21f), lettuce, g, false, false);
      AddBox("IconBottomBun", icon + new Vector3(0f, -0.14f, 0f), new Vector3(0.5f, 0.1f, 0.2f), bun, g, false, false);

      AddText("SignText", "BURGER TRUCK", new Vector3(0.35f, y, z - 0.09f), Vector3.zero, 0.052f, Cream, g);
    }

    // ------------------------------------------------------------------
    // Cac khu vuc tren mat ban: Preparation (tham lot dia), Cooking (vi nuong tuong tac). Mon duoc giao o bo cua so.
    // ------------------------------------------------------------------
    private void BuildCounterDetails(float plateZ, float plateSize)
    {
      var g = Group("CounterAreas");
      var red = Mat(BrandRed, 0.3f);
      var mustard = Mat(new Color(0.98f, 0.78f, 0.25f), 0.3f);

      // Preparation Area: tham tron quanh cai dia (rat mong, khong anh huong dia va vat ly)
      AddCyl("PrepRing", new Vector3(0f, 0.004f, plateZ), plateSize + 1.0f, 0.008f, red, g, false);
      AddCyl("PrepMat", new Vector3(0f, 0.01f, plateZ), plateSize + 0.7f, 0.012f, mustard, g, false);

      // Cooking Area: neu vi nuong la model BBQ thi builder lo (khe tren ban + model), o day khong ve gi them.
      if (_grillIsModel) return;

      // Vi nuong hop (du phong khi chua gan model). Than vi nuong CO va cham de patty tha xuong nam duoc tren mat vi.
      // (GrillStation do BurgerSceneBuilder tao se nuong patty nam tren mat nay.)
      var body = Mat(Charcoal, 0.4f);
      var grate = Mat(new Color(0.3f, 0.31f, 0.34f), 0.5f);
      var grill = new Vector3(GrillX, 0f, GrillZ);
      AddBox("GrillBody", grill + new Vector3(0f, GrillTopY * 0.5f, 0f),
        new Vector3(GrillWidth, GrillTopY, GrillDepth), body, g, true);
      for (var i = 0; i < 6; i++)
      {
        AddBox("GrillBar", grill + new Vector3(0f, GrillTopY + 0.01f, -0.45f + i * 0.18f),
          new Vector3(GrillWidth - 0.3f, 0.03f, 0.05f), grate, g, false, false);
      }
    }

    // ------------------------------------------------------------------
    // Via he: cay, ban ghe, den day
    // ------------------------------------------------------------------
    private void BuildOutdoorProps()
    {
      var g = Group("Outdoor");

      // Co model thi dat model, khong thi ghep khoi nhu cu
      var treeX = new[] { -6.6f, 6.3f, -15f, 15f };
      var treeSize = new[] { 1.0f, 1.1f, 1.1f, 1.0f };
      for (var i = 0; i < treeX.Length; i++)
      {
        var foot = new Vector3(treeX[i], SidewalkTopY, 11.0f);
        if (!PlaceModel(Pick(_models.Trees, i), g, foot, 4.8f * treeSize[i], FitMode.Height))
          AddTree(g, foot.x, foot.z, treeSize[i]);
      }

      var tableX = new[] { -4.0f, 4.6f, -9.5f };
      var tableZ = new[] { 8.8f, 9.4f, 8.6f };
      var umbrellas = new[] { BrandRed, BrandYellow, BrandOrange };
      for (var i = 0; i < tableX.Length; i++)
      {
        var foot = new Vector3(tableX[i], SidewalkTopY, tableZ[i]);
        if (!PlaceModel(_models.Bench, g, foot, 2.4f, FitMode.Length))
          AddTable(g, foot.x, foot.z, Mat(umbrellas[i], 0.3f));
      }

      // Den duong va xe chi co khi gan model
      for (var side = -1; side <= 1; side += 2)
      {
        PlaceModel(_models.StreetLight, g, new Vector3(side * 4.6f, SidewalkTopY, 10.8f), 4.5f, FitMode.Height);
      }

      var carX = new[] { -5.5f, 4.0f, 13f };
      var carZ = new[] { 12.8f, 15.3f, 12.8f };
      for (var i = 0; i < carX.Length; i++)
      {
        PlaceModel(Pick(_models.Cars, i), g, new Vector3(carX[i], StreetY, carZ[i]), 4.2f, FitMode.Length);
      }

    }

    private void AddTree(Transform parent, float x, float z, float s)
    {
      var trunk = Mat(new Color(0.42f, 0.28f, 0.17f), 0.2f);
      var leafA = Mat(new Color(0.32f, 0.62f, 0.28f), 0.2f);
      var leafB = Mat(new Color(0.4f, 0.7f, 0.3f), 0.2f);
      var leafC = Mat(new Color(0.28f, 0.55f, 0.26f), 0.2f);
      var b = SidewalkTopY;

      AddCyl("Trunk", new Vector3(x, b + 1.0f * s, z), 0.4f * s, 2.0f * s, trunk, parent);
      AddBall("Leaves", new Vector3(x, b + 3.0f * s, z), Vector3.one * 2.8f * s, leafA, parent);
      AddBall("Leaves", new Vector3(x + 0.7f * s, b + 3.9f * s, z + 0.1f * s), Vector3.one * 2.0f * s, leafB, parent);
      AddBall("Leaves", new Vector3(x - 0.8f * s, b + 3.5f * s, z - 0.2f * s), Vector3.one * 1.9f * s, leafC, parent);
    }

    private void AddTable(Transform parent, float x, float z, Material umbrella)
    {
      var steel = Mat(Steel, 0.4f);
      var top = Mat(Wood, 0.3f);
      var seats = new[] { Mat(BrandRed, 0.3f), Mat(BrandYellow, 0.3f) };
      var b = SidewalkTopY;

      AddCyl("TableLeg", new Vector3(x, b + 0.4f, z), 0.14f, 0.8f, steel, parent);
      AddCyl("TableBase", new Vector3(x, b + 0.02f, z), 0.7f, 0.04f, steel, parent);
      AddCyl("TableTop", new Vector3(x, b + 0.82f, z), 1.5f, 0.06f, top, parent);

      for (var i = 0; i < 2; i++)
      {
        var sx = x + (i == 0 ? -1.1f : 1.1f);
        AddCyl("StoolLeg", new Vector3(sx, b + 0.25f, z + 0.1f), 0.1f, 0.5f, steel, parent, false);
        AddCyl("StoolSeat", new Vector3(sx, b + 0.52f, z + 0.1f), 0.55f, 0.07f, seats[i], parent, false);
      }

      AddCyl("UmbrellaPole", new Vector3(x, b + 1.1f, z), 0.07f, 2.2f, steel, parent, false);
      AddBall("UmbrellaTop", new Vector3(x, b + 2.25f, z), new Vector3(2.8f, 0.55f, 2.8f), umbrella, parent);
    }

    // ------------------------------------------------------------------
    // Street food: bang menu dung tren via he, xe day do an, chum bong bay hai ben cua so
    // ------------------------------------------------------------------
    private void BuildStreetFood()
    {
      var g = Group("StreetFood");
      var wood = Mat(DarkWood, 0.3f);
      var red = Mat(BrandRed, 0.3f);
      var yellow = Mat(BrandYellow, 0.3f);
      var cream = Mat(Cream, 0.3f);
      var steel = Mat(Steel, 0.4f);
      var b = SidewalkTopY;

      // Bang menu dung
      const float menuX = -2.1f;
      const float menuZ = 7.4f;
      AddBox("StandFrame", new Vector3(menuX, b + 1.25f, menuZ), new Vector3(1.3f, 1.9f, 0.1f), wood, g);
      AddBox("StandBoard", new Vector3(menuX, b + 1.3f, menuZ - 0.06f), new Vector3(1.1f, 1.6f, 0.04f),
        Mat(new Color(0.17f, 0.22f, 0.2f), 0.1f), g);
      AddText("StandText", "TODAY\nBURGER\nFRIES\nCOLA", new Vector3(menuX, b + 1.3f, menuZ - 0.1f), Vector3.zero,
        0.028f, Cream, g);

      // Xe day do an co du che
      const float cartX = 2.0f;
      const float cartZ = 7.8f;
      AddBox("Cart", new Vector3(cartX, b + 0.75f, cartZ), new Vector3(1.5f, 0.9f, 0.8f), red, g);
      AddBox("CartTop", new Vector3(cartX, b + 1.23f, cartZ), new Vector3(1.65f, 0.08f, 0.9f), steel, g);
      for (var side = -1; side <= 1; side += 2)
      {
        AddBall("Wheel", new Vector3(cartX + side * 0.5f, b + 0.22f, cartZ - 0.42f), new Vector3(0.45f, 0.45f, 0.15f), wood, g);
        AddCyl("CartPole", new Vector3(cartX + side * 0.7f, b + 1.85f, cartZ), 0.06f, 1.2f, steel, g);
      }
      for (var i = 0; i < 6; i++)
      {
        AddBox("CartRoof", new Vector3(cartX - 0.75f + i * 0.3f, b + 2.5f, cartZ), new Vector3(0.3f, 0.18f, 1.0f),
          i % 2 == 0 ? yellow : cream, g);
      }
      AddCyl("Sauce", new Vector3(cartX - 0.4f, b + 1.45f, cartZ), 0.18f, 0.36f, red, g);
      AddCyl("Mustard", new Vector3(cartX - 0.15f, b + 1.45f, cartZ), 0.18f, 0.36f, yellow, g);
      AddBox("FriesBox", new Vector3(cartX + 0.4f, b + 1.42f, cartZ), new Vector3(0.3f, 0.3f, 0.25f), cream, g);

      // Bong bay o hai mep cua so
      var colors = new[] { red, yellow, cream, Mat(new Color(0.3f, 0.6f, 0.9f), 0.5f) };
      var offsets = new[] { new Vector3(0f, 0f, 0f), new Vector3(0.3f, 0.35f, 0.1f), new Vector3(-0.25f, 0.45f, 0.15f), new Vector3(0.05f, 0.75f, 0.05f) };
      for (var side = -1; side <= 1; side += 2)
      {
        var anchor = new Vector3(side * (_windowHalfWidth - 1.6f), 1.1f, 3.9f);
        AddCyl("BalloonStick", anchor + new Vector3(0f, -0.55f, 0f), 0.04f, 1.1f, steel, g, false);
        for (var i = 0; i < offsets.Length; i++)
        {
          AddBall("Balloon", anchor + offsets[i], new Vector3(0.45f, 0.55f, 0.45f), colors[(i + (side > 0 ? 1 : 0)) % colors.Length], g, false);
        }
      }
    }

    // ------------------------------------------------------------------
    // Toa nha nen doi dien: chi thay phan chan (camera nhin tu tren xuong), nen tap trung cua hang tang tret
    // ------------------------------------------------------------------
    private void BuildBackdrop()
    {
      var g = Group("Backdrop");
      if (BuildModelBackdrop(g)) return;

      var wallColors = new[]
      {
        new Color(0.95f, 0.87f, 0.7f), new Color(0.95f, 0.7f, 0.55f), new Color(0.7f, 0.85f, 0.78f),
        new Color(0.65f, 0.78f, 0.9f), new Color(0.97f, 0.88f, 0.55f)
      };
      var glass = Mat(new Color(0.62f, 0.78f, 0.88f), 0.6f);
      var door = Mat(DarkWood, 0.3f);
      var awningColors = new[] { Mat(BrandRed, 0.3f), Mat(BrandOrange, 0.3f), Mat(new Color(0.3f, 0.6f, 0.45f), 0.3f) };

      const float buildingWidth = 14f;
      const float depth = 6f;
      for (var i = 0; i < 7; i++)
      {
        var x = (i - 3) * (buildingWidth + 0.4f);
        var height = 8f + (i % 3) * 2f;
        var frontZ = _backdropZ;

        AddBox("Building", new Vector3(x, StreetY + height * 0.5f, frontZ + depth * 0.5f),
          new Vector3(buildingWidth, height, depth), Mat(wallColors[i % wallColors.Length], 0.2f), g, false, false);

        // Cua hang tang tret: cua ra vao, hai o kinh, mai che nho
        AddBox("ShopDoor", new Vector3(x - 4f, SidewalkTopY + 1.1f, frontZ - 0.06f), new Vector3(1.4f, 2.2f, 0.12f), door, g, false, false);
        AddBox("ShopWindow", new Vector3(x - 0.8f, SidewalkTopY + 1.2f, frontZ - 0.06f), new Vector3(3.2f, 1.6f, 0.12f), glass, g, false, false);
        AddBox("ShopWindow", new Vector3(x + 3.2f, SidewalkTopY + 1.2f, frontZ - 0.06f), new Vector3(3.2f, 1.6f, 0.12f), glass, g, false, false);
        AddBox("ShopAwning", new Vector3(x + 1.2f, SidewalkTopY + 2.5f, frontZ - 0.45f), new Vector3(9.5f, 0.1f, 1.0f),
          awningColors[i % awningColors.Length], g, false, false, new Vector3(20f, 0f, 0f));

        // Mot hang cua so tang tren
        for (var c = 0; c < 3; c++)
        {
          AddBox("UpperWindow", new Vector3(x - 4f + c * 4f, SidewalkTopY + 4.8f, frontZ - 0.06f), new Vector3(1.8f, 1.6f, 0.12f), glass, g, false, false);
        }
      }
    }

    // Xep cac model nha sat nhau thanh day pho. false = chua gan model (dung day nha khoi)
    private bool BuildModelBackdrop(Transform parent)
    {
      var x = -40f;
      var placed = 0;
      for (var i = 0; x < 40f && i < 40; i++)
      {
        var slot = Pick(_models.Buildings, i);
        var building = SpawnModel(slot, parent, 7f, FitMode.Height, out var size);
        if (building == null) break;

        // Mat truoc nha nam dung tai _backdropZ
        building.localPosition = new Vector3(x + size.x * 0.5f, SidewalkTopY, _backdropZ + size.z * 0.5f);
        x += size.x + 0.3f;
        placed++;
      }
      return placed > 0;
    }

    // ------------------------------------------------------------------
    // Model 3D cho canh ben ngoai
    // ------------------------------------------------------------------
    private enum FitMode { Height, Length }

    private static ModelSlot Pick(ModelSlot[] slots, int index)
      => slots != null && slots.Length > 0 ? slots[index % slots.Length] : null;

    // Dat model sao cho day model cham dung diem "foot". false = o trong hoac model loi.
    private bool PlaceModel(ModelSlot slot, Transform parent, Vector3 foot, float target, FitMode mode)
    {
      var holder = SpawnModel(slot, parent, target, mode, out _);
      if (holder == null) return false;
      holder.localPosition = foot;
      return true;
    }

    // Tra ve doi tuong "giu" co goc nam o GIUA DAY model, da phong dung co.
    // Height: target = chieu cao. Length: target = chieu dai, canh dai tu xoay nam ngang theo truc x (xe, ghe).
    private Transform SpawnModel(ModelSlot slot, Transform parent, float target, FitMode mode, out Vector3 size)
    {
      size = Vector3.zero;
      if (slot == null || !slot.HasModel) return null;

      var holder = new GameObject(slot.Prefab.name).transform;
      holder.SetParent(parent, false);
      var model = Instantiate(slot.Prefab, holder, false).transform;
      model.localPosition = Vector3.zero;
      model.localRotation = slot.Prefab.transform.localRotation;

      foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);

      if (!TryBounds(model, out var bounds))
      {
        Debug.LogWarning("FoodTruckEnvironment: model '" + slot.Prefab.name + "' has no visible mesh.");
        Destroy(holder.gameObject);
        return null;
      }

      // Xoay: canh dai theo truc x, roi cong them Rotation nguoi dung chinh
      var auto = mode == FitMode.Length && bounds.size.z > bounds.size.x ? 90f : 0f;
      model.localRotation = Quaternion.Euler(slot.Rotation) * Quaternion.Euler(0f, auto, 0f) * model.localRotation;
      TryBounds(model, out bounds);

      var current = mode == FitMode.Height ? bounds.size.y : Mathf.Max(bounds.size.x, bounds.size.z);
      if (current < 1e-5f)
      {
        Destroy(holder.gameObject);
        return null;
      }
      model.localScale *= target * slot.EffectiveWidthScale / current;

      // Do lai sau khi phong, dich cho giua day model ve dung goc cua holder
      TryBounds(model, out bounds);
      var bottom = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
      model.position += holder.position - bottom;
      size = bounds.size;
      return holder;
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

    // ------------------------------------------------------------------
    // Diem neo cho khach hang / phuc vu (Buoc 4 se dung)
    // ------------------------------------------------------------------
    private void BuildAnchors()
    {
      var g = Group("Anchors");
      SpawnPoint = Anchor(g, "SpawnPoint", 13f, CustomerZ, SidewalkTopY);
      ExitPoint = Anchor(g, "ExitPoint", -13f, CustomerZ, SidewalkTopY);
      OrderSlot = Anchor(g, "OrderSlot", 0f, CustomerZ, SidewalkTopY);
      QueueSlots = new[]
      {
        Anchor(g, "QueueSlot1", SlotSpacing, CustomerZ, SidewalkTopY),
        Anchor(g, "QueueSlot2", -SlotSpacing, CustomerZ, SidewalkTopY)
      };
      ServingTray = Anchor(g, "ServingTray", 0f, LedgeZ, 0.02f);
      ServiceLedge = Anchor(g, "ServiceLedge", 0f, LedgeZ, 0f);
    }

    private static Transform Anchor(Transform parent, string anchorName, float x, float z, float y)
    {
      var t = new GameObject(anchorName).transform;
      t.SetParent(parent, false);
      t.localPosition = new Vector3(x, y, z);
      t.localRotation = Quaternion.LookRotation(Vector3.back); // nhin vao xe (ve phia nguoi choi)
      return t;
    }

    // Anh nang am hon mot chut (chi doi mau/nhiet do mau, khong dung toi cuong do hay goc chieu)
    private static void BuildLighting()
    {
      foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
      {
        if (light.type != LightType.Directional) continue;
        light.useColorTemperature = true;
        light.colorTemperature = 5800f;
        break;
      }
    }

    // ------------------------------------------------------------------
    // Noi that trong xe: day den, day co, may tinh tien, chai sot, hop khan giay
    // ------------------------------------------------------------------
    private void BuildInterior()
    {
      var g = Group("Interior");
      var w = _windowHalfWidth;
      const float z = WallZ - 0.45f;

      AddGarland(g, -w, w, _windowTop - 0.08f, 0.16f, z);
      AddRegister(g, new Vector3(-6.3f, 0f, 1.3f));

      var red = Mat(BrandRed, 0.5f);
      var yellow = Mat(BrandYellow, 0.5f);
      var steel = ShinySteel();
      var cream = Mat(Cream, 0.3f);
      // Co model thi dat model (day cham mat quay), khong thi dung khoi nhu cu
      if (!PlaceModel(_models.Ketchup, g, new Vector3(5.6f, 0f, 1.5f), 0.85f, FitMode.Height))
      {
        AddCyl("Ketchup", new Vector3(5.6f, 0.32f, 1.5f), 0.34f, 0.64f, red, g);
        AddCyl("KetchupCap", new Vector3(5.6f, 0.72f, 1.5f), 0.12f, 0.16f, red, g);
      }
      if (!PlaceModel(_models.Mustard, g, new Vector3(6.05f, 0f, 1.2f), 0.85f, FitMode.Height))
      {
        AddCyl("Mustard", new Vector3(6.05f, 0.32f, 1.3f), 0.34f, 0.64f, yellow, g);
        AddCyl("MustardCap", new Vector3(6.05f, 0.72f, 1.3f), 0.12f, 0.16f, yellow, g);
      }
      AddBox("NapkinHolder", new Vector3(6.7f, 0.25f, 1.2f), new Vector3(0.6f, 0.5f, 0.4f), steel, g);
      AddBox("Napkins", new Vector3(6.7f, 0.56f, 1.2f), new Vector3(0.48f, 0.14f, 0.28f), cream, g);
      // Ly soda: 3 ly o goc phai; chua gan model thi giu chong ly giay
      var sodaSpots = new[] { new Vector3(5.5f, 0f, 0.35f), new Vector3(6.15f, 0f, 0.55f), new Vector3(6.0f, 0f, -0.15f) };
      var hasSoda = false;
      foreach (var spot in sodaSpots)
      {
        hasSoda |= PlaceModel(_models.Soda, g, spot, 0.8f, FitMode.Height);
      }
      if (hasSoda) return;

      for (var i = 0; i < 4; i++)
      {
        AddCyl("Cup", new Vector3(5.9f, 0.09f + i * 0.14f, 0.5f), 0.42f - (i % 2) * 0.03f, 0.13f, i % 2 == 0 ? cream : red, g);
      }
    }

    // Day bong den + day co tam giac, vong xuong theo tung nhip
    private void AddGarland(Transform parent, float xMin, float xMax, float topY, float sag, float z)
    {
      const int spans = 3;
      const int steps = 12;   // so doan day moi nhip
      var wire = Mat(Charcoal, 0.2f);
      var socket = Mat(new Color(0.25f, 0.22f, 0.2f), 0.4f);
      var glow = Mat(new Color(1f, 0.82f, 0.45f), 0.3f, true);
      var flags = new[]
      {
        Mat(new Color(0.55f, 0.1f, 0.1f), 0.1f), Mat(new Color(0.1f, 0.32f, 0.4f), 0.1f),
        Mat(new Color(0.8f, 0.4f, 0.18f), 0.1f), Mat(new Color(0.5f, 0.6f, 0.28f), 0.1f)
      };
      var flagMesh = TriangleMesh(0.55f, 0.42f);
      var spanWidth = (xMax - xMin) / spans;
      var flag = 0;

      for (var s = 0; s < spans; s++)
      {
        var previous = Vector3.zero;
        for (var i = 0; i <= steps; i++)
        {
          var u = i / (float)steps;
          var point = new Vector3(xMin + spanWidth * (s + u), topY - sag * 4f * u * (1f - u), z);
          if (i > 0)
          {
            var delta = point - previous;
            AddBox("Wire", (point + previous) * 0.5f, new Vector3(delta.magnitude + 0.01f, 0.025f, 0.025f), wire, parent,
              false, false, new Vector3(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg));
          }
          previous = point;

          if (i % 3 == 1)
          {
            AddCyl("Socket", point + new Vector3(0f, -0.07f, 0f), 0.09f, 0.11f, socket, parent, false);
            AddBall("Bulb", point + new Vector3(0f, -0.2f, 0f), new Vector3(0.17f, 0.23f, 0.17f), glow, parent, false);
          }
          else if (i % 3 == 0 && i < steps)
          {
            AddFlag(parent, flagMesh, point + new Vector3(spanWidth / steps * 0.5f, -0.04f, 0.08f), flags[flag % flags.Length]);
            flag++;
          }
        }
      }
    }

    private void AddFlag(Transform parent, Mesh mesh, Vector3 position, Material material)
    {
      var go = new GameObject("Flag");
      go.transform.SetParent(parent, false);
      go.transform.localPosition = position;
      go.AddComponent<MeshFilter>().sharedMesh = mesh;
      var r = go.AddComponent<MeshRenderer>();
      r.sharedMaterial = material;
      r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // Tam giac chui xuong, co hai mat (nhin phia nao cung thay)
    private Mesh TriangleMesh(float width, float height)
    {
      var left = new Vector3(-width * 0.5f, 0f, 0f);
      var right = new Vector3(width * 0.5f, 0f, 0f);
      var tip = new Vector3(0f, -height, 0f);
      var mesh = new Mesh { name = "Flag" };
      mesh.vertices = new[] { left, right, tip, left, tip, right };
      mesh.triangles = new[] { 0, 1, 2, 3, 4, 5 };
      mesh.RecalculateNormals();
      _flagMesh = mesh;
      return mesh;
    }

    // May tinh tien nho o goc trai quay
    private void AddRegister(Transform parent, Vector3 position)
    {
      var body = Mat(Charcoal, 0.5f);
      var key = Mat(Steel, 0.4f);
      var screen = Mat(new Color(0.55f, 0.72f, 0.55f), 0.6f);
      var tilt = new Vector3(-12f, 0f, 0f);

      AddBox("RegisterBase", position + new Vector3(0f, 0.18f, 0f), new Vector3(1.3f, 0.36f, 1.1f), body, parent);
      AddBox("RegisterHead", position + new Vector3(0f, 0.62f, 0.32f), new Vector3(1.2f, 0.55f, 0.3f), body, parent,
        false, true, tilt);
      AddBox("RegisterScreen", position + new Vector3(0f, 0.65f, 0.14f), new Vector3(0.9f, 0.34f, 0.04f), screen, parent,
        false, false, tilt);
      for (var row = 0; row < 3; row++)
      {
        for (var col = 0; col < 4; col++)
        {
          AddBox("Key", position + new Vector3(-0.36f + col * 0.24f, 0.385f, -0.36f + row * 0.21f),
            new Vector3(0.17f, 0.05f, 0.14f), key, parent, false, false);
        }
      }
    }

    private Material ShinySteel()
    {
      const string key = "shiny-steel";
      if (_materials.TryGetValue(key, out var found)) return found;

      var material = new Material(_template) { name = "Env " + key };
      material.color = new Color(0.78f, 0.8f, 0.84f);
      if (material.HasProperty(SmoothnessId)) material.SetFloat(SmoothnessId, 0.75f);
      if (material.HasProperty(MetallicId)) material.SetFloat(MetallicId, 0.45f);
      _materials[key] = material;
      _owned.Add(material);
      return material;
    }

    // ------------------------------------------------------------------
    // Cho he thong khach hang dung chung vat lieu va font
    // ------------------------------------------------------------------
    public Material SharedMaterial(Color color, float smoothness) => Mat(color, smoothness);

    public void AddWorldText(Transform parent, string text, Vector3 localPosition, float size, Color color)
      => AddText("Text", text, localPosition, Vector3.zero, size, color, parent);

    // ------------------------------------------------------------------
    // Ham ho tro tao hinh
    // ------------------------------------------------------------------
    private Transform Group(string groupName)
    {
      var t = new GameObject(groupName).transform;
      t.SetParent(_root, false);
      return t;
    }

    // Vat lieu dung chung theo mau (tranh tao mot Material rieng cho tung vat nhu cach cu)
    private Material Mat(Color color, float smoothness = 0.25f, bool glow = false)
    {
      var key = color.r.ToString("0.00") + color.g.ToString("0.00") + color.b.ToString("0.00") +
                smoothness.ToString("0.00") + (glow ? "g" : "");
      if (_materials.TryGetValue(key, out var found)) return found;

      var material = new Material(_template) { name = "Env " + key };
      material.color = color;
      if (material.HasProperty(SmoothnessId)) material.SetFloat(SmoothnessId, smoothness);
      if (material.HasProperty(MetallicId)) material.SetFloat(MetallicId, 0f);
      if (glow && material.HasProperty(EmissionId))
      {
        material.EnableKeyword("_EMISSION");
        material.SetColor(EmissionId, color * 1.8f);
      }
      _materials[key] = material;
      _owned.Add(material);
      return material;
    }

    // Vat lieu co texture neu o texture da gan, khong thi mau tron
    private Material Surface(SurfaceSlot slot, float width, float height, Color fallback, float smoothness)
    {
      var material = slot != null ? slot.CreateMaterial(_template, width, height) : null;
      if (material == null) return Mat(fallback, smoothness);
      _owned.Add(material);
      return material;
    }

    private GameObject AddPart(PrimitiveType type, string objectName, Vector3 center, Vector3 size,
      Material material, Transform parent, bool solid, bool castShadow, Vector3 euler)
    {
      var go = GameObject.CreatePrimitive(type);
      go.name = objectName;
      var t = go.transform;
      t.SetParent(parent != null ? parent : _root, false);
      t.localPosition = center;
      t.localEulerAngles = euler;
      t.localScale = size;

      var r = go.GetComponent<Renderer>();
      r.sharedMaterial = material;
      if (!castShadow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      if (!solid)
      {
        var c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);
      }
      return go;
    }

    private GameObject AddBox(string objectName, Vector3 center, Vector3 size, Material material, Transform parent,
      bool solid = false, bool castShadow = true, Vector3 euler = default)
    {
      return AddPart(PrimitiveType.Cube, objectName, center, size, material, parent, solid, castShadow, euler);
    }

    // Tru dung: diameter = duong kinh, height = chieu cao that (Unity cylinder cao 2 don vi o scale 1)
    private GameObject AddCyl(string objectName, Vector3 center, float diameter, float height,
      Material material, Transform parent, bool castShadow = true)
    {
      return AddPart(PrimitiveType.Cylinder, objectName, center, new Vector3(diameter, height * 0.5f, diameter),
        material, parent, false, castShadow, default);
    }

    private GameObject AddBall(string objectName, Vector3 center, Vector3 size, Material material,
      Transform parent, bool castShadow = true)
    {
      return AddPart(PrimitiveType.Sphere, objectName, center, size, material, parent, false, castShadow, default);
    }

    private void AddText(string objectName, string text, Vector3 position, Vector3 euler, float size,
      Color color, Transform parent)
    {
      var go = new GameObject(objectName);
      var t = go.transform;
      t.SetParent(parent, false);
      t.localPosition = position;
      t.localEulerAngles = euler;

      var mesh = go.AddComponent<TextMesh>();
      mesh.font = _font;
      mesh.text = text;
      mesh.fontSize = 100;
      mesh.characterSize = size;
      mesh.anchor = TextAnchor.MiddleCenter;
      mesh.alignment = TextAlignment.Center;
      mesh.color = color;

      var r = go.GetComponent<MeshRenderer>();
      r.sharedMaterial = _font.material;
      r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      r.receiveShadows = false;
    }

    private void OnDestroy()
    {
      foreach (var material in _owned)
      {
        if (material != null) Destroy(material);
      }
      _owned.Clear();
      _materials.Clear();
      if (_flagMesh != null) Destroy(_flagMesh);
      if (_root != null) Destroy(_root.gameObject);
    }
  }
}