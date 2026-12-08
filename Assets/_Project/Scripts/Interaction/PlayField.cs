using UnityEngine;

namespace HandTrackingProject.Interaction
{
  // Mo ta "mat ban" ma tay di chuyen tren do. Camera nhin nghieng xuong ban; tay chi cho biet vi tri tren man hinh.
  // Vi tri that tren ban = giao diem cua tia (camera -> tay) voi mat phang nam ngang.
  public class PlayField : MonoBehaviour
  {
    [SerializeField] private float _tableY = 0f;
    [Tooltip("Do cao vat bay len khi dang cam (so voi mat ban). Phai cao hon chong burger.")]
    [SerializeField] private float _carryHeight = 1.1f;

    public float TableY => _tableY;
    public float CarryHeight => _carryHeight;

    public void Configure(float tableY, float carryHeight)
    {
      _tableY = tableY;
      _carryHeight = carryHeight;
    }

    // Tia di tu camera xuyen qua diem tay
    public Ray RayThrough(Camera camera, Vector3 handWorld)
    {
      var origin = camera.transform.position;
      return new Ray(origin, (handWorld - origin).normalized);
    }

    // Diem tren mat phang ngang o do cao (TableY + height) ma tia di qua
    public Vector3 Project(Camera camera, Vector3 handWorld, float height)
    {
      var ray = RayThrough(camera, handWorld);
      var direction = ray.direction;
      if (direction.y > -0.02f) direction.y = -0.02f; // tay o tren duong chan troi thi keo xuong de khong bay mat
      var t = (_tableY + height - ray.origin.y) / direction.y;
      return ray.origin + direction * Mathf.Clamp(t, 0f, 200f);
    }
  }
}