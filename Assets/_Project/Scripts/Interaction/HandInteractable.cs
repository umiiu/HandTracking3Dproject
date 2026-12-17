using System;
using UnityEngine;

namespace HandTrackingProject.Interaction
{
  // Gan len vat nao muon cam duoc. Vat can co Collider; Rigidbody se tu duoc them.
  [RequireComponent(typeof(Rigidbody))]
  public class HandInteractable : MonoBehaviour
  {
    [SerializeField] private float _followStrength = 35f; // cao hon = vat dinh sat tay hon (it tre)
    [SerializeField] private float _maxSpeed = 25f;
    [SerializeField] private Color _hoverColor = Color.yellow;
    [SerializeField] private Color _heldColor = Color.red;

    [Header("Phan hoi bang do phong (cho vat khong co Renderer o goc, vd model 3D)")]
    [SerializeField] private float _hoverScale = 1.06f;
    [SerializeField] private float _heldScale = 1.1f;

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

    private Transform _feedback;      // phan "nhin" cua vat (vd model 3D), duoc phong to nhe de bao hieu
    private Vector3 _feedbackBaseScale = Vector3.one;
    private float _feedbackFactor = 1f;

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

    // Dung cho vat co phan hinh nam o doi tuong con (model 3D): hover/cam se phong to doi tuong do.
    public void SetFeedbackTarget(Transform target)
    {
      _feedback = target;
      _feedbackBaseScale = target != null ? target.localScale : Vector3.one;
    }

    private void Update()
    {
      if (_feedback == null) return;
      var goal = _feedbackBaseScale * _feedbackFactor;
      _feedback.localScale = Vector3.Lerp(_feedback.localScale, goal, 1f - Mathf.Exp(-Time.deltaTime / 0.05f));
    }

    public void SetHover(bool hover)
    {
      if (IsHeld) return;
      _feedbackFactor = hover ? _hoverScale : 1f;
      SetColor(hover ? _hoverColor : _normalColor);
    }

    public void BeginHold(Vector3 handPoint)
    {
      IsHeld = true;
      _offset = _body.position - handPoint; // giu nguyen cho cam, vat khong nhay vao giua tay
      _target = _body.position;
      _body.useGravity = false;
      _feedbackFactor = _heldScale;
      SetColor(_heldColor);
      Grabbed?.Invoke(this);
    }

    // Tinh lai khoang lech khi DIEM CAM doi (vd: chum <-> nam) ma vat dang duoc cam.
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
      _feedbackFactor = 1f;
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