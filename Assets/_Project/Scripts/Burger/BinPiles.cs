using System.Collections;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // DONG NGUYEN LIEU DAY KHAY: moi khay trong 6 khay co mot dong ban sao (chi de nhin) cua chinh nguyen lieu do,
  // nguyen lieu that (cai cam duoc) nam tren dinh dong. Lay mot cai thi cai khac hien len tren cung, dong khong vo.
  // ShopSystem tu them component nay, khong can sua BurgerSceneBuilder.
  public class BinPiles : MonoBehaviour
  {
    private const float BinFloor = 0.1f;   // cao do day khay (khop BurgerSceneBuilder)

    [Tooltip("Dong cao bao nhieu (don vi Unity) so voi day khay. Cao hon = day hon, nhung nho cham den tay.")]
    [SerializeField] private float _pileHeight = 0.3f;

    private IEnumerator Start()
    {
      FoodTruckEnvironment env = null;
      var waited = 0f;
      while (env == null || !env.IsBuilt)
      {
        env = FindFirstObjectByType<FoodTruckEnvironment>();
        waited += Time.unscaledDeltaTime;
        if (waited > 10f)
        {
          enabled = false;
          yield break;
        }
        yield return null;
      }

      // Cho cac khay sinh xong nguyen lieu dau tien (va Cookable chay Start de thit co mau song)
      yield return new WaitForSecondsRealtime(0.6f);
      foreach (var spawner in FindObjectsByType<IngredientSpawner>(FindObjectsSortMode.None)) BuildPile(spawner);
    }

    private void BuildPile(IngredientSpawner spawner)
    {
      var source = NearestIngredient(spawner.transform.position);
      if (source == null) return;

      var thickness = Mathf.Max(0.03f, source.Thickness);
      var step = thickness * 0.8f;
      var count = Mathf.Clamp(Mathf.CeilToInt(_pileHeight / step), 3, 9);
      var top = (count - 1) * step + thickness;

      var origin = spawner.transform.position;
      var root = new GameObject("Pile " + spawner.Type).transform;
      root.SetParent(transform, false);

      var visual = source.transform.Find("Visual");
      for (var k = 0; k < count; k++)
      {
        var layer = new GameObject("Layer").transform;
        layer.SetParent(root, false);
        layer.position = new Vector3(origin.x + Random.Range(-0.07f, 0.07f), BinFloor + k * step + thickness * 0.5f,
          origin.z + Random.Range(-0.06f, 0.06f));
        layer.rotation = Quaternion.Euler(Random.Range(-4f, 4f), Random.Range(0f, 360f), Random.Range(-4f, 4f));

        if (visual != null) CloneModel(visual, layer);
        else CloneBlock(source, layer);
      }

      // San vo hinh o dinh dong de nguyen lieu that nam yen tren do
      var platform = new GameObject("PileTop");
      platform.transform.SetParent(root, false);
      platform.transform.position = new Vector3(origin.x, BinFloor + top - 0.01f, origin.z);
      platform.AddComponent<BoxCollider>().size = new Vector3(1.1f, 0.02f, 0.9f);

      spawner.SetPile(top);
    }

    // Nguyen lieu (chua bi cam / chua len dia) gan khay nhat
    private static Ingredient NearestIngredient(Vector3 position)
    {
      Ingredient best = null;
      var bestDistance = 0.4f * 0.4f;
      foreach (var item in FindObjectsByType<Ingredient>(FindObjectsSortMode.None))
      {
        if (item.IsHeld || item.IsPlaced) continue;
        var d = item.transform.position - position;
        d.y = 0f;
        if (d.sqrMagnitude > bestDistance) continue;
        best = item;
        bestDistance = d.sqrMagnitude;
      }
      return best;
    }

    // Ban sao phan hinh cua model, giu nguyen mau (ke ca mau "thit song" cua patty)
    private static void CloneModel(Transform visual, Transform holder)
    {
      var clone = Instantiate(visual.gameObject, holder, false).transform;
      foreach (var c in clone.GetComponentsInChildren<Collider>()) Destroy(c);

      var from = visual.GetComponentsInChildren<Renderer>();
      var to = clone.GetComponentsInChildren<Renderer>();
      var block = new MaterialPropertyBlock();
      for (var i = 0; i < Mathf.Min(from.Length, to.Length); i++)
      {
        to[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var materials = from[i].sharedMaterials.Length;
        for (var m = 0; m < materials; m++)
        {
          from[i].GetPropertyBlock(block, m);
          to[i].SetPropertyBlock(block, m);
        }
      }
    }

    // Nguyen lieu chua co model: dung khoi hop cung mau
    private static void CloneBlock(Ingredient source, Transform holder)
    {
      var sourceRenderer = source.GetComponent<Renderer>();
      if (sourceRenderer == null) return;

      var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
      Destroy(block.GetComponent<Collider>());
      block.transform.SetParent(holder, false);
      block.transform.localScale = source.transform.localScale;
      var r = block.GetComponent<Renderer>();
      r.sharedMaterial = sourceRenderer.sharedMaterial;
      r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
  }
}