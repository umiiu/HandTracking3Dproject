using HandTrackingProject.Interaction;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  public enum IngredientType { BottomBun, Patty, Cheese, Lettuce, Tomato, TopBun }

  // Gan len moi nguyen lieu. Biet minh la loai gi, day bao nhieu, va co dang nam tren dia khong.
  // Khi nguyen lieu dang nam tren dia ma bi tay cam len thi tu bao dia "bo ra".
  [RequireComponent(typeof(HandInteractable))]
  public class Ingredient : MonoBehaviour
  {
    [SerializeField] private IngredientType _type;
    [Tooltip("Do day cua lop (don vi Unity). De 0 = tu do tu collider.")]
    [SerializeField] private float _thickness = 0f;
    [Tooltip("Bat neu tam (pivot) cua model nam o DAY. Khoi vuong mac dinh thi de tat.")]
    [SerializeField] private bool _pivotAtBottom = false;

    private HandInteractable _interactable;
    private Rigidbody _body;
    private BurgerPlate _plate;

    public IngredientType Type => _type;
    public bool PivotAtBottom => _pivotAtBottom;
    public bool IsPlaced { get; private set; }
    public bool IsHeld => _interactable != null && _interactable.IsHeld;

    public float Thickness
    {
      get
      {
        if (_thickness <= 0f)
        {
          var c = GetComponent<Collider>();
          if (c != null) _thickness = c.bounds.size.y;
        }
        return _thickness;
      }
    }

    private void Awake()
    {
      _interactable = GetComponent<HandInteractable>();
      _body = GetComponent<Rigidbody>();
    }

    private void OnEnable()
    {
      _interactable.Grabbed += OnGrabbed;
    }

    private void OnDisable()
    {
      _interactable.Grabbed -= OnGrabbed;
    }

    // Dung khi tao nguyen lieu bang code (IngredientSpawner)
    public void Setup(IngredientType type, float thickness)
    {
      _type = type;
      _thickness = thickness;
    }

    // Dia goi: khoa nguyen lieu tai vi tri xep (kinematic = khong con roi/truot nua)
    public void PlaceOnPlate(BurgerPlate plate, Vector3 position)
    {
      _plate = plate;
      IsPlaced = true;
      _body.linearVelocity = Vector3.zero;
      _body.angularVelocity = Vector3.zero;
      _body.isKinematic = true;
      transform.position = position;
    }

    // Dia goi: tra nguyen lieu ve vat ly binh thuong
    public void LeavePlate()
    {
      IsPlaced = false;
      _plate = null;
      _body.isKinematic = false;
    }

    private void OnGrabbed(HandInteractable item)
    {
      if (IsPlaced && _plate != null) _plate.Detach(this);
    }

    private void OnDestroy()
    {
      if (IsPlaced && _plate != null) _plate.Detach(this);
    }
  }
}