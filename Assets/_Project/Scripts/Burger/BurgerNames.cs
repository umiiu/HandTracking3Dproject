using System.Collections.Generic;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Ten mon + mo ta loi giao sai. Khong biet gi ve tay, UI hay khach.
  public static class BurgerNames
  {
    // order: thu tu tu DUOI len TREN (giong OrderManager.CurrentOrder)
    public static string For(IReadOnlyList<IngredientType> order)
    {
      var patty = false;
      var cheese = false;
      var lettuce = false;
      var tomato = false;
      for (var i = 0; i < order.Count; i++)
      {
        switch (order[i])
        {
          case IngredientType.Patty: patty = true; break;
          case IngredientType.Cheese: cheese = true; break;
          case IngredientType.Lettuce: lettuce = true; break;
          case IngredientType.Tomato: tomato = true; break;
        }
      }

      var veg = lettuce || tomato;
      if (patty && cheese && lettuce && tomato) return "Classic Beef Burger";
      if (patty && cheese && veg) return "Deluxe Cheeseburger";
      if (patty && cheese) return "Cheeseburger";
      if (patty && veg) return "Garden Beef Burger";
      if (patty) return "Beef Burger";
      if (cheese && veg) return "Veggie Cheese Burger";
      if (veg) return "Veggie Burger";
      if (cheese) return "Cheese Burger";
      return "Burger";
    }

    public static string Pretty(IngredientType type)
    {
      switch (type)
      {
        case IngredientType.BottomBun: return "bottom bun";
        case IngredientType.Patty: return "patty";
        case IngredientType.Cheese: return "cheese";
        case IngredientType.Lettuce: return "lettuce";
        case IngredientType.Tomato: return "tomato";
        default: return "top bun";
      }
    }

    // Tra ve cau ngan cho biet sai o dau (de HUD hien). Chuoi rong = khong sai.
    public static string DescribeMistake(IReadOnlyList<Ingredient> stack, IReadOnlyList<IngredientType> order)
    {
      var shared = Mathf.Min(stack.Count, order.Count);
      for (var i = 0; i < shared; i++)
      {
        if (stack[i].Type != order[i])
          return "need " + Pretty(order[i]) + ", not " + Pretty(stack[i].Type);
      }
      if (stack.Count < order.Count) return "missing " + Pretty(order[stack.Count]);
      if (stack.Count > order.Count) return "extra layer";
      return "";
    }
  }
}