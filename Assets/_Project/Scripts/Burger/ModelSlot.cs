using System;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Mot "o" gan model 3D cho nguyen lieu / dia / chuong. De trong Prefab = dung khoi mau tam.
  [Serializable]
  public class ModelSlot
  {
    [Tooltip("Keo file .glb (da import) vao day. De trong = dung khoi mau tam.")]
    public GameObject Prefab;
    [Tooltip("Xoay them (do) neu model bi nam ngang hoac nguoc. Vd thu X = 90 hoac -90.")]
    public Vector3 Rotation;
    [Tooltip("Nhan them vao be ngang chuan. 1 = giu nguyen. 0 duoc coi la 1.")]
    public float WidthScale = 1f;

    public bool HasModel => Prefab != null;
    public float EffectiveWidthScale => Mathf.Approximately(WidthScale, 0f) ? 1f : WidthScale;
  }
}