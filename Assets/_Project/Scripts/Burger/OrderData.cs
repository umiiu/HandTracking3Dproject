using System.Collections.Generic;

namespace HandTrackingProject.Burger
{
  // Cac trang thai cua mot don hang (theo spec muc 10.4)
  public enum OrderState
  {
    Waiting,    // khach dang toi / dang cho den luot
    Ordering,   // khach da dat mon (bong bong + phieu don hien ra)
    Preparing,  // nguoi choi da bat dau xep nguyen lieu len dia
    Completed,  // burger dung cong thuc
    Served,     // da giao cho khach
    Failed      // giao sai qua so lan cho phep / het gio / khach bo di
  }

  // Thong tin MOT don hang. Chi la du lieu, khong biet gi ve tay, UI hay khach.
  // OrderManager tao va cap nhat; code khac (HUD, thong ke...) chi doc.
  public class OrderData
  {
    public readonly int CustomerId;
    public string BurgerType = "";                                   // vd "Cheeseburger"
    public readonly List<IngredientType> Ingredients = new List<IngredientType>(); // duoi len tren
    public readonly List<SideType> Sides = new List<SideType>();     // mon phu kem theo (khoai, nuoc)
    public OrderState State = OrderState.Waiting;
    public float WaitTime;       // so giay tu luc khach dat mon (chi dem khi dang lam don)
    public float TimeLimit;      // thoi gian cho phep (giay)
    public bool HasResult;
    public DeliveryResult Result;
    public int Stars;            // 0..3
    public int Points;           // diem cong/tru cua don nay

    public OrderData(int customerId)
    {
      CustomerId = customerId;
    }
  }
}