using System;
using UnityEngine;

namespace HandTrackingProject.Interaction
{
  // Gan len vat nao muon cam duoc. Vat can co Collider; Rigidbody se tu duoc them.
  // MOI: tha tay la vat ROI NHANH (xem muc "Tha tay: roi nhanh"), khong troi lo lung nua.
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

    [Header("Tha tay: roi nhanh")]
    [Tooltip("Vua tha la vat co van toc di xuong it nhat bang nay (don vi Unity / giay). Lon = roi ngay.")]
    [SerializeField] private float _releaseDownSpeed = 8f;
    [Tooltip("Luc keo xuong CONG THEM vao trong luc (9.81) cho toi khi vat cham vat khac. Lon = roi nhanh hon.")]
    [SerializeField] private float _extraGravity = 45f;
    [Tooltip("Giu lai bao nhieu van toc NGANG luc tha. 0 = roi thang dung cho vong chi bao, 1 = nem di nhu truoc.")]
    [Range(0f, 1f)] [SerializeField] private float _releaseHorizontalKeep = 0.35f;
    [Tooltip("Luc keo them chi keo dai toi da bay nhieu giay (phong khi vat khong cham gi).")]
    [SerializeField] private float _dropBoostMaxSeconds = 1.2f;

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
    private float _boostUntil;        // den thoi diem nay (Time.time) con keo them xuong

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
      _boostUntil = 0f;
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
      _body.useGravity = _originalUseGravity; // tra lai nhu ban dau
      _feedbackFactor = 1f;
      SetColor(_normalColor);

      // Roi NGAY: it truot ngang (de roi dung cho vong chi bao) va co van toc xuong san, khong lo lung nua
      if (!_body.isKinematic)
      {
        var v = _body.linearVelocity;
        v.x *= _releaseHorizontalKeep;
        v.z *= _releaseHorizontalKeep;
        v.y = Mathf.Min(v.y, -_releaseDownSpeed);
        _body.linearVelocity = v;
        _body.angularVelocity = Vector3.zero;
      }
      _boostUntil = Time.time + _dropBoostMaxSeconds;

      Released?.Invoke(this);
    }

    private void FixedUpdate()
    {
      if (!IsHeld)
      {
        // Vua tha: keo them xuong cho toi khi cham vat khac
        if (Time.time < _boostUntil && !_body.isKinematic && _body.useGravity)
          _body.AddForce(Vector3.down * _extraGravity, ForceMode.Acceleration);
        return;
      }

      // Keo vat bang van toc (khong dich chuyen tuc thoi) de van va cham voi vat khac
      var velocity = (_target - _body.position) * _followStrength;
      _body.linearVelocity = Vector3.ClampMagnitude(velocity, _maxSpeed);
      _body.angularVelocity = Vector3.zero;
    }

    // Cham ban / dia / vat khac thi thoi keo them, de vat nam yen binh thuong
    private void OnCollisionEnter(Collision collision)
    {
      _boostUntil = 0f;
    }

    private void SetColor(Color color)
    {
      if (_renderer != null) _renderer.material.color = color;
    }
  }
}
