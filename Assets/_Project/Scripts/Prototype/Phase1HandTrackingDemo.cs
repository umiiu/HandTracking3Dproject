// File: Assets/_Project/Scripts/Prototype/Phase1HandTrackingDemo.cs
//
// Prototype Giai doan 1: webcam -> MediaPipe Hand Landmarker (CPU, LIVE_STREAM)
// -> ve 21 landmark len man hinh + trang thai + FPS.
//
// Mot so phan duoc tham khao tu code mau cua homuler/MediaPipeUnityPlugin
// (MIT License, Copyright (c) homuler, https://opensource.org/licenses/MIT).

using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Mediapipe;
using Mediapipe.Unity;
using Mediapipe.Tasks.Vision.HandLandmarker;

// Alias: tranh nham voi cac kieu cung ten trong namespace Mediapipe (vd: Mediapipe.Rect).
using Debug = UnityEngine.Debug;
using Color = UnityEngine.Color;
using Rect = UnityEngine.Rect;
using Screen = UnityEngine.Screen;
using Event = UnityEngine.Event;

namespace HandTrackingProject.Prototype
{
  public class Phase1HandTrackingDemo : MonoBehaviour
  {
    private const int MaxHands = 2;
    private const int LandmarkCount = 21;
    private const string ModelFileName = "hand_landmarker.bytes";

    // Cac cap diem noi nhau tao thanh "bo xuong" ban tay (chuan MediaPipe, 21 diem).
    // 0 = co tay, 4 = dau ngon cai, 8 = tro, 12 = giua, 16 = ap ut, 20 = ut.
    private static readonly int[] Connections =
    {
      0, 1, 1, 2, 2, 3, 3, 4,
      0, 5, 5, 6, 6, 7, 7, 8,
      5, 9, 9, 10, 10, 11, 11, 12,
      9, 13, 13, 14, 14, 15, 15, 16,
      13, 17, 17, 18, 18, 19, 19, 20,
      0, 17
    };

    [Header("Camera")]
    [SerializeField] private int _cameraIndex = 0;
    [SerializeField] private int _requestedWidth = 640;
    [SerializeField] private int _requestedHeight = 480;
    [SerializeField] private int _requestedFps = 30;
    [Tooltip("Lat anh nhu guong (tu nhien khi tu nhin minh). Anh huong ca anh dua cho MediaPipe.")]
    [SerializeField] private bool _mirrorHorizontally = true;

    [Header("Hand Landmarker")]
    [Range(1, MaxHands)] [SerializeField] private int _numHands = 2;
    [Range(0f, 1f)] [SerializeField] private float _minHandDetectionConfidence = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float _minHandPresenceConfidence = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float _minTrackingConfidence = 0.5f;
    [Tooltip("Sau bao nhieu giay khong co ket qua moi thi coi nhu mat tay.")]
    [SerializeField] private float _lostTimeoutSeconds = 0.3f;

    [Header("Debug draw")]
    [SerializeField] private float _dotSize = 10f;
    [SerializeField] private float _lineWidth = 3f;

    // ---- MediaPipe / camera ----
    private WebCamTexture _webCam;
    private Mediapipe.Unity.Experimental.TextureFramePool _framePool;
    private HandLandmarker _landmarker;
    private bool _glogInitialized;

    // ---- Ket qua tu luong MediaPipe (callback) ----
    private readonly object _resultLock = new object();
    private HandLandmarkerResult _latestResult;
    private bool _hasNewResult;
    private long _latestLatencyMs;
    private int _resultCounter;
    private readonly System.Diagnostics.Stopwatch _clock = new System.Diagnostics.Stopwatch();
    private long _lastTimestampMs = -1;

    // ---- Du lieu dung de ve (chi luong chinh dung) ----
    private readonly Vector2[,] _points = new Vector2[MaxHands, LandmarkCount]; // toa do chuan hoa 0..1
    private readonly string[] _handLabels = new string[MaxHands];
    private readonly float[] _handScores = new float[MaxHands];
    private int _handCount;
    private float _lastResultTime = -999f;

    // ---- HUD ----
    private string _status = "Starting...";
    private float _hudTimer;
    private int _frameCounter;
    private float _renderFps;
    private float _trackingFps;
    private readonly System.Text.StringBuilder _hudBuilder = new System.Text.StringBuilder(256);
    private string _hudText = "";
    private GUIStyle _hudStyle;
    private GUIStyle _labelStyle;

    private bool IsDetected => _handCount > 0 && (Time.unscaledTime - _lastResultTime) < _lostTimeoutSeconds;

