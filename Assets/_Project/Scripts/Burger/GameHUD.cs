using System.Collections.Generic;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Giao dien kieu game mau: thanh tieu de o giua, mang song, o Level / Diem bo tron, phieu don hang (ticket),
  // man Game Over, chu duoi chuong. Ve bang OnGUI nhung dung texture bo goc tu tao luc chay (khong can file ngoai).
  public class GameHUD : MonoBehaviour
  {
    [Tooltip("Hien nut 'Deliver (test)' bam bang chuot. Da co chuong cham nen mac dinh tat.")]
    [SerializeField] private bool _showTestDeliverButton = false;
    [SerializeField] private float _messageSeconds = 2f;
    [Tooltip("Bang ket qua don hang hien bao lau (giay).")]
    [SerializeField] private float _resultSeconds = 3f;
    [Tooltip("Font tuy chon (vd Lilita One, Baloo 2, Fredoka). De trong = font mac dinh cua Unity.")]
    [SerializeField] private Font _font;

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

    // Ten lop kem huong dan khi dung loai nhung chua chin / da chay (tao san, tranh sinh rac moi frame)
    private static readonly string[] GrillNames = WithSuffix(" - Grill it!");
    private static readonly string[] BurntNames = WithSuffix(" - Burnt!");

    private static string[] WithSuffix(string suffix)
    {
      var result = new string[Names.Length];
      for (var i = 0; i < result.Length; i++) result[i] = Names[i] + suffix;
      return result;
    }

    private static readonly Color Ink = new Color(0.09f, 0.11f, 0.15f, 0.92f);
    private static readonly Color Orange = new Color(1f, 0.55f, 0.15f);
    private static readonly Color Accent = new Color(1f, 0.72f, 0.2f);
    private static readonly Color Paper = new Color(0.98f, 0.95f, 0.86f);
    private static readonly Color PaperInk = new Color(0.22f, 0.16f, 0.1f);
    private static readonly Color Good = new Color(0.4f, 0.9f, 0.35f);
    private static readonly Color Bad = new Color(1f, 0.38f, 0.35f);

    private const float TicketWidth = 230f;
    private const float RowHeight = 26f;
    private const float RowGap = 4f;

    private OrderManager _orders;
    private IngredientIcons _icons;
    private string _nextText = "";
    private int _cachedNextSeconds = -1;
    private TouchButton _bell;
    private Camera _bellCamera;

    private readonly Dictionary<int, GUIStyle> _rounded = new Dictionary<int, GUIStyle>();
    private readonly List<Texture2D> _textures = new List<Texture2D>();

    private GUIStyle _tiny, _tinyLeft, _headline, _score, _ticketTitle, _ticketTimer, _row, _warn,
      _over, _mid, _hint, _bellLabel, _streak;

    // Chuoi chu chi tao lai khi gia tri doi, tranh sinh rac moi frame
    private string _orderText = "";
    private string _titleText = "";
    private string _scoreText = "0";
    private string _timerText = "";
    private string _streakText = "";
    private string _finalScoreText = "";
    private string _bestText = "";
    private int _cachedScore = -1;
    private int _cachedOrderNumber = -1;
    private bool _cachedWaiting;
    private int _cachedSeconds = -1;
    private int _cachedStreak = -1;
    private int _maxLives;

    private string _message = "";
    private Color _messageColor = Color.white;
    private float _messageUntil;

    // Bang ket qua don vua xong (chuoi tao 1 lan khi don ket thuc)
    private float _resultUntil;
    private DeliveryResult _result;
    private int _resultStars;
    private string _resultTitle = "";
    private string _resultTotal = "";
    private string _resultIngredients = "";
    private string _resultTime = "";
    private string _resultStreak = "";
    private Texture2D _star;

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
      _orders.WrongAttempt += OnWrongAttempt;
    }

    private void OnDisable()
    {
      if (_orders == null) return;
      _orders.OrderFinished -= OnOrderFinished;
      _orders.GameEnded -= OnGameEnded;
      _orders.WrongAttempt -= OnWrongAttempt;
    }

    private void OnDestroy()
    {
      foreach (var t in _textures)
      {
        if (t != null) Destroy(t);
      }
      _textures.Clear();
      _rounded.Clear();
      _icons?.Dispose();
    }

    private void OnOrderFinished(DeliveryResult result, int delta)
    {
      var change = delta.ToString("+0;-0;0");
      switch (result)
      {
        case DeliveryResult.Correct:
          _message = "Correct!  " + change;
          _messageColor = Good;
          break;
        case DeliveryResult.Wrong:
          _message = string.IsNullOrEmpty(_orders.LastMistake)
            ? "Wrong order  " + change
            : "Wrong: " + _orders.LastMistake + "  " + change;
          _messageColor = Bad;
          break;
        default:
          _message = "Time's up  " + change;
          _messageColor = Accent;
          break;
      }
      _messageUntil = Time.unscaledTime + _messageSeconds;

      _result = result;
      _resultStars = _orders.LastStars;
      _resultTitle = result == DeliveryResult.Correct
        ? (_resultStars >= 3 ? "PERFECT!" : _resultStars == 2 ? "GOOD JOB!" : "SERVED")
        : result == DeliveryResult.Wrong ? "WRONG ORDER" : "TIME'S UP";
      _resultTotal = change;
      if (result == DeliveryResult.Correct)
      {
        _resultIngredients = "+" + _orders.LastIngredientPoints;
        _resultTime = "+" + _orders.LastTimeBonus;
        _resultStreak = "+" + _orders.LastStreakBonus;
      }
      _resultUntil = Time.unscaledTime + _resultSeconds;
    }

    // Giao sai nhung con duoc sua: bao ly do, khong hien bang ket qua
    private void OnWrongAttempt(string mistake, int retriesLeft)
    {
      _message = string.IsNullOrEmpty(mistake) ? "Not right - fix it!" : "Not right: " + mistake + " - fix it!";
      _messageColor = Bad;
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
      var savedColor = GUI.color;
      GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

      // Tranh tai tho / camera khoet o tren dien thoai
      var safe = Screen.safeArea;
      var left = safe.xMin / scale;
      var right = safe.xMax / scale;
      var top = (Screen.height - safe.yMax) / scale;
      var height = Screen.height / scale;
      var centerX = (left + right) * 0.5f;

      DrawTitleBar(centerX, top + 8f);
      DrawLives(left + 8f, top + 8f);
      var pillsBottom = DrawStatPills(right - 8f, top + 8f);

      if (_orders.IsGameOver)
      {
        DrawGameOver(centerX, height);
      }
      else if (!_orders.IsWaiting) // chua co khach thi chua co phieu don
      {
        var x = right - 8f - TicketWidth;
        var ticketBottom = DrawTicket(x, pillsBottom + 10f);
        if (_showTestDeliverButton &&
            GUI.Button(new Rect(x, ticketBottom + 8f, TicketWidth, 36f), "Deliver (test)"))
        {
          _orders.Deliver();
        }
      }

      // Ben trai, khong che khach va ban
      // Co nut NEXT ORDER: bang o lai den khi qua don moi. Tat nut: bang tu tat sau _resultSeconds nhu cu.
      var showResult = _orders.WaitsForNextButton ? _orders.IsReviewing : Time.unscaledTime <= _resultUntil;
      if (!_orders.IsGameOver && showResult) DrawResultCard(left + 8f, top + 232f);

      DrawBellLabel(scale);
      GUI.matrix = savedMatrix;
      GUI.color = savedColor;
    }

    // ---------------- Cac khoi giao dien ----------------

    // Thanh giua tren: "ORDER #n - ten mon" nho + dong chinh (thong bao ket qua / huong dan)
    private void DrawTitleBar(float centerX, float y)
    {
      var rect = new Rect(centerX - 220f, y, 440f, 60f);
      Fill(Grow(rect, 2f), Accent, 18);
      Fill(rect, Ink, 16);

      var header = _orders.IsGameOver ? (_orders.DayFinished ? "CLOSING TIME" : "FINISHED") : _titleText;
      Label(new Rect(rect.x, rect.y + 5f, rect.width, 18f), header, _tiny, Accent);

      string main;
      Color color;
      if (_orders.IsGameOver)
      {
        main = _orders.DayFinished ? "Day complete!" : "Game over";
        color = _orders.DayFinished ? Good : Bad;
      }
      else if (Time.unscaledTime <= _messageUntil) { main = _message; color = _messageColor; }
      else if (_orders.IsTimerFrozenNoHand) { main = "Clock paused - show your hand"; color = Accent; }
      else if (_orders.IsReviewing) { main = "Ready for the next order?"; color = Color.white; }
      else if (_orders.IsWaiting) { main = "Waiting for a customer..."; color = Color.white; }
      else { main = "Build the burger on the ticket"; color = Color.white; }
      Label(new Rect(rect.x, rect.y + 22f, rect.width, 34f), main, _headline, color);
    }

    // Mang song: cac cham tron do (mat mang thi xam)
    private void DrawLives(float x, float y)
    {
      _maxLives = Mathf.Max(_maxLives, _orders.Lives);
      var count = Mathf.Max(1, _maxLives);
      var width = 24f + count * 20f + (count - 1) * 6f;
      Fill(new Rect(x, y, width, 40f), Ink, 20);
      for (var i = 0; i < count; i++)
      {
        var color = i < _orders.Lives ? new Color(1f, 0.28f, 0.32f) : new Color(0.35f, 0.37f, 0.42f);
        Fill(new Rect(x + 12f + i * 26f, y + 10f, 20f, 20f), color, 10);
      }
    }

    // O Diem o goc phai tren (Level va coins da co o thanh giua cua RewardSystem). Tra ve toa do Y cua day.
    private float DrawStatPills(float right, float y)
    {
      var scoreRect = new Rect(right - 150f, y, 150f, 40f);
      Fill(scoreRect, Ink, 20);
      Label(new Rect(scoreRect.x + 16f, y, 56f, 40f), "SCORE", _tinyLeft, Accent);
      Label(new Rect(scoreRect.x + 66f, y, scoreRect.width - 82f, 40f), _scoreText, _score, Good);
      return y + 40f;
    }

    // Phieu don hang mau kem: tieu de + dong ho + cac lop (banh tren o tren cung). Tra ve toa do Y cua day.
    private float DrawTicket(float x, float y)
    {
      var order = _orders.CurrentOrder;
      var count = order.Count;
      var extraLayer = _orders.WrongIndex >= count;
      var showStreak = _orders.Streak >= 2;
      var height = 62f + count * (RowHeight + RowGap) + 8f + (extraLayer ? 24f : 0f) + (showStreak ? 24f : 0f);
      var rect = new Rect(x, y, TicketWidth, height);

      Fill(new Rect(rect.x + 3f, rect.y + 5f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.28f), 14); // bong
      Fill(rect, Paper, 14);

      Label(new Rect(x + 14f, y + 8f, 130f, 24f), _orderText, _ticketTitle, PaperInk, false);
      Label(new Rect(x + TicketWidth - 84f, y + 8f, 70f, 24f), _timerText, _ticketTimer, PaperInk, false);

      // Thanh thoi gian: xanh -> do khi sap het gio
      var fraction = Mathf.Clamp01(_orders.TimeLeft / Mathf.Max(_orders.TimeLimit, 0.01f));
      var bar = new Rect(x + 14f, y + 38f, TicketWidth - 28f, 12f);
      Fill(bar, new Color(0f, 0f, 0f, 0.13f), 6);
      if (fraction > 0f)
      {
        // Dong ho dang dung vi mat tay: thanh chuyen xam
        var barColor = _orders.IsTimerFrozenNoHand
          ? new Color(0.6f, 0.6f, 0.62f)
          : Color.Lerp(new Color(0.9f, 0.25f, 0.2f), new Color(0.35f, 0.8f, 0.25f), fraction);
        Fill(new Rect(bar.x, bar.y, Mathf.Max(12f, bar.width * fraction), bar.height), barColor, 6);
      }

      // Cac lop: banh tren nam tren cung, giong burger that
      var rowY = y + 62f;
      for (var i = count - 1; i >= 0; i--)
      {
        var type = (int)order[i];
        var row = new Rect(x + 14f, rowY, TicketWidth - 28f, RowHeight);

        // Dung loai nhung patty chua chin / da chay: vien cam (song) hoac do (chay) thay vi xanh,
        // de nguoi choi biet chua giao duoc
        var cook = i < _orders.MatchedCount ? _orders.GetLayerCookState(i) : CookState.Cooked;
        var name = Names[type];

        if (i < _orders.MatchedCount)
        {
          if (cook == CookState.Raw) { Fill(Grow(row, 2.5f), Orange, 11); name = GrillNames[type]; }
          else if (cook == CookState.Burnt) { Fill(Grow(row, 2.5f), Bad, 11); name = BurntNames[type]; }
          else Fill(Grow(row, 2.5f), Good, 11);
        }
        else if (i == _orders.WrongIndex) Fill(Grow(row, 2.5f), Bad, 11);

        Fill(row, Colors[type], 9);
        var badge = new Rect(row.x + 2f, row.y + 1f, 24f, 24f);
        Fill(badge, new Color(1f, 1f, 1f, 0.88f), 12);
        _icons.Draw(Grow(badge, -1f), order[i]);
        Label(row, name, _row, Colors[type].grayscale > 0.5f ? Color.black : Color.white, false);
        rowY += RowHeight + RowGap;
      }

      if (extraLayer)
      {
        Label(new Rect(x + 14f, rowY + 2f, TicketWidth - 28f, 20f), "Extra layer!", _warn, new Color(0.85f, 0.2f, 0.15f), false);
        rowY += 24f;
      }
      if (showStreak)
      {
        Label(new Rect(x + 14f, rowY + 2f, TicketWidth - 28f, 20f), _streakText, _streak, new Color(0.85f, 0.4f, 0.05f), false);
      }
      return y + height;
    }

    // Bang ket qua: tieu de, 3 sao, diem tung phan
    private void DrawResultCard(float x, float y)
    {
      var correct = _result == DeliveryResult.Correct;
      var baseHeight = correct ? 196f : 128f;
      var rect = new Rect(x, y, 210f, baseHeight + (_orders.IsReviewing ? 72f : 0f));
      Fill(new Rect(rect.x + 3f, rect.y + 5f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.28f), 14);
      Fill(rect, Paper, 14);

      var titleColor = correct ? new Color(0.15f, 0.55f, 0.15f) : new Color(0.8f, 0.18f, 0.15f);
      Label(new Rect(x, y + 8f, rect.width, 30f), _resultTitle, _headline, titleColor, false);

      var saved = GUI.color;
      for (var i = 0; i < 3; i++)
      {
        GUI.color = i < _resultStars ? new Color(1f, 0.72f, 0.05f) : new Color(0f, 0f, 0f, 0.15f);
        GUI.DrawTexture(new Rect(x + 33f + i * 50f, y + 44f, 44f, 44f), _star);
      }
      GUI.color = saved;

      var rowY = y + 94f;
      if (correct)
      {
        ResultRow(x, rowY, "Burger", _resultIngredients);
        ResultRow(x, rowY + 22f, "Time bonus", _resultTime);
        ResultRow(x, rowY + 44f, "Streak", _resultStreak);
        rowY += 68f;
      }
      Fill(new Rect(x + 16f, rowY, rect.width - 32f, 2f), new Color(0f, 0f, 0f, 0.2f), 1);
      Label(new Rect(x, rowY + 5f, rect.width, 26f), _resultTotal, _headline, titleColor, false);

      if (!_orders.IsReviewing) return;
      var seconds = Mathf.CeilToInt(Mathf.Max(0f, _orders.ReviewTimeLeft));
      if (seconds != _cachedNextSeconds)
      {
        _cachedNextSeconds = seconds;
        _nextText = "NEXT ORDER  (" + seconds + ")";
      }
      var button = new Rect(x + 14f, y + baseHeight, rect.width - 28f, 42f);
      Fill(button, new Color(0.18f, 0.7f, 0.3f), 21);
      Label(button, _nextText, _bellLabel, Color.white);
      Label(new Rect(x, button.yMax + 4f, rect.width, 20f), "click, or hold the bell", _tiny, PaperInk, false);
      if (GUI.Button(button, GUIContent.none, GUIStyle.none)) _orders.ContinueToNextOrder();
    }

    private void ResultRow(float x, float y, string label, string value)
    {
      Label(new Rect(x + 20f, y, 110f, 20f), label, _ticketTitle, PaperInk, false);
      Label(new Rect(x + 120f, y, 70f, 20f), value, _ticketTimer, PaperInk, false);
    }

    // Tu ve ngoi sao 5 canh (khong can file anh)
    private Texture2D MakeStar(int size)
    {
      var points = new Vector2[10];
      for (var i = 0; i < 10; i++)
      {
        var angle = (90f + i * 36f) * Mathf.Deg2Rad;
        var radius = size * (i % 2 == 0 ? 0.5f : 0.23f);
        points[i] = new Vector2(size * 0.5f + Mathf.Cos(angle) * radius, size * 0.47f + Mathf.Sin(angle) * radius);
      }

      var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
      {
        filterMode = FilterMode.Bilinear,
        wrapMode = TextureWrapMode.Clamp,
        hideFlags = HideFlags.HideAndDontSave
      };
      var pixels = new Color32[size * size];
      for (var y = 0; y < size; y++)
      {
        for (var x = 0; x < size; x++)
        {
          var inside = false;
          for (int i = 0, j = 9; i < 10; j = i++)
          {
            var a = points[i];
            var b = points[j];
            if ((a.y > y + 0.5f) != (b.y > y + 0.5f) &&
                x + 0.5f < (b.x - a.x) * (y + 0.5f - a.y) / (b.y - a.y) + a.x) inside = !inside;
          }
          pixels[y * size + x] = new Color32(255, 255, 255, inside ? (byte)255 : (byte)0);
        }
      }
      texture.SetPixels32(pixels);
      texture.Apply(false, true);
      _textures.Add(texture);
      return texture;
    }

    private void DrawGameOver(float centerX, float height)
    {
      var rect = new Rect(centerX - 200f, height * 0.2f, 400f, 220f);
      Fill(new Rect(rect.x + 4f, rect.y + 6f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.35f), 20);
      Fill(Grow(rect, 3f), Accent, 22);
      Fill(rect, Ink, 20);

      Label(new Rect(rect.x, rect.y + 12f, rect.width, 50f), _orders.DayFinished ? "DAY COMPLETE" : "GAME OVER",
        _over, _orders.DayFinished ? Good : Bad);
      Label(new Rect(rect.x, rect.y + 72f, rect.width, 36f), _finalScoreText, _headline, Color.white);
      Label(new Rect(rect.x, rect.y + 112f, rect.width, 32f), _bestText, _mid,
        _orders.IsNewBest ? new Color(1f, 0.85f, 0.2f) : Color.white);

      var hint = new Rect(rect.x + 40f, rect.y + 158f, rect.width - 80f, 38f);
      Fill(hint, new Color(1f, 1f, 1f, 0.1f), 19);
      Label(hint, "Hold the bell to play again", _hint, new Color(0.9f, 0.9f, 0.9f), false);
    }

    // Nhan "DELIVER" / "PLAY AGAIN" ngay duoi chuong; sang vang khi tay lai gan
    private void DrawBellLabel(float scale)
    {
      if (_bell == null) return;
      var cam = _bellCamera != null ? _bellCamera : Camera.main;
      if (cam == null) return;

      var screenPoint = cam.WorldToScreenPoint(_bell.transform.position);
      if (screenPoint.z <= 0f) return;

      var x = screenPoint.x / scale;
      var y = (Screen.height - screenPoint.y) / scale; // OnGUI tinh Y tu tren xuong
      var rect = new Rect(x - 80f, y + 34f, 160f, 28f);
      var progress = _bell.HoldProgress;
      Fill(rect, Ink, 14);
      // Dang giu: nen vang lap day dan tu trai sang phai
      if (progress > 0f) Fill(new Rect(rect.x, rect.y, Mathf.Max(28f, rect.width * progress), rect.height), Accent, 14);

      var text = _orders.IsGameOver
        ? (progress > 0f ? "HOLD..." : "HOLD TO REPLAY")
        : progress > 0f ? "HOLD..." : _orders.IsReviewing ? "HOLD FOR NEXT" : "HOLD TO DELIVER";
      Label(rect, text, _bellLabel, progress > 0.5f ? Color.black : Color.white, false);
    }

    // ---------------- Cap nhat chuoi chu ----------------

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
        _scoreText = _cachedScore.ToString();
      }
      if (_orders.OrderNumber != _cachedOrderNumber || _orders.IsWaiting != _cachedWaiting)
      {
        _cachedOrderNumber = _orders.OrderNumber;
        _cachedWaiting = _orders.IsWaiting;
        _orderText = "ORDER #" + _cachedOrderNumber;
        _titleText = _cachedWaiting ? _orderText : _orderText + "  -  " + BurgerNames.For(_orders.CurrentOrder);
      }
      if (_orders.Streak != _cachedStreak)
      {
        _cachedStreak = _orders.Streak;
        _streakText = "Streak x" + _cachedStreak;
      }
    }

    // ---------------- Ve hinh bo goc + chu ----------------

    private void EnsureStyles()
    {
      if (_tiny != null) return;
      _star = MakeStar(64);
      _icons = new IngredientIcons();
      _tiny = MakeText(12, true, TextAnchor.MiddleCenter);
      _tinyLeft = MakeText(12, true, TextAnchor.MiddleLeft);
      _headline = MakeText(22, true, TextAnchor.MiddleCenter);
      _score = MakeText(22, true, TextAnchor.MiddleRight);
      _ticketTitle = MakeText(16, true, TextAnchor.MiddleLeft);
      _ticketTimer = MakeText(15, true, TextAnchor.MiddleRight);
      _row = MakeText(14, true, TextAnchor.MiddleLeft);
      _row.padding = new RectOffset(32, 4, 0, 0);
      _warn = MakeText(13, true, TextAnchor.MiddleLeft);
      _streak = MakeText(13, true, TextAnchor.MiddleLeft);
      _over = MakeText(38, true, TextAnchor.MiddleCenter);
      _mid = MakeText(22, true, TextAnchor.MiddleCenter);
      _hint = MakeText(15, false, TextAnchor.MiddleCenter);
      _bellLabel = MakeText(14, true, TextAnchor.MiddleCenter);
    }

    private GUIStyle MakeText(int size, bool bold, TextAnchor anchor)
    {
      var style = new GUIStyle(GUI.skin.label)
      {
        fontSize = size,
        fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
        alignment = anchor,
        padding = new RectOffset(0, 0, 0, 0),
        wordWrap = false,
        clipping = TextClipping.Overflow
      };
      if (_font != null) style.font = _font;
      style.normal.textColor = Color.white; // mau that chinh bang contentColor
      return style;
    }

    // Style 9-slice bo goc voi ban kinh cho truoc (tao texture mot lan, dung lai)
    private GUIStyle Round(int radius)
    {
      if (_rounded.TryGetValue(radius, out var style)) return style;

      var size = radius * 2 + 2;
      var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
      {
        filterMode = FilterMode.Bilinear,
        wrapMode = TextureWrapMode.Clamp,
        hideFlags = HideFlags.HideAndDontSave
      };
      var pixels = new Color32[size * size];
      for (var py = 0; py < size; py++)
      {
        for (var px = 0; px < size; px++)
        {
          var cx = Mathf.Clamp(px + 0.5f, radius, size - radius);
          var cy = Mathf.Clamp(py + 0.5f, radius, size - radius);
          var dx = px + 0.5f - cx;
          var dy = py + 0.5f - cy;
          var alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
          pixels[py * size + px] = new Color32(255, 255, 255, (byte)(alpha * 255f));
        }
      }
      texture.SetPixels32(pixels);
      texture.Apply(false, true);
      _textures.Add(texture);

      style = new GUIStyle { border = new RectOffset(radius, radius, radius, radius) };
      style.normal.background = texture;
      _rounded[radius] = style;
      return style;
    }

    private void Fill(Rect rect, Color color, int radius)
    {
      var saved = GUI.color;
      GUI.color = color;
      GUI.Box(rect, GUIContent.none, Round(radius));
      GUI.color = saved;
    }

    private static Rect Grow(Rect rect, float amount)
    {
      return new Rect(rect.x - amount, rect.y - amount, rect.width + amount * 2f, rect.height + amount * 2f);
    }

    private static void Label(Rect rect, string text, GUIStyle style, Color color, bool shadow = true)
    {
      var saved = GUI.contentColor;
      if (shadow)
      {
        GUI.contentColor = new Color(0f, 0f, 0f, 0.45f * color.a);
        GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), text, style);
      }
      GUI.contentColor = color;
      GUI.Label(rect, text, style);
      GUI.contentColor = saved;
    }
  }
}