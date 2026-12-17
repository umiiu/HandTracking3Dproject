// File: Assets/_Project/Scripts/Tracking/MediaPipe/MediaPipeHandTrackingProvider.cs
// (doi ten tu WindowsHandTrackingProvider; chay tren Windows va Android)
//
// Mot so phan duoc tham khao tu code mau cua homuler/MediaPipeUnityPlugin
// (MIT License, Copyright (c) homuler, https://opensource.org/licenses/MIT).
using System.Collections;
using HandTrackingProject.Core;
using Mediapipe;
using Mediapipe.Tasks.Vision.HandLandmarker;
using Mediapipe.Unity;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

using Debug = UnityEngine.Debug;

namespace HandTrackingProject.Tracking
{
  public enum CameraFacing { Front, Back }

  public class MediaPipeHandTrackingProvider : MonoBehaviour, IHandTrackingProvider, ICameraPreview
  {
    private const string ModelFileName = "hand_landmarker.bytes";

    [Header("Camera")]
    [Tooltip("Chi dung tren PC. Tren Android dung 'Android Camera'.")]
    [SerializeField] private int _cameraIndex = 0;
    [Tooltip("Chi dung tren Android: camera truoc hay sau.")]
    [SerializeField] private CameraFacing _androidCamera = CameraFacing.Front;
    [SerializeField] private int _requestedWidth = 640;
    [SerializeField] private int _requestedHeight = 480;
    [SerializeField] private int _requestedFps = 30;
    [Tooltip("Chi dung tren PC. Tren Android: camera truoc tu dong lat guong, camera sau thi khong.")]
    [SerializeField] private bool _mirrorHorizontally = true;
    [Tooltip("Android: cho nguoi dung cap quyen camera toi da bao nhieu giay.")]
    [SerializeField] private float _permissionTimeoutSeconds = 30f;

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
    private bool _mirror;               // ket qua cuoi cung: co lat guong hay khong (tuy nen tang)
    private bool _resumeAfterPause;

    public bool IsRunning { get; private set; }
    // Loi thi bat dau bang "ERROR: " + cau ngan de nguoi choi doc duoc (CameraStatusBanner hien cau nay)
    public string StatusMessage { get; private set; } = "Stopped";
    public float TrackingFps { get; private set; }
    public float LatencyMs => System.Threading.Interlocked.Read(ref _latestLatencyMs);

    public Texture PreviewTexture => _webCam != null && _webCam.width > 16 ? _webCam : null;
    // Nguoi choi xoay dien thoai 180 do thi anh camera bi xoay theo (videoRotationAngle = 180)
    private bool UpsideDown => _webCam != null && _webCam.videoRotationAngle == 180;
    public bool IsMirrored => _mirror;
    public bool PreviewFlipHorizontally => _mirror ^ UpsideDown;
    public bool PreviewFlipVertically => _webCam != null && (_webCam.videoVerticallyMirrored ^ UpsideDown);

    public HandTrackingData GetTrackingData() => _data;

    private void Awake()
    {
      _latestResult = HandLandmarkerResult.Alloc(HandTrackingData.MaxHands);

#if UNITY_ANDROID && !UNITY_EDITOR
      // Khoa game o che do ngang (van xoay duoc ca hai chieu ngang)
      UnityEngine.Screen.autorotateToPortrait = false;
      UnityEngine.Screen.autorotateToPortraitUpsideDown = false;
      UnityEngine.Screen.autorotateToLandscapeLeft = true;
      UnityEngine.Screen.autorotateToLandscapeRight = true;
      UnityEngine.Screen.orientation = UnityEngine.ScreenOrientation.AutoRotation;
#endif
    }

    private void OnEnable()
    {
      if (_startOnEnable) StartTracking();
    }

    private void OnDisable()
    {
      StopTracking();
    }

    // Android dua app xuong nen thi camera bi ngat: dung han, quay lai thi chay lai tu dau.
    private void OnApplicationPause(bool paused)
    {
      if (!isActiveAndEnabled) return;

      if (paused)
      {
        _resumeAfterPause = _routine != null || IsRunning;
        StopTracking();
      }
      else if (_resumeAfterPause)
      {
        _resumeAfterPause = false;
        StartTracking();
      }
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
        Fail("Hand tracking could not start", "Cannot create HandLandmarker: " + e);
        yield break;
      }

#if UNITY_ANDROID && !UNITY_EDITOR
      // Android: phai co quyen camera truoc khi liet ke / mo camera
      if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
      {
        StatusMessage = "Waiting for camera permission...";

        // Bi tu choi thi bao loi ngay, khong cho het timeout
        var denied = false;
        var blocked = false;
        var callbacks = new PermissionCallbacks();
        callbacks.PermissionDenied += _ => denied = true;
        callbacks.PermissionDeniedAndDontAskAgain += _ => { denied = true; blocked = true; };
        Permission.RequestUserPermission(Permission.Camera, callbacks);

        var permissionWait = 0f;
        while (!Permission.HasUserAuthorizedPermission(Permission.Camera) && !denied &&
               permissionWait < _permissionTimeoutSeconds)
        {
          permissionWait += Time.unscaledDeltaTime;
          yield return null;
        }
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
          Fail(blocked ? "Camera permission blocked" : "Camera permission denied");
          yield break;
        }
      }
#endif

      var devices = WebCamTexture.devices;
      if (devices.Length == 0)
      {
        Fail("No camera found");
        yield break;
      }

      var index = ChooseCameraIndex(devices);
#if UNITY_ANDROID && !UNITY_EDITOR
      _mirror = devices[index].isFrontFacing; // camera truoc: lat guong; camera sau: khong
#else
      _mirror = _mirrorHorizontally;
#endif
      Debug.Log($"Camera [{index}]: {devices[index].name} (isFrontFacing={devices[index].isFrontFacing}), mirror={_mirror}");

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
        Fail("Camera did not start. Is another app using it?");
        yield break;
      }
      Debug.Log($"Camera started: {_webCam.width}x{_webCam.height}, " +
                $"videoVerticallyMirrored={_webCam.videoVerticallyMirrored}, " +
                $"videoRotationAngle={_webCam.videoRotationAngle}");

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

        // Tinh lai moi frame vi nguoi choi co the xoay may bat cu luc nao
        var transformation = Mediapipe.Unity.Experimental.ImageTransformationOptions.Build(
          _mirror, _webCam.videoVerticallyMirrored, (RotationAngle)_webCam.videoRotationAngle);
        var processingOptions = new Mediapipe.Tasks.Vision.Core.ImageProcessingOptions(
          rotationDegrees: (int)transformation.rotationAngle);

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
          Fail("Hand tracking stopped unexpectedly", "DetectAsync failed: " + e);
          yield break;
        }
      }
    }

    private int ChooseCameraIndex(WebCamDevice[] devices)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
      var wantFront = _androidCamera == CameraFacing.Front;
      for (var i = 0; i < devices.Length; i++)
      {
        if (devices[i].isFrontFacing == wantFront) return i;
      }
#endif
      return Mathf.Clamp(_cameraIndex, 0, devices.Length - 1);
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
          var upsideDown = UpsideDown;
          for (var i = 0; i < points.Count && i < HandData.LandmarkCount; i++)
          {
            var p = points[i];
            // MediaPipe tra toa do theo anh GOC (chua xoay), nen phai tu xoay 180 do
            hand.Landmarks[i] = upsideDown
              ? new Vector3(1f - p.x, 1f - p.y, p.z)
              : new Vector3(p.x, p.y, p.z);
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

    // Khi anh bi lat guong, nhan cua MediaPipe nguoc voi tay that (da thay khi chay prototype tren PC).
    // Tren Android chua kiem chung; LandmarkProcessor chi dung nhan de chon o khi tay moi xuat hien.
    private HandSide ToHandSide(string name)
    {
      if (name != "Left" && name != "Right") return HandSide.Unknown;
      var isLeft = name == "Left";
      if (_mirror) isLeft = !isLeft;
      return isLeft ? HandSide.Left : HandSide.Right;
    }

    // userMessage: cau ngan cho nguoi choi (len StatusMessage). logDetail: chi tiet ky thuat cho Console.
    private void Fail(string userMessage, string logDetail = null)
    {
      Debug.LogError(logDetail ?? userMessage);
      _routine = null;
      Release();
      StatusMessage = "ERROR: " + userMessage;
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