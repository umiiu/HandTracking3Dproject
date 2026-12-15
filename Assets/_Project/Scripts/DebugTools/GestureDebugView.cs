using HandTrackingProject.Gestures;
using UnityEngine;

namespace HandTrackingProject.DebugTools
{
  // Hien cu chi, so do va su kien gan nhat de kiem tra va chinh nguong.
  public class GestureDebugView : MonoBehaviour
  {
    [Tooltip("Bat de hien panel debug o goc tren trai. Mac dinh tat de khong de len HUD game.")]
    [SerializeField] private bool _showPanel = false;

    private GestureDetector _detector;
    private string _lastEvent = "-";

    private void Awake()
    {
      _detector = GetComponent<GestureDetector>();
      if (_detector == null)
      {
        Debug.LogError("GestureDebugView needs GestureDetector on the same GameObject.");
        enabled = false;
      }
    }

    private void OnEnable()
    {
      if (_detector == null) return;
      _detector.GrabStarted += OnGrab;
      _detector.Released += OnRelease;
      _detector.PinchStarted += OnPinch;
      _detector.PinchEnded += OnPinchEnd;
    }

    private void OnDisable()
    {
      if (_detector == null) return;
      _detector.GrabStarted -= OnGrab;
      _detector.Released -= OnRelease;
      _detector.PinchStarted -= OnPinch;
      _detector.PinchEnded -= OnPinchEnd;
    }

    private void OnGrab(int hand) => Log("Grab", hand);
    private void OnRelease(int hand) => Log("Release", hand);
    private void OnPinch(int hand) => Log("Pinch start", hand);
    private void OnPinchEnd(int hand) => Log("Pinch end", hand);

    private void Log(string name, int hand)
    {
      _lastEvent = name + " (" + HandName(hand) + ")";
      Debug.Log("Gesture event: " + _lastEvent);
    }

    private static string HandName(int hand) => hand == 0 ? "Left" : "Right";

    private void OnGUI()
    {
      if (!_showPanel) return;

      GUI.color = new Color(0f, 0f, 0f, 0.65f);
      GUI.DrawTexture(new Rect(8, 8, 360, 80), Texture2D.whiteTexture);
      GUI.color = Color.white;
      for (var h = 0; h < 2; h++)
      {
        GUI.Label(new Rect(16, 12 + h * 22, 350, 22),
          $"{HandName(h)}: {_detector.GetGesture(h)} | pinch {_detector.GetPinchRatio(h):0.00}" +
          $" | ext {_detector.GetMinExtension(h):0.00}-{_detector.GetMaxExtension(h):0.00}");
      }
      GUI.Label(new Rect(16, 58, 350, 22), "Last event: " + _lastEvent);
    }
  }
}