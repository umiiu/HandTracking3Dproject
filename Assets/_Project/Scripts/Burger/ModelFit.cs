using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Dat mot model 3D vao dung be ngang va dua tam model ve goc cua parent. Khong biet gi ve game.
  public static class ModelFit
  {
    // Tra ve Transform "Visual" (la con cua parent), hoac null neu model khong dung duoc.
    // targetWidth: be ngang mong muon (lay max cua X va Z). size: kich thuoc cuoi cung theo don vi Unity.
    public static Transform Fit(ModelSlot slot, Transform parent, float targetWidth, out Vector3 size)
    {
      size = Vector3.zero;
      if (slot == null || !slot.HasModel) return null;

      // Do tren mot "cho trong" o goc toa do, khong xoay: Renderer.bounds luc do chinh la kich thuoc that cua model
      var scratch = new GameObject("ModelFitScratch").transform;
      var visual = Object.Instantiate(slot.Prefab, scratch, false).transform;
      visual.name = "Visual";
      var baseScale = slot.Prefab.transform.localScale;
      visual.localPosition = Vector3.zero;
      visual.localRotation = Quaternion.Euler(slot.Rotation) * slot.Prefab.transform.localRotation;
      visual.localScale = baseScale;

      // Model chi de nhin, khong co va cham rieng (collider cua vat do code tao)
      foreach (var collider in visual.GetComponentsInChildren<Collider>())
      {
        collider.enabled = false;
        Object.Destroy(collider);
      }

      var renderers = visual.GetComponentsInChildren<Renderer>();
      if (renderers.Length == 0)
      {
        Debug.LogWarning("ModelFit: model '" + slot.Prefab.name + "' has no Renderer.");
        Object.Destroy(scratch.gameObject);
        return null;
      }

      var bounds = renderers[0].bounds;
      for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

      var footprint = Mathf.Max(bounds.size.x, bounds.size.z);
      if (footprint < 1e-5f)
      {
        Debug.LogWarning("ModelFit: model '" + slot.Prefab.name + "' has zero size.");
        Object.Destroy(scratch.gameObject);
        return null;
      }

      // Phong/thu cho vua be ngang, roi dich de tam model nam ngay goc cua parent
      var scale = targetWidth * slot.EffectiveWidthScale / footprint;
      visual.localScale = baseScale * scale;
      visual.localPosition = -bounds.center * scale;
      size = bounds.size * scale;

      visual.SetParent(parent, false);
      Object.Destroy(scratch.gameObject);
      return visual;
    }
  }
}