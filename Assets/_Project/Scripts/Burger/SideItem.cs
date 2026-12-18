using HandTrackingProject.Interaction;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  public enum SideType { Fries, Soda }

  // Gan len moi mon phu (hop khoai, ly nuoc). Biet minh la loai gi. Cam / tha bang HandInteractable.
  [RequireComponent(typeof(HandInteractable))]
  public class SideItem : MonoBehaviour
  {
    public SideType Type { get; private set; }

    public void Setup(SideType type) => Type = type;
  }
}