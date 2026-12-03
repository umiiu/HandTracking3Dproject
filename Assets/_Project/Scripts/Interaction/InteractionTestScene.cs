using HandTrackingProject.Processing;
using UnityEngine;

namespace HandTrackingProject.Interaction
{
  // Tu tao san, tuong va vai vat de thu khi bam Play. Chi dung de kiem tra.
  public class InteractionTestScene : MonoBehaviour
  {
    [SerializeField] private float _objectSize = 0.7f;
    [Tooltip("Keo mot Material cua project vao day, neu khong ban build se bi mau hong.")]
    [SerializeField] private Material _material;

    private Transform _view;
    private float _distance;

    private void Start()
    {
      var processor = GetComponent<LandmarkProcessor>();
      if (processor == null || processor.ViewCamera == null)
      {
        Debug.LogError("InteractionTestScene needs LandmarkProcessor on the same GameObject.");
        return;
      }
      _view = processor.ViewCamera.transform;
      _distance = processor.Distance;

      CreateWall("Floor", new Vector3(0f, -2.4f, 0f), new Vector3(9f, 0.2f, 2f));
      CreateWall("LeftWall", new Vector3(-4.5f, 0f, 0f), new Vector3(0.2f, 5f, 2f));
      CreateWall("RightWall", new Vector3(4.5f, 0f, 0f), new Vector3(0.2f, 5f, 2f));

      CreateItem(PrimitiveType.Cube, -2f, Color.magenta);
      CreateItem(PrimitiveType.Sphere, 0f, Color.clear);
      CreateItem(PrimitiveType.Cube, 2f, Color.green);
       CreateItem(PrimitiveType.Cube, -2f, Color.gray);
      CreateItem(PrimitiveType.Sphere, 0f, Color.white);
      CreateItem(PrimitiveType.Cube, 2f, Color.blue);
    }

    private GameObject CreatePart(PrimitiveType type, Vector3 offset)
    {
      var part = GameObject.CreatePrimitive(type);
      if (_material != null) part.GetComponent<Renderer>().sharedMaterial = _material;
      else Debug.LogError("InteractionTestScene: Material is not assigned.");
      part.transform.position = _view.TransformPoint(offset + new Vector3(0f, 0f, _distance));
      part.transform.rotation = _view.rotation;
      return part;
    }

    private void CreateWall(string wallName, Vector3 offset, Vector3 size)
    {
      var wall = CreatePart(PrimitiveType.Cube, offset);
      wall.name = wallName;
      wall.transform.localScale = size;
    }

    private void CreateItem(PrimitiveType type, float x, Color color)
    {
      var item = CreatePart(type, new Vector3(x, -1.5f, 0f));
      item.name = "Item " + type;
      item.transform.localScale = Vector3.one * _objectSize;
      item.GetComponent<Renderer>().material.color = color;
      item.AddComponent<HandInteractable>();

      var body = item.GetComponent<Rigidbody>();
      body.constraints = RigidbodyConstraints.FreezePositionZ; // khong troi ra khoi mat phang choi
      body.interpolation = RigidbodyInterpolation.Interpolate;
    }
  }
}
