using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Nhac nen vui nhe. Tu TAO mot vong lap 8 giay bang code (C - Am - F - G, arpeggio + bass), khong can file.
  // Muon dung nhac that: keo AudioClip vao "Music File". Nho am luong khi tam dung.
  // Am luong tong van do AudioListener.volume (thanh keo trong menu pause) dieu khien.
  public class GameMusic : MonoBehaviour
  {
    private const int SampleRate = 44100;

    [Range(0f, 1f)] [SerializeField] private float _volume = 0.18f;
    [Tooltip("Am luong khi dang tam dung.")]
    [Range(0f, 1f)] [SerializeField] private float _pausedVolume = 0.05f;
    [Tooltip("Tuy chon: nhac nen rieng (lap lai). De trong = dung nhac tu tao.")]
    [SerializeField] private AudioClip _musicFile;

    private AudioSource _source;
    private OrderManager _orders;
    private AudioClip _generated;

    private void Awake()
    {
      _orders = GetComponent<OrderManager>();

      var clip = _musicFile;
      if (clip == null)
      {
        _generated = Generate();
        clip = _generated;
      }

      _source = gameObject.AddComponent<AudioSource>();
      _source.clip = clip;
      _source.loop = true;
      _source.playOnAwake = false;
      _source.spatialBlend = 0f;
      _source.volume = _volume;
      _source.Play();
    }

    private void Update()
    {
      var target = _orders != null && _orders.IsPaused ? _pausedVolume : _volume;
      _source.volume = Mathf.MoveTowards(_source.volume, target, Time.unscaledDeltaTime * 0.5f);
    }

    private void OnDestroy()
    {
      if (_generated != null) Destroy(_generated);
    }

    private static float Hz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

    private static AudioClip Generate()
    {
      const float beat = 0.5f;                 // 120 BPM
      const float step = beat * 0.5f;          // not 1/8
      const float bar = beat * 4f;             // 2 giay
      var chords = new[]
      {
        new[] { 60, 64, 67 },  // C
        new[] { 57, 60, 64 },  // Am
        new[] { 57, 60, 65 },  // F
        new[] { 59, 62, 67 }   // G
      };
      var bass = new[] { 48, 45, 41, 43 };
      var pattern = new[] { 0, 1, 2, 1, 0, 1, 2, 1 };

      var samples = new float[Mathf.CeilToInt(bar * chords.Length * SampleRate)];
      for (var b = 0; b < chords.Length; b++)
      {
        var start = b * bar;
        AddNote(samples, Hz(bass[b]), start, bar, 0.22f, true);
        for (var s = 0; s < pattern.Length; s++)
        {
          AddNote(samples, Hz(chords[b][pattern[s]] + 12), start + s * step, 0.45f, 0.12f, false);
        }
      }
      for (var i = 0; i < samples.Length; i++) samples[i] = Mathf.Clamp(samples[i], -1f, 1f);

      var clip = AudioClip.Create("GameMusic", samples.Length, 1, SampleRate, false);
      clip.SetData(samples, 0);
      return clip;
    }

    // Cong mot not vao bo dem. Doan vuot qua cuoi bo dem duoc quay vong ve dau de vong lap lien mach.
    private static void AddNote(float[] samples, float frequency, float start, float length, float loudness, bool sustain)
    {
      var first = (int)(start * SampleRate);
      var count = (int)(length * SampleRate);
      for (var i = 0; i < count; i++)
      {
        var t = i / (float)SampleRate;
        var attack = Mathf.Min(1f, t / 0.015f);
        var envelope = sustain
          ? attack * Mathf.Clamp01((length - t) / 0.05f)
          : attack * Mathf.Pow(1f - i / (float)count, 2f);
        var wave = Mathf.Sin(2f * Mathf.PI * frequency * t) + 0.25f * Mathf.Sin(4f * Mathf.PI * frequency * t);
        samples[(first + i) % samples.Length] += wave * envelope * loudness;
      }
    }
  }
}