    private void Awake()
    {
      // Cap phat san bo dem ket qua de callback khong phai tao moi moi frame.
      _latestResult = HandLandmarkerResult.Alloc(MaxHands);
    }

    private IEnumerator Start()
    {
      // 1) Khoi tao MediaPipe (theo thu tu nhu Bootstrap cua sample)
      Protobuf.SetLogHandler(Protobuf.DefaultLogHandler);
      Glog.Initialize("MediaPipeUnityPlugin");
      _glogInitialized = true;

      _status = "Loading model...";
      IResourceManager resourceManager = new StreamingAssetsResourceManager();
      yield return resourceManager.PrepareAssetAsync(ModelFileName, ModelFileName, false);

      var created = false;
      try
      {
        var baseOptions = new Mediapipe.Tasks.Core.BaseOptions(
          Mediapipe.Tasks.Core.BaseOptions.Delegate.CPU, modelAssetPath: ModelFileName);

        var options = new HandLandmarkerOptions(
          baseOptions,
          runningMode: Mediapipe.Tasks.Vision.Core.RunningMode.LIVE_STREAM,
          numHands: _numHands,
          minHandDetectionConfidence: _minHandDetectionConfidence,
          minHandPresenceConfidence: _minHandPresenceConfidence,
          minTrackingConfidence: _minTrackingConfidence,
          resultCallback: OnResult);

        _landmarker = HandLandmarker.CreateFromOptions(options, GpuManager.GpuResources);
        created = true;
      }
      catch (System.Exception e)
      {
        _status = "ERROR: cannot create HandLandmarker";
        Debug.LogError($"Cannot create HandLandmarker: {e}");
      }
      if (!created) yield break;

      // 2) Mo webcam
      var devices = WebCamTexture.devices;
      if (devices.Length == 0)
      {
        _status = "ERROR: no webcam found";
        Debug.LogError("No webcam found.");
        yield break;
      }
      for (var i = 0; i < devices.Length; i++)
      {
        Debug.Log($"Webcam [{i}]: {devices[i].name} (isFrontFacing={devices[i].isFrontFacing})");
      }

      var camIndex = Mathf.Clamp(_cameraIndex, 0, devices.Length - 1);
      _webCam = new WebCamTexture(devices[camIndex].name, _requestedWidth, _requestedHeight, _requestedFps);
      _webCam.Play();

      // Cho webcam khoi dong (width <= 16 nghia la chua co hinh), toi da 5 giay.
      var waited = 0f;
      while (_webCam.width <= 16 && waited < 5f)
      {
        waited += Time.unscaledDeltaTime;
        yield return null;
      }
      if (_webCam.width <= 16)
      {
        _status = "ERROR: webcam did not start";
        Debug.LogError("Webcam did not start within 5 seconds. Is another app using it?");
        yield break;
      }
      Debug.Log($"Webcam started: {_webCam.width}x{_webCam.height}, " +
                $"videoVerticallyMirrored={_webCam.videoVerticallyMirrored}, " +
                $"videoRotationAngle={_webCam.videoRotationAngle}");

      // 3) Chuan bi cach lat/xoay anh dua cho MediaPipe
      var transformation = Mediapipe.Unity.Experimental.ImageTransformationOptions.Build(
        _mirrorHorizontally,
        _webCam.videoVerticallyMirrored,
        (RotationAngle)_webCam.videoRotationAngle);
      var processingOptions = new Mediapipe.Tasks.Vision.Core.ImageProcessingOptions(
        rotationDegrees: (int)transformation.rotationAngle);

      // Be chua san cac frame (tai su dung bo nho, tranh tao rac lien tuc)
      _framePool = new Mediapipe.Unity.Experimental.TextureFramePool(
        _webCam.width, _webCam.height, TextureFormat.RGBA32, 10);

      _clock.Restart();
      _status = "Running (show your hand)";

      AsyncGPUReadbackRequest request = default;
      var waitForRequest = new WaitUntil(() => request.done);

      // 4) Vong lap chinh
      while (true)
      {
        // Chi xu ly khi camera co frame MOI (khong xu ly lai frame cu)
        if (!_webCam.didUpdateThisFrame)
        {
          yield return null;
          continue;
        }

        if (!_framePool.TryGetTextureFrame(out var textureFrame))
        {
          // Cac frame dang ban => bo qua frame nay, uu tien do tre thap
          yield return null;
          continue;
        }

        // Doc anh tu GPU sang CPU bat dong bo (khong chan luong chinh)
        request = textureFrame.ReadTextureAsync(
          _webCam, transformation.flipHorizontally, transformation.flipVertically);
        yield return waitForRequest;

        if (request.hasError)
        {
          Debug.LogWarning("Failed to read texture from webcam");
          textureFrame.Release();
          continue;
        }

        var image = textureFrame.BuildCPUImage();
        textureFrame.Release();

        try
        {
          _landmarker.DetectAsync(image, NextTimestampMs(), processingOptions);
        }
        catch (System.Exception e)
        {
          _status = "ERROR: DetectAsync failed (see Console)";
          Debug.LogError($"DetectAsync failed: {e}");
          yield break;
        }
      }
    }

