using HandTrackingProject.Core;
using HandTrackingProject.Processing;
using UnityEngine;

namespace HandTrackingProject.DebugTools
{
  // Ban tay 3D tam: 21 khoi cau + cac "xuong", tu tao khi bam Play.
  public class Hand3DPointsView : MonoBehaviour
  {
    [SerializeField] private float _jointSize = 0.15f;
    [SerializeField] private float _boneSize = 0.06f;
    [Tooltip("Keo mot Material cua project vao day, neu khong ban build se bi mau hong.")]
    [SerializeField] private Material _material;

    private LandmarkProcessor _processor;
    private readonly GameObject[] _roots = new GameObject[2];
    private readonly Transform[][] _joints = new Transform[2][];
    private readonly Transform[][] _bones = new Transform[2][];

    private void Awake()
    {
      _processor = GetComponent<LandmarkProcessor>();
      if (_processor == null)
      {
        Debug.LogError("Hand3DPointsView needs LandmarkProcessor on the same GameObject.");
        enabled = false;
        return;
      }

      for (var h = 0; h < 2; h++)
      {
        var isLeft = h == LandmarkProcessor.LeftIndex;
        var color = isLeft ? Color.green : Color.cyan;
        _roots[h] = new GameObject(isLeft ? "LeftHand3D" : "RightHand3D");

        _joints[h] = new Transform[HandData.LandmarkCount];
        for (var i = 0; i < _joints[h].Length; i++)
        {
          _joints[h][i] = CreatePart(PrimitiveType.Sphere, _roots[h].transform, color);
          _joints[h][i].localScale = Vector3.one * _jointSize;
        }

        _bones[h] = new Transform[HandSkeleton.Connections.Length / 2];
        for (var i = 0; i < _bones[h].Length; i++)
        {
          _bones[h][i] = CreatePart(PrimitiveType.Cube, _roots[h].transform, color);
        }

        _roots[h].SetActive(false);
      }
    }

    private Transform CreatePart(PrimitiveType type, Transform parent, Color color)
    {
      var part = GameObject.CreatePrimitive(type);
      part.transform.SetParent(parent);
      Destroy(part.GetComponent<Collider>()); // va cham se lam o Giai doan 3
      var partRenderer = part.GetComponent<Renderer>();
      if (_material != null) partRenderer.sharedMaterial = _material;
      else Debug.LogError("Hand3DPointsView: Material is not assigned.");
      partRenderer.material.color = color; // tao ban sao rieng roi to mau
      return part.transform;
    }

    // LateUpdate chay sau Update, nen du lieu da xu ly xong
    private void LateUpdate()
    {
      for (var h = 0; h < 2; h++)
      {
        var hand = _processor.GetHand(h);
        _roots[h].SetActive(hand.IsTracked);
        if (!hand.IsTracked) continue;

        for (var i = 0; i < _joints[h].Length; i++) _joints[h][i].position = hand.Positions[i];

        for (var i = 0; i < _bones[h].Length; i++)
        {
          var a = hand.Positions[HandSkeleton.Connections[i * 2]];
          var b = hand.Positions[HandSkeleton.Connections[i * 2 + 1]];
          var delta = b - a;
          var bone = _bones[h][i];
          bone.position = (a + b) * 0.5f;
          if (delta.sqrMagnitude > 0.000001f) bone.rotation = Quaternion.LookRotation(delta);
          bone.localScale = new Vector3(_boneSize, _boneSize, delta.magnitude);
        }
      }
    }
  }
}
