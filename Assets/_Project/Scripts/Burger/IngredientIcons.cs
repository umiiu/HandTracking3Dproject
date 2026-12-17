using System;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Icon nho cho tung nguyen lieu (banh, thit, pho mai, rau, ca chua). Ve bang code, khong can file anh.
  // GameHUD (phieu don) va BinLabelsHUD (nhan khay) dung chung. Nho goi Dispose() khi khong dung nua.
  public sealed class IngredientIcons : IDisposable
  {
    private const int Size = 64;
    private readonly Texture2D[] _textures = new Texture2D[6];

    public void Draw(Rect rect, IngredientType type)
    {
      if (Event.current.type != EventType.Repaint) return;
      var i = (int)type;
      if (_textures[i] == null) _textures[i] = Make(type);
      GUI.DrawTexture(rect, _textures[i]);
    }

    public void Dispose()
    {
      for (var i = 0; i < _textures.Length; i++)
      {
        if (_textures[i] != null) UnityEngine.Object.Destroy(_textures[i]);
        _textures[i] = null;
      }
    }

    private static Texture2D Make(IngredientType type)
    {
      var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
      {
        filterMode = FilterMode.Bilinear,
        wrapMode = TextureWrapMode.Clamp,
        hideFlags = HideFlags.HideAndDontSave
      };
      var pixels = new Color32[Size * Size];
      for (var py = 0; py < Size; py++)
      {
        for (var px = 0; px < Size; px++)
        {
          // Lay 4 mau moi pixel cho vien do rang cua
          float r = 0f, g = 0f, b = 0f;
          var hits = 0;
          for (var s = 0; s < 4; s++)
          {
            var x = (px + 0.25f + 0.5f * (s % 2)) / Size * 2f - 1f;
            var y = (py + 0.25f + 0.5f * (s / 2)) / Size * 2f - 1f;
            if (!Sample(type, x, y, out var c)) continue;
            r += c.r; g += c.g; b += c.b;
            hits++;
          }
          pixels[py * Size + px] = hits == 0
            ? new Color32(255, 255, 255, 0)
            : new Color32((byte)(r / hits * 255f), (byte)(g / hits * 255f), (byte)(b / hits * 255f), (byte)(hits * 255 / 4));
        }
      }
      texture.SetPixels32(pixels);
      texture.Apply(false, true);
      return texture;
    }

    private static bool Ellipse(float x, float y, float cx, float cy, float rx, float ry)
    {
      var dx = (x - cx) / rx;
      var dy = (y - cy) / ry;
      return dx * dx + dy * dy <= 1f;
    }

    // (x, y) trong khoang -1..1, y huong len. Tra ve false = trong suot.
    private static bool Sample(IngredientType type, float x, float y, out Color color)
    {
      color = Color.white;
      switch (type)
      {
        case IngredientType.TopBun:
          if (y < -0.28f || !Ellipse(x, y, 0f, -0.28f, 0.76f, 0.88f)) return false;
          var seed = Ellipse(x, y, -0.32f, 0.12f, 0.11f, 0.07f) || Ellipse(x, y, 0.3f, 0.05f, 0.11f, 0.07f)
                     || Ellipse(x, y, 0f, 0.38f, 0.11f, 0.07f);
          color = seed ? new Color(1f, 0.97f, 0.8f) : new Color(0.89f, 0.55f, 0.16f);
          return true;

        case IngredientType.BottomBun:
          if (!Ellipse(x, y, 0f, 0f, 0.78f, 0.42f)) return false;
          color = y > 0.08f ? new Color(0.97f, 0.83f, 0.55f) : new Color(0.78f, 0.49f, 0.16f);
          return true;

        case IngredientType.Patty:
          if (!Ellipse(x, y, 0f, 0f, 0.78f, 0.5f)) return false;
          var t = (x + y * 0.6f + 2f) % 0.5f;
          color = t < 0.13f ? new Color(0.18f, 0.07f, 0.03f) : new Color(0.48f, 0.23f, 0.1f);
          return true;

        case IngredientType.Cheese:
          if (x < -0.72f || x > 0.72f || y < -0.55f || y > -0.05f + (x + 0.72f) * 0.45f) return false;
          var hole = Ellipse(x, y, -0.28f, -0.32f, 0.14f, 0.14f) || Ellipse(x, y, 0.35f, -0.2f, 0.17f, 0.17f)
                     || Ellipse(x, y, 0.45f, 0.28f, 0.11f, 0.11f);
          color = hole ? new Color(0.9f, 0.58f, 0.02f) : new Color(1f, 0.79f, 0.08f);
          return true;

        case IngredientType.Lettuce:
          var radius = Mathf.Sqrt(x * x + y * y);
          var edge = 0.7f + 0.1f * Mathf.Sin(Mathf.Atan2(y, x) * 9f);
          if (radius > edge) return false;
          color = Mathf.Abs(x) < 0.06f || Mathf.Abs(y - Mathf.Abs(x) * 0.8f) < 0.06f
            ? new Color(0.75f, 0.95f, 0.55f) : new Color(0.25f, 0.68f, 0.15f);
          return true;

        default: // Tomato
          if (!Ellipse(x, y, 0f, 0f, 0.76f, 0.76f)) return false;
          var inner = Ellipse(x, y, -0.29f, 0.19f, 0.22f, 0.22f) || Ellipse(x, y, 0.29f, 0.19f, 0.22f, 0.22f)
                      || Ellipse(x, y, 0f, -0.34f, 0.22f, 0.22f);
          color = inner ? new Color(1f, 0.6f, 0.48f) : new Color(0.88f, 0.13f, 0.09f);
          return true;
      }
    }
  }
}