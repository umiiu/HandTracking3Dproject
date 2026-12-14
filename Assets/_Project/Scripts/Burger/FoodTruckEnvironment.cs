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
    [Header("Bang hieu (TextMesh)")]
    [SerializeField] private string _signText = "BURGER TRUCK";
    [Tooltip("Chieu cao tam bang. Dat ngay tren mep cua so; mep tren khoang 4.1 de khop _viewTopHeight cua BurgerSceneBuilder.")]
    [SerializeField] private float _signHeight = 0.55f;
    [Tooltip("Chu to/nho. Neu chu bi tran bang hoac qua be thi chinh o day (khoang 0.04 - 0.12).")]
    [SerializeField] private float _signTextSize = 0.047f;

    [Header("Kich thuoc truck")]
    [Tooltip("Nua be ngang than xe (tinh tu giua).")]
    [SerializeField] private float _truckHalfWidth = 9f;
    [Tooltip("Nua be ngang cua so phuc vu. Khach dung o x = -3.2..3.2 phai nam trong khoang nay.")]
    [SerializeField] private float _windowHalfWidth = 5.2f;
    [Tooltip("Do cao mep tren cua so. Thanh ngang phia tren che mat canh phia ngoai: " +
             "cao hon = thay duoc nhieu duong pho/cay hon, thap hon = thay ro bang hieu hon.")]
    [SerializeField] private float _windowTop = 3.3f;
    [Tooltip("Do cao dinh tuong truoc (phan tren bang hieu).")]
    [SerializeField] private float _wallTop = 6.5f;

    [Header("Khach hang tam (khoi hinh)")]
    [SerializeField] private bool _showCustomers = true;
    [SerializeField] private bool _showOrderBubbles = true;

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
    public const float WallZ = 3.0f;             // tuong truoc (co cua so phuc vu)
    private const float WallThickness = 0.2f;
    public const float CustomerZ = 4.15f;        // khach dung sat cua so
    public const float QueueHalfSpan = 4.0f;     // nua be ngang hang cho (khach ngoai cung x=3.2 + nua than khach)
    public const float CustomerHeadY = 2.55f;    // dinh dau khach (dung de can khung camera)
    private const float LedgeZ = 3.45f;          // bo cua so phia ngoai
    private const float SlotSpacing = 3.2f;      // khoang cach giua 2 khach

    // ---- Bang mau ----
    private static readonly Color BrandOrange = new Color(0.96f, 0.52f, 0.14f);
    private static readonly Color BrandRed = new Color(0.85f, 0.2f, 0.17f);
    private static readonly Color BrandYellow = new Color(1f, 0.78f, 0.2f);
    private static readonly Color Cream = new Color(0.98f, 0.93f, 0.82f);
    private static readonly Color Wood = new Color(0.62f, 0.4f, 0.22f);
    private static readonly Color DarkWood = new Color(0.38f, 0.24f, 0.14f);
    private static readonly Color Steel = new Color(0.62f, 0.64f, 0.68f);
    private static readonly Color Charcoal = new Color(0.16f, 0.17f, 0.2f);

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
    private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();
    private readonly List<Material> _owned = new List<Material>();

    // Goi tu BurgerSceneBuilder.BuildKitchen(): Build(_material, _signFont, _wallSurface).
    // San + mat ban van do BurgerSceneBuilder tao (co va cham); o day chi la phan con lai cua food truck.
    // plateZ / plateSize: tuy chon, de tham "Preparation" khop voi cai dia (mac dinh khop gia tri mac dinh cua builder).
    public void Build(Material template, Font signFont, SurfaceSlot wall, float plateZ = -0.6f, float plateSize = 1.9f)
    {
      if (_root != null) return;
      if (template == null)
      {
        Debug.LogError("FoodTruckEnvironment: Material is not assigned (check BurgerSceneBuilder > Material).");
        return;
      }

      _template = template;
      _font = signFont != null ? signFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
      _root = new GameObject("FoodTruckEnvironment").transform;

      BuildStreet();
      BuildTruckShell(wall);
      BuildWindowFrame();
      BuildAwning();
      BuildSign();
      BuildCounterDetails(plateZ, plateSize);
      BuildWallProps();
      BuildOutdoorProps();
      BuildStreetFood();
      BuildBackdrop();
      BuildAnchors();
      BuildCustomers();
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
      var orange = Mat(BrandOrange, 0.3f);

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
          Surface(wall, pillarWidth, wallHeight, new Color(0.95f, 0.83f, 0.62f), 0.3f), g, true);

        // Hai dau xe (mat trong), khong do bong de khong toi san
        AddBox("EndWall", new Vector3(side * (_truckHalfWidth + 0.15f), wallCenterY, -3.8f),
          new Vector3(0.3f, wallHeight, 15.4f), orange, g, true, false);
      }

      var windowWidth = _windowHalfWidth * 2f;
      AddBox("Lintel", new Vector3(0f, (_windowTop + _wallTop) * 0.5f, WallZ),
        new Vector3(windowWidth, _wallTop - _windowTop, WallThickness), orange, g, true);
      AddBox("UnderWindow", new Vector3(0f, (0f + wallBottom) * 0.5f, WallZ),
        new Vector3(windowWidth, 0f - wallBottom, WallThickness), orange, g, true);
    }

    // Khung cua so + bo cua so phia ngoai + "tam chan" vo hinh (vat nem ra khong bay mat ra duong)
    private void BuildWindowFrame()
    {
      var g = Group("WindowFrame");
      var red = Mat(BrandRed, 0.3f);
      var yellow = Mat(BrandYellow, 0.3f);
      var w = _windowHalfWidth;

      AddBox("ServiceLedge", new Vector3(0f, -0.05f, LedgeZ), new Vector3(w * 2f + 0.4f, 0.1f, 0.9f),
        Mat(DarkWood, 0.3f), g);
      AddBox("JambLeft", new Vector3(-w, _windowTop * 0.5f, WallZ), new Vector3(0.3f, _windowTop, 0.4f), red, g);
      AddBox("JambRight", new Vector3(w, _windowTop * 0.5f, WallZ), new Vector3(0.3f, _windowTop, 0.4f), red, g);
      AddBox("Header", new Vector3(0f, _windowTop - 0.12f, WallZ), new Vector3(w * 2f + 0.3f, 0.24f, 0.4f), yellow, g);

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

    // Bang hieu quay mat vao TRONG xe (huong ve nguoi choi), gan tren thanh ngang phia tren cua so
    private void BuildSign()
    {
      var g = Group("Sign");
      var height = Mathf.Clamp(_signHeight, 0.5f, Mathf.Max(0.5f, _wallTop - _windowTop - 0.3f));
      var signY = _windowTop + 0.15f + height * 0.5f;
      var innerFace = WallZ - WallThickness * 0.5f; // mat tuong huong ve nguoi choi

      AddBox("SignBorder", new Vector3(0f, signY, innerFace - 0.03f), new Vector3(8.2f, height + 0.25f, 0.06f),
        Mat(BrandYellow, 0.3f), g, false, false);
      AddBox("SignBoard", new Vector3(0f, signY, innerFace - 0.1f), new Vector3(7.9f, height, 0.08f),
        Mat(BrandRed, 0.3f), g, false, false);
      AddText("SignText", _signText, new Vector3(0f, signY, innerFace - 0.17f), Vector3.zero,
        _signTextSize, Cream, g);

      AddBurgerIcon(g, new Vector3(-3.4f, signY, innerFace - 0.2f), height * 0.9f);
      AddBurgerIcon(g, new Vector3(3.4f, signY, innerFace - 0.2f), height * 0.9f);
    }

    // ------------------------------------------------------------------
    // Cac khu vuc tren mat ban: Preparation (tham lot dia), Cooking (vi nuong trang tri). Mon duoc giao o bo cua so.
    // ------------------------------------------------------------------
    private void BuildCounterDetails(float plateZ, float plateSize)
    {
      var g = Group("CounterAreas");
      var red = Mat(BrandRed, 0.3f);
      var mustard = Mat(new Color(0.98f, 0.78f, 0.25f), 0.3f);

      // Preparation Area: tham tron quanh cai dia (rat mong, khong anh huong dia va vat ly)
      AddCyl("PrepRing", new Vector3(0f, 0.004f, plateZ), plateSize + 1.0f, 0.008f, red, g, false);
      AddCyl("PrepMat", new Vector3(0f, 0.01f, plateZ), plateSize + 0.7f, 0.012f, mustard, g, false);

      // Cooking Area: vi nuong chi de trang tri (gameplay hien chua co buoc nuong)
      var body = Mat(Charcoal, 0.4f);
      var grate = Mat(new Color(0.3f, 0.31f, 0.34f), 0.5f);
      var patty = Mat(new Color(0.33f, 0.16f, 0.08f), 0.3f);
      var grill = new Vector3(-4.6f, 0f, -0.4f);
      AddBox("GrillBody", grill + new Vector3(0f, 0.15f, 0f), new Vector3(1.6f, 0.3f, 1.1f), body, g);
      for (var i = 0; i < 6; i++)
      {
        AddBox("GrillBar", grill + new Vector3(0f, 0.31f, -0.45f + i * 0.18f), new Vector3(1.4f, 0.03f, 0.05f), grate, g, false, false);
      }
      AddCyl("GrillPatty", grill + new Vector3(-0.35f, 0.35f, 0.1f), 0.45f, 0.06f, patty, g, false);
      AddCyl("GrillPatty", grill + new Vector3(0.3f, 0.35f, -0.15f), 0.45f, 0.06f, patty, g, false);
    }

    // ------------------------------------------------------------------
    // Ke + bang menu tren tuong hai ben cua so (nam ngoai vung choi)
    // ------------------------------------------------------------------
    private void BuildWallProps()
    {
      var g = Group("WallProps");
      var pillarMin = _windowHalfWidth + 0.3f;
      var pillarMax = _truckHalfWidth - 0.4f;
      var pillarCenter = (_truckHalfWidth + _windowHalfWidth) * 0.5f;

      // Tru trai: hai tang ke
      AddShelf(g, -pillarMax, -pillarMin, 1.9f);
      AddShelf(g, -pillarMax, -pillarMin, 3.3f);

      // Tru phai: bang menu + mot tang ke phia tren
      AddShelf(g, pillarMin, pillarMax, 3.6f);
      var innerFace = WallZ - WallThickness * 0.5f;
      AddBox("MenuFrame", new Vector3(pillarCenter, 2.2f, innerFace - 0.03f), new Vector3(3.2f, 2.2f, 0.06f),
        Mat(DarkWood, 0.3f), g, false, false);
      AddBox("MenuBoard", new Vector3(pillarCenter, 2.2f, innerFace - 0.07f), new Vector3(3.0f, 2.0f, 0.06f),
        Mat(new Color(0.17f, 0.22f, 0.2f), 0.1f), g, false, false);
      AddText("MenuTitle", "MENU", new Vector3(pillarCenter, 2.85f, innerFace - 0.12f), Vector3.zero, 0.06f, BrandYellow, g);
      AddText("MenuLine1", "Classic Beef Burger", new Vector3(pillarCenter, 2.3f, innerFace - 0.12f), Vector3.zero, 0.03f, Cream, g);
      AddText("MenuLine2", "Cheese Burger", new Vector3(pillarCenter, 1.85f, innerFace - 0.12f), Vector3.zero, 0.03f, Cream, g);
    }

    private void AddShelf(Transform parent, float xMin, float xMax, float y)
    {
      var steel = Mat(Steel, 0.4f);
      var crates = new[] { Mat(new Color(0.6f, 0.4f, 0.22f), 0.2f), Mat(new Color(0.25f, 0.45f, 0.8f), 0.2f) };
      var bottles = new[] { Mat(new Color(0.85f, 0.15f, 0.12f), 0.5f), Mat(new Color(1f, 0.8f, 0.15f), 0.5f), Mat(Color.white, 0.5f) };

      AddBox("Shelf", new Vector3((xMin + xMax) * 0.5f, y, WallZ - WallThickness * 0.5f - 0.3f),
        new Vector3(xMax - xMin, 0.08f, 0.6f), steel, parent, false, false);

      var index = 0;
      for (var x = xMin + 0.35f; x <= xMax - 0.3f; x += 0.8f)
      {
        var z = WallZ - WallThickness * 0.5f - 0.3f;
        if (index % 3 == 2)
        {
          AddBox("Crate", new Vector3(x, y + 0.04f + 0.225f, z), new Vector3(0.65f, 0.45f, 0.45f),
            crates[index % 2], parent, false, false);
        }
        else
        {
          AddCyl("Bottle", new Vector3(x, y + 0.04f + 0.25f, z), 0.22f, 0.5f, bottles[index % 3], parent, false);
        }
        index++;
      }
    }

    // ------------------------------------------------------------------
    // Via he: cay, ban ghe, den day
    // ------------------------------------------------------------------
    private void BuildOutdoorProps()
    {
      var g = Group("Outdoor");

      AddTree(g, -6.6f, 11.0f, 1.0f);
      AddTree(g, 6.3f, 11.2f, 1.1f);
      AddTree(g, -15f, 11.0f, 1.1f);
      AddTree(g, 15f, 11.0f, 1.0f);

      AddTable(g, -4.0f, 8.8f, Mat(BrandRed, 0.3f));
      AddTable(g, 4.6f, 9.4f, Mat(BrandYellow, 0.3f));
      AddTable(g, -9.5f, 8.6f, Mat(BrandOrange, 0.3f));

      AddStringLights(g, 6.2f, 6.2f, 2.95f, 0.45f);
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

    // Day den: hai cot + chuoi bong den phat sang (emissive), trung xuong nhe o giua
    private void AddStringLights(Transform parent, float z, float halfSpan, float topY, float sag)
    {
      var pole = Mat(Charcoal, 0.3f);
      var poleHeight = topY - SidewalkTopY;
      for (var side = -1; side <= 1; side += 2)
      {
        AddCyl("LightPole", new Vector3(side * halfSpan, SidewalkTopY + poleHeight * 0.5f, z), 0.16f, poleHeight, pole, parent, false);
      }

      var warm = Mat(new Color(1f, 0.85f, 0.4f), 0.3f, true);
      var orange = Mat(new Color(1f, 0.6f, 0.25f), 0.3f, true);
      const int bulbs = 19;
      for (var i = 0; i < bulbs; i++)
      {
        var u = (i / (bulbs - 1f)) * 2f - 1f;
        var position = new Vector3(u * halfSpan, topY - sag * (1f - u * u), z);
        AddBall("Bulb", position, Vector3.one * 0.24f, i % 2 == 0 ? warm : orange, parent, false);
      }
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
        var anchor = new Vector3(side * 4.95f, 1.1f, 3.9f);
        AddCyl("BalloonStick", anchor + new Vector3(0f, -0.55f, 0f), 0.04f, 1.1f, steel, g, false);
        for (var i = 0; i < offsets.Length; i++)
        {
          AddBall("Balloon", anchor + offsets[i], new Vector3(0.45f, 0.55f, 0.45f), colors[(i + (side > 0 ? 1 : 0)) % colors.Length], g, false);
        }
      }
    }

    // ------------------------------------------------------------------
    // Khach hang tam (khoi hinh), dung sau cua so kieu game nau an. Chua co logic: chua di lai, chua goi mon.
    // Moi khach la 1 GameObject rieng trong "Customers" de sau nay thay bang model 3D / cho di chuyen.
    // ------------------------------------------------------------------
    private void BuildCustomers()
    {
      if (!_showCustomers) return;
      var g = Group("Customers");

      AddCustomer(g, OrderSlot.localPosition, new Color(0.24f, 0.26f, 0.32f), new Color(0.96f, 0.76f, 0.6f),
        new Color(0.36f, 0.22f, 0.12f), HairStyle.Short);
      AddCustomer(g, QueueSlots[0].localPosition, new Color(0.25f, 0.5f, 0.72f), new Color(0.88f, 0.66f, 0.5f),
        new Color(0.18f, 0.12f, 0.09f), HairStyle.Glasses);
      AddCustomer(g, QueueSlots[1].localPosition, new Color(0.93f, 0.9f, 0.86f), new Color(0.82f, 0.58f, 0.42f),
        new Color(0.5f, 0.3f, 0.14f), HairStyle.Long);
    }

    private enum HairStyle { Short, Long, Glasses }

    private void AddCustomer(Transform parent, Vector3 feet, Color shirtColor, Color skinColor, Color hairColor,
      HairStyle style)
    {
      var customer = new GameObject("Customer").transform;
      customer.SetParent(parent, false);
      customer.localPosition = new Vector3(feet.x, 0f, feet.z); // y = 0 ngang mat ban cho de tinh

      var shirt = Mat(shirtColor, 0.15f);
      var skin = Mat(skinColor, 0.2f);
      var hair = Mat(hairColor, 0.25f);
      var dark = Mat(Charcoal, 0.3f);
      var white = Mat(Color.white, 0.3f);
      var lips = Mat(new Color(0.72f, 0.3f, 0.3f), 0.3f);

      // Than (phan duoi mat ban bi tuong che)
      AddBox("Legs", new Vector3(0f, -0.9f, 0f), new Vector3(0.8f, 1.2f, 0.4f), dark, customer);
      AddBox("Torso", new Vector3(0f, 0.3f, 0f), new Vector3(1.15f, 1.3f, 0.55f), shirt, customer);
      AddBall("Shoulders", new Vector3(0f, 0.95f, 0f), new Vector3(1.35f, 0.65f, 0.6f), shirt, customer);
      for (var side = -1; side <= 1; side += 2)
      {
        AddBall("Arm", new Vector3(side * 0.66f, 0.45f, 0f), new Vector3(0.34f, 1.1f, 0.4f), shirt, customer);
        AddBall("Hand", new Vector3(side * 0.68f, -0.08f, -0.05f), Vector3.one * 0.26f, skin, customer);
      }

      // Dau va mat (mat nguoi choi nhin vao huong -z)
      const float headY = 1.75f;
      AddCyl("Neck", new Vector3(0f, 1.28f, 0f), 0.3f, 0.3f, skin, customer);
      AddBall("Head", new Vector3(0f, headY, 0f), new Vector3(0.95f, 1.05f, 0.9f), skin, customer);
      for (var side = -1; side <= 1; side += 2)
      {
        AddBall("EyeWhite", new Vector3(side * 0.18f, headY + 0.04f, -0.42f), new Vector3(0.19f, 0.16f, 0.08f), white, customer, false);
        AddBall("Pupil", new Vector3(side * 0.18f, headY + 0.04f, -0.47f), Vector3.one * 0.085f, dark, customer, false);
        AddBox("Brow", new Vector3(side * 0.19f, headY + 0.18f, -0.45f), new Vector3(0.2f, 0.045f, 0.05f), hair, customer, false, false);
        AddBall("Ear", new Vector3(side * 0.48f, headY, 0f), new Vector3(0.14f, 0.24f, 0.16f), skin, customer);
      }
      AddBall("Nose", new Vector3(0f, headY - 0.09f, -0.46f), new Vector3(0.13f, 0.17f, 0.13f), skin, customer, false);
      AddBox("Mouth", new Vector3(0f, headY - 0.27f, -0.42f), new Vector3(0.24f, 0.055f, 0.06f), lips, customer, false, false);

      // Toc
      AddBall("HairTop", new Vector3(0f, headY + 0.34f, 0.05f), new Vector3(1.04f, 0.62f, 1.0f), hair, customer);
      AddBall("HairBack", new Vector3(0f, headY + 0.05f, 0.18f), new Vector3(1.02f, 0.95f, 0.75f), hair, customer);
      if (style == HairStyle.Long)
      {
        for (var side = -1; side <= 1; side += 2)
        {
          AddBall("HairSide", new Vector3(side * 0.47f, headY - 0.3f, 0.05f), new Vector3(0.36f, 1.25f, 0.55f), hair, customer);
        }
      }
      if (style == HairStyle.Glasses)
      {
        for (var side = -1; side <= 1; side += 2)
        {
          AddBox("GlassTop", new Vector3(side * 0.19f, headY + 0.13f, -0.51f), new Vector3(0.27f, 0.035f, 0.03f), dark, customer, false, false);
          AddBox("GlassBottom", new Vector3(side * 0.19f, headY - 0.06f, -0.51f), new Vector3(0.27f, 0.035f, 0.03f), dark, customer, false, false);
          AddBox("GlassSide", new Vector3(side * 0.32f, headY + 0.035f, -0.51f), new Vector3(0.035f, 0.22f, 0.03f), dark, customer, false, false);
        }
        AddBox("GlassBridge", new Vector3(0f, headY + 0.09f, -0.51f), new Vector3(0.12f, 0.03f, 0.03f), dark, customer, false, false);
        AddBall("Beard", new Vector3(0f, headY - 0.38f, -0.22f), new Vector3(0.62f, 0.34f, 0.45f), hair, customer, false);
      }

      if (!_showOrderBubbles) return;

      // Bong bong goi mon ben trai khach (moi chi la hinh trang tri)
      var bubble = new Vector3(-0.98f, 1.55f, -0.1f);
      AddBox("Bubble", bubble, new Vector3(0.75f, 0.9f, 0.05f), white, customer, false, false);
      AddBox("BubbleTail", bubble + new Vector3(0.38f, -0.15f, 0f), new Vector3(0.2f, 0.2f, 0.04f), white, customer, false, false,
        new Vector3(0f, 0f, 45f));
      AddBurgerIcon(customer, bubble + new Vector3(-0.05f, 0.05f, -0.2f), 0.65f);
      AddBox("Patience", bubble + new Vector3(0.3f, 0f, -0.04f), new Vector3(0.07f, 0.75f, 0.02f),
        Mat(new Color(0.3f, 0.8f, 0.25f), 0.2f), customer, false, false);
    }

    // ------------------------------------------------------------------
    // Toa nha nen doi dien: chi thay phan chan (camera nhin tu tren xuong), nen tap trung cua hang tang tret
    // ------------------------------------------------------------------
    private void BuildBackdrop()
    {
      var g = Group("Backdrop");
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

    // Burger nho tu cac khoi tron (icon tren bang hieu)
    private void AddBurgerIcon(Transform parent, Vector3 center, float s)
    {
      var bun = Mat(new Color(0.93f, 0.66f, 0.3f), 0.3f);
      var patty = Mat(new Color(0.33f, 0.16f, 0.08f), 0.3f);
      var tomato = Mat(new Color(0.85f, 0.15f, 0.1f), 0.3f);
      var lettuce = Mat(new Color(0.3f, 0.75f, 0.2f), 0.3f);

      AddCyl("IconBottomBun", center + new Vector3(0f, -0.33f * s, 0f), 0.8f * s, 0.14f * s, bun, parent, false);
      AddCyl("IconPatty", center + new Vector3(0f, -0.22f * s, 0f), 0.86f * s, 0.12f * s, patty, parent, false);
      AddCyl("IconTomato", center + new Vector3(0f, -0.14f * s, 0f), 0.8f * s, 0.05f * s, tomato, parent, false);
      AddCyl("IconLettuce", center + new Vector3(0f, -0.09f * s, 0f), 0.92f * s, 0.05f * s, lettuce, parent, false);
      AddBall("IconTopBun", center + new Vector3(0f, 0.1f * s, 0f), new Vector3(0.84f * s, 0.52f * s, 0.84f * s), bun, parent, false);
    }

    private void OnDestroy()
    {
      foreach (var material in _owned)
      {
        if (material != null) Destroy(material);
      }
      _owned.Clear();
      _materials.Clear();
      if (_root != null) Destroy(_root.gameObject);
    }
  }
}