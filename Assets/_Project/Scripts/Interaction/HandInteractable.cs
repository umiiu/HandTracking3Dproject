using System;
using UnityEngine;

namespace HandTrackingProject.Interaction
{
  // Gan len vat nao muon cam duoc. Vat can co Collider; Rigidbody se tu duoc them.
  [RequireComponent(typeof(Rigidbody))]
  public class HandInteractable : MonoBehaviour
  {
    [SerializeField] private float _followStrength = 20f;
    [SerializeField] private float _maxSpeed = 15f;
    [SerializeField] private Color _hoverColor = Color.yellow;
    [SerializeField] private Color _heldColor = Color.red;

    // Code khac trong game dang ky vao day de biet vat bi cam/tha
    public event Action<HandInteractable> Grabbed;
    public event Action<HandInteractable> Released;

    public bool IsHeld { get; private set; }

    private Rigidbody _body;
    private Renderer _renderer;
    private Color _normalColor;
    private Vector3 _target;
    private Vector3 _offset;
    private bool _originalUseGravity; // nho trong luc ban dau de tra lai khi tha

    private void Awake()
    {
      _body = GetComponent<Rigidbody>();
      _renderer = GetComponent<Renderer>();
      _originalUseGravity = _body.useGravity;
    }

    private void Start()
    {
      if (_renderer != null) _normalColor = _renderer.material.color;
    }

    public void SetHover(bool hover)
    {
      if (!IsHeld) SetColor(hover ? _hoverColor : _normalColor);
    }

    public void BeginHold(Vector3 handPoint)
    {
      IsHeld = true;
      _offset = _body.position - handPoint; // giu nguyen cho cam, vat khong nhay vao giua tay
      _target = _body.position;
      _body.useGravity = false;
      SetColor(_heldColor);
      Grabbed?.Invoke(this);
    }

    // Dat vat nam TREN ban tay: day vat cham vao diem do
    public void BeginCarry(Vector3 supportPoint)
    {
      var collider = GetComponent<Collider>();
      var halfHeight = collider.bounds.extents.y;
      var sideOffset = _body.position.x - supportPoint.x;
      BeginHold(supportPoint);
      _offset = new Vector3(sideOffset, halfHeight, 0f);
      _target = supportPoint + _offset;
    }

    // Tinh lai khoang lech khi DIEM CAM doi (vd: chum <-> nam) ma vat dang duoc cam.
    // Khong goi cho vat dang nam tren long ban tay (Carry) vi no dung offset rieng.
    public void Rebase(Vector3 handPoint)
    {
      if (!IsHeld) return;
      _offset = _body.position - handPoint;
      _target = _body.position;
    }

    public void MoveHold(Vector3 handPoint)
    {
      _target = handPoint + _offset;
    }

    public void EndHold()
    {
      if (!IsHeld) return;
      IsHeld = false;
      _body.useGravity = _originalUseGravity; // tra lai nhu ban dau; van giu van toc nen co the nem vat
      SetColor(_normalColor);
      Released?.Invoke(this);
    }

    private void FixedUpdate()
    {
      if (!IsHeld) return;
      // Keo vat bang van toc (khong dich chuyen tuc thoi) de van va cham voi vat khac
      var velocity = (_target - _body.position) * _followStrength;
      _body.linearVelocity = Vector3.ClampMagnitude(velocity, _maxSpeed);
      _body.angularVelocity = Vector3.zero;
    }

    private void SetColor(Color color)
    {
      if (_renderer != null) _renderer.material.color = color;
    }
  }
}