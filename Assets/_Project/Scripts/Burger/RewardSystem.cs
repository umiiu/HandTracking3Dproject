using UnityEngine;

namespace HandTrackingProject.Burger
{
  // LEVEL + PHAN THUONG (lop hien thi + coins). Khong sua logic OrderManager, chi LANG NGHE su kien cua no:
  //  - Thanh tien do level + so coins o giua tren (duoi thanh tieu de cua GameHUD)
  //  - Coins moi don dung: co ban + sao + chuoi lien tiep; thuong them khi len level. Coins luu qua cac van (PlayerPrefs)
  //  - Banner "LEVEL UP!" voi thuong (diem, mang, coins) va do kho moi
  //  - The tong ket khi het mang: hang (rank), so don, chuoi tot nhat, coins
  //  - MOI: TrySpend() de Shop tieu coins
  // BurgerSceneBuilder tu them component nay (xem PATCHES.md). Dat tren cung GameObject voi OrderManager.
  [DefaultExecutionOrder(350)]
  public class RewardSystem : MonoBehaviour
  {
    private const string CoinsKey = "HandBurger.Coins";

    // Moi hang ung voi 2 level
    private static readonly string[] Ranks = { "Rookie", "Line Cook", "Grill Master", "Head Chef", "Burger Legend" };

    private static readonly Color Ink = new Color(0.09f, 0.11f, 0.15f, 0.92f);
    private static readonly Color Accent = new Color(1f, 0.72f, 0.2f);
    private static readonly Color Good = new Color(0.4f, 0.9f, 0.35f);
    private static readonly Color Gold = new Color(1f, 0.78f, 0.15f);

    [Tooltip("Font tuy chon (vd Lilita One). De trong = font mac dinh.")]
    [SerializeField] private Font _font;
    [SerializeField] private float _bannerSeconds = 2.6f;

    [Header("Coins moi don LAM DUNG")]
    [SerializeField] private int _baseCoins = 5;
    [SerializeField] private int _coinsPerStar = 3;
    [SerializeField] private int _coinsPerStreakStep = 2;
    [SerializeField] private int _maxStreakSteps = 5;
    [Tooltip("Coins thuong them moi lan len level.")]
    [SerializeField] private int _levelUpCoins = 20;

    public int TotalCoins { get; private set; }
    public int RunCoins { get; private set; }
    public int RunBestStreak { get; private set; }

    private OrderManager _orders;
    private GUIStyle _small, _smallLeft, _mid, _big, _tiny;
    private Texture2D _white;

    private int _cachedLevel = -1, _cachedInto = -1, _cachedCoins = -1;
    private string _levelText = "", _progressText = "", _coinText = "";

    private string _gainText = "";
    private float _gainUntil;

    private float _bannerUntil;
    private string _bannerTitle = "", _bannerRewards = "", _bannerUnlock = "";

    private string _summaryRank = "", _summaryOrders = "", _summaryCoins = "";

    public void SetFont(Font font) => _font = font;

    public static string RankFor(int level) => Ranks[Mathf.Clamp((level - 1) / 2, 0, Ranks.Length - 1)];

    // Shop goi de tieu coins. Tra ve false neu khong du.
    public bool TrySpend(int amount)
    {
      if (amount < 0 || TotalCoins < amount) return false;
      TotalCoins -= amount;
      PlayerPrefs.SetInt(CoinsKey, TotalCoins);
      PlayerPrefs.Save();

      // The tong ket (man Game over) hien "Total": cap nhat cho khop
      if (_orders != null && _orders.IsGameOver) _summaryCoins = "Coins +" + RunCoins + "     Total " + TotalCoins;
      return true;
    }

    private void Awake()
    {
      _orders = GetComponent<OrderManager>();
      if (_orders == null)
      {
        Debug.LogError("RewardSystem needs OrderManager on the same GameObject.");
        enabled = false;
        return;
      }
      TotalCoins = PlayerPrefs.GetInt(CoinsKey, 0);
    }

    private void OnEnable()
    {
      if (_orders == null) return;
      _orders.OrderFinished += OnOrderFinished;
      _orders.LevelUp += OnLevelUp;
      _orders.GameStarted += OnGameStarted;
      _orders.GameEnded += OnGameEnded;
    }

    private void OnDisable()
    {
      if (_orders == null) return;
      _orders.OrderFinished -= OnOrderFinished;
      _orders.LevelUp -= OnLevelUp;
      _orders.GameStarted -= OnGameStarted;
      _orders.GameEnded -= OnGameEnded;
    }

    private void OnDestroy()
    {
      if (_white != null) Destroy(_white);
    }

    private void OnGameStarted()
    {
      RunCoins = 0;
      RunBestStreak = 0;
      _bannerUntil = 0f;
      _gainUntil = 0f;
    }

    private void OnOrderFinished(DeliveryResult result, int points)
    {
      if (result != DeliveryResult.Correct) return;

      // Streak da duoc OrderManager tang truoc khi phat su kien: don dau tien khong co thuong chuoi
      var streakSteps = Mathf.Min(Mathf.Max(0, _orders.Streak - 1), _maxStreakSteps);
      var gain = _baseCoins + _coinsPerStar * _orders.LastStars + _coinsPerStreakStep * streakSteps;
      AddCoins(gain);
      RunBestStreak = Mathf.Max(RunBestStreak, _orders.Streak);

      _gainText = "+" + gain;
      _gainUntil = Time.unscaledTime + 1.2f;
    }

    private void OnLevelUp(int level)
    {
      AddCoins(_levelUpCoins);

      _bannerTitle = "LEVEL " + level + "  -  " + RankFor(level);
      var rewards = "+" + _orders.LevelUpBonusPoints + " pts";
      if (_orders.LastLevelUpGaveLife) rewards += "    +1 life";
      rewards += "    +" + _levelUpCoins + " coins";
      _bannerRewards = rewards;
      _bannerUnlock = "Burgers now have " + _orders.CurrentFillings + " fillings";
      _bannerUntil = Time.unscaledTime + _bannerSeconds;
    }

    private void OnGameEnded()
    {
      PlayerPrefs.SetInt(CoinsKey, TotalCoins);
      PlayerPrefs.Save();

      _summaryRank = "Rank: " + RankFor(_orders.Level) + "   (LV " + _orders.Level + ")";
      _summaryOrders = "Served " + _orders.OrdersCompleted + "     Best streak " + RunBestStreak;
      _summaryCoins = "Coins +" + RunCoins + "     Total " + TotalCoins;
    }

    private void AddCoins(int amount)
    {
      RunCoins += amount;
      TotalCoins += amount;
    }

    // ---------------- Ve ----------------

    private void OnGUI()
    {
      if (_orders == null || Event.current.type != EventType.Repaint) return;
      if (!_orders.IsRunning && !_orders.IsGameOver) return;

      EnsureResources();
      GUI.depth = -10;

      var scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 3f);
      var savedMatrix = GUI.matrix;
      var savedColor = GUI.color;
      GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

      var safe = Screen.safeArea;
      var centerX = (safe.xMin + safe.xMax) * 0.5f / scale;
      var top = (Screen.height - safe.yMax) / scale;
      var height = Screen.height / scale;

      if (_orders.IsGameOver) DrawSummary(centerX, height);
      else DrawLevelBar(centerX, top + 74f);

      if (Time.unscaledTime < _bannerUntil) DrawBanner(centerX, height);

      GUI.matrix = savedMatrix;
      GUI.color = savedColor;
    }

    // [LV n] [thanh tien do] [x/y] [coin] [so coins]
    private void DrawLevelBar(float centerX, float y)
    {
      RefreshTexts();
      var r = new Rect(centerX - 170f, y, 340f, 26f);
      Fill(r, Ink, 13f);

      Label(new Rect(r.x + 10f, r.y, 48f, r.height), _levelText, _smallLeft, Accent);

      var track = new Rect(r.x + 60f, r.y + 8f, 146f, 10f);
      Fill(track, new Color(1f, 1f, 1f, 0.15f), 5f);
      var fraction = _orders.OrdersIntoLevel / (float)_orders.OrdersPerLevel;
      if (fraction > 0f)
      {
        var nearlyThere = _orders.OrdersPerLevel - _orders.OrdersIntoLevel == 1; // don tiep theo se len level
        Fill(new Rect(track.x, track.y, Mathf.Max(10f, track.width * fraction), track.height),
          nearlyThere ? Good : Accent, 5f);
      }
      Label(new Rect(r.x + 210f, r.y, 40f, r.height), _progressText, _tiny, Color.white);

      Fill(new Rect(r.x + 256f, r.y + 6f, 14f, 14f), Gold, 7f);
      Fill(new Rect(r.x + 259f, r.y + 9f, 8f, 8f), new Color(1f, 0.92f, 0.45f), 4f);
      Label(new Rect(r.x + 274f, r.y, 60f, r.height), _coinText, _smallLeft, Gold);

      // "+N" bay len khi vua nhan coins
      var remaining = _gainUntil - Time.unscaledTime;
      if (remaining > 0f)
      {
        var alpha = Mathf.Clamp01(remaining / 0.4f);
        var lift = (1f - remaining / 1.2f) * 14f;
        Label(new Rect(r.x + 274f, r.y + 24f + lift * 0.3f, 60f, 20f), _gainText, _smallLeft, With(Good, alpha));
      }
    }

    private void DrawBanner(float centerX, float height)
    {
      var remaining = _bannerUntil - Time.unscaledTime;
      var age = _bannerSeconds - remaining;
      var alpha = Mathf.Clamp01(remaining / 0.4f) * Mathf.Clamp01(age / 0.15f);
      var slide = (1f - Mathf.Clamp01(age / 0.25f)) * -24f;

      var rect = new Rect(centerX - 215f, height * 0.26f + slide, 430f, 150f);
      Fill(new Rect(rect.x + 4f, rect.y + 6f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.35f * alpha), 20f);
      Fill(Grow(rect, 3f), With(Accent, alpha), 22f);
      Fill(rect, With(Ink, alpha), 20f);

      Label(new Rect(rect.x, rect.y + 10f, rect.width, 48f), "LEVEL UP!", _big, With(Accent, alpha));
      Label(new Rect(rect.x, rect.y + 60f, rect.width, 30f), _bannerTitle, _mid, With(Color.white, alpha));
      Label(new Rect(rect.x, rect.y + 94f, rect.width, 22f), _bannerRewards, _small, With(Good, alpha));
      Label(new Rect(rect.x, rect.y + 118f, rect.width, 22f), _bannerUnlock, _small, With(new Color(0.85f, 0.85f, 0.9f), alpha));
    }

    // The tong ket nam duoi bang GAME OVER cua GameHUD (bang do cao height*0.2, cao 220)
    private void DrawSummary(float centerX, float height)
    {
      var rect = new Rect(centerX - 200f, height * 0.2f + 232f, 400f, 104f);
      Fill(Grow(rect, 3f), Accent, 20f);
      Fill(rect, Ink, 18f);
      Label(new Rect(rect.x, rect.y + 8f, rect.width, 28f), _summaryRank, _mid, Accent);
      Label(new Rect(rect.x, rect.y + 42f, rect.width, 24f), _summaryOrders, _small, Color.white);
      Label(new Rect(rect.x, rect.y + 68f, rect.width, 24f), _summaryCoins, _small, Gold);
    }

    // Chi tao lai chuoi chu khi gia tri doi, tranh sinh rac moi frame
    private void RefreshTexts()
    {
      if (_orders.Level != _cachedLevel)
      {
        _cachedLevel = _orders.Level;
        _levelText = "LV " + _cachedLevel;
      }
      if (_orders.OrdersIntoLevel != _cachedInto)
      {
        _cachedInto = _orders.OrdersIntoLevel;
        _progressText = _cachedInto + "/" + _orders.OrdersPerLevel;
      }
      if (TotalCoins != _cachedCoins)
      {
        _cachedCoins = TotalCoins;
        _coinText = _cachedCoins.ToString();
      }
    }

    // ---------------- Ve co ban ----------------

    private void EnsureResources()
    {
      if (_white == null)
      {
        _white = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
        _white.SetPixel(0, 0, Color.white);
        _white.Apply();
      }
      if (_small != null) return;

      _tiny = MakeStyle(11, TextAnchor.MiddleCenter);
      _small = MakeStyle(15, TextAnchor.MiddleCenter);
      _smallLeft = MakeStyle(14, TextAnchor.MiddleLeft);
      _mid = MakeStyle(22, TextAnchor.MiddleCenter);
      _big = MakeStyle(40, TextAnchor.MiddleCenter);
    }

    private GUIStyle MakeStyle(int size, TextAnchor anchor)
    {
      var style = new GUIStyle(GUI.skin.label)
      {
        fontSize = size,
        fontStyle = _font == null ? FontStyle.Bold : FontStyle.Normal,
        alignment = anchor,
        padding = new RectOffset(0, 0, 0, 0),
        wordWrap = false,
        clipping = TextClipping.Overflow
      };
      if (_font != null) style.font = _font;
      return style;
    }

    private void Fill(Rect rect, Color color, float radius)
    {
      GUI.DrawTexture(rect, _white, ScaleMode.StretchToFill, true, 0f, color, Vector4.zero,
        new Vector4(radius, radius, radius, radius));
    }

    private static Rect Grow(Rect rect, float amount)
      => new Rect(rect.x - amount, rect.y - amount, rect.width + amount * 2f, rect.height + amount * 2f);

    private static Color With(Color color, float alpha)
    {
      color.a *= alpha;
      return color;
    }

    private static void Label(Rect rect, string text, GUIStyle style, Color color)
    {
      var saved = GUI.contentColor;
      GUI.contentColor = new Color(0f, 0f, 0f, 0.45f * color.a);
      GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), text, style);
      GUI.contentColor = color;
      GUI.Label(rect, text, style);
      GUI.contentColor = saved;
    }
  }
}