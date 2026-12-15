using System;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  public enum CookState { Raw, Cooked, Burnt }

  // Gan len nguyen lieu can NUONG (hien chi patty). Chi la du lieu + mau sac; GrillStation moi la noi goi Heat().
  //  - Chua nuong: Raw (nhuom hong).  Du gio: Cooked (mau goc cua model).  Nuong qua: Burnt (den).
  //  - Mau doi bang MaterialPropertyBlock (nhan len mau goc cua model) nen khong tao ban sao Material.
  // IngredientSpawner tu them component nay cho patty (xem PATCHES.md).
  [RequireComponent(typeof(Ingredient))]
  public class Cookable : MonoBehaviour
  {
    // Ai cung co the nghe de phat am thanh / hieu ung khi trang thai doi
    public static event Action<Cookable> StateChanged;

    [Tooltip("Thoi gian tren vi nuong de chin (giay).")]
    [SerializeField] private float _secondsToCook = 6f;
    [Tooltip("Sau khi chin con bao lau thi chay (giay). Cang dai = cang de tha.")]
    [SerializeField] private float _perfectWindow = 5f;
    [SerializeField] private Color _rawTint = new Color(1f, 0.55f, 0.5f);
    [SerializeField] private Color _cookedTint = Color.white;
    [SerializeField] private Color _burntTint = new Color(0.16f, 0.14f, 0.13f);

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    public CookState State { get; private set; }
    public float CookTime { get; private set; }
    public float BurntTime { get; private set; }   // da chay bao lau (giay)

    // 0..1 tren toan bo thanh (Raw -> Cooked -> Burnt)
    public float Progress => Mathf.Clamp01(CookTime / Total);
    // Vi tri tren thanh (0..1) noi bat dau chin
    public float CookedAt => _secondsToCook / Total;

    private float Total => Mathf.Max(0.1f, _secondsToCook + _perfectWindow);

    private Renderer[] _renderers;
    private Color[] _baseColors;
    private MaterialPropertyBlock _block;

    private void Awake()
    {
      _block = new MaterialPropertyBlock();
      _renderers = GetComponentsInChildren<Renderer>();
      _baseColors = new Color[_renderers.Length];
      for (var i = 0; i < _renderers.Length; i++)
      {
        var material = _renderers[i].sharedMaterial;
        if (material == null) _baseColors[i] = Color.white;
        else if (material.HasProperty(BaseColorId)) _baseColors[i] = material.GetColor(BaseColorId);
        else if (material.HasProperty(ColorId)) _baseColors[i] = material.GetColor(ColorId);
        else _baseColors[i] = Color.white;
      }
    }

    private void Start()
    {
      Apply(); // hien mau "song" ngay tu dau
    }

    // GrillStation goi moi frame khi vat dang nam tren vi nuong
    public void Heat(float deltaTime)
    {
      if (State == CookState.Burnt)
      {
        BurntTime += deltaTime;
        return;
      }

      CookTime += deltaTime;
      var next = CookTime >= Total ? CookState.Burnt
        : CookTime >= _secondsToCook ? CookState.Cooked : CookState.Raw;
      Apply();

      if (next == State) return;
      State = next;
      StateChanged?.Invoke(this);
    }

    private void Apply()
    {
      Color tint;
      if (CookTime < _secondsToCook)
      {
        tint = Color.Lerp(_rawTint, _cookedTint, CookTime / Mathf.Max(0.01f, _secondsToCook));
      }
      else
      {
        // Giu mau chin mot luc roi sam dan khi sap chay (40% cuoi cua khoang chin)
        var window = (CookTime - _secondsToCook) / Mathf.Max(0.01f, _perfectWindow);
        tint = Color.Lerp(_cookedTint, _burntTint, Mathf.InverseLerp(0.6f, 1f, window));
      }

      for (var i = 0; i < _renderers.Length; i++)
      {
        if (_renderers[i] == null) continue;
        var b = _baseColors[i];
        var color = new Color(b.r * tint.r, b.g * tint.g, b.b * tint.b, b.a);
        _renderers[i].GetPropertyBlock(_block);
        _block.SetColor(BaseColorId, color);
        _block.SetColor(ColorId, color);
        _renderers[i].SetPropertyBlock(_block);
      }
    }
  }
}