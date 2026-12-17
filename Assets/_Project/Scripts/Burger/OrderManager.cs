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
    [Tooltip("Moi don lam dung thi thoi gian giam bay nhieu (0.04 = 4%).")]
    [SerializeField] private float _timeShrinkPerOrder = 0.04f;
    [Tooltip("Thoi gian khong bao gio giam xuong duoi ti le nay (0.5 = mot nua).")]
    [Range(0.2f, 1f)] [SerializeField] private float _minTimeScale = 0.5f;

    [Header("Danh gia sao (theo ti le thoi gian con lai)")]
    [Range(0f, 1f)] [SerializeField] private float _threeStarTime = 0.4f;
    [Range(0f, 1f)] [SerializeField] private float _twoStarTime = 0.15f;

    [Header("Diem")]
    [SerializeField] private int _pointsPerIngredient = 20;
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

    // Cac loai nhan co the xuat hien o giua don
    private static readonly IngredientType[] Fillings =
    {
      IngredientType.Patty, IngredientType.Cheese, IngredientType.Lettuce, IngredientType.Tomato
    };

    // Tham so: ket qua, so diem thay doi (am = bi tru)
    public event Action<DeliveryResult, int> OrderFinished;
    // Het mang. Diem, diem cao nhat va IsNewBest da duoc cap nhat truoc khi su kien nay phat ra.
    public event Action GameEnded;

    // Van choi moi bat dau (lan dau hoac choi lai)
    public event Action GameStarted;

    // Quay ve man hinh tieu de (khach cu se bi don dep)
    public event Action ReturnedToTitle;

    // Tam dung / tiep tuc. Tham so: true = dang tam dung
    public event Action<bool> PauseChanged;

    // Giao sai nhung con duoc sua: (ly do sai, so lan sua con lai). Don CHUA ket thuc, dia KHONG bi xoa.
    public event Action<string, int> WrongAttempt;

    // Trang thai don thay doi (Ordering -> Preparing -> Completed -> Served / Failed)
    public event Action<OrderData> OrderStateChanged;

    // Tham so: level moi. Phat SAU OrderFinished, diem thuong + mang da duoc cong.
    public event Action<int> LevelUp;

    private bool _useCustomers;

    // true = don vua xong, dang hien bang ket qua va cho bam NEXT ORDER (IsWaiting cung = true)
    public bool IsReviewing { get; private set; }
    public float ReviewTimeLeft { get; private set; }
    public bool WaitsForNextButton => _waitForNextButton;

    public void ContinueToNextOrder()
    {
      if (!IsReviewing || !IsRunning || IsPaused) return;
      IsReviewing = false;
      QueueNextOrder();
    }

    // true = dang cho khach toi quay, chua co don va chua dem gio
    public bool IsWaiting { get; private set; }

    // true = dang o man hinh tieu de (chua choi)
    public bool IsTitle { get; private set; }

    // true = tam dung (Time.timeScale = 0)
    public bool IsPaused { get; private set; }

    // true = dang co don nhung dong ho DUNG vi camera khong thay tay (HUD hien nhac "show your hand")
    public bool IsTimerFrozenNoHand { get; private set; }

    private LandmarkProcessor _processor;
    private float _noHandTime;

    // CustomerQueueManager goi: tu nay don chi bat dau khi goi BeginNextOrder
    public void UseCustomers() => _useCustomers = true;

    public void BeginNextOrder()
    {
      if (!IsRunning || !IsWaiting || IsReviewing) return;
      StartNewOrder();
    }

    private readonly List<IngredientType> _order = new List<IngredientType>();
    private BurgerPlate _plate;
    private int _wrongAttempts;

    // Thong tin don hien tai / don vua xong (null truoc don dau tien)
    public OrderData CurrentOrderData { get; private set; }

    // Ket qua cua don VUA xong (dung cho bang ket qua va cam xuc khach)
    public int LastStars { get; private set; }            // 0 = hong, 1..3 = giao dung
    public int LastIngredientPoints { get; private set; }
    public int LastTimeBonus { get; private set; }
    public int LastStreakBonus { get; private set; }
    // Ly do giao sai (vd "missing tomato"). Rong neu don vua xong khong phai giao sai.
    public string LastMistake { get; private set; } = "";

    public bool IsRunning { get; private set; }
    public bool IsGameOver { get; private set; }
    public bool IsNewBest { get; private set; }
    public int Score { get; private set; }
    public int BestScore { get; private set; }
    public int Lives { get; private set; }
    public int Streak { get; private set; }          // so don dung lien tiep
    public int OrdersCompleted { get; private set; } // chi dem don lam DUNG
    public int OrderNumber { get; private set; }     // so thu tu don hien tai
    public int Level => 1 + OrdersCompleted / Mathf.Max(1, _ordersPerLevel);
    public float TimeLeft { get; private set; }
    public float TimeLimit { get; private set; }

    // ---- Level / thuong (RewardSystem doc cac gia tri nay) ----
    public int LevelUpBonusPoints => _levelUpBonusPoints;
    public bool LastLevelUpGaveLife { get; private set; }
    public int OrdersPerLevel => Mathf.Max(1, _ordersPerLevel);
    public int OrdersIntoLevel => OrdersCompleted % OrdersPerLevel;   // tien do trong level hien tai
    public int CurrentFillings => Mathf.Clamp(_startFillings + OrdersCompleted / OrdersPerLevel, _startFillings, _maxFillings);

    // Thu tu tu DUOI len TREN
    public IReadOnlyList<IngredientType> CurrentOrder => _order;

    // Da xep dung bao nhieu lop (tinh tu day len, dung lien tuc)
    public int MatchedCount { get; private set; }
    // Vi tri lop dau tien sai (-1 = khong sai). Neu >= so lop cua don nghia la xep THUA lop.
    public int WrongIndex { get; private set; } = -1;

    private void Update()
    {
      // Cai dia do BurgerSceneBuilder tao ra o Start, nen co the chua co ngay luc nay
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
      if (IsTimerFrozenNoHand) return; // mat tay: dung dong ho, thay tay lai thi chay tiep

      TimeLeft -= Time.deltaTime;
      if (CurrentOrderData != null) CurrentOrderData.WaitTime = Mathf.Max(0f, TimeLimit - TimeLeft);
      if (TimeLeft <= 0f) Finish(DeliveryResult.TimedOut, -_timeoutPenalty);
    }

    // Dem thoi gian khong thay tay nao. Khong co LandmarkProcessor (hoac dang tat) thi coi nhu luc nao cung co tay,
    // de khong bao gio dung dong ho oan.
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
      Time.timeScale = 1f; // dung de lai trang thai pause khi thoat Play
    }

    // Android dua app xuong nen / PC mat focus: tu dong tam dung de khong bi tru mang oan
    private void OnApplicationPause(bool paused)
    {
      if (paused) SetPaused(true);
    }

    // Chuong duoc bam: o Title thi vao choi, dang choi thi giao don, het mang thi choi lai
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

    // Bam nut START o man hinh tieu de
    public void StartFromTitle()
    {
      if (!IsTitle || _plate == null) return;
      StartGame();
    }

    // Ve man hinh tieu de (tu menu pause)
    public void ReturnToTitle()
    {
      if (_plate == null) return;
      SetPaused(false);
      _plate.ClearStack();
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

    // Choi lai tu dau
    public void Restart()
    {
      if (_plate == null) return;
      _plate.ClearStack();
      StartGame();
    }

    // Giao don: so burger tren dia voi don hang
    public void Deliver()
    {
      if (!IsRunning || IsWaiting || IsPaused || _plate == null) return;
      var stack = _plate.Stack;
      if (stack.Count == 0) return; // dia trong thi bo qua, tranh bam nham

      if (IsCorrect(stack))
      {
        LastIngredientPoints = _pointsPerIngredient * _order.Count;
        LastTimeBonus = _bonusPerSecondLeft * Mathf.CeilToInt(Mathf.Max(0f, TimeLeft));
        LastStreakBonus = _streakBonus * Mathf.Min(Streak, _maxStreakSteps);
        Finish(DeliveryResult.Correct, LastIngredientPoints + LastTimeBonus + LastStreakBonus);
      }
      else
      {
        // Phai tinh TRUOC Finish, vi Finish xoa dia
        LastMistake = BurgerNames.DescribeMistake(stack, _order);
        // Dung thu tu, dung loai nhung patty chua chin / da chay
        if (string.IsNullOrEmpty(LastMistake)) LastMistake = NotCookedReason(stack);
        if (_wrongAttempts < _wrongRetriesPerOrder)
        {
          // Cho sua lai: khong ket thuc don, khong xoa dia, khong tru mang
          _wrongAttempts++;
          WrongAttempt?.Invoke(LastMistake, _wrongRetriesPerOrder - _wrongAttempts);
          return;
        }
        Finish(DeliveryResult.Wrong, -_wrongPenalty);
      }
    }

    private void EnterTitle()
    {
      IsTitle = true;
      IsReviewing = false;
      IsRunning = false;
      IsGameOver = false;
      IsWaiting = false;
      BestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
    }

    private void StartGame()
    {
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

    // Co khach: cho khach toi quay. Khong co khach (khong dung he thong khach): ra don ngay nhu cu.
    private void QueueNextOrder()
    {
      if (!_useCustomers)
      {
        StartNewOrder();
        return;
      }
      IsWaiting = true;
      _order.Clear();
      TimeLeft = 0f;
      RefreshProgress();
    }

    private void StartNewOrder()
    {
      IsWaiting = false;
      OrderNumber++;
      _wrongAttempts = 0;
      GenerateOrder();

      var scale = Mathf.Max(_minTimeScale, 1f - _timeShrinkPerOrder * OrdersCompleted);
      TimeLimit = (_baseTime + _timePerIngredient * _order.Count) * scale;
      TimeLeft = TimeLimit;

      CurrentOrderData = new OrderData(OrderNumber)
      {
        BurgerType = BurgerNames.For(_order),
        TimeLimit = TimeLimit
      };
      CurrentOrderData.Ingredients.AddRange(_order);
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
        // Khong de hai lop giong het nhau lien tiep cho don de doc hon
        int pick;
        do { pick = UnityEngine.Random.Range(0, Fillings.Length); }
        while (pick == previous && Fillings.Length > 1);
        previous = pick;
        _order.Add(Fillings[pick]);
      }

      _order.Add(IngredientType.TopBun);
    }

    private bool IsCorrect(IReadOnlyList<Ingredient> stack)
    {
      if (stack.Count != _order.Count) return false;
      for (var i = 0; i < stack.Count; i++)
      {
        if (stack[i].Type != _order[i]) return false;
        if (!IsCooked(stack[i])) return false; // patty phai nuong chin
      }
      return true;
    }

    // Nguyen lieu khong can nuong (khong co Cookable) luon tinh la san sang
    private static bool IsCooked(Ingredient item)
    {
      var cookable = item.GetComponent<Cookable>();
      return cookable == null || cookable.State == CookState.Cooked;
    }

    // Trang thai nuong cua lop thu index tren dia (0 = day). Lop khong can nuong (hoac index ngoai pham vi)
    // tra ve Cooked. GameHUD dung de to vien cam "Grill it!" cho lop dung loai nhung chua chin.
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

      // Het gio / giao dung thi khong co ly do "giao sai"
      if (result != DeliveryResult.Wrong) LastMistake = "";

      var before = Score;
      Score = Mathf.Max(0, Score + points); // diem khong xuong duoi 0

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
      OrderFinished?.Invoke(result, Score - before);

      // Len level: cong diem thuong + mang SAU khi OrderFinished da bao ket qua don nay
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

    // Goi moi khi chong tren dia thay doi, de HUD biet lop nao dung/sai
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

      // Dat lop dau tien len dia = bat dau che bien
      if (stack.Count > 0 && CurrentOrderData != null && CurrentOrderData.State == OrderState.Ordering
          && !IsWaiting && IsRunning)
        SetOrderState(OrderState.Preparing);
    }
  }
}