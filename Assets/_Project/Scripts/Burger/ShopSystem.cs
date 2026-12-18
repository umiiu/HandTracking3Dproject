using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Noi tat ca lai: khay mon phu, khay phuc vu quanh chuong, the mon phu, Shop, do trang tri.
  // Tu them vao object co OrderManager luc bam Play (khong can sua BurgerSceneBuilder, khong can keo tha gi).
  public class ShopSystem : MonoBehaviour
  {
    // Vi tri 2 khay mon phu tren mat ban: ben trai va ben phai hang khay nguyen lieu (z = 1.7)
    private static readonly Vector3 FriesBinPosition = new Vector3(-4.85f, 0f, 1.7f);
    private static readonly Vector3 SodaBinPosition = new Vector3(4.85f, 0f, 1.7f);

    private FoodTruckEnvironment _env;
    private SideTray _tray;
    private ShopDecorations _decor;
    private readonly Dictionary<SideType, SideSpawner> _spawners = new Dictionary<SideType, SideSpawner>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
      var orders = FindFirstObjectByType<OrderManager>();
      if (orders != null && orders.GetComponent<ShopSystem>() == null) orders.gameObject.AddComponent<ShopSystem>();
    }

    private IEnumerator Start()
    {
      GameObject bell = null;
      var waited = 0f;
      while (_env == null || !_env.IsBuilt || bell == null)
      {
        _env = FindFirstObjectByType<FoodTruckEnvironment>();
        bell = GameObject.Find("Bell");
        waited += Time.unscaledDeltaTime;
        if (waited > 10f)
        {
          Debug.LogWarning("ShopSystem: food truck or bell was not built, disabling.");
          enabled = false;
          yield break;
        }
        yield return null;
      }

      // Khay phuc vu = cai tham do-vang quanh chuong
      var pad = new Vector3(bell.transform.position.x, 0f, bell.transform.position.z);
      _tray = new GameObject("SideTray").AddComponent<SideTray>();
      _tray.Configure(pad, 1.15f);

      gameObject.AddComponent<SidesHUD>().Setup(_tray);
      gameObject.AddComponent<ShopUI>();
      _decor = gameObject.AddComponent<ShopDecorations>();
      _decor.Initialize(_env);

      ShopCatalog.Changed += Refresh;
      Refresh();
    }

    private void Refresh()
    {
      EnsureSide("fries", SideType.Fries, FriesBinPosition);
      EnsureSide("soda", SideType.Soda, SodaBinPosition);
      if (_decor != null) _decor.Refresh();
    }

    private void EnsureSide(string id, SideType type, Vector3 position)
    {
      if (!ShopCatalog.Owns(id) || _spawners.ContainsKey(type)) return;

      var go = new GameObject("SideBin " + type);
      go.transform.position = position;
      var spawner = go.AddComponent<SideSpawner>();
      spawner.Configure(type, _env);
      _spawners[type] = spawner;
    }

    private void OnDestroy()
    {
      ShopCatalog.Changed -= Refresh;
    }
  }
}