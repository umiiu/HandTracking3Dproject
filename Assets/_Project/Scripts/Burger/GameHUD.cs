using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Ve giao dien: bang don hang (dang chong burger), dong ho, diem, mang, man game over, chu duoi chuong.
  // Dung OnGUI cho nhanh va don gian; sau nay co the doi sang Unity UI.
  public class GameHUD : MonoBehaviour
  {
    [Tooltip("Hien nut 'Deliver (test)' bam bang chuot. Da co chuong chum nen mac dinh tat.")]
    [SerializeField] private bool _showTestDeliverButton = false;
    [SerializeField] private float _messageSeconds = 2f;

    // Thu tu cua 2 mang nay PHAI giong thu tu enum IngredientType
    private static readonly string[] Names =
    {
      "Bottom bun", "Patty", "Cheese", "Lettuce", "Tomato", "Top bun"
    };
    private static readonly Color[] Colors =
    {
      new Color(0.87f, 0.62f, 0.28f),
      new Color(0.33f, 0.16f, 0.08f),
      new Color(1.00f, 0.80f, 0.10f),
      new Color(0.30f, 0.75f, 0.20f),
      new Color(0.85f, 0.15f, 0.10f),
      new Color(0.95f, 0.70f, 0.32f),
    };

    private const float PanelWidth = 240f;
    private const float RowHeight = 24f;
    private const float RowGap = 2f;

    private OrderManager _orders;
    private TouchButton _bell;
    private Camera _bellCamera;

    private GUIStyle _label;
    private GUIStyle _labelDark;
    private GUIStyle _title;
    private GUIStyle _warn;
    private GUIStyle _big;
    private GUIStyle _overTitle;
    private GUIStyle _mid;
    private GUIStyle _hint;
    private GUIStyle _bellLabel;

    // Chuoi chu chi tao lai khi gia tri doi, tranh sinh rac moi frame
    private string _titleText = "";
    private string _scoreText = "";
    private string _timerText = "";
    private string _finalScoreText = "";
    private string _bestText = "";
    private int _cachedScore = -1;
    private int _cachedOrderNumber = -1;
    private int _cachedLevel = -1;
    private int _cachedSeconds = -1;

    private string _message = "";
    private Color _messageColor = Color.white;
    private float _messageUntil;

    // BurgerSceneBuilder goi ham nay sau khi tao chuong
    public void SetBell(TouchButton bell, Camera camera)
    {
      _bell = bell;
      _bellCamera = camera;
    }

    private void Awake()
    {
      _orders = GetComponent<OrderManager>();
      if (_orders == null)
      {
        Debug.LogError("GameHUD needs OrderManager on the same GameObject.");
        enabled = false;
      }
    }

    private void OnEnable()
    {
      if (_orders == null) return;
      _orders.OrderFinished += OnOrderFinished;
      _orders.GameEnded += OnGameEnded;
    }

    private void OnDisable()
    {
      if (_orders == null) return;
      _orders.OrderFinished -= OnOrderFinished;
      _orders.GameEnded -= OnGameEnded;
    }

    private void OnOrderFinished(DeliveryResult result, int delta)
    {
      var change = delta.ToString("+0;-0;0");
      switch (result)
      {
        case DeliveryResult.Correct:
          _message = "Correct!  " + change;
          _messageColor = new Color(0.4f, 1f, 0.4f);
          break;
        case DeliveryResult.Wrong:
          _message = "Wrong order  " + change;
          _messageColor = new Color(1f, 0.4f, 0.4f);
          break;
        default:
          _message = "Time's up  " + change;
          _messageColor = new Color(1f, 0.75f, 0.2f);
          break;
      }
      _messageUntil = Time.unscaledTime + _messageSeconds;
    }

    private void OnGameEnded()
    {
      _finalScoreText = "Score  " + _orders.Score;
      _bestText = (_orders.IsNewBest ? "New best!  " : "Best  ") + _orders.BestScore;
    }

    private void OnGUI()
    {
      if (_orders == null) return;
      if (!_orders.IsRunning && !_orders.IsGameOver) return;

      EnsureStyles();
      RefreshTexts();

      // Phong to giao dien theo chieu cao man hinh (de doc tren man hinh lon / dien thoai)
      var scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 3f);
      var savedMatrix = GUI.matrix;
      GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
      var width = Screen.width / scale;
      var height = Screen.height / scale;

      DrawScore(width);

      if (_orders.IsGameOver)
      {
        DrawGameOver(width, height);
      }
      else
      {
        var panelX = width - PanelWidth - 8f;
        var panelBottom = DrawOrderPanel(panelX, 8f);
        DrawMessage(width);

        if (_showTestDeliverButton &&
            GUI.Button(new Rect(panelX, panelBottom + 8f, PanelWidth, 36f), "Deliver (test)"))
        {
          _orders.Deliver();
        }
      }

      DrawBellLabel(scale);
      GUI.matrix = savedMatrix;
    }

    // Tra ve toa do Y cua day bang
    private float DrawOrderPanel(float x, float y)
    {
      var order = _orders.CurrentOrder;
      var count = order.Count;
      var extraLayer = _orders.WrongIndex >= count;
      var height = 62f + count * (RowHeight + RowGap) + (extraLayer ? 24f : 0f);

      Fill(new Rect(x, y, PanelWidth, height), new Color(0f, 0f, 0f, 0.65f));
      GUI.Label(new Rect(x + 8f, y + 4f, PanelWidth - 16f, 22f), _titleText, _title);

      // Thanh thoi gian: xanh -> do khi sap het gio
      var fraction = Mathf.Clamp01(_orders.TimeLeft / Mathf.Max(_orders.TimeLimit, 0.01f));
      Fill(new Rect(x + 8f, y + 30f, PanelWidth - 16f, 12f), new Color(1f, 1f, 1f, 0.2f));
      Fill(new Rect(x + 8f, y + 30f, (PanelWidth - 16f) * fraction, 12f),
        Color.Lerp(Color.red, Color.green, fraction));
      GUI.Label(new Rect(x + 8f, y + 42f, PanelWidth - 16f, 18f), _timerText, _label);

      // Cac lop: banh tren nam tren cung, giong burger that
      var rowY = y + 62f;
      for (var i = count - 1; i >= 0; i--)
      {
        var type = (int)order[i];
        var row = new Rect(x + 8f, rowY, PanelWidth - 16f, RowHeight);

        if (i < _orders.MatchedCount)
        {
          Fill(new Rect(row.x - 2f, row.y - 2f, row.width + 4f, row.height + 4f), Color.green);
        }
        else if (i == _orders.WrongIndex)
        {
          Fill(new Rect(row.x - 2f, row.y - 2f, row.width + 4f, row.height + 4f), Color.red);
        }

        Fill(row, Colors[type]);
        GUI.Label(row, Names[type], Colors[type].grayscale > 0.5f ? _labelDark : _label);
        rowY += RowHeight + RowGap;
      }

      if (extraLayer) GUI.Label(new Rect(x + 8f, rowY, PanelWidth - 16f, 22f), "Extra layer!", _warn);
      return y + height;
    }

    // O diem o giua tren, kem cac o vuong do = so mang con lai
    private void DrawScore(float width)
    {
      var rect = new Rect(width * 0.5f - 150f, 8f, 300f, 40f);
      Fill(rect, new Color(0f, 0f, 0f, 0.65f));
      GUI.Label(rect, _scoreText, _big);

      const float lifeSize = 14f;
      for (var i = 0; i < _orders.Lives; i++)
      {
        Fill(new Rect(rect.x + 10f + i * (lifeSize + 4f), rect.y + 13f, lifeSize, lifeSize),
          new Color(1f, 0.25f, 0.3f));
      }
    }

    private void DrawGameOver(float width, float height)
    {
      var rect = new Rect(width * 0.5f - 190f, height * 0.18f, 380f, 190f);
      Fill(rect, new Color(0f, 0f, 0f, 0.75f));
      GUI.Label(new Rect(rect.x, rect.y + 10f, rect.width, 44f), "GAME OVER", _overTitle);
      GUI.Label(new Rect(rect.x, rect.y + 64f, rect.width, 34f), _finalScoreText, _big);

      var savedColor = GUI.contentColor;
      GUI.contentColor = _orders.IsNewBest ? new Color(1f, 0.85f, 0.2f) : Color.white;
      GUI.Label(new Rect(rect.x, rect.y + 102f, rect.width, 30f), _bestText, _mid);
      GUI.contentColor = savedColor;

      GUI.Label(new Rect(rect.x, rect.y + 146f, rect.width, 28f), "Touch the bell to play again", _hint);
    }

    private void DrawMessage(float width)
    {
      if (Time.unscaledTime > _messageUntil) return;
      var savedColor = GUI.contentColor;
      GUI.contentColor = _messageColor;
      GUI.Label(new Rect(width * 0.5f - 250f, 56f, 500f, 44f), _message, _big);
      GUI.contentColor = savedColor;
    }

    // Chu "DELIVER" / "PLAY AGAIN" ngay duoi chuong; sang vang khi tay lai gan
    private void DrawBellLabel(float scale)
    {
      if (_bell == null) return;
      var cam = _bellCamera != null ? _bellCamera : Camera.main;
      if (cam == null) return;

      var screenPoint = cam.WorldToScreenPoint(_bell.transform.position);
      if (screenPoint.z <= 0f) return;

      var x = screenPoint.x / scale;
      var y = (Screen.height - screenPoint.y) / scale; // OnGUI tinh Y tu tren xuong
      var savedColor = GUI.contentColor;
      GUI.contentColor = _bell.IsHovered ? Color.yellow : Color.white;
      GUI.Label(new Rect(x - 90f, y + 38f, 180f, 24f), _orders.IsGameOver ? "PLAY AGAIN" : "DELIVER", _bellLabel);
      GUI.contentColor = savedColor;
    }

    private void RefreshTexts()
    {
      var seconds = Mathf.CeilToInt(Mathf.Max(0f, _orders.TimeLeft));
      if (seconds != _cachedSeconds)
      {
        _cachedSeconds = seconds;
        _timerText = seconds + " s";
      }
      if (_orders.Score != _cachedScore)
      {
        _cachedScore = _orders.Score;
        _scoreText = "Score  " + _cachedScore;
      }
      if (_orders.OrderNumber != _cachedOrderNumber || _orders.Level != _cachedLevel)
      {
        _cachedOrderNumber = _orders.OrderNumber;
        _cachedLevel = _orders.Level;
        _titleText = "Order #" + _cachedOrderNumber + "    Lv " + _cachedLevel;
      }
    }

    private void EnsureStyles()
    {
      if (_label != null) return;
      _label = MakeStyle(14, FontStyle.Normal, TextAnchor.MiddleLeft, Color.white);
      _labelDark = MakeStyle(14, FontStyle.Normal, TextAnchor.MiddleLeft, Color.black);
      _title = MakeStyle(16, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
      _warn = MakeStyle(14, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(1f, 0.4f, 0.4f));
      _big = MakeStyle(28, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
      _overTitle = MakeStyle(36, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.35f, 0.35f));
      _mid = MakeStyle(22, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
      _hint = MakeStyle(16, FontStyle.Normal, TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.85f));
      _bellLabel = MakeStyle(16, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
    }

    private static GUIStyle MakeStyle(int size, FontStyle fontStyle, TextAnchor anchor, Color color)
    {
      var style = new GUIStyle(GUI.skin.label)
      {
        fontSize = size,
        fontStyle = fontStyle,
        alignment = anchor,
        padding = new RectOffset(8, 4, 0, 0)
      };
      style.normal.textColor = color;
      return style;
    }

    private static void Fill(Rect rect, Color color)
    {
      var saved = GUI.color;
      GUI.color = color;
      GUI.DrawTexture(rect, Texture2D.whiteTexture);
      GUI.color = saved;
    }
  }
}