using HandTrackingProject.Interaction;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // THUNG RAC: nguyen lieu / mon phu duoc THA ra phia tren mieng thung thi thu nho dan roi bien mat.
  // Them viec don ban: bat dau van moi / choi lai / ve man hinh Start thi xoa het do cu
  // (cac khay tu sinh cai moi). BurgerSceneBuilder tu tao, khong can gan tay.
  public class TrashBin : MonoBehaviour
  {
    private const int MaxFalling = 8;

    [Tooltip("Tha trong ban kinh nay quanh tam thung la bi bo.")]
    [SerializeField] private float _radius = 0.51f;
    [SerializeField] private float _height = 0.5f;
    [Tooltip("Vat cao hon mieng thung bao nhieu thi doi no roi xuong them moi xoa.")]
    [SerializeField] private float _catchReach = 0.6f;
    [SerializeField] private float _shrinkSeconds = 0.25f;

    private readonly Collider[] _found = new Collider[16];
    private readonly Transform[] _falling = new Transform[MaxFalling];
    private readonly Vector3[] _fromPosition = new Vector3[MaxFalling];
    private readonly Vector3[] _fromScale = new Vector3[MaxFalling];
    private readonly float[] _age = new float[MaxFalling];
    private OrderManager _orders;

    public void Configure(OrderManager orders, float radius, float height)
    {
      _radius = radius;
      _height = height;
      _orders = orders;
      if (_orders == null) return;
      _orders.GameStarted += ClearAllFood;
      _orders.ReturnedToTitle += ClearAllFood;
    }

    private void OnDestroy()
    {
      if (_orders == null) return;
      _orders.GameStarted -= ClearAllFood;
      _orders.ReturnedToTitle -= ClearAllFood;
    }

    // Tha o vi tri nay thi co vao thung khong? (dung cho vong bao cho tha)
    public bool WillCatch(Bounds bounds, out Vector3 landing, out float radius)
    {
      landing = transform.position + Vector3.up * _height;
      radius = _radius;
      return IsOverMouth(bounds.center);
    }

    private bool IsOverMouth(Vector3 world)
    {
      var d = world - transform.position;
      if (d.y < 0f) return false;
      d.y = 0f;
      return d.sqrMagnitude <= _radius * _radius;
    }

    private void FixedUpdate()
    {
      var reach = _height + _catchReach;
      var center = transform.position + Vector3.up * (reach * 0.5f);
      var half = new Vector3(_radius, reach * 0.5f, _radius);
      var count = Physics.OverlapBoxNonAlloc(center, half, _found, Quaternion.identity, ~0,
        QueryTriggerInteraction.Ignore);

      for (var i = 0; i < count; i++)
      {
        var ingredient = _found[i].GetComponent<Ingredient>();
        var side = ingredient == null ? _found[i].GetComponent<SideItem>() : null;
        if (ingredient == null && side == null) continue;

        var hand = _found[i].GetComponent<HandInteractable>();
        if (hand != null && hand.IsHeld) continue;
        if (ingredient != null && ingredient.IsPlaced) continue;

        var position = _found[i].transform.position;
        if (!IsOverMouth(position) || position.y - transform.position.y > reach) continue;

        Swallow(ingredient != null ? (Component)ingredient : side);
      }
    }

    private void Swallow(Component item)
    {
      var slot = -1;
      for (var i = 0; i < MaxFalling; i++)
      {
        if (_falling[i] == null) { slot = i; break; }
      }
      if (slot < 0) return; // dang xoa qua nhieu vat cung luc: frame sau thu lai

      var body = item.GetComponent<Rigidbody>();
      if (body != null)
      {
        if (!body.isKinematic)
        {
          body.linearVelocity = Vector3.zero;
          body.angularVelocity = Vector3.zero;
        }
        body.isKinematic = true;
      }
      // Tat va cham de tay khong nhat lai va dia khong hut trong luc dang bien mat
      foreach (var c in item.GetComponentsInChildren<Collider>()) c.enabled = false;

      _falling[slot] = item.transform;
      _fromPosition[slot] = item.transform.position;
      _fromScale[slot] = item.transform.localScale;
      _age[slot] = 0f;
    }

    private void Update()
    {
      var target = transform.position + Vector3.up * _height;
      for (var i = 0; i < MaxFalling; i++)
      {
        var t = _falling[i];
        if (t == null) continue;

        _age[i] += Time.deltaTime;
        var k = Mathf.Clamp01(_age[i] / Mathf.Max(0.01f, _shrinkSeconds));
        t.position = Vector3.Lerp(_fromPosition[i], target, k);
        t.localScale = _fromScale[i] * Mathf.Lerp(1f, 0.05f, k);
        if (k < 1f) continue;

        Destroy(t.gameObject);
        _falling[i] = null;
      }
    }

    private void ClearAllFood()
    {
      foreach (var item in FindObjectsByType<Ingredient>(FindObjectsSortMode.None))
        Destroy(item.gameObject);
      foreach (var item in FindObjectsByType<SideItem>(FindObjectsSortMode.None))
        Destroy(item.gameObject);
    }
  }
}