using System;
using System.Collections.Generic;
using UnityEngine;

namespace HandTrackingProject.Burger
{
  // Am thanh cua cac tram. Tu TAO bang code (khong can file), giong GameAudio.
  public static class StationSfx
  {
    private const int Rate = 22050;
    private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

    public static AudioSource AddSource(GameObject go)
    {
      var s = go.AddComponent<AudioSource>();
      s.playOnAwake = false;
      s.spatialBlend = 0f;
      return s;
    }

    public static void Play(AudioSource source, string id, float volume = 0.6f)
    {
      if (source != null) source.PlayOneShot(Get(id), volume);
    }

    public static AudioClip Get(string id)
    {
      if (Cache.TryGetValue(id, out var clip) && clip != null) return clip;
      clip = Make(id);
      Cache[id] = clip;
      return clip;
    }

    private static AudioClip Make(string id)
    {
      const float tau = 6.2831853f;
      switch (id)
      {
        case "sizzle": // dau xeo: nhieu trang tat dan
          return Build(id, 0.5f, (t, n) => (UnityEngine.Random.value * 2f - 1f) * 0.45f * Mathf.Pow(1f - n, 1.5f));
        case "ding":   // hoan thanh (khoai vang / nuoc day)
          return Build(id, 0.6f, (t, n) =>
            (Mathf.Sin(tau * 1568f * t) + 0.5f * Mathf.Sin(tau * 2093f * t)) * 0.3f * Mathf.Pow(1f - n, 2f));
        case "pop":    // lap tram / hut ly vao khay
          return Build(id, 0.18f, (t, n) => Mathf.Sin(tau * Mathf.Lerp(380f, 900f, n) * t) * (1f - n) * 0.5f);
        case "burnt":  // chay
          return Build(id, 0.35f, (t, n) => Mathf.Sign(Mathf.Sin(tau * 180f * t)) * 0.22f * (1f - n));
        default:       // "pour": nuoc chay (lap duoc, chu ky 0.5 giay)
          var rng = new System.Random(7);
          var freq = new float[24];
          var phase = new float[24];
          for (var i = 0; i < freq.Length; i++)
          {
            freq[i] = 2f * rng.Next(60, 200);
            phase[i] = (float)rng.NextDouble() * tau;
          }
          return Build(id, 0.5f, (t, n) =>
          {
            var sum = 0f;
            for (var i = 0; i < freq.Length; i++) sum += Mathf.Sin(tau * freq[i] * t + phase[i]);
            return sum / freq.Length * 0.55f;
          });
      }
    }

    private static AudioClip Build(string id, float length, Func<float, float, float> sample)
    {
      var count = Mathf.CeilToInt(length * Rate);
      var data = new float[count];
      for (var i = 0; i < count; i++) data[i] = Mathf.Clamp(sample(i / (float)Rate, i / (float)count), -1f, 1f);
      var clip = AudioClip.Create("Station " + id, count, 1, Rate, false);
      clip.SetData(data, 0);
      return clip;
    }
  }
}