using System.Collections.Generic;
using HandTrackingProject.Interaction;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // KHAY PHUC VU: tam khay do-vang quanh cai dia, co 2 vong tron cho mon phu: FRIES ben trai dia, SODA ben phai dia.
  // Tha mon phu len khay thi tu hut vao dung vong. Vong XANH = mon dung va san sang (khoai vang / ly day),
  // CAM = co mon nhung chua san sang (khoai song / chay, ly chua day).
  // OrderManager hoi Check() khi giao don va goi ClearTray() sau moi don. ShopSystem tao + goi EnableSlot().
  public class SideTray : MonoBehaviour, IDropTarget
  {
    private const float RingDiameter = 0.75f;

    private class Slot
    {
      public Vector3 Position;
      public bool Enabled;
      public SideItem Locked;
      public Renderer Ring;
    }

    private readonly Slot[] _slots = { new Slot(), new Slot() };
    private readonly List<SideItem> _items = new List<SideItem>();
    private readonly int[] _counts = new int[2];
    private readonly Collider[] _hits = new Collider[32];

    private FoodTruckEnvironment _env;
    private GameObject _mat;
    private Material _ringIdle, _ringDone, _ringWarn;
    private float _xMin, _xMax, _zMin, _zMax;

    public bool HasSlot(SideType type) => _slots[(int)type].Enabled;
    public Vector3 SlotPosition(SideType type) => _slots[(int)type].Position;

    // So mon loai nay dang nam tren khay (ke ca chua san sang)
    public int Count(SideType type) => _counts[(int)type];

    // Mon da nam trong vong VA san sang giao (khoai vang / ly day)
    public bool IsReady(SideType type)
    {
      var slot = _slots[(int)type];
      return slot.Enabled && slot.Locked != null && IsReadyItem(slot.Locked);
    }

    private static bool IsReadyItem(SideItem item)
    {
      var fry = item.GetComponent<Fryable>();
      if (fry != null) return fry.State == FryState.Golden;
      var cup = item.GetComponent<SodaCup>();
      return cup == null || cup.IsFull;
    }

    private void OnEnable() => DropTargets.All.Add(this);
    private void OnDisable() => DropTargets.All.Remove(this);

    public void Configure(FoodTruckEnvironment env, float plateX, float plateZ)
    {
      _env = env;
      _xMin = plateX - 2.55f;
      _xMax = plateX + 1.95f;
      _zMin = plateZ - 1.3f;
      _zMax = plateZ + 0.9f;

      _slots[(int)SideType.Fries].Position = new Vector3(plateX + StationLayout.FriesSlotDx, 0.03f, plateZ + StationLayout.SlotDz);
      _slots[(int)SideType.Soda].Position = new Vector3(plateX + StationLayout.SodaSlotDx, 0.03f, plateZ + StationLayout.SlotDz);

      _ringIdle = env.SharedMaterial(new Color(1f, 0.78f, 0.25f), 0.2f);
      _ringDone = env.SharedMaterial(new Color(0.4f, 0.9f, 0.35f), 0.2f);
      _ringWarn = env.SharedMaterial(new Color(1f, 0.5f, 0.15f), 0.2f);

      // Tam khay lon (chi hien khi da mua mon phu dau tien)
      _mat = new GameObject("TrayMat");
      _mat.transform.SetParent(transform, false);
      Flat("TrayRim", new Vector3(plateX - 0.3f, 0.004f, plateZ - 0.2f), new Vector3(4.5f, 0.008f, 2.2f),
        env.SharedMaterial(new Color(0.85f, 0.2f, 0.17f), 0.3f));
      Flat("TrayInner", new Vector3(plateX - 0.3f, 0.01f, plateZ - 0.2f), new Vector3(4.3f, 0.012f, 2.0f),
        env.SharedMaterial(new Color(0.98f, 0.78f, 0.25f), 0.3f));
      _mat.SetActive(false);
    }

    // Goi khi nguoi choi da mua mon phu: hien khay + ve vong tron cho mon do
    public void EnableSlot(SideType type)
    {
      var slot = _slots[(int)type];
      if (slot.Enabled || _env == null) return;
      slot.Enabled = true;
      _mat.SetActive(true);

      var ring = Disc("SlotRing " + type, slot.Position + Vector3.down * 0.01f, RingDiameter, _ringIdle);
      Disc("SlotInner " + type, slot.Position + Vector3.down * 0.008f, RingDiameter * 0.88f,
        _env.SharedMaterial(new Color(0.12f, 0.13f, 0.15f), 0.2f));
      slot.Ring = ring.GetComponent<Renderer>();
    }

    private void Flat(string objectName, Vector3 position, Vector3 size, Material material)
    {
      var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
      go.name = objectName;
      Destroy(go.GetComponent<Collider>());
      go.transform.SetParent(_mat.transform, false);
      go.transform.position = position;
      go.transform.localScale = size;
      var r = go.GetComponent<Renderer>();
      r.sharedMaterial = material;
      r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      r.receiveShadows = false;
    }

    private GameObject Disc(string objectName, Vector3 position, float diameter, Material material)
    {
      var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
      go.name = objectName;
      Destroy(go.GetComponent<Collider>());
      go.transform.SetParent(transform, false);
      go.transform.position = position;
      go.transform.localScale = new Vector3(diameter, 0.004f, diameter);
      var r = go.GetComponent<Renderer>();
      r.sharedMaterial = material;
      r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      r.receiveShadows = false;
      return go;
    }

    private void Update()
    {
      Scan();
      for (var i = 0; i < _slots.Length; i++)
      {
        var slot = _slots[i];
        if (!slot.Enabled || slot.Ring == null) continue;
        slot.Ring.sharedMaterial = slot.Locked == null ? _ringIdle : IsReadyItem(slot.Locked) ? _ringDone : _ringWarn;
      }
    }

    // Tim mon phu dang nam tren khay (khong tinh mon dang cam), dem theo loai, va hut mon vao vong cua no
    private void Scan()
    {
      _items.Clear();
      _counts[0] = 0;
      _counts[1] = 0;

      var center = new Vector3((_xMin + _xMax) * 0.5f, 0.4f, (_zMin + _zMax) * 0.5f);
      var half = new Vector3((_xMax - _xMin) * 0.5f, 0.6f, (_zMax - _zMin) * 0.5f);
      var n = Physics.OverlapBoxNonAlloc(center, half, _hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
      for (var i = 0; i < n; i++)
      {
        var item = _hits[i].GetComponent<SideItem>();
        if (item == null || _items.Contains(item)) continue;

        var hand = item.GetComponent<HandInteractable>();
        if (hand != null && hand.IsHeld) continue;

        var p = item.transform.position;
        if (p.y > 0.9f || p.x < _xMin || p.x > _xMax || p.z < _zMin || p.z > _zMax) continue;

        _items.Add(item);
        _counts[(int)item.Type]++;
      }

      for (var t = 0; t < _slots.Length; t++)
      {
        var slot = _slots[t];
        if (!slot.Enabled) continue;

        // Mon trong vong bi cam di / bi xoa thi vong trong tro lai
        if (slot.Locked != null && !_items.Contains(slot.Locked)) slot.Locked = null;
        if (slot.Locked != null) continue;

        foreach (var item in _items)
        {
          if ((int)item.Type != t || item.IsLocked) continue;
          item.SnapTo(slot.Position);
          slot.Locked = item;
          break;
        }
      }
    }

    // Tha mon phu xuong khay thi vong nao se nhan? (vong chi cho tha)
    public bool WillCatch(Component item, Bounds bounds, out Vector3 landing, out float radius)
    {
      landing = transform.position;
      radius = RingDiameter * 0.5f + 0.05f;
      var side = item.GetComponent<SideItem>();
      if (side == null || !_slots[(int)side.Type].Enabled) return false;

      var c = bounds.center;
      if (c.x < _xMin - bounds.extents.x || c.x > _xMax + bounds.extents.x) return false;
      if (c.z < _zMin - bounds.extents.z || c.z > _zMax + bounds.extents.z) return false;
      if (c.y < 0.2f) return false;

      landing = _slots[(int)side.Type].Position;
      return true;
    }

    // Chuoi rong = dung. Nguoc lai: "need fries", "extra soda", "fries are raw", "soda is not full"...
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

      foreach (var item in _items)
      {
        var fry = item.GetComponent<Fryable>();
        if (fry != null && fry.State == FryState.Raw) return "fries are raw";
        if (fry != null && fry.State == FryState.Burnt) return "fries are burnt";
        var cup = item.GetComponent<SodaCup>();
        if (cup != null && !cup.IsFull) return "soda is not full";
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
      for (var i = 0; i < _slots.Length; i++) _slots[i].Locked = null;
    }

    private static string NameOf(int type) => type == (int)SideType.Fries ? "fries" : "soda";
  }
}