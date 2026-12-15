using System;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Am thanh cua game. Tu TAO tieng bang code (song hinh sin) nen khong can tai file nao.
  // Muon dung file rieng: keo vao o tuong ung trong Inspector, o nao de trong thi dung tieng tu tao.
  // BurgerSceneBuilder tu them component nay.
  public class GameAudio : MonoBehaviour
  {
    private const int SampleRate = 44100;

    [Range(0f, 1f)] [SerializeField] private float _volume = 0.7f;
    [Tooltip("Con bay nhieu giay thi bat dau keu tich tac.")]
    [SerializeField] private int _warningSeconds = 5;

    [Header("File am thanh rieng (tuy chon)")]
    [SerializeField] private AudioClip _bell;
    [SerializeField] private AudioClip _newOrder;
    [SerializeField] private AudioClip _place;     // dat nguyen lieu len dia
    [SerializeField] private AudioClip _correct;
    [SerializeField] private AudioClip _wrong;
    [SerializeField] private AudioClip _tick;
    [SerializeField] private AudioClip _gameOver;

    private AudioSource _source;
    private OrderManager _orders;
    private TouchButton _button;
    private BurgerPlate _plate;
    private bool _wasWaiting = true;
    private int _lastLayers;
    private int _lastTickSecond;

    public void Initialize(OrderManager orders, TouchButton bellButton)
    {
      _orders = orders;
      _button = bellButton;

      _source = gameObject.AddComponent<AudioSource>();
      _source.playOnAwake = false;
      _source.spatialBlend = 0f; // am thanh 2D, nghe deu o moi vi tri

      // Moi not: tan so (Hz), luc bat dau (giay), do dai (giay)
      if (_bell == null) _bell = Make("Bell", 0.5f, new Note(1568f, 0f, 0.8f), new Note(2637f, 0f, 0.5f));
      if (_newOrder == null) _newOrder = Make("NewOrder", 0.4f, new Note(659f, 0f, 0.15f), new Note(880f, 0.12f, 0.25f));
      if (_place == null) _place = Make("Place", 0.5f, new Note(330f, 0f, 0.09f));
      if (_correct == null)
        _correct = Make("Correct", 0.4f, new Note(523f, 0f, 0.15f), new Note(659f, 0.1f, 0.15f),
          new Note(784f, 0.2f, 0.15f), new Note(1047f, 0.3f, 0.35f));
      if (_wrong == null) _wrong = Make("Wrong", 0.5f, new Note(220f, 0f, 0.22f), new Note(165f, 0.18f, 0.35f));
      if (_tick == null) _tick = Make("Tick", 0.35f, new Note(1200f, 0f, 0.05f));
      if (_gameOver == null)
        _gameOver = Make("GameOver", 0.45f, new Note(392f, 0f, 0.3f), new Note(330f, 0.25f, 0.3f),
          new Note(262f, 0.5f, 0.7f));

      _orders.OrderFinished += OnOrderFinished;
      _orders.GameEnded += OnGameEnded;
      _orders.WrongAttempt += OnWrongAttempt;
      if (_button != null) _button.Pressed += OnBellPressed;
    }

    private void OnDestroy()
    {
      if (_orders != null)
      {
        _orders.OrderFinished -= OnOrderFinished;
        _orders.GameEnded -= OnGameEnded;
        _orders.WrongAttempt -= OnWrongAttempt;
      }
      if (_button != null) _button.Pressed -= OnBellPressed;
      if (_plate != null) _plate.StackChanged -= OnStackChanged;
    }

    private void Update()
    {
      if (_orders == null) return;

      // Cai dia duoc tao bang code nen tim sau
      if (_plate == null)
      {
        _plate = FindFirstObjectByType<BurgerPlate>();
        if (_plate != null) _plate.StackChanged += OnStackChanged;
      }

      // Khach vua toi quay va goi mon
      if (_wasWaiting && !_orders.IsWaiting && _orders.IsRunning) Play(_newOrder);
      _wasWaiting = _orders.IsWaiting;

      if (!_orders.IsRunning || _orders.IsWaiting) return;
      var second = Mathf.CeilToInt(_orders.TimeLeft);
      if (second != _lastTickSecond && second > 0 && second <= _warningSeconds) Play(_tick);
      _lastTickSecond = second;
    }

    private void OnBellPressed() => Play(_bell);

    private void OnStackChanged()
    {
      var layers = _plate.Stack.Count;
      if (layers > _lastLayers) Play(_place); // chi keu khi THEM lop
      _lastLayers = layers;
    }

    private void OnOrderFinished(DeliveryResult result, int points)
      => Play(result == DeliveryResult.Correct ? _correct : _wrong);

    private void OnWrongAttempt(string mistake, int retriesLeft) => Play(_wrong);

    private void OnGameEnded() => Play(_gameOver);

    private void Play(AudioClip clip)
    {
      if (clip != null) _source.PlayOneShot(clip, _volume);
    }

    private readonly struct Note
    {
      public readonly float Frequency, Start, Length;
      public Note(float frequency, float start, float length)
      {
        Frequency = frequency; Start = start; Length = length;
      }
    }

    // Cong cac not lai thanh mot doan am thanh; moi not to nhanh roi nho dan cho nghe "ting"
    private static AudioClip Make(string clipName, float loudness, params Note[] notes)
    {
      var length = 0f;
      foreach (var n in notes) length = Mathf.Max(length, n.Start + n.Length);

      var samples = new float[Mathf.CeilToInt(length * SampleRate)];
      foreach (var n in notes)
      {
        var first = (int)(n.Start * SampleRate);
        var count = (int)(n.Length * SampleRate);
        for (var i = 0; i < count && first + i < samples.Length; i++)
        {
          var t = i / (float)SampleRate;
          var envelope = Mathf.Min(1f, t / 0.005f) * Mathf.Pow(1f - i / (float)count, 2f);
          samples[first + i] += Mathf.Sin(2f * Mathf.PI * n.Frequency * t) * envelope * loudness;
        }
      }
      for (var i = 0; i < samples.Length; i++) samples[i] = Mathf.Clamp(samples[i], -1f, 1f);

      var clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
      clip.SetData(samples, 0);
      return clip;
    }
  }
}