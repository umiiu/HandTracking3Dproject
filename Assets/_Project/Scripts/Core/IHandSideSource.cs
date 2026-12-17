namespace HandTrackingProject.Core
{
  // "Cau noi" nam trong Core de hai nhom code khong thay nhau (Visuals va Burger) van noi chuyen duoc:
  // CartoonHandView (Visuals) biet tay nao la trai/phai, HandStatusHUD (Burger) hoi qua interface nay.
  public interface IHandSideSource
  {
    // Tay o o 'slot' (0 hoac 1) dang la tay nao. Unknown = chua biet / chua thay tay.
    HandSide GetShownSide(int slot);
  }
}