using System;

namespace HandTrackingProject.Burger
{
  // Cac "o" gan model 3D cho canh trang tri (ngoai duong va tren quay). O nao de trong thi van dung khoi mau tam.
  // Hien trong Inspector cua BurgerSceneBuilder (muc "Environment Models").
  [Serializable]
  public class EnvironmentModels
  {
    public ModelSlot[] Buildings = new ModelSlot[0];   // build1..build5
    public ModelSlot[] Cars = new ModelSlot[0];        // Car1..Car3
    public ModelSlot[] Trees = new ModelSlot[0];       // Tree1, Tree2
    public ModelSlot Bench = new ModelSlot();          // Chair
    public ModelSlot StreetLight = new ModelSlot();    // streetlight

    // Do trang tri tren quay (chuong thi gan o muc "Bell Model" cua BurgerSceneBuilder)
    public ModelSlot Ketchup = new ModelSlot();
    public ModelSlot Mustard = new ModelSlot();
    public ModelSlot Soda = new ModelSlot();           // ly soda, dat 3 ly
  }
}