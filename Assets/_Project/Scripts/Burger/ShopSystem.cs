using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Noi tat ca lai: khay phuc vu, khu chien khoai, may nuoc ngot, the mon phu, Shop, do trang tri,
  // dong nguyen lieu day khay, don dep cho cac khu moi, bang ron "MO KHOA".
  // Tu them vao object co OrderManager luc bam Play (khong can sua BurgerSceneBuilder, khong can keo tha gi).
  // Vi tri cac khu nam o StationLayout.
  public class ShopSystem : MonoBehaviour
  {
    private FoodTruckEnvironment _env;
    private OrderManager _orders;
    private SideTray _tray;
    private ShopDecorations _decor;
    private FryStation _fryer;
    private SodaMachine _soda;
    private float _plateX, _plateZ;
    private bool _cleanedUp;     // da qua buoc don dep (sau khi cac he thong khac tao xong bong do...)
    private bool _trashMoved;

    // Bang ron "MO KHOA": hien khi bat dau van choi
    private readonly List<string> _news = new List<string>();
    private string _bannerTitle = "", _bannerText = "";
    private float _bannerUntil;
    private GUIStyle _bannerBig, _bannerSmall;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
      var orders = FindFirstObjectByType<OrderManager>();
      if (orders != null && orders.GetComponent<ShopSystem>() == null) orders.gameObject.AddComponent<ShopSystem>();
    }

    private IEnumerator Start()
    {
      _orders = GetComponent<OrderManager>();

      GameObject plate = null;
      var waited = 0f;
      while (_env == null || !_env.IsBuilt || plate == null)
      {
        _env = FindFirstObjectByType<FoodTruckEnvironment>();
        plate = GameObject.Find("Plate");
        waited += Time.unscaledDeltaTime;
        if (waited > 10f)
        {
          Debug.LogWarning("ShopSystem: food truck or plate was not built, disabling.");
          enabled = false;
          yield break;
        }
        yield return null;
      }

      _plateX = plate.transform.position.x;
      _plateZ = plate.transform.position.z;

      _tray = new GameObject("SideTray").AddComponent<SideTray>();
      _tray.Configure(_env, _plateX, _plateZ);

      gameObject.AddComponent<SidesHUD>().Setup(_tray);
      gameObject.AddComponent<ShopUI>();
      gameObject.AddComponent<BinPiles>();
      _decor = gameObject.AddComponent<ShopDecorations>();
      _decor.Initialize(_env);

      if (_orders != null) _orders.GameStarted += ShowBanner;
      ShopCatalog.Changed += OnShopChanged;
      Refresh(false);

      // Doi cac he thong khac (DepthLook tao bong do...) xong roi moi don dep
      yield return new WaitForSecondsRealtime(1f);
      _cleanedUp = true;
      Declutter();
    }

    private void OnShopChanged() => Refresh(true);

    private void Refresh(bool animate)
    {
      if (ShopCatalog.Owns("fries") && _fryer == null) BuildFries(animate);
      if (ShopCatalog.Owns("soda") && _soda == null) BuildSoda(animate);
      if (_decor != null)
      {
        _decor.Refresh();
        PlaceDecor();
      }
      if (_cleanedUp) Declutter();
    }

    private void BuildFries(bool animate)
    {
      _fryer = new GameObject("FryStation").AddComponent<FryStation>();
      _fryer.Build(_env, animate);
      SpawnBin("RawFriesBin", SideType.Fries, StationLayout.RawFriesBin, "RAW FRIES");
      _tray.EnableSlot(SideType.Fries);
      if (animate) _news.Add("FRYER INSTALLED!|Fry raw fries on the left, then put them on the tray.");
    }

    private void BuildSoda(bool animate)
    {
      _soda = new GameObject("SodaMachine").AddComponent<SodaMachine>();
      _soda.Build(_env, animate);
      SpawnBin("CupBin", SideType.Soda, StationLayout.CupBin, "CUPS");
      _tray.EnableSlot(SideType.Soda);
      if (animate) _news.Add("SODA MACHINE INSTALLED!|Put a cup under a tap, wait until full, then serve it.");
    }

    private void SpawnBin(string objectName, SideType type, Vector3 position, string label)
    {
      var go = new GameObject(objectName);
      go.transform.position = position;
      go.AddComponent<SideSpawner>().Configure(type, _env, 1.0f, 0.8f, label);
    }

    // ---------------- Don dep cho cac khu moi ----------------

    private void Declutter()
    {
      // Hop hamburger tren ban chiem cho (cung bong do cua no)
      DestroyByName("BurgerBox");
      DestroyByName("ContactShadow BurgerBox");

      // Thung rac dich sang phai de nhuong cho vong nuoc (va bong cua no)
      if (!_trashMoved)
      {
        var trash = GameObject.Find("TrashBin");
        if (trash != null)
        {
          var shift = Vector3.right * StationLayout.TrashShiftX;
          trash.transform.position += shift;
          var shadow = GameObject.Find("ContactShadow TrashBin");
          if (shadow != null) shadow.transform.position += shift;
          _trashMoved = true;
        }
      }

      if (_fryer == null && _soda == null) return;
      HideByName("PrepRing");   // tham tron cu quanh dia: thay bang tam khay phuc vu
      HideByName("PrepMat");

      // May tinh tien / chai sot / ly giay trang tri nam cho may moi thi cat bot
      var interior = _env.OrderSlot.root.Find("Interior");
      if (interior == null) return;
      foreach (Transform child in interior)
      {
        if (!child.gameObject.activeSelf) continue;
        var p = child.position;
        if (p.y > 1.5f) continue; // day den, co: giu
        var leftZone = _fryer != null && p.x < -4.9f && p.z > 0.4f;
        var rightZone = _soda != null && p.x > 4.9f && p.z > -0.3f;
        if (!leftZone && !rightZone) continue;

        child.gameObject.SetActive(false);
        HideByName("ContactShadow " + child.name);
      }
    }

    // Do trang tri bi may che thi dem sang cho nhin thay duoc
    private void PlaceDecor()
    {
      var root = GameObject.Find("ShopDecorations");
      if (root == null) return;

      foreach (Transform c in root.transform)
      {
        switch (c.name)
        {
          case "PotPlant": c.position = new Vector3(-4.7f, 0.08f, 2.7f); break;
          case "TipJar": c.position = new Vector3(5.5f, 0f, 0.55f); break;
          case "RetroRadio": c.position = new Vector3(-6.0f, 0f, 0.95f); break;
          case "LuckyCat": c.position = new Vector3(4.9f, 0.08f, 2.7f); break;
          case "FlowerBox": c.position = new Vector3(Mathf.Sign(c.position.x) * 4.1f, 0f, 3.6f); break;
        }
      }
    }

    private static void DestroyByName(string objectName)
    {
      var go = GameObject.Find(objectName);
      if (go != null) Destroy(go);
    }

    private static void HideByName(string objectName)
    {
      var go = GameObject.Find(objectName);
      if (go != null) go.SetActive(false);
    }

    // ---------------- Bang ron MO KHOA ----------------

    private void ShowBanner()
    {
      if (_news.Count == 0) return;
      var parts = _news[0].Split('|');
      _bannerTitle = parts[0];
      _bannerText = parts.Length > 1 ? parts[1] : "";
      _news.RemoveAt(0);
      _bannerUntil = Time.unscaledTime + 4.5f;
      // Con tin nua thi hien tiep o van sau
    }

    private void OnGUI()
    {
      if (Time.unscaledTime >= _bannerUntil) return;

      if (_bannerBig == null)
      {
        _bannerBig = UiKit.Style(26, TextAnchor.MiddleCenter);
        _bannerSmall = UiKit.Style(15, TextAnchor.MiddleCenter);
      }

      GUI.depth = -20;
      var scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 3f);
      var saved = GUI.matrix;
      GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

      var remaining = _bannerUntil - Time.unscaledTime;
      var age = 4.5f - remaining;
      var alpha = Mathf.Clamp01(remaining / 0.4f) * Mathf.Clamp01(age / 0.15f);
      var slide = (1f - Mathf.Clamp01(age / 0.25f)) * -30f;

      var safe = Screen.safeArea;
      var centerX = (safe.xMin + safe.xMax) * 0.5f / scale;
      var height = Screen.height / scale;
      var rect = new Rect(centerX - 250f, height * 0.27f + slide, 500f, 84f);

      var accent = new Color(1f, 0.72f, 0.2f, alpha);
      UiKit.Fill(new Rect(rect.x - 3f, rect.y - 3f, rect.width + 6f, rect.height + 6f), accent, 22f);
      UiKit.Fill(rect, new Color(0.09f, 0.11f, 0.15f, 0.95f * alpha), 20f);
      UiKit.Label(new Rect(rect.x, rect.y + 8f, rect.width, 34f), "NEW!  " + _bannerTitle, _bannerBig, accent);
      UiKit.Label(new Rect(rect.x + 10f, rect.y + 46f, rect.width - 20f, 28f), _bannerText, _bannerSmall,
        new Color(1f, 1f, 1f, alpha));

      GUI.matrix = saved;
    }

    private void OnDestroy()
    {
      ShopCatalog.Changed -= OnShopChanged;
      if (_orders != null) _orders.GameStarted -= ShowBanner;
    }
  }
}