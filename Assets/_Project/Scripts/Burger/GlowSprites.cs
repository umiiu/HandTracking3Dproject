using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Tao "quang sang" tron mem (hinh anh mo dan ra mep) bang code, dung cho den, bong den, bien neon.
  // Khong can file anh. Dung Sprites/Default nen khong bi hong mau khi build Android.
  public static class GlowSprites
  {
    private static Sprite _soft;

    public static Sprite Soft
    {
      get
      {
        if (_soft == null) _soft = Make();
        return _soft;
      }
    }

    private static Sprite Make()
    {
      const int size = 64;
      var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
      {
        wrapMode = TextureWrapMode.Clamp,
        filterMode = FilterMode.Bilinear,
        hideFlags = HideFlags.HideAndDontSave
      };
      var pixels = new Color32[size * size];
      var half = size * 0.5f;
      for (var y = 0; y < size; y++)
      {
        for (var x = 0; x < size; x++)
        {
          var dx = (x + 0.5f - half) / half;
          var dy = (y + 0.5f - half) / half;
          var d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
          var alpha = Mathf.Pow(1f - d, 2f);
          pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
        }
      }
      texture.SetPixels32(pixels);
      texture.Apply(false, true);

      var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
      sprite.hideFlags = HideFlags.HideAndDontSave;
      return sprite;
    }

    // size = kich thuoc that (don vi Unity). rotation: xoay ve phia camera, hoac nam ngang (Euler 90,0,0) cho vet sang tren mat dat.
    public static SpriteRenderer Create(Transform parent, string name, Vector3 worldPosition, Vector2 size,
      Color color, Quaternion rotation, int sortingOrder = 5)
    {
      var go = new GameObject(name);
      go.transform.SetParent(parent, false);
      go.transform.position = worldPosition;
      go.transform.rotation = rotation;
      go.transform.localScale = new Vector3(size.x, size.y, 1f);

      var renderer = go.AddComponent<SpriteRenderer>();
      renderer.sprite = Soft;
      renderer.color = color;
      renderer.sortingOrder = sortingOrder;
      return renderer;
    }
  }
}