    // Timestamp phai tang dan (don vi: mili-giay) cho che do LIVE_STREAM.
    private long NextTimestampMs()
    {
      var ts = _clock.ElapsedMilliseconds;
      if (ts <= _lastTimestampMs) ts = _lastTimestampMs + 1;
      _lastTimestampMs = ts;
      return ts;
    }

    // Callback: chay o LUONG KHAC, khong duoc dung Unity API o day.
    // Chi chep ket qua vao bo dem roi thoat that nhanh.
    private void OnResult(HandLandmarkerResult result, Mediapipe.Image image, long timestamp)
    {
      lock (_resultLock)
      {
        result.CloneTo(ref _latestResult);
        _hasNewResult = true;
      }
      System.Threading.Interlocked.Exchange(ref _latestLatencyMs, _clock.ElapsedMilliseconds - timestamp);
      System.Threading.Interlocked.Increment(ref _resultCounter);
    }

    private void Update()
    {
      SyncFromLatestResult();

      _frameCounter++;
      _hudTimer += Time.unscaledDeltaTime;
      if (_hudTimer >= 0.5f)
      {
        _renderFps = _frameCounter / _hudTimer;
        _trackingFps = System.Threading.Interlocked.Exchange(ref _resultCounter, 0) / _hudTimer;
        _frameCounter = 0;
        _hudTimer = 0f;
        RebuildHudText();
      }
    }

    // Chep ket qua tu bo dem (luong MediaPipe) sang du lieu ve (luong chinh).
    private void SyncFromLatestResult()
    {
      lock (_resultLock)
      {
        if (!_hasNewResult) return;
        _hasNewResult = false;

        var hands = _latestResult.handLandmarks;
        var count = hands == null ? 0 : Mathf.Min(hands.Count, MaxHands);

        for (var h = 0; h < count; h++)
        {
          var lms = hands[h].landmarks;
          var n = lms == null ? 0 : Mathf.Min(lms.Count, LandmarkCount);
          for (var i = 0; i < n; i++)
          {
            var lm = lms[i];
            _points[h, i] = new Vector2(lm.x, lm.y);
          }

          _handLabels[h] = "?";
          _handScores[h] = 0f;
          var handedness = _latestResult.handedness;
          if (handedness != null && h < handedness.Count)
          {
            var cats = handedness[h].categories;
            if (cats != null && cats.Count > 0)
            {
             var name = cats[0].categoryName;
// Khi anh bi lat guong, nhan MediaPipe tra ve dang nguoc voi tay that => doi lai
if (_mirrorHorizontally)
{
  name = name == "Left" ? "Right" : name == "Right" ? "Left" : name;
}
_handLabels[h] = name;
              _handScores[h] = cats[0].score;
            }
          }
        }

        _handCount = count;
        _lastResultTime = Time.unscaledTime;
      }
    }

    private void RebuildHudText()
    {
      var sb = _hudBuilder;
      sb.Clear();
      sb.Append("Status: ").Append(IsDetected ? "HAND DETECTED" : "no hand").Append(" | ").Append(_status).Append('\n');
      if (_webCam != null && _webCam.width > 16)
      {
        sb.Append("Camera: ").Append(_webCam.width).Append('x').Append(_webCam.height)
          .Append(" (requested ").Append(_requestedWidth).Append('x').Append(_requestedHeight).Append(")\n");
      }
      sb.Append("Render FPS: ").Append(_renderFps.ToString("0")).Append('\n');
      sb.Append("Tracking FPS: ").Append(_trackingFps.ToString("0")).Append('\n');
      sb.Append("Latency (submit->result): ")
        .Append(System.Threading.Interlocked.Read(ref _latestLatencyMs)).Append(" ms\n");
      sb.Append("Hands: ").Append(IsDetected ? _handCount : 0);
      if (IsDetected)
      {
        for (var h = 0; h < _handCount; h++)
        {
          sb.Append("\n  #").Append(h).Append(": ").Append(_handLabels[h])
            .Append(" (").Append(_handScores[h].ToString("0.00")).Append(')');
        }
      }
      _hudText = sb.ToString();
    }

