using System;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  public enum FryState { Raw, Golden, Burnt }

  // Gan len hop khoai. Chi doi mau cac que khoai: nhat (song) -> vang gion -> nau den (chay).
  // FryStation goi Heat() khi hop nam trong be dau.
  public class Fryable : MonoBehaviour
  {
    public const float CookSeconds = 5f;     // song -> vang
    public const float GoldenWindow = 5f;    // vang -> chay (cang dai cang de)
    private const float Total = CookSeconds + GoldenWindow;

    private static readonly Color RawColor = new Color(0.96f, 0.92f, 0.66f);
    private static readonly Color GoldenColor = new Color(1f, 0.78f, 0.15f);
    private static readonly Color BurntColor = new Color(0.22f, 0.13f, 0.07f);
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    public static event Action<Fryable> StateChanged;

    public FryState State { get; private set; }
    public float CookTime { get; private set; }
    public float BurntTime { get; private set; }
    public float Progress => Mathf.Clamp01(CookTime / Total);
    public float GoldenAt => CookSeconds / Total;

    private Renderer[] _sticks = new Renderer[0];
    private MaterialPropertyBlock _block;

    public void Setup(Renderer[] sticks)
    {
      _sticks = sticks;
      _block = new MaterialPropertyBlock();
      Apply();
    }

    public void Heat(float dt)
    {
      if (State == FryState.Burnt)
      {
        BurntTime += dt;
        return;
      }

      CookTime += dt;
      var next = CookTime >= Total ? FryState.Burnt : CookTime >= CookSeconds ? FryState.Golden : FryState.Raw;
      Apply();
      if (next == State) return;
      State = next;
      StateChanged?.Invoke(this);
    }

    private void Apply()
    {
      Color color;
      if (CookTime < CookSeconds)
      {
        color = Color.Lerp(RawColor, GoldenColor, CookTime / CookSeconds);
      }
      else
      {
        // Giu mau vang mot luc roi sam dan khi sap chay (40% cuoi cua khoang vang)
        var window = (CookTime - CookSeconds) / GoldenWindow;
        color = Color.Lerp(GoldenColor, BurntColor, Mathf.InverseLerp(0.6f, 1f, window));
      }

      for (var i = 0; i < _sticks.Length; i++)
      {
        var r = _sticks[i];
        if (r == null) continue;
        r.GetPropertyBlock(_block);
        _block.SetColor(BaseColorId, color);
        r.SetPropertyBlock(_block);
      }
    }
  }
}