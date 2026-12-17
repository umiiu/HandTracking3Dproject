using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Cai dia. Moi nguyen lieu tha vao vung "hut" phia tren dia se tu khop len chong, tu duoi len tren.
  // Lop da khop bi khoa cung (kinematic) nen khong rung, khong bi tay day do.
  public class BurgerPlate : MonoBehaviour
  {
    [Tooltip("Diem mat tren cua dia. De trong = tu lay mat tren cua Collider.")]
    [SerializeField] private Transform _stackOrigin;
    [Header("Vung hut nguyen lieu (phia tren dinh chong)")]
    [SerializeField] private float _snapWidth = 1.6f;
    [SerializeField] private float _snapHeight = 0.5f;
    [SerializeField] private float _snapDepth = 2f;
    [Tooltip("Khe ho nho giua cac lop de khong bi nhap vao nhau.")]
    [SerializeField] private float _layerGap = 0.01f;
    [Header("Debug")]
    [SerializeField] private bool _showDebugText = false;

    // Bao cho code khac (don hang, diem...) khi chong thay doi
    public event Action StackChanged;

    private readonly List<Ingredient> _stack = new List<Ingredient>();
    private readonly Collider[] _found = new Collider[16];
    private readonly StringBuilder _builder = new StringBuilder(128);
    private Collider _ownCollider;
    private string _debugText = "Plate: (empty)";

    // Thu tu tu DUOI len TREN
    public IReadOnlyList<Ingredient> Stack => _stack;

    private void Awake()
    {
      _ownCollider = GetComponent<Collider>();
    }

    private Vector3 GetOrigin()
    {
      if (_stackOrigin != null) return _stackOrigin.position;
      if (_ownCollider != null)
      {
        var b = _ownCollider.bounds;
        return new Vector3(b.center.x, b.max.y, b.center.z);
      }
      return transform.position;
    }

    private float StackHeight()
    {
      var height = 0f;
      for (var i = 0; i < _stack.Count; i++) height += _stack[i].Thickness + _layerGap;
      return height;
    }

    // Tha mot vat co khung bao 'bounds' ngay luc nay thi dia co hut khong? (dung cho vong bao cho tha)
    // landing = diem no se nam xuong (dinh chong hien tai), radius = co vong sang quanh dia.
    public bool WillCatch(Bounds bounds, out Vector3 landing, out float radius)
    {
      var origin = GetOrigin();
      landing = new Vector3(origin.x, origin.y + StackHeight(), origin.z);
      radius = _ownCollider != null ? _ownCollider.bounds.extents.x : _snapWidth * 0.5f;
      return Mathf.Abs(bounds.center.x - origin.x) <= _snapWidth * 0.5f + bounds.extents.x
             && Mathf.Abs(bounds.center.z - origin.z) <= _snapDepth * 0.5f + bounds.extents.z
             && bounds.min.y >= landing.y;
    }

    private void FixedUpdate()
    {
      var origin = GetOrigin();
      var top = origin.y + StackHeight();
      var center = new Vector3(origin.x, top + _snapHeight * 0.5f, origin.z);
      var half = new Vector3(_snapWidth, _snapHeight, _snapDepth) * 0.5f;

      var count = Physics.OverlapBoxNonAlloc(center, half, _found, Quaternion.identity,
        ~0, QueryTriggerInteraction.Ignore);

      for (var i = 0; i < count; i++)
      {
        var item = _found[i].GetComponent<Ingredient>();
        if (item == null || item.IsPlaced || item.IsHeld) continue;

        Place(item, origin);
        break; // moi lan chi khop mot cai, vong sau tinh lai chieu cao chong
      }
    }

    private void Place(Ingredient item, Vector3 origin)
    {
      var y = origin.y + StackHeight() + (item.PivotAtBottom ? 0f : item.Thickness * 0.5f);
      // Chi chinh X va Y; giu nguyen Z cua vat (mat phang choi)
      var position = new Vector3(origin.x, y, origin.z);
      item.PlaceOnPlate(this, position);
      _stack.Add(item);
      OnStackChanged();
    }

    // Nguyen lieu bi cam len: bo no va moi lop phia tren no (cac lop tren se roi xuong va tu khop lai)
    public void Detach(Ingredient item)
    {
      var index = _stack.IndexOf(item);
      if (index < 0) return;

      for (var i = _stack.Count - 1; i >= index; i--)
      {
        _stack[i].LeavePlate();
        _stack.RemoveAt(i);
      }
      OnStackChanged();
    }

    // Xoa sach chong (dung khi giao don xong, se dung o buoc sau)
    public void ClearStack()
    {
      var items = new List<Ingredient>(_stack);
      _stack.Clear();
      foreach (var item in items)
      {
        if (item != null) Destroy(item.gameObject);
      }
      OnStackChanged();
    }

    private void OnStackChanged()
    {
      _builder.Clear();
      _builder.Append("Plate: ");
      if (_stack.Count == 0) _builder.Append("(empty)");
      for (var i = 0; i < _stack.Count; i++)
      {
        if (i > 0) _builder.Append(" > ");
        _builder.Append(_stack[i].Type);
      }
      _debugText = _builder.ToString();
      StackChanged?.Invoke();
    }

    private void OnGUI()
    {
      if (!_showDebugText) return;
      GUI.color = new Color(0f, 0f, 0f, 0.65f);
      GUI.DrawTexture(new Rect(8, 96, 620, 28), Texture2D.whiteTexture);
      GUI.color = Color.white;
      GUI.Label(new Rect(16, 99, 610, 24), _debugText);
    }
  }
}