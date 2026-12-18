using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Gan len ly nuoc. Fill 0..1: nuoc dang day tu day ly; day thi hien nap + ong hut.
  // SodaMachine goi AddFill() khi ly dang o duoi voi.
  public class SodaCup : MonoBehaviour
  {
    public const float MaxLiquid = 0.42f;   // chieu cao nuoc khi day (don vi Unity)
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    public float Fill { get; private set; }
    public bool IsFull => Fill >= 0.995f;
    // Cao do mat nuoc (the gioi): dung de ve tia nuoc cham mat nuoc
    public float SurfaceY => transform.position.y + 0.04f + MaxLiquid * Fill;

    private Transform _liquid;
    private Renderer _liquidRenderer;
    private GameObject _lid, _straw;
    private MaterialPropertyBlock _block;

    public void Setup(Transform liquid, GameObject lid, GameObject straw)
    {
      _liquid = liquid;
      _liquidRenderer = liquid != null ? liquid.GetComponent<Renderer>() : null;
      _lid = lid;
      _straw = straw;
      _block = new MaterialPropertyBlock();
      Apply();
    }

    public void SetFlavor(Color color)
    {
      if (_liquidRenderer == null) return;
      _liquidRenderer.GetPropertyBlock(_block);
      _block.SetColor(BaseColorId, color);
      _liquidRenderer.SetPropertyBlock(_block);
    }

    public void AddFill(float amount)
    {
      Fill = Mathf.Clamp01(Fill + amount);
      Apply();
    }

    private void Apply()
    {
      if (_liquid != null)
      {
        var h = Mathf.Max(0.001f, MaxLiquid * Fill);
        _liquid.gameObject.SetActive(Fill > 0.01f);
        _liquid.localScale = new Vector3(_liquid.localScale.x, h * 0.5f, _liquid.localScale.z);
        _liquid.localPosition = new Vector3(_liquid.localPosition.x, 0.04f + h * 0.5f, _liquid.localPosition.z);
      }
      if (_lid != null) _lid.SetActive(IsFull);
      if (_straw != null) _straw.SetActive(IsFull);
    }
  }
}