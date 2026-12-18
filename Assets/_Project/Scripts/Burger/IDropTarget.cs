using System.Collections.Generic;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Mot "cho nhan do": DropIndicator hoi cac cho nay xem tha mon dang cam xuong thi ai se nhan.
  public interface IDropTarget
  {
    // true neu tha vat nay ngay luc nay thi cho nay se nhan. landing = noi vat se nam, radius = co vong chi.
    bool WillCatch(Component item, Bounds bounds, out Vector3 landing, out float radius);
  }

  public static class DropTargets
  {
    public static readonly List<IDropTarget> All = new List<IDropTarget>();
  }
}