using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Toan bo vi tri cua cac khu moi nam o DAY. Muon doi cho thi sua so o day.
  // Quy uoc: mat ban y = 0, x sang phai, z ra xa nguoi choi. Huong "truoc" cua tram = -z (ve phia nguoi choi).
  public static class StationLayout
  {
    // Khu chien khoai (goc trai sau) + khay khoai song ngay ben phai may chien
    public static readonly Vector3 Fryer = new Vector3(-5.7f, 0f, 1.75f);
    public static readonly Vector3 RawFriesBin = new Vector3(-4.4f, 0f, 1.7f);

    // May nuoc ngot (goc phai sau) + khay ly rong ngay ben trai may
    public static readonly Vector3 SodaMachine = new Vector3(5.9f, 0f, 2.15f);
    public static readonly Vector3 CupBin = new Vector3(4.55f, 0f, 1.7f);

    // Khay phuc vu quanh cai dia: vong khoai ben trai dia, vong nuoc ben phai dia (so voi tam dia)
    public const float FriesSlotDx = -1.7f;
    public const float SodaSlotDx = 1.3f;
    public const float SlotDz = -0.75f;

    // Thung rac dich sang phai de nhuong cho vong nuoc
    public const float TrashShiftX = 0.45f;
  }
}