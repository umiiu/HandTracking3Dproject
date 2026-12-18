using System.Collections.Generic;
using HandTrackingProject.Interaction;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Cai tham do-vang quanh chuong = "khay phuc vu" mon phu. Mon phu tha len day (khong dang cam)
  // thi duoc tinh. OrderManager hoi Check() khi giao don, va xoa sach bang ClearTray() sau moi don.
  public class SideTray : MonoBehaviour
  {
    private readonly Collider[] _hits = new Collider[32];
    private readonly List<SideItem> _items = new List<SideItem>();
    private readonly int[] _counts = new int[2];
    private float _radius = 1.15f;

    public void Configure(Vector3 center, float radius)
    {
      transform.position = center;
      _radius = radius;
    }

    // So mon loai nay dang nam tren tham
    public int Count(SideType type) => _counts[(int)type];

    private void Update() => Scan();

    private void Scan()
    {
      _items.Clear();
      _counts[0] = 0;
      _counts[1] = 0;

      var center = transform.position;
      var n = Physics.OverlapSphereNonAlloc(center + Vector3.up * 0.4f, _radius + 0.4f, _hits, ~0,
        QueryTriggerInteraction.Ignore);
      for (var i = 0; i < n; i++)
      {
        var item = _hits[i].GetComponent<SideItem>();
        if (item == null || _items.Contains(item)) continue;

        var hand = item.GetComponent<HandInteractable>();
        if (hand != null && hand.IsHeld) continue;

        var p = item.transform.position;
        if (p.y > 0.9f) continue;
        var dx = p.x - center.x;
        var dz = p.z - center.z;
        if (dx * dx + dz * dz > _radius * _radius) continue;

        _items.Add(item);
        _counts[(int)item.Type]++;
      }
    }

    // Chuoi rong = dung. Nguoc lai: "need fries", "extra soda"...
    public string Check(IReadOnlyList<SideType> required)
    {
      Scan();
      var need = new int[2];
      for (var i = 0; i < required.Count; i++) need[(int)required[i]]++;

      for (var t = 0; t < 2; t++)
      {
        if (_counts[t] < need[t]) return "need " + NameOf(t);
      }
      for (var t = 0; t < 2; t++)
      {
        if (_counts[t] > need[t]) return "extra " + NameOf(t);
      }
      return "";
    }

    public void ClearTray()
    {
      Scan();
      foreach (var item in _items)
      {
        if (item != null) Destroy(item.gameObject);
      }
      _items.Clear();
      _counts[0] = 0;
      _counts[1] = 0;
    }

    private static string NameOf(int type) => type == (int)SideType.Fries ? "fries" : "soda";
  }
}