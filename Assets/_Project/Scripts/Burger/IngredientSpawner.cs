using HandTrackingProject.Interaction;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Mot "khay": luon co san mot nguyen lieu o day. Lay no di xa thi tu sinh cai moi.
  // Thu tu uu tien: Prefab Ingredient > model 3D (ModelSlot) > khoi hop mau tam.
  // MOI: patty duoc gan Cookable (phai nuong tren vi nuong moi chin).
  // MOI: SetPile() - nguyen lieu that sinh ra tren dinh dong nguyen lieu trang tri (BinPiles).
  public class IngredientSpawner : MonoBehaviour
  {
    private const float MinColliderThickness = 0.06f; // collider khong mong hon muc nay cho vat ly on dinh
    private const float DropMargin = 0.05f;           // tha vat cao hon san mot chut cho tu roi xuong nam yen

    [SerializeField] private IngredientType _type;
    [Tooltip("Prefab Ingredient co san (tuy chon). De trong thi dung model 3D hoac khoi mau.")]
    [SerializeField] private Ingredient _prefab;
    [SerializeField] private Material _material;
    [SerializeField] private Color _color = Color.white;
    [SerializeField] private Vector3 _size = new Vector3(0.9f, 0.2f, 0.9f);
    [Tooltip("Vat bi keo di xa khay hon khoang nay thi sinh vat moi. Nen lon hon be ngang vat.")]
    [SerializeField] private float _respawnDistance = 1f;

    public IngredientType Type => _type; // BinLabelsHUD doc de ghi ten khay

    private ModelSlot _model;
    private float _floorY;
    private bool _hasFloorY;
    private float _pileHeight;
    private Ingredient _current;

    // Dung khi khay duoc tao bang code (BurgerSceneBuilder). Goi truoc khi Start chay.
    public void Configure(IngredientType type, Material material, Color color, Vector3 size,
      ModelSlot model, float floorY)
    {
      _type = type;
      _material = material;
      _color = color;
      _size = size;
      _model = model;
      _floorY = floorY;
      _hasFloorY = true;
    }

    // Nang cho sinh nguyen lieu len cao them 'height' (nam tren dong). Sinh lai ngay nguyen lieu hien tai.
    public void SetPile(float height)
    {
      _pileHeight = height;
      if (_current != null) Destroy(_current.gameObject);
      _current = null;
      Spawn();
    }

    private void Start()
    {
      Spawn();
    }

    private void Update()
    {
      // Vat da bi huy (Unity null) hoac da bi keo di xa => sinh vat moi
      if (_current == null)
      {
        Spawn();
        return;
      }
      var away = (_current.transform.position - transform.position).sqrMagnitude;
      if (away > _respawnDistance * _respawnDistance) Spawn();
    }

    private void Spawn()
    {
      Ingredient item = null;
      if (_prefab != null)
        item = Instantiate(_prefab, transform.position + Vector3.up * _pileHeight, transform.rotation);
      else if (_model != null && _model.HasModel) item = CreateFromModel();

      // Khong co model hoac model loi => khoi mau tam
      if (item == null) item = CreatePlaceholder();
      if (item == null) return;

      var body = item.GetComponent<Rigidbody>();
      // Chi choi tren mat phang (khoa Z), khong xoay de lop luon nam phang
      body.constraints = RigidbodyConstraints.FreezeRotation;
      body.interpolation = RigidbodyInterpolation.Interpolate;
      // Lop mong + tay nem nhanh de xuyen qua san => dung che do va cham lien tuc
      body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

      // Patty phai nuong tren vi nuong moi chin
      if (_type == IngredientType.Patty && item.GetComponent<Cookable>() == null)
        item.gameObject.AddComponent<Cookable>();

      _current = item;
    }

    // Vat = doi tuong rong (tam o giua) + BoxCollider + model nam o doi tuong con "Visual"
    private Ingredient CreateFromModel()
    {
      var root = new GameObject("Ingredient " + _type);
      var visual = ModelFit.Fit(_model, root.transform, _size.x, out var size);
      if (visual == null)
      {
        Destroy(root);
        return null;
      }

      // Do day NHIN THAY: dung cho viec chong lop tren dia (khong co khe ho giua cac lop mong).
      // Collider thi duoc day len toi thieu MinColliderThickness de vat ly on dinh.
      var stackThickness = size.y;
      size.y = Mathf.Max(size.y, MinColliderThickness);

      // Dat vi tri truoc khi them Rigidbody: be mat duoi cua vat cach san DropMargin
      var position = transform.position;
      if (_hasFloorY) position.y = _floorY + size.y * 0.5f + DropMargin;
      position.y += _pileHeight;
      root.transform.SetPositionAndRotation(position, transform.rotation);

      root.AddComponent<BoxCollider>().size = size;
      var item = root.AddComponent<Ingredient>(); // tu keo theo HandInteractable va Rigidbody
      item.Setup(_type, stackThickness);
      item.GetComponent<HandInteractable>().SetFeedbackTarget(visual);
      return item;
    }

    private Ingredient CreatePlaceholder()
    {
      if (_material == null)
      {
        Debug.LogError("IngredientSpawner: Material is not assigned.");
        enabled = false;
        return null;
      }

      var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
      go.name = "Ingredient " + _type;
      go.transform.SetPositionAndRotation(transform.position + Vector3.up * _pileHeight, transform.rotation);
      go.transform.localScale = _size;

      var meshRenderer = go.GetComponent<Renderer>();
      meshRenderer.sharedMaterial = _material;
      meshRenderer.material.color = _color; // dat mau truoc khi HandInteractable.Start doc mau goc

      var item = go.AddComponent<Ingredient>(); // tu keo theo HandInteractable va Rigidbody
      item.Setup(_type, _size.y);
      return item;
    }
  }
}