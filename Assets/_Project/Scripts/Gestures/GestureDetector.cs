using System;
using HandTrackingProject.Processing;
using UnityEngine;

namespace HandTrackingProject.Gestures
{
  // Nhin hinh dang tay -> doan cu chi -> bao su kien. Khong biet gi ve vat the trong game.
  public class GestureDetector : MonoBehaviour
  {
    [Header("Pinch: khoang cach ngon cai - ngon tro / co long ban tay")]
    [SerializeField] private float _pinchEnter = 0.25f;
    [SerializeField] private float _pinchExit = 0.40f;

    [Header("Do duoi ngon: (co tay->dau ngon) / (co tay->khop giua)")]
    [SerializeField] private float _openEnter = 1.25f;
    [SerializeField] private float _openExit = 1.15f;
    [SerializeField] private float _fistEnter = 1.00f;
    [SerializeField] private float _fistExit = 1.10f;

    [Header("Chong nhap nhay")]
    [Tooltip("Cu chi moi phai giu lien tuc bao lau (giay) moi duoc chap nhan.")]
    [SerializeField] private float _holdTime = 0.08f;

    // Tham so int: 0 = tay trai, 1 = tay phai
    public event Action<int> GrabStarted;
    public event Action<int> Released;
    public event Action<int> PinchStarted;
    public event Action<int> PinchEnded;

    private class State
    {
      public HandGesture Current;
      public HandGesture Candidate;
      public float CandidateTime;
      public float PinchRatio;
      public float MinExtension;
      public float MaxExtension;
    }

    private readonly State[] _states = { new State(), new State() };
    private LandmarkProcessor _processor;

    public HandGesture GetGesture(int hand) => _states[hand].Current;
    public float GetPinchRatio(int hand) => _states[hand].PinchRatio;
    public float GetMinExtension(int hand) => _states[hand].MinExtension;
    public float GetMaxExtension(int hand) => _states[hand].MaxExtension;

    private void Awake()
    {
      _processor = GetComponent<LandmarkProcessor>();
      if (_processor == null)
      {
        Debug.LogError("GestureDetector needs LandmarkProcessor on the same GameObject.");
        enabled = false;
      }
    }

    private void LateUpdate()
    {
      for (var i = 0; i < _states.Length; i++)
      {
        var hand = _processor.GetHand(i);
        var state = _states[i];

        if (!hand.IsTracked)
        {
          // Mat tay thi tha ngay, de vat khong bi "dinh" vao tay
          state.Candidate = HandGesture.None;
          ChangeTo(i, HandGesture.None);
          continue;
        }

        var next = Classify(hand.ShapePoints, state);
        if (next != state.Candidate)
        {
          state.Candidate = next;
          state.CandidateTime = 0f;
        }
        state.CandidateTime += Time.deltaTime;

        if (state.CandidateTime >= _holdTime) ChangeTo(i, next);
      }
    }

    private HandGesture Classify(Vector3[] p, State state)
    {
      // Chia cho kich thuoc long ban tay de tay to/nho, gan/xa deu nhu nhau
      var palm = Mathf.Max(Vector3.Distance(p[0], p[9]), 0.0001f);
      state.PinchRatio = Vector3.Distance(p[4], p[8]) / palm;

      // Xet 4 ngon: tro, giua, ap ut, ut (dau ngon = 8, 12, 16, 20)
      var min = float.MaxValue;
      var max = 0f;
      for (var tip = 8; tip <= 20; tip += 4)
      {
        var middleJoint = Mathf.Max(Vector3.Distance(p[0], p[tip - 2]), 0.0001f);
        var extension = Vector3.Distance(p[0], p[tip]) / middleJoint;
        min = Mathf.Min(min, extension);
        max = Mathf.Max(max, extension);
      }
      state.MinExtension = min;
      state.MaxExtension = max;

      // Hysteresis: nguong de THOAT de hon nguong de VAO, nen khong bi nhay qua lai
      var current = state.Current;
      if (max < (current == HandGesture.Fist ? _fistExit : _fistEnter)) return HandGesture.Fist;
      if (state.PinchRatio < (current == HandGesture.Pinch ? _pinchExit : _pinchEnter)) return HandGesture.Pinch;
      if (min > (current == HandGesture.OpenPalm ? _openExit : _openEnter)) return HandGesture.OpenPalm;
      return HandGesture.None;
    }

    private void ChangeTo(int hand, HandGesture next)
    {
      var previous = _states[hand].Current;
      if (previous == next) return;
      _states[hand].Current = next;

      // Grab = bat dau nam tay; Release = het nam tay
      if (previous == HandGesture.Fist) Released?.Invoke(hand);
      if (previous == HandGesture.Pinch) PinchEnded?.Invoke(hand);
      if (next == HandGesture.Fist) GrabStarted?.Invoke(hand);
      if (next == HandGesture.Pinch) PinchStarted?.Invoke(hand);
    }
  }
}
