using System;
using System.Collections.Generic;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  public enum ShopCategory { Menu, Decor }

  public class ShopItem
  {
    public readonly string Id;
    public readonly string Name;
    public readonly string Description;
    public readonly int Cost;
    public readonly ShopCategory Category;

    public ShopItem(string id, string name, string description, int cost, ShopCategory category)
    {
      Id = id;
      Name = name;
      Description = description;
      Cost = cost;
      Category = category;
    }
  }

  // Danh sach do trong Shop + nhung gi nguoi choi da mua (luu bang PlayerPrefs).
  public static class ShopCatalog
  {
    private const string OwnedKey = "HandBurger.Owned";

    public static readonly ShopItem[] Items =
    {
      new ShopItem("fries", "French Fries", "New side dish! Customers start ordering fries.", 120, ShopCategory.Menu),
      new ShopItem("soda", "Soda", "New drink! Customers start ordering soda.", 90, ShopCategory.Menu),
      new ShopItem("plant", "Potted Plant", "A little green on the window sill.", 30, ShopCategory.Decor),
      new ShopItem("tipjar", "Tip Jar", "A jar for happy customers' tips.", 40, ShopCategory.Decor),
      new ShopItem("flowers", "Flower Boxes", "Colourful flowers on the window ledge.", 50, ShopCategory.Decor),
      new ShopItem("radio", "Retro Radio", "Plays your shop's favourite tunes.", 60, ShopCategory.Decor),
      new ShopItem("lanterns", "Paper Lanterns", "Glowing red lanterns outside the window.", 70, ShopCategory.Decor),
      new ShopItem("cat", "Lucky Cat", "Waves hello to every customer.", 100, ShopCategory.Decor),
    };

    // Bao cho code khac (tao khay mon phu, bay do trang tri) khi vua mua gi do
    public static event Action Changed;

    private static HashSet<string> _owned;

    private static void Load()
    {
      if (_owned != null) return;
      _owned = new HashSet<string>();
      var saved = PlayerPrefs.GetString(OwnedKey, "");
      if (string.IsNullOrEmpty(saved)) return;
      foreach (var id in saved.Split(',')) _owned.Add(id);
    }

    public static bool Owns(string id)
    {
      Load();
      return _owned.Contains(id);
    }

    public static bool TryBuy(ShopItem item, RewardSystem rewards, out string message)
    {
      Load();
      if (_owned.Contains(item.Id))
      {
        message = "Already owned";
        return false;
      }
      if (rewards == null || !rewards.TrySpend(item.Cost))
      {
        message = "Not enough coins";
        return false;
      }

      _owned.Add(item.Id);
      PlayerPrefs.SetString(OwnedKey, string.Join(",", _owned));
      PlayerPrefs.Save();
      message = "Bought " + item.Name + "!";
      Changed?.Invoke();
      return true;
    }
  }

  // Ham ve IMGUI dung chung cho SidesHUD va ShopUI
  public static class UiKit
  {
    public static void Fill(Rect rect, Color color, float radius)
    {
      var saved = GUI.color;
      GUI.color = Color.white;
      GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
      GUI.color = saved;
    }

    public static GUIStyle Style(int size, TextAnchor anchor, bool wrap = false)
    {
      var style = new GUIStyle(GUI.skin.label)
      {
        fontSize = size,
        fontStyle = FontStyle.Bold,
        alignment = anchor,
        wordWrap = wrap,
        clipping = TextClipping.Overflow,
        padding = new RectOffset(0, 0, 0, 0)
      };
      style.normal.textColor = Color.white;
      return style;
    }

    public static void Label(Rect rect, string text, GUIStyle style, Color color)
    {
      var saved = GUI.contentColor;
      GUI.contentColor = new Color(0f, 0f, 0f, 0.35f * color.a);
      GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), text, style);
      GUI.contentColor = color;
      GUI.Label(rect, text, style);
      GUI.contentColor = saved;
    }
  }
}