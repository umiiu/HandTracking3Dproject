// Mot so phan duoc tham khao tu code mau cua homuler/MediaPipeUnityPlugin
// (MIT License, Copyright (c) homuler, https://opensource.org/licenses/MIT).
using System.Collections;
using HandTrackingProject.Core;
using Mediapipe;
using Mediapipe.Tasks.Vision.HandLandmarker;
using Mediapipe.Unity;
using UnityEngine;
using UnityEngine.Rendering;

using Debug = UnityEngine.Debug;

namespace HandTrackingProject.Tracking.Windows
{
  public class WindowsHandTrackingProvider : MonoBehaviour, IHandTrackingProvider, ICameraPreview
  {
    private const string ModelFileName = "hand_landmarker.bytes";

    [Header("Camera")]
    [SerializeField] private int _cameraIndex = 0;
    [SerializeField] private int _requestedWidth = 640;
    [SerializeField] private int _requestedHeight = 480;
    [SerializeField] private int _requestedFps = 30;
    [SerializeField] private bool _mirrorHorizontally = true;

    [Header("Hand Landmarker")]
    [Range(1, HandTrackingData.MaxHands)] [SerializeField] private int _numHands = 2;
    [Range(0f, 1f)] [SerializeField] private float _minDetectionConfidence = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float _minPresenceConfidence = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float _minTrackingConfidence = 0.5f;
    [SerializeField] private float _lostTimeoutSeconds = 0.3f;
    [SerializeField] private bool _startOnEnable = true;

    private readonly HandTrackingData _data = new HandTrackingData();
    private readonly object _resultLock = new object();
    private readonly System.Diagnostics.Stopwatch _clock = new System.Diagnostics.Stopwatch();

    private HandLandmarkerResult _latestResult;
    private bool _hasNewResult;
    private long _latestLatencyMs;
    private int _resultCounter;
    private long _lastTimestampMs = -1;
    private float _lastResultTime;
    private float _fpsTimer;

    private WebCamTexture _webCam;
    private Mediapipe.Unity.Experimental.TextureFramePool _framePool;
    private HandLandmarker _landmarker;
    private Coroutine _routine;
    private bool _nativeInitialized;

    public bool IsRunning { get; private set; }
    public string StatusMessage { get; private set; } = "Stopped";
    public float TrackingFps { get; private set; }
    public float LatencyMs => System.Threading.Interlocked.Read(ref _latestLatencyMs);

    public Texture PreviewTexture => _webCam != null && _webCam.width > 16 ? _webCam : null;
    public bool PreviewFlipHorizontally => _mirrorHorizontally;
    public bool PreviewFlipVertically => _webCam != null && _webCam.videoVerticallyMirrored;

    public HandTrackingData GetTrackingData() => _data;

    private void Awake()
    {
      _latestResult = HandLandmarkerResult.Alloc(HandTrackingData.MaxHands);
    }

    private void OnEnable()
    {
      if (_startOnEnable) StartTracking();
    }

    private void OnDisable()
    {
      StopTracking();
    }

    public void StartTracking()
    {
      if (_routine != null) return; // dang chay roi
      _routine = StartCoroutine(Run());
    }

    public void StopTracking()
    {
      if (_routine != null)
      {
        StopCoroutine(_routine);
        _routine = null;
      }
      Release();
      StatusMessage = "Stopped";
    }

    private IEnumerator Run()
    {
      StatusMessage = "Loading model...";
      if (!_nativeInitialized)
      {
        Protobuf.SetLogHandler(Protobuf.DefaultLogHandler);
        Glog.Initialize("MediaPipeUnityPlugin");
        _nativeInitialized = true;
      }

      IResourceManager resourceManager = new StreamingAssetsResourceManager();
      yield return resourceManager.PrepareAssetAsync(ModelFileName, ModelFileName, false);

      try
      {
        var baseOptions = new Mediapipe.Tasks.Core.BaseOptions(
          Mediapipe.Tasks.Core.BaseOptions.Delegate.CPU, modelAssetPath: ModelFileName);
        var options = new HandLandmarkerOptions(
          baseOptions,
          runningMode: Mediapipe.Tasks.Vision.Core.RunningMode.LIVE_STREAM,
          numHands: _numHands,
          minHandDetectionConfidence: _minDetectionConfidence,
          minHandPresenceConfidence: _minPresenceConfidence,
          minTrackingConfidence: _minTrackingConfidence,
          resultCallback: OnResult);
        _landmarker = HandLandmarker.CreateFromOptions(options, GpuManager.GpuResources);
      }
      catch (System.Exception e)
      {
        Fail("Cannot create HandLandmarker: " + e);
        yield break;
      }

      var devices = WebCamTexture.devices;
      if (devices.Length == 0)
      {
        Fail("No webcam found");
        yield break;
      }

      var index = Mathf.Clamp(_cameraIndex, 0, devices.Length - 1);
      _webCam = new WebCamTexture(devices[index].name, _requestedWidth, _requestedHeight, _requestedFps);
      _webCam.Play();

      var waited = 0f;
      while (_webCam.width <= 16 && waited < 5f)
      {
        waited += Time.unscaledDeltaTime;
        yield return null;
      }
      if (_webCam.width <= 16)
      {
        Fail("Webcam did not start. Is another app using it?");
        yield break;
      }

      var transformation = Mediapipe.Unity.Experimental.ImageTransformationOptions.Build(
        _mirrorHorizontally, _webCam.videoVerticallyMirrored, (RotationAngle)_webCam.videoRotationAngle);
      var processingOptions = new Mediapipe.Tasks.Vision.Core.ImageProcessingOptions(
        rotationDegrees: (int)transformation.rotationAngle);

      _framePool = new Mediapipe.Unity.Experimental.TextureFramePool(
        _webCam.width, _webCam.height, TextureFormat.RGBA32, 10);

      _data.ImageAspect = (float)_webCam.width / _webCam.height;

      _clock.Restart();
      _lastTimestampMs = -1;
      IsRunning = true;
      StatusMessage = "Running";

      AsyncGPUReadbackRequest request = default;
      var waitForRequest = new WaitUntil(() => request.done);

      while (true)
      {
        if (!_webCam.didUpdateThisFrame || !_framePool.TryGetTextureFrame(out var textureFrame))
        {
          yield return null;
          continue;
        }

        request = textureFrame.ReadTextureAsync(
          _webCam, transformation.flipHorizontally, transformation.flipVertically);
        yield return waitForRequest;

        if (request.hasError)
        {
          textureFrame.Release();
          continue;
        }

        var image = textureFrame.BuildCPUImage();
        textureFrame.Release();

        try
        {
          var timestamp = System.Math.Max(_clock.ElapsedMilliseconds, _lastTimestampMs + 1);
          _lastTimestampMs = timestamp;
          _landmarker.DetectAsync(image, timestamp, processingOptions);
        }
        catch (System.Exception e)
        {
          Fail("DetectAsync failed: " + e);
          yield break;
        }
      }
    }