    // ------------------------------------------------------------------
    // Ve bang OnGUI (chi de debug prototype)
    // ------------------------------------------------------------------
    private void OnGUI()
    {
      if (Event.current.type != EventType.Repaint) return;

      if (_hudStyle == null)
      {
        _hudStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.UpperLeft };
        _hudStyle.normal.textColor = Color.white;
        _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
        _labelStyle.normal.textColor = Color.yellow;
      }

      if (_webCam != null && _webCam.width > 16)
      {
        DrawCameraAndHands();
      }

      GUI.color = new Color(0f, 0f, 0f, 0.65f);
      GUI.DrawTexture(new Rect(8f, 8f, 420f, 170f), Texture2D.whiteTexture);
      GUI.color = Color.white;
      GUI.Label(new Rect(16f, 12f, 410f, 165f), _hudText, _hudStyle);
    }

    private void DrawCameraAndHands()
    {
      float camW = _webCam.width;
      float camH = _webCam.height;
      var scale = Mathf.Min(Screen.width / camW, Screen.height / camH);
      var w = camW * scale;
      var h = camH * scale;
      var area = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

      // Hien thi giong het anh da dua cho MediaPipe (cung lat ngang / lat doc).
      var flipH = _mirrorHorizontally;
      var flipV = _webCam.videoVerticallyMirrored;
      var uv = new Rect(flipH ? 1f : 0f, flipV ? 1f : 0f, flipH ? -1f : 1f, flipV ? -1f : 1f);
      GUI.color = Color.white;
      GUI.DrawTextureWithTexCoords(area, _webCam, uv);

      if (!IsDetected) return;

      for (var hand = 0; hand < _handCount; hand++)
      {
        var color = hand == 0 ? new Color(0.2f, 1f, 0.2f) : new Color(0.2f, 0.9f, 1f);

        for (var k = 0; k + 1 < Connections.Length; k += 2)
        {
          DrawLine(ToScreen(area, hand, Connections[k]), ToScreen(area, hand, Connections[k + 1]), _lineWidth, color);
        }

        GUI.color = color;
        for (var i = 0; i < LandmarkCount; i++)
        {
          var p = ToScreen(area, hand, i);
          GUI.DrawTexture(new Rect(p.x - _dotSize * 0.5f, p.y - _dotSize * 0.5f, _dotSize, _dotSize), Texture2D.whiteTexture);
        }

        GUI.color = Color.white;
        var wrist = ToScreen(area, hand, 0);
        GUI.Label(new Rect(wrist.x + 8f, wrist.y + 8f, 160f, 28f), _handLabels[hand], _labelStyle);
      }
      GUI.color = Color.white;
    }

    private Vector2 ToScreen(Rect area, int hand, int index)
    {
      var p = _points[hand, index];
      return new Vector2(area.x + p.x * area.width, area.y + p.y * area.height);
    }

    private static void DrawLine(Vector2 a, Vector2 b, float width, Color color)
    {
      var delta = b - a;
      var length = delta.magnitude;
      if (length < 0.5f) return;

      var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
      var savedMatrix = GUI.matrix;
      GUI.color = color;
      GUIUtility.RotateAroundPivot(angle, a);
      GUI.DrawTexture(new Rect(a.x, a.y - width * 0.5f, length, width), Texture2D.whiteTexture);
      GUI.matrix = savedMatrix;
    }

    // ------------------------------------------------------------------
    // Don dep: thu tu quan trong (dong luong -> dong landmarker -> tat Glog)
    // ------------------------------------------------------------------
    private void OnDisable()
    {
      Cleanup();
    }

    private void OnApplicationQuit()
    {
      Cleanup();
      GpuManager.Shutdown();
      if (_glogInitialized)
      {
        Glog.Shutdown();
        _glogInitialized = false;
      }
      Protobuf.ResetLogHandler();
    }

    private void Cleanup()
    {
      StopAllCoroutines();

      if (_framePool != null)
      {
        _framePool.Dispose();
        _framePool = null;
      }

      if (_landmarker != null)
      {
        try { _landmarker.Close(); }
        catch (System.Exception e) { Debug.LogWarning($"HandLandmarker.Close failed: {e.Message}"); }
        _landmarker = null;
      }

      if (_webCam != null)
      {
        _webCam.Stop();
        _webCam = null;
      }
    }
  }
}