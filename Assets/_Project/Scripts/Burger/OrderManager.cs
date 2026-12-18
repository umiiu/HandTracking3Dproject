
using System;
using System.Collections.Generic;
using HandTrackingProject.Processing;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  public enum DeliveryResult { Correct, Wrong, TimedOut }

  // Tao don hang, dem gio, tinh mang song, cham diem. Khong ve gi het (viec ve la cua GameHUD / GameFlowUI).
  // Dat tren cung GameObject voi BurgerSceneBuilder (cai dia duoc tao luc bam Play).
  // MOI: man hinh tieu de (Title), tam dung (Pause), ve lai Title.
  // MOI: len level (thuong diem + mang), patty phai nuong chin moi tinh la dung.
  // MOI: het gio mo cua -> "dong quan": khong nhan khach moi, xong don cuoi thi ket thuc ngay.
  // MOI: mon phu (khoai, nuoc) - chi xuat hien khi nguoi choi da mua trong Shop.
  public class OrderManager : MonoBehaviour
  {
    private const string BestScoreKey = "HandBurger.BestScore";

    [Header("Man hinh")]
    [Tooltip("Bat: vao game se hien man hinh tieu de, nguoi choi bam START (hoac giu tay tren chuong) moi bat dau.")]
    [SerializeField] private bool _showTitleScreen = true;

    [Header("Mat tay")]
    [Tooltip("Bat: mat tay qua lau thi dong ho don hang DUNG LAI, thay tay lai thi chay tiep (khong bi mat mang oan). " +
             "Tat neu muon thu bang chuot/ban phim khi khong co camera.")]
    [SerializeField] private bool _freezeTimerWhenNoHand = true;
    [Tooltip("Mat tay bao lau (giay) thi dung dong ho.")]
    [SerializeField] private float _noHandFreezeDelay = 1.5f;

    [Header("Bang ket qua")]
    [Tooltip("Bat: giao xong thi cho nguoi choi bam NEXT ORDER (chuot hoac giu tay tren chuong) roi moi ra don moi.")]
    [SerializeField] private bool _waitForNextButton = true;
    [Tooltip("Khong bam thi tu qua don moi sau bay nhieu giay.")]
    [SerializeField] private float _autoNextSeconds = 6f;

    [Header("Mang song")]
    [Tooltip("So lan duoc sai / het gio truoc khi thua.")]
    [SerializeField] private int _startingLives = 3;

    [Header("Do dai don")]
    [Tooltip("So lop nhan (thit, pho mai...) o don dau tien. Chua tinh 2 lop banh.")]
    [SerializeField] private int _startFillings = 1;
    [SerializeField] private int _maxFillings = 5;
    [Tooltip("Cu moi bay nhieu don LAM DUNG thi them mot lop nhan.")]
    [SerializeField] private int _ordersPerLevel = 2;

    [Header("Thoi gian (giay)")]
    [SerializeField] private float _baseTime = 15f;
    [SerializeField] private float _timePerIngredient = 7f;
    [Tooltip("Moi mon phu (khoai / nuoc) cong them bay nhieu giay.")]
    [SerializeField] private float _timePerSide = 6f;
    [Tooltip("Moi don lam dung thi thoi gian giam bay nhieu (0.04 = 4%).")]
    [SerializeField] private float _timeShrinkPerOrder = 0.04f;
    [Tooltip("Thoi gian khong bao gio giam xuong duoi ti le nay (0.5 = mot nua).")]
    [Range(0.2f, 1f)] [SerializeField] private float _minTimeScale = 0.5f;

    [Header("Danh gia sao (theo ti le thoi gian con lai)")]
    [Range(0f, 1f)] [SerializeField] private float _threeStarTime = 0.4f;
    [Range(0f, 1f)] [SerializeField] private float _twoStarTime = 0.15f;

    [Header("Diem")]
    [SerializeField] private int _pointsPerIngredient = 20;
    [SerializeField] private int _pointsPerSide = 30;
    [SerializeField] private int _bonusPerSecondLeft = 2;
    [Tooltip("Diem thuong them cho moi don dung LIEN TIEP truoc do.")]
    [SerializeField] private int _streakBonus = 10;
    [Tooltip("Thuong chuoi toi da tinh cho bay nhieu don lien tiep.")]
    [SerializeField] private int _maxStreakSteps = 5;
    [SerializeField] private int _wrongPenalty = 30;
    [SerializeField] private int _timeoutPenalty = 20;

    [Header("Giao sai")]
    [Tooltip("Giao sai mon: duoc sua lai bay nhieu lan truoc khi tinh la that bai (0 = giao sai la that bai ngay, nhu ban cu).")]
    [SerializeField] private int _wrongRetriesPerOrder = 1;

    [Header("Len level")]
    [Tooltip("Diem thuong khi len level.")]
    [SerializeField] private int _levelUpBonusPoints = 50;
    [Tooltip("Len level thi duoc +1 mang (khong vuot qua Max Lives).")]
    [SerializeField] private bool _levelUpGivesLife = true;
    [SerializeField] private int _maxLives = 5;

    private static readonly IngredientType[] Fillings =
    {
      IngredientType.Patty, IngredientType.Cheese, IngredientType.Lettuce, IngredientType.Tomato
    };

    public event Action<DeliveryResult, int> OrderFinished;
    public event Action GameEnded;
    public event Action GameStarted;
    public event Action ReturnedToTitle;
    public event Action<bool> PauseChanged;
    public event Action<string, int> WrongAttempt;
    public event Action<OrderData> OrderStateChanged;
    public event Action<int> LevelUp;
    // Het gio mo cua: bat dau "dong quan" (khong nhan khach moi)
    public event Action ClosingStarted;

    private bool _useCustomers;

    public bool IsReviewing { get; private set; }
    public float ReviewTimeLeft { get; private set; }
    public bool WaitsForNextButton => _waitForNextButton;

    // true = ngay lam viec da ket thuc do het gio mo cua
    public bool DayFinished { get; private set; }
    // true = da het gio mo cua, dang cho xong don cuoi cung
    public bool IsClosing { get; private set; }

    public void ContinueToNextOrder()
    {
      if (!IsReviewing || !IsRunning || IsPaused) return;
      IsReviewing = false;
      QueueNextOrder();
    }

    public bool IsWaiting { get; private set; }
    public bool IsTitle { get; private set; }
    public bool IsPaused { get; private set; }
    public bool IsTimerFrozenNoHand { get; private set; }

    private LandmarkProcessor _processor;
    private float _noHandTime;

    public void UseCustomers() => _useCustomers = true;

    public void BeginNextOrder()
    {
      if (!IsRunning || !IsWaiting || IsReviewing || IsClosing) return;
      StartNewOrder();
    }

    private readonly List<IngredientType> _order = new List<IngredientType>();
    private readonly List<SideType> _sides = new List<SideType>();
    private BurgerPlate _plate;
    private SideTray _tray;
    private int _wrongAttempts;

    public OrderData CurrentOrderData { get; private set; }

    public int LastStars { get; private set; }
    public int LastIngredientPoints { get; private set; }
    public int LastTimeBonus { get; private set; }
    public int LastStreakBonus { get; private set; }
    public string LastMistake { get; private set; } = "";

    public bool IsRunning { get; private set; }
    public bool IsGameOver { get; private set; }
    public bool IsNewBest { get; private set; }
    public int Score { get; private set; }
    public int BestScore { get; private set; }
    public int Lives { get; private set; }
    public int Streak { get; private set; }
    public int OrdersCompleted { get; private set; }
    public int OrderNumber { get; private set; }
    public int Level => 1 + OrdersCompleted / Mathf.Max(1, _ordersPerLevel);
    public float TimeLeft { get; private set; }
    public float TimeLimit { get; private set; }

    public int LevelUpBonusPoints => _levelUpBonusPoints;
    public bool LastLevelUpGaveLife { get; private set; }
    public int OrdersPerLevel => Mathf.Max(1, _ordersPerLevel);
    public int OrdersIntoLevel => OrdersCompleted % OrdersPerLevel;
    public int CurrentFillings => Mathf.Clamp(_startFillings + OrdersCompleted / OrdersPerLevel, _startFillings, _maxFillings);

    public IReadOnlyList<IngredientType> CurrentOrder => _order;
    // Mon phu cua don hien tai (khoai, nuoc). Rong neu don khong co / chua mua.
    public IReadOnlyList<SideType> CurrentSides => _sides;

    public int MatchedCount { get; private set; }
    public int WrongIndex { get; private set; } = -1;

    private void Update()
    {
      if (_plate == null)
      {
        _plate = FindFirstObjectByType<BurgerPlate>();
        if (_plate == null) return;
        _plate.StackChanged += RefreshProgress;
        if (_showTitleScreen) EnterTitle();
        else StartGame();
      }

      UpdateNoHandState();

      if (IsReviewing && IsRunning && !IsPaused)
      {
        ReviewTimeLeft -= Time.deltaTime;
        if (ReviewTimeLeft <= 0f) ContinueToNextOrder();
        return;
      }

      if (!IsRunning || IsWaiting || IsPaused) return;
      if (IsTimerFrozenNoHand) return;

      TimeLeft -= Time.deltaTime;
      if (CurrentOrderData != null) CurrentOrderData.WaitTime = Mathf.Max(0f, TimeLimit - TimeLeft);
      if (TimeLeft <= 0f) Finish(DeliveryResult.TimedOut, -_timeoutPenalty);
    }

    private void UpdateNoHandState()
    {
      if (_processor == null) _processor = GetComponent<LandmarkProcessor>();

      var anyHand = _processor == null || !_processor.isActiveAndEnabled
                    || _processor.GetHand(0).IsTracked || _processor.GetHand(1).IsTracked;
      _noHandTime = anyHand ? 0f : _noHandTime + Time.unscaledDeltaTime;

      IsTimerFrozenNoHand = _freezeTimerWhenNoHand && IsRunning && !IsWaiting && !IsPaused
                            && _noHandTime >= _noHandFreezeDelay;
    }

    private void OnDestroy()
    {
      if (_plate != null) _plate.StackChanged -= RefreshProgress;
      Time.timeScale = 1f;
    }

    private void OnApplicationPause(bool paused)
    {
      if (paused) SetPaused(true);
    }

    public void OnBellPressed()
    {
      if (IsPaused) return;
      if (IsTitle)
      {
        StartFromTitle();
        return;
      }
      if (IsGameOver) Restart();
      else if (IsReviewing) ContinueToNextOrder();
      else Deliver();
    }

    public void StartFromTitle()
    {
      if (!IsTitle || _plate == null) return;
      StartGame();
    }

    public void ReturnToTitle()
    {
      if (_plate == null) return;
      SetPaused(false);
      _plate.ClearStack();
      ClearSideTray();
      EnterTitle();
      ReturnedToTitle?.Invoke();
    }

    public void SetPaused(bool paused)
    {
      if (paused && (!IsRunning || IsPaused)) return;
      if (!paused && !IsPaused) return;
      IsPaused = paused;
      Time.timeScale = paused ? 0f : 1f;
      PauseChanged?.Invoke(paused);
    }

    public void TogglePause() => SetPaused(!IsPaused);

    public void Restart()
    {
      if (_plate == null) return;
      _plate.ClearStack();
      ClearSideTray();
      StartGame();
    }

    // Het gio mo cua (DayNightCycle goi): khong nhan khach moi. Don dang lam duoc lam cho xong,
    // sau do (bam NEXT ORDER hoac tu qua) ngay ket thuc. Khong co don nao dang lam thi ket thuc luon.
    public void BeginClosing()
    {
      if (!IsRunning || IsClosing) return;
      IsClosing = true;
      ClosingStarted?.Invoke();

      if (IsWaiting && !IsReviewing) FinishDay();
    }

    private void FinishDay()
    {
      DayFinished = true;
      IsWaiting = false;
      IsReviewing = false;
      _order.Clear();
      _sides.Clear();
      TimeLeft = 0f;
      RefreshProgress();
      EndGame();
    }

    public void Deliver()
    {
      if (!IsRunning || IsWaiting || IsPaused || _plate == null) return;
      var stack = _plate.Stack;
      if (stack.Count == 0) return;

      var burgerOk = IsCorrect(stack);
      var sideMistake = burgerOk ? CheckSides() : "";

      if (burgerOk && string.IsNullOrEmpty(sideMistake))
      {
        LastIngredientPoints = _pointsPerIngredient * _order.Count + _pointsPerSide * _sides.Count;
        LastTimeBonus = _bonusPerSecondLeft * Mathf.CeilToInt(Mathf.Max(0f, TimeLeft));
        LastStreakBonus = _streakBonus * Mathf.Min(Streak, _maxStreakSteps);
        Finish(DeliveryResult.Correct, LastIngredientPoints + LastTimeBonus + LastStreakBonus);
      }
      else
      {
        if (burgerOk)
        {
          LastMistake = sideMistake;
        }
        else
        {
          LastMistake = BurgerNames.DescribeMistake(stack, _order);
          if (string.IsNullOrEmpty(LastMistake)) LastMistake = NotCookedReason(stack);
        }

        if (_wrongAttempts < _wrongRetriesPerOrder)
        {
          _wrongAttempts++;
          WrongAttempt?.Invoke(LastMistake, _wrongRetriesPerOrder - _wrongAttempts);
          return;
        }
        Finish(DeliveryResult.Wrong, -_wrongPenalty);
      }
    }

    // Khay phuc vu mon phu duoc ShopSystem tao luc bam Play. Chua co khay thi bo qua (don chi co burger).
    private string CheckSides()
    {
      if (_tray == null) _tray = FindFirstObjectByType<SideTray>();
      return _tray == null ? "" : _tray.Check(_sides);
    }

    private void ClearSideTray()
    {
      if (_tray == null) _tray = FindFirstObjectByType<SideTray>();
      if (_tray != null) _tray.ClearTray();
    }

    private void EnterTitle()
    {
      DayFinished = false;
      IsClosing = false;
      IsTitle = true;
      IsReviewing = false;
      IsRunning = false;
      IsGameOver = false;
      IsWaiting = false;
      _sides.Clear();
      BestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
    }

    private void StartGame()
    {
      DayFinished = false;
      IsClosing = false;
      IsTitle = false;
      IsReviewing = false;
      SetPaused(false);
      Score = 0;
      OrdersCompleted = 0;
      OrderNumber = 0;
      Streak = 0;
      Lives = Mathf.Max(1, _startingLives);
      BestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
      IsNewBest = false;
      IsGameOver = false;
      IsRunning = true;
      LastMistake = "";
      LastLevelUpGaveLife = false;
      GameStarted?.Invoke();
      QueueNextOrder();
    }

    private void QueueNextOrder()
    {
      // Het gio mo cua: khong ra don moi nua, ket thuc ngay
      if (IsClosing)
      {
        FinishDay();
        return;
      }

      if (!_useCustomers)
      {
        StartNewOrder();
        return;
      }
      IsWaiting = true;
      _order.Clear();
      _sides.Clear();
      TimeLeft = 0f;
      RefreshProgress();
    }

    private void StartNewOrder()
    {
      IsWaiting = false;
      OrderNumber++;
      _wrongAttempts = 0;
      GenerateOrder();
      GenerateSides();

      var scale = Mathf.Max(_minTimeScale, 1f - _timeShrinkPerOrder * OrdersCompleted);
      TimeLimit = (_baseTime + _timePerIngredient * _order.Count + _timePerSide * _sides.Count) * scale;
      TimeLeft = TimeLimit;

      CurrentOrderData = new OrderData(OrderNumber)
      {
        BurgerType = BurgerNames.For(_order),
        TimeLimit = TimeLimit
      };
      CurrentOrderData.Ingredients.AddRange(_order);
      CurrentOrderData.Sides.AddRange(_sides);
      SetOrderState(OrderState.Ordering);
      RefreshProgress();
    }

    private void SetOrderState(OrderState state)
    {
      if (CurrentOrderData == null || CurrentOrderData.State == state) return;
      CurrentOrderData.State = state;
      OrderStateChanged?.Invoke(CurrentOrderData);
    }

    private void GenerateOrder()
    {
      _order.Clear();
      _order.Add(IngredientType.BottomBun);

      var fillings = Mathf.Clamp(_startFillings + OrdersCompleted / Mathf.Max(1, _ordersPerLevel),
        _startFillings, _maxFillings);
      var previous = -1;
      for (var i = 0; i < fillings; i++)
      {
        int pick;
        do { pick = UnityEngine.Random.Range(0, Fillings.Length); }
        while (pick == previous && Fillings.Length > 1);
        previous = pick;
        _order.Add(Fillings[pick]);
      }

      _order.Add(IngredientType.TopBun);
    }

    // Moi mon phu da mua co xac suat di kem don (cao dan theo level)
    private void GenerateSides()
    {
      _sides.Clear();
      var chance = Mathf.Clamp(0.3f + 0.1f * Level, 0.3f, 0.8f);
      if (ShopCatalog.Owns("fries") && UnityEngine.Random.value < chance) _sides.Add(SideType.Fries);
      if (ShopCatalog.Owns("soda") && UnityEngine.Random.value < chance) _sides.Add(SideType.Soda);
    }

    private bool IsCorrect(IReadOnlyList<Ingredient> stack)
    {
      if (stack.Count != _order.Count) return false;
      for (var i = 0; i < stack.Count; i++)
      {
        if (stack[i].Type != _order[i]) return false;
        if (!IsCooked(stack[i])) return false;
      }
      return true;
    }

    private static bool IsCooked(Ingredient item)
    {
      var cookable = item.GetComponent<Cookable>();
      return cookable == null || cookable.State == CookState.Cooked;
    }

    public CookState GetLayerCookState(int index)
    {
      if (_plate == null) return CookState.Cooked;
      var stack = _plate.Stack;
      if (index < 0 || index >= stack.Count) return CookState.Cooked;
      var cookable = stack[index].GetComponent<Cookable>();
      return cookable == null ? CookState.Cooked : cookable.State;
    }

    private static string NotCookedReason(IReadOnlyList<Ingredient> stack)
    {
      for (var i = 0; i < stack.Count; i++)
      {
        var cookable = stack[i].GetComponent<Cookable>();
        if (cookable == null) continue;
        if (cookable.State == CookState.Raw) return "patty is raw";
        if (cookable.State == CookState.Burnt) return "patty is burnt";
      }
      return "";
    }

    private void Finish(DeliveryResult result, int points)
    {
      var levelBefore = Level;
      var timeFraction = TimeLeft / Mathf.Max(TimeLimit, 0.01f);
      if (result != DeliveryResult.Correct) LastStars = 0;
      else LastStars = timeFraction >= _threeStarTime ? 3 : timeFraction >= _twoStarTime ? 2 : 1;

      if (result != DeliveryResult.Wrong) LastMistake = "";

      var before = Score;
      Score = Mathf.Max(0, Score + points);

      if (result == DeliveryResult.Correct)
      {
        OrdersCompleted++;
        Streak++;
      }
      else
      {
        Streak = 0;
        Lives = Mathf.Max(0, Lives - 1);
      }

      if (CurrentOrderData != null)
      {
        CurrentOrderData.HasResult = true;
        CurrentOrderData.Result = result;
        CurrentOrderData.Stars = LastStars;
        CurrentOrderData.Points = Score - before;
        if (result == DeliveryResult.Correct)
        {
          SetOrderState(OrderState.Completed);
          SetOrderState(OrderState.Served);
        }
        else
        {
          SetOrderState(OrderState.Failed);
        }
      }

      _plate.ClearStack();
      ClearSideTray();
      OrderFinished?.Invoke(result, Score - before);

      LastLevelUpGaveLife = false;
      if (result == DeliveryResult.Correct && Level > levelBefore)
      {
        Score += _levelUpBonusPoints;
        LastLevelUpGaveLife = _levelUpGivesLife && Lives < _maxLives;
        if (LastLevelUpGaveLife) Lives++;
        LevelUp?.Invoke(Level);
      }

      if (Lives <= 0)
      {
        EndGame();
        return;
      }

      if (!_waitForNextButton)
      {
        QueueNextOrder();
        return;
      }
      IsReviewing = true;
      ReviewTimeLeft = _autoNextSeconds;
      IsWaiting = true;
      _order.Clear();
      _sides.Clear();
      TimeLeft = 0f;
      RefreshProgress();
    }

    private void EndGame()
    {
      IsRunning = false;
      IsGameOver = true;
      IsNewBest = Score > BestScore;
      if (IsNewBest)
      {
        BestScore = Score;
        PlayerPrefs.SetInt(BestScoreKey, BestScore);
        PlayerPrefs.Save();
      }
      GameEnded?.Invoke();
    }

    private void RefreshProgress()
    {
      MatchedCount = 0;
      WrongIndex = -1;
      if (_plate == null) return;

      var stack = _plate.Stack;
      for (var i = 0; i < stack.Count; i++)
      {
        if (i < _order.Count && stack[i].Type == _order[i])
        {
          MatchedCount++;
        }
        else
        {
          WrongIndex = i;
          break;
        }
      }

      if (stack.Count > 0 && CurrentOrderData != null && CurrentOrderData.State == OrderState.Ordering
          && !IsWaiting && IsRunning)
        SetOrderState(OrderState.Preparing);
    }
  }
}