using System;
using System.Collections.Generic;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  public enum CookState { Raw, Cooked, Burnt }

  // Gan len nguyen lieu can NUONG (hien chi patty). Chi la du lieu + mau sac; GrillStation moi la noi goi Heat().
  //  - Chua nuong: Raw (hong). Du gio: Cooked (mau goc cua model). Nuong qua: Burnt (den).
  //  - Mau doi bang MaterialPropertyBlock (khong tao ban sao Material). Tu dong tim ten property mau cua shader
  //    (_BaseColor, baseColorFactor, _Color...) nen chay duoc voi ca model .glb (glTFast).
  //  - Tint la phep NHAN len texture. Texture patty mau nau nen Raw Tint co gia tri > 1 de lam sang va ngả hong.
  // IngredientSpawner tu them component nay cho patty.
  [RequireComponent(typeof(Ingredient))]
  public class Cookable : MonoBehaviour
  {
    // Ai cung co the nghe de phat am thanh / hieu ung khi trang thai doi
    public static event Action<Cookable> StateChanged;

    [Tooltip("Thoi gian tren vi nuong de chin (giay).")]
    [SerializeField] private float _secondsToCook = 6f;
    [Tooltip("Sau khi chin con bao lau thi chay (giay). Cang dai = cang de tha.")]
    [SerializeField] private float _perfectWindow = 5f;
    [Tooltip("Mau thit SONG. Day la he so NHAN len texture (cho phep > 1). Chua thay hong thi tang R va B.")]
    [SerializeField] private Color _rawTint = new Color(1.8f, 1.5f, 2.3f, 1f);
    [SerializeField] private Color _cookedTint = Color.white;
    [SerializeField] private Color _burntTint = new Color(0.16f, 0.14f, 0.13f, 1f);

    private static readonly string[] ColorPropertyNames =
      { "_BaseColor", "baseColorFactor", "_Color", "_MainColor", "_TintColor" };

    private struct Target
    {
      public Renderer Renderer;
      public int MaterialIndex;
      public int[] PropertyIds;
      public Color BaseColor;
    }

    public CookState State { get; private set; }
    public float CookTime { get; private set; }
    public float BurntTime { get; private set; }   // da chay bao lau (giay)

    // 0..1 tren toan bo thanh (Raw -> Cooked -> Burnt)
    public float Progress => Mathf.Clamp01(CookTime / Total);
    // Vi tri tren thanh (0..1) noi bat dau chin
    public float CookedAt => _secondsToCook / Total;

    private float Total => Mathf.Max(0.1f, _secondsToCook + _perfectWindow);

    private readonly List<Target> _targets = new List<Target>();
    private MaterialPropertyBlock _block;

    private void Awake()
    {
      _block = new MaterialPropertyBlock();

      foreach (var r in GetComponentsInChildren<Renderer>())
      {
        var materials = r.sharedMaterials;
        for (var m = 0; m < materials.Length; m++)
        {
          var material = materials[m];
          if (material == null) continue;

          var ids = new List<int>();
          var baseColor = Color.white;
          var captured = false;
          foreach (var propertyName in ColorPropertyNames)
          {
            var id = Shader.PropertyToID(propertyName);
            if (!material.HasProperty(id)) continue;
            ids.Add(id);
            if (!captured)
            {
              baseColor = material.GetColor(id);
              captured = true;
            }
          }

          if (ids.Count == 0)
          {
            Debug.LogWarning("Cookable: shader '" + material.shader.name + "' (" + r.name +
                             ") khong co property mau quen thuoc, mau song/chin se khong hien. " +
                             "Hay bao ten property mau cua shader nay.");
            continue;
          }

          _targets.Add(new Target
          {
            Renderer = r,
            MaterialIndex = m,
            PropertyIds = ids.ToArray(),
            BaseColor = baseColor
          });
        }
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

      for (var i = 0; i < _targets.Count; i++)
      {
        var t = _targets[i];
        if (t.Renderer == null) continue;

        var b = t.BaseColor;
        var color = new Color(b.r * tint.r, b.g * tint.g, b.b * tint.b, b.a);
        t.Renderer.GetPropertyBlock(_block, t.MaterialIndex);
        for (var p = 0; p < t.PropertyIds.Length; p++) _block.SetColor(t.PropertyIds[p], color);
        t.Renderer.SetPropertyBlock(_block, t.MaterialIndex);
      }
    }
  }
}