using System;
using System.Collections.Generic;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Sinh khach, xep hang, va noi khach voi OrderManager:
  //   khach dau hang toi noi -> bat dau don -> thanh kien nhan = thoi gian don -> giao/het gio -> phan ung -> roi di.
  // BurgerSceneBuilder tu them component nay, khong can gan bang tay.
  // Khi nguoi choi ve man hinh tieu de thi don sach khach (nhu luc choi lai).
  // MOI: het gio mo cua -> khong sinh khach moi, khach xep hang bo ve ("Closed!").
  public class CustomerQueueManager : MonoBehaviour
  {
    [Header("Hang cho (x). Phan tu dau tien = khach dang goi mon (ben trai)")]
    [SerializeField] private float[] _slotX = { -2.85f, 0.15f, 3.15f };
    [SerializeField] private float _enterX = 8f;
    [SerializeField] private float _exitX = -8f;

    [Header("Nhip (giay)")]
    [SerializeField] private float _spawnInterval = 3f;
    [Tooltip("Khach dung lai the hien cam xuc bao lau truoc khi di.")]
    [SerializeField] private float _reactSeconds = 1.4f;
    [Tooltip("Khach dung CHO SAU khach dang goi mon se bo ve neu cho qua bay nhieu giay (0 = khong bao gio bo ve). Khong tru mang/diem.")]
    [SerializeField] private float _queueLeaveSeconds = 40f;

    private readonly List<CustomerView> _queue = new List<CustomerView>();
    private readonly List<CustomerView> _leaving = new List<CustomerView>();
    private readonly Dictionary<CustomerView, float> _queueWait = new Dictionary<CustomerView, float>();
    private ModelSlot[] _models;
    private Func<IngredientType, ModelSlot> _ingredientModel;
    private FoodTruckEnvironment _env;
    private OrderManager _orders;
    private CustomerView _reacting;
    private float _reactUntil;
    private float _nextSpawnAt;
    private int _spawned;

    public void Initialize(FoodTruckEnvironment env, OrderManager orders, ModelSlot[] models,
      Func<IngredientType, ModelSlot> ingredientModel)
    {
      _models = models;
      _ingredientModel = ingredientModel;
      _env = env;
      _orders = orders;
      _orders.UseCustomers(); // don chi bat dau khi co khach dung o quay
      _orders.OrderFinished += OnOrderFinished;
      _orders.GameStarted += OnGameStarted;
      _orders.ReturnedToTitle += OnGameStarted; // ve man hinh tieu de: don khach cu
      _orders.ClosingStarted += OnClosingStarted;
      _orders.GameEnded += OnGameEnded;
    }

    private void OnDestroy()
    {
      if (_orders == null) return;
      _orders.OrderFinished -= OnOrderFinished;
      _orders.GameStarted -= OnGameStarted;
      _orders.ReturnedToTitle -= OnGameStarted;
      _orders.ClosingStarted -= OnClosingStarted;
      _orders.GameEnded -= OnGameEnded;
    }

    private void Update()
    {
      if (_orders == null) return;
      RemoveGoneCustomers();

      // Khach vua duoc phuc vu: dung dien cam xuc xong moi di, roi hang moi don len
      if (_reacting != null && Time.time >= _reactUntil)
      {
        _reacting.HideBubble();
        _reacting.WalkTo(_exitX);
        _leaving.Add(_reacting);
        _reacting = null;
      }

      if (!_orders.IsRunning) return;

      TickQueuePatience();

      // Het gio mo cua thi khong nhan khach moi
      if (_reacting == null && !_orders.IsClosing && _queue.Count < _slotX.Length && Time.time >= _nextSpawnAt) Spawn();

      // Khi nguoi truoc con dung o quay thi hang chua nhuc nhich
      if (_reacting != null) return;

      for (var i = 0; i < _queue.Count; i++) _queue[i].WalkTo(_slotX[i]);
      if (_queue.Count == 0) return;

      var front = _queue[0];
      if (_orders.IsWaiting)
      {
        if (!front.HasArrived || _orders.IsReviewing || _orders.IsClosing) return; // dang xem ket qua / dong quan: khong ra don moi
        _orders.BeginNextOrder();
        front.ShowOrder(_orders.CurrentOrder);
      }
      else
      {
        front.SetPatience(_orders.TimeLeft / Mathf.Max(_orders.TimeLimit, 0.01f));
      }
    }

    // Khach tu vi tri thu 2 tro di: dem thoi gian cho, qua gioi han thi bo ve
    private void TickQueuePatience()
    {
      if (_queueLeaveSeconds <= 0f) return;
      for (var i = _queue.Count - 1; i >= 1; i--)
      {
        var customer = _queue[i];
        if (!customer.HasArrived) continue; // chua toi cho thi chua tinh
        _queueWait.TryGetValue(customer, out var waited);
        waited += Time.deltaTime;
        if (waited < _queueLeaveSeconds)
        {
          _queueWait[customer] = waited;
          continue;
        }

        _queue.RemoveAt(i);
        _queueWait.Remove(customer);
        customer.GiveUp("Too long!");
        customer.WalkTo(_exitX);
        _leaving.Add(customer);
      }
    }

    private void Spawn()
    {
      var go = new GameObject("Customer " + (_spawned + 1));
      go.transform.position = new Vector3(_enterX, 0f, FoodTruckEnvironment.CustomerZ);
      var customer = go.AddComponent<CustomerView>();
      // Co model thi xoay vong cac model, khong thi dung khach ghep khoi
      var model = _models != null && _models.Length > 0 ? _models[_spawned % _models.Length] : null;
      customer.Build(_env, _spawned, model, _ingredientModel);
      customer.ShowQueued();
      _queue.Add(customer);
      _spawned++;
      _nextSpawnAt = Time.time + _spawnInterval;
    }

    private void OnOrderFinished(DeliveryResult result, int points)
    {
      if (_queue.Count == 0) return;
      var front = _queue[0];
      _queue.RemoveAt(0);
      _queueWait.Remove(front);
      _reacting = front;
      _reactUntil = Time.time + _reactSeconds;

      // Luc su kien nay chay, CurrentOrder va TimeLeft van la cua don vua xong
      if (result == DeliveryResult.Correct)
      {
        var fast = _orders.LastStars >= 3;
        front.React(fast ? CustomerMood.Happy : CustomerMood.Neutral, fast ? "Perfect!" : "Thanks",
          _orders.CurrentOrder);
      }
      else
      {
        front.React(CustomerMood.Unhappy, result == DeliveryResult.Wrong ? "Wrong!" : "Too slow!", null);
      }
    }

    // Het gio mo cua: khach dang goi mon (dau hang) o lai cho xong don; tat ca khach phia sau bo ve.
    // Neu luc nay khong co don nao dang lam thi moi khach trong hang deu ve (ngay se ket thuc ngay).
    private void OnClosingStarted()
    {
      SendQueueHome(_orders.IsWaiting ? 0 : 1);
    }

    // Het ngay: khach con lai trong hang ra ve
    private void OnGameEnded()
    {
      if (_orders.DayFinished) SendQueueHome(0);
    }

    private void SendQueueHome(int fromIndex)
    {
      for (var i = _queue.Count - 1; i >= fromIndex; i--)
      {
        var customer = _queue[i];
        _queue.RemoveAt(i);
        _queueWait.Remove(customer);
        customer.GiveUp("Closed!");
        customer.WalkTo(_exitX);
        _leaving.Add(customer);
      }
    }

    // Choi lai tu dau hoac ve man hinh tieu de: xoa het khach cu
    private void OnGameStarted()
    {
      if (_reacting != null) Destroy(_reacting.gameObject);
      _reacting = null;
      foreach (var c in _queue) Destroy(c.gameObject);
      foreach (var c in _leaving) Destroy(c.gameObject);
      _queue.Clear();
      _leaving.Clear();
      _queueWait.Clear();
      _nextSpawnAt = 0f;
    }

    private void RemoveGoneCustomers()
    {
      for (var i = _leaving.Count - 1; i >= 0; i--)
      {
        if (!_leaving[i].HasArrived) continue;
        Destroy(_leaving[i].gameObject);
        _leaving.RemoveAt(i);
      }
    }
  }
}