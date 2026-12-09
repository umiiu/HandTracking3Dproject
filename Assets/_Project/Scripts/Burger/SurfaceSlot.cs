using System;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Mot "o" gan texture cho mot be mat (tuong, mat ban...). De trong ColorMap = dung mau tron.
  // Khong biet gi ve game: chi tao ra Material tu DebugMat + texture.
  [Serializable]
  public class SurfaceSlot
  {
    [Tooltip("Anh mau (file ..._Color.jpg). De trong = dung mau tron.")]
    public Texture2D ColorMap;
    [Tooltip("Anh chieu noi (file ..._NormalGL.jpg, KHONG dung NormalDX). Tuy chon.")]
    public Texture2D NormalMap;
    [Tooltip("Nhan mau len texture. Trang = giu nguyen mau texture.")]
    public Color Tint = Color.white;
    [Tooltip("Mot lan lap lai cua texture rong bao nhieu don vi trong game. Lon = hoa van to, nho = hoa van day.")]
    public float UnitSize = 4f;
    [Tooltip("Do chieu noi cua normal map. 0 = phang, 1 = binh thuong.")]
    [Range(0f, 2f)] public float NormalStrength = 1f;
    [Range(0f, 1f)] public float Smoothness = 0.35f;
    [Range(0f, 1f)] public float Metallic = 0f;

    public bool HasTexture => ColorMap != null;

    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    private static readonly int BumpMapId = Shader.PropertyToID("_BumpMap");
    private static readonly int BumpScaleId = Shader.PropertyToID("_BumpScale");
    private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
    private static readonly int MetallicId = Shader.PropertyToID("_Metallic");

    // Tao vat lieu cho mot mat phang rong areaWidth x areaHeight (don vi game): texture lap lai dung kich thuoc.
    // Tra ve null neu chua gan ColorMap (noi goi se dung mau tron nhu cu).
    public Material CreateMaterial(Material template, float areaWidth, float areaHeight)
    {
      if (!HasTexture || template == null) return null;

      var material = new Material(template) { name = "Surface " + ColorMap.name };
      material.SetTexture(BaseMapId, ColorMap);
      material.color = Tint;
      var unit = Mathf.Max(UnitSize, 0.01f);
      material.mainTextureScale = new Vector2(areaWidth / unit, areaHeight / unit);

      if (material.HasProperty(SmoothnessId)) material.SetFloat(SmoothnessId, Smoothness);
      if (material.HasProperty(MetallicId)) material.SetFloat(MetallicId, Metallic);

      if (NormalMap != null && material.HasProperty(BumpMapId))
      {
        material.SetTexture(BumpMapId, NormalMap);
        material.SetFloat(BumpScaleId, NormalStrength);
        material.EnableKeyword("_NORMALMAP");
      }
      return material;
    }
  }
}