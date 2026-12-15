using HandTrackingProject.Core;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Banner bao loi camera / quyen camera + nut RETRY (va OPEN SETTINGS tren Android).
  // Chi doc IHandTrackingProvider (StatusMessage, StopTracking, StartTracking) nen khong phu thuoc MediaPipe.
  // Dat tren cung GameObject voi MediaPipeHandTrackingProvider. Ve bang IMGUI, bam duoc bang chuot / cham.
  [DefaultExecutionOrder(450)]
  public class CameraStatusBanner : MonoBehaviour
  {
    [Tooltip("Font tuy chon (vd Lilita One). De trong = font mac dinh.")]
    [SerializeField] private Font _font;
    [Tooltip("Loi phai keo dai bao lau moi hien banner (giay), tranh nhay khi dang khoi dong lai.")]
    [SerializeField] private float _showDelay = 0.5f;

    private static readonly Color Ink = new Color(0.09f, 0.11f, 0.15f, 0.96f);
    private static readonly Color Accent = new Color(1f, 0.72f, 0.2f);
    private static readonly Color Bad = new Color(1f, 0.38f, 0.35f);

    private IHandTrackingProvider _provider;
    private GUIStyle _title, _body, _button;
    private Texture2D _white;
    private float _errorSince = -1f;
    private string _lastStatus = "";
    private string _bodyText = "";
    private string _hintText = "";

    public void SetFont(Font font) => _font = font;

    private void Awake()
    {
      _provider = GetComponent<IHandTrackingProvider>();
      if (_provider == null)
      {
        Debug.LogError("CameraStatusBanner needs a tracking provider on the same GameObject.");
        enabled = false;
      }
    }

    private void OnDestroy()
    {
      if (_white != null) Destroy(_white);
    }

    // Quay lai app (vd tu man hinh Settings cua Android) thi tu thu lai.
    // Bi tu choi quyen thi KHONG tu thu, de khong bat hop thoai quyen lien tuc.
    private void OnApplicationFocus(bool focus)
    {
      if (!focus || _provider == null) return;
      var status = _provider.StatusMessage ?? "";
      if (IsError(status) && !status.Contains("denied")) Retry();
    }

    private static bool IsError(string status) => status.StartsWith("ERROR", System.StringComparison.Ordinal);

    private void Retry()
    {
      _provider.StopTracking();
      _provider.StartTracking();
    }

    private void OnGUI()
    {
      if (_provider == null) return;
      var status = _provider.StatusMessage ?? "";
      var error = IsError(status);
      var waiting = status.StartsWith("Waiting for camera permission", System.StringComparison.Ordinal);

      if (error)
      {
        if (_errorSince < 0f) _errorSince = Time.unscaledTime;
      }
      else
      {
        _errorSince = -1f;
      }

      var show = waiting || (error && Time.unscaledTime - _errorSince >= _showDelay);
      if (!show) return;

      if (status != _lastStatus)
      {
        _lastStatus = status;
        BuildTexts(status, waiting);
      }

      EnsureResources();
      GUI.depth = -900; // tren HUD, duoi menu pause (-1000)

      var scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 3f);
      var saved = GUI.matrix;
      GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

      var safe = Screen.safeArea;
      var centerX = (safe.xMin + safe.xMax) * 0.5f / scale;
      var height = Screen.height / scale;
      var bottomInset = Mathf.Max(0f, safe.yMin / scale);

      const float w = 560f, h = 132f;
      var card = new Rect(centerX - w * 0.5f, height - bottomInset - h - 70f, w, h);
      Rounded(card, Ink);
      Rounded(new Rect(card.x, card.y, w, 6f), waiting ? Accent : Bad);

      Label(new Rect(card.x, card.y + 12f, w, 28f), waiting ? "Camera access needed" : "Camera problem", _title,
        waiting ? Accent : Bad);
      Label(new Rect(card.x + 16f, card.y + 42f, w - 32f, 22f), _bodyText, _body, Color.white);
      Label(new Rect(card.x + 16f, card.y + 62f, w - 32f, 22f), _hintText, _body, new Color(0.8f, 0.8f, 0.85f));

      if (error)
      {
        var settings = false;
#if UNITY_ANDROID && !UNITY_EDITOR
        settings = status.Contains("permission");
#endif
        var buttonWidth = 170f;
        var total = settings ? buttonWidth * 2f + 14f : buttonWidth;
        var x = card.x + (w - total) * 0.5f;
        var y = card.y + h - 42f;

        if (Button(new Rect(x, y, buttonWidth, 32f), "RETRY", new Color(0.18f, 0.7f, 0.3f))) Retry();
#if UNITY_ANDROID && !UNITY_EDITOR
        if (settings && Button(new Rect(x + buttonWidth + 14f, y, buttonWidth, 32f), "OPEN SETTINGS", new Color(0.95f, 0.6f, 0.1f)))
          OpenAppSettings();
#endif
      }

      GUI.matrix = saved;
    }

    private void BuildTexts(string status, bool waiting)
    {
      if (waiting)
      {
        _bodyText = "Tap ALLOW in the permission popup.";
        _hintText = "The camera is only used to see your hands.";
        return;
      }

      _bodyText = status.Length > 6 ? status.Substring(6).Trim() : "Camera error";
      if (status.Contains("No camera")) _hintText = "Plug in a webcam, then press RETRY.";
      else if (status.Contains("did not start")) _hintText = "Close other apps using the camera, then press RETRY.";
      else if (status.Contains("blocked")) _hintText = "Turn on Camera in the app Settings, then come back.";
      else if (status.Contains("permission")) _hintText = "Allow camera access, then press RETRY.";
      else _hintText = "Press RETRY. If it keeps failing, restart the game.";
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static void OpenAppSettings()
    {
      try
      {
        using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
        using (var uriClass = new AndroidJavaClass("android.net.Uri"))
        {
          var packageName = activity.Call<string>("getPackageName");
          using (var uri = uriClass.CallStatic<AndroidJavaObject>("fromParts", "package", packageName, null))
          using (var intent = new AndroidJavaObject("android.content.Intent",
                   "android.settings.APPLICATION_DETAILS_SETTINGS", uri))
          {
            activity.Call("startActivity", intent);
          }
        }
      }
      catch (System.Exception e)
      {
        Debug.LogWarning("Cannot open app settings: " + e.Message);
      }
    }
#endif

    // ---------------- Ve co ban ----------------

    private void EnsureResources()
    {
      if (_white == null)
      {
        _white = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
        _white.SetPixel(0, 0, Color.white);
        _white.Apply();
      }
      if (_title != null) return;
      _title = MakeStyle(24);
      _body = MakeStyle(16);
      _button = MakeStyle(18);
    }

    private GUIStyle MakeStyle(int size)
    {
      var s = new GUIStyle(GUI.skin.label)
      {
        fontSize = size,
        alignment = TextAnchor.MiddleCenter,
        fontStyle = _font == null ? FontStyle.Bold : FontStyle.Normal,
        wordWrap = false,
        clipping = TextClipping.Overflow
      };
      if (_font != null) s.font = _font;
      return s;
    }

    private void Rounded(Rect r, Color c)
    {
      GUI.DrawTexture(r, _white, ScaleMode.StretchToFill, true, 0f, c, Vector4.zero, new Vector4(12, 12, 12, 12));
    }

    private bool Button(Rect r, string text, Color color)
    {
      Rounded(r, color);
      Label(r, text, _button, Color.white);
      return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    private static void Label(Rect r, string text, GUIStyle style, Color color)
    {
      style.normal.textColor = new Color(0f, 0f, 0f, 0.3f);
      GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, style);
      style.normal.textColor = color;
      GUI.Label(r, text, style);
    }
  }
}