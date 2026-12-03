using HandTrackingProject.Core;
using UnityEngine;

namespace HandTrackingProject.DebugTools
{
  // Ve camera + 21 diem + thong so. Chi biet den interface, khong biet MediaPipe.
  public class HandTrackingDebugView : MonoBehaviour
  {
    [SerializeField] private float _dotSize = 10f;
    [SerializeField] private float _lineWidth = 3f;

    private IHandTrackingProvider _provider;
    private ICameraPreview _preview;
    private string _hud = "";
    private float _timer;
    private int _frames;

    private void Awake()
    {
      _provider = GetComponent<IHandTrackingProvider>();
      _preview = GetComponent<ICameraPreview>();
      if (_provider == null)
      {
        Debug.LogError("HandTrackingDebugView needs a tracking provider on the same GameObject.");
        enabled = false;
      }
    }

    private void Update()
    {
      _frames++;
      _timer += Time.unscaledDeltaTime;
      if (_timer < 0.5f) return;

      var data = _provider.GetTrackingData();
      _hud = $"Status: {_provider.StatusMessage}\n" +
             $"Render FPS: {_frames / _timer:0}\n" +
             $"Tracking FPS: {_provider.TrackingFps:0}\n" +
             $"Latency: {_provider.LatencyMs:0} ms\n" +
             $"Hands: {data.HandCount}";
      _timer = 0f;
      _frames = 0;
    }

    private void OnGUI()
    {
      if (Event.current.type != EventType.Repaint) return;

      var texture = _preview?.PreviewTexture;
      if (texture != null)
      {
        var scale = Mathf.Min((float)Screen.width / texture.width, (float)Screen.height / texture.height);
        var size = new Vector2(texture.width, texture.height) * scale;
        var area = new Rect((Screen.width - size.x) * 0.5f, (Screen.height - size.y) * 0.5f, size.x, size.y);

        var h = _preview.PreviewFlipHorizontally;
        var v = _preview.PreviewFlipVertically;
        GUI.color = Color.white;
        GUI.DrawTextureWithTexCoords(area, texture, new Rect(h ? 1 : 0, v ? 1 : 0, h ? -1 : 1, v ? -1 : 1));

        var data = _provider.GetTrackingData();
        for (var i = 0; i < data.HandCount; i++) DrawHand(area, data.Hands[i], i == 0 ? Color.green : Color.cyan);
      }

      GUI.color = new Color(0f, 0f, 0f, 0.65f);
      GUI.DrawTexture(new Rect(8, 8, 260, 105), Texture2D.whiteTexture);
      GUI.color = Color.white;
      GUI.Label(new Rect(16, 12, 250, 100), _hud);
    }

    private void DrawHand(Rect area, HandData hand, Color color)
    {
      GUI.color = color;
      for (var k = 0; k < HandSkeleton.Connections.Length; k += 2)
      {
        DrawLine(ToScreen(area, hand.Landmarks[HandSkeleton.Connections[k]]), ToScreen(area, hand.Landmarks[HandSkeleton.Connections[k + 1]]));
      }
      foreach (var landmark in hand.Landmarks)
      {
        var p = ToScreen(area, landmark);
        GUI.DrawTexture(new Rect(p.x - _dotSize / 2, p.y - _dotSize / 2, _dotSize, _dotSize), Texture2D.whiteTexture);
      }
      GUI.color = Color.yellow;
      var wrist = ToScreen(area, hand.Landmarks[0]);
      GUI.Label(new Rect(wrist.x + 8, wrist.y + 8, 100, 24), hand.Side.ToString());
    }

    private static Vector2 ToScreen(Rect area, Vector3 p)
    {
      return new Vector2(area.x + p.x * area.width, area.y + p.y * area.height);
    }

    private void DrawLine(Vector2 a, Vector2 b)
    {
      var delta = b - a;
      var matrix = GUI.matrix;
      GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, a);
      GUI.DrawTexture(new Rect(a.x, a.y - _lineWidth / 2, delta.magnitude, _lineWidth), Texture2D.whiteTexture);
      GUI.matrix = matrix;
    }
  }
}