    // Chay o luong cua MediaPipe: chi chep du lieu, khong goi Unity API.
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
      if (!IsRunning) return;

      CopyLatestResult();

      // Qua lau khong co ket qua moi (vd camera bi ngat) => coi nhu mat tay
      if (Time.unscaledTime - _lastResultTime > _lostTimeoutSeconds) _data.HandCount = 0;

      _fpsTimer += Time.unscaledDeltaTime;
      if (_fpsTimer >= 0.5f)
      {
        TrackingFps = System.Threading.Interlocked.Exchange(ref _resultCounter, 0) / _fpsTimer;
        _fpsTimer = 0f;
      }
    }

    // Chuyen ket qua cua MediaPipe thanh du lieu chung HandTrackingData.
    private void CopyLatestResult()
    {
      lock (_resultLock)
      {
        if (!_hasNewResult) return;
        _hasNewResult = false;

        var hands = _latestResult.handLandmarks;
        var worlds = _latestResult.handWorldLandmarks;
        var sides = _latestResult.handedness;
        var count = hands == null ? 0 : Mathf.Min(hands.Count, HandTrackingData.MaxHands);

        for (var h = 0; h < count; h++)
        {
          var hand = _data.Hands[h];

          var points = hands[h].landmarks;
          for (var i = 0; i < points.Count && i < HandData.LandmarkCount; i++)
          {
            hand.Landmarks[i] = new Vector3(points[i].x, points[i].y, points[i].z);
          }

          if (worlds != null && h < worlds.Count)
          {
            var world = worlds[h].landmarks;
            for (var i = 0; i < world.Count && i < HandData.LandmarkCount; i++)
            {
              hand.WorldLandmarks[i] = new Vector3(world[i].x, world[i].y, world[i].z);
            }
          }

          hand.Side = HandSide.Unknown;
          hand.Score = 0f;
          if (sides != null && h < sides.Count && sides[h].categories != null && sides[h].categories.Count > 0)
          {
            var category = sides[h].categories[0];
            hand.Side = ToHandSide(category.categoryName);
            hand.Score = category.score;
          }
        }

        _data.HandCount = count;
        _data.FrameId++;
        _lastResultTime = Time.unscaledTime;
      }
    }

    // Khi anh bi lat guong, nhan cua MediaPipe nguoc voi tay that (da thay khi chay prototype).
    private HandSide ToHandSide(string name)
    {
      if (name != "Left" && name != "Right") return HandSide.Unknown;
      var isLeft = name == "Left";
      if (_mirrorHorizontally) isLeft = !isLeft;
      return isLeft ? HandSide.Left : HandSide.Right;
    }

    private void Fail(string message)
    {
      Debug.LogError(message);
      _routine = null;
      Release();
      StatusMessage = "ERROR (see Console)";
    }

    private void Release()
    {
      IsRunning = false;
      _data.HandCount = 0;
      TrackingFps = 0f;

      if (_landmarker != null)
      {
        try { _landmarker.Close(); }
        catch (System.Exception e) { Debug.LogWarning("Close failed: " + e.Message); }
        _landmarker = null;
      }
      if (_framePool != null)
      {
        AsyncGPUReadback.WaitAllRequests(); // doi lenh doc anh dang do xong roi moi huy
        _framePool.Dispose();
        _framePool = null;
      }
      if (_webCam != null)
      {
        _webCam.Stop();
        Destroy(_webCam);
        _webCam = null;
      }
      lock (_resultLock) { _hasNewResult = false; }
    }

    private void OnApplicationQuit()
    {
      StopTracking();
      if (!_nativeInitialized) return;
      GpuManager.Shutdown();
      Glog.Shutdown();
      Protobuf.ResetLogHandler();
      _nativeInitialized = false;
    }
  }
}
