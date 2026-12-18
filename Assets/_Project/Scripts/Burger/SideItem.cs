using HandTrackingProject.Interaction;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  public enum SideType { Fries, Soda }

  // Gan len moi mon phu (hop khoai, ly nuoc). Biet minh la loai gi.
  // Khay phuc vu (SideTray) hut mon vao vong tron: SnapTo() khoa tai cho, cam len thi tu nha ra.
  [RequireComponent(typeof(HandInteractable))]
  public class SideItem : MonoBehaviour
  {
    public SideType Type { get; private set; }
    public bool IsLocked { get; private set; }

    private HandInteractable _hand;
    private Rigidbody _body;
    private Vector3 _snapTarget;
    private bool _snapping;

    public void Setup(SideType type) => Type = type;

    private void Awake()
    {
      _hand = GetComponent<HandInteractable>();
      _body = GetComponent<Rigidbody>();
    }

    private void OnEnable()
    {
      if (_hand == null) _hand = GetComponent<HandInteractable>();
      _hand.Grabbed += OnGrabbed;
    }

    private void OnDisable()
    {
      if (_hand != null) _hand.Grabbed -= OnGrabbed;
    }

    // Bay vao vong tron roi khoa cung (kinematic) cho khong truot / bi day
    public void SnapTo(Vector3 position)
    {
      IsLocked = true;
      _snapping = true;
      _snapTarget = position;
      if (_body != null)
      {
        if (!_body.isKinematic)
        {
          _body.linearVelocity = Vector3.zero;
          _body.angularVelocity = Vector3.zero;
        }
        _body.isKinematic = true;
      }
    }

    public void Unlock()
    {
      IsLocked = false;
      _snapping = false;
      if (_body != null) _body.isKinematic = false;
    }

    private void OnGrabbed(HandInteractable item) => Unlock();

    private void Update()
    {
      if (!_snapping) return;
      transform.position = Vector3.MoveTowards(transform.position, _snapTarget, 10f * Time.deltaTime);
      if ((transform.position - _snapTarget).sqrMagnitude > 1e-6f) return;
      _snapping = false;
      transform.rotation = Quaternion.identity;
    }
  }
}