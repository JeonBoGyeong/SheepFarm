using System;
using UnityEngine;

/// 음원 파일 없이 코드로 만든 임시 효과음입니다.
public class Sfx : MonoBehaviour
{
    public enum Clip { Harvest, Munch, Poof, Coin, Fanfare, Tap }

    const int Rate = 44100;
    AudioSource[] sources;
    AudioClip[] clips;
    int next;

    void Awake()
    {
        sources = new AudioSource[8];
        for (int i = 0; i < sources.Length; i++)
        {
            sources[i] = gameObject.AddComponent<AudioSource>();
            sources[i].playOnAwake = false;
        }

        clips = new AudioClip[6];
        clips[(int)Clip.Harvest] = Make("Harvest", 0.12f, t => Tone(420f + 2600f * t, t) * Mathf.Exp(-t * 22f));
        clips[(int)Clip.Munch] = Make("Munch", 0.14f, t => (Tone(190f - 500f * t, t) * 0.7f + Noise() * 0.25f) * Mathf.Exp(-t * 26f));
        clips[(int)Clip.Poof] = Make("Poof", 0.22f, t => Noise() * 0.5f * Mathf.Exp(-t * 18f) + Tone(300f + 900f * t, t) * 0.35f * Mathf.Exp(-t * 14f));
        clips[(int)Clip.Coin] = Make("Coin", 0.35f, t => (Tone(1568f, t) * (t < 0.05f ? 1f : 0f)
            + (t >= 0.05f ? Tone(2093f, t) * 0.9f + Tone(4186f, t) * 0.25f : 0f)) * Mathf.Exp(-t * 11f) * 0.7f);
        clips[(int)Clip.Fanfare] = Make("Fanfare", 0.7f, t =>
        {
            float[] notes = { 784f, 988f, 1175f, 1568f };
            int n = Mathf.Min(3, (int)(t / 0.1f));
            float local = t - n * 0.1f;
            return Tone(notes[n], t) * 0.7f * Mathf.Exp(-local * (n == 3 ? 5f : 9f));
        });
        clips[(int)Clip.Tap] = Make("Tap", 0.06f, t => Tone(700f, t) * 0.6f * Mathf.Exp(-t * 60f));
    }

    public void Play(Clip clip, float pitch = 1f, float volume = 0.45f)
    {
        var source = sources[next];
        next = (next + 1) % sources.Length;
        source.pitch = pitch;
        source.volume = volume;
        source.clip = clips[(int)clip];
        source.Play();
    }

    static float Tone(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);
    static float Noise() => UnityEngine.Random.value * 2f - 1f;

    static AudioClip Make(string name, float seconds, Func<float, float> wave)
    {
        int count = (int)(Rate * seconds);
        var data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float fadeOut = Mathf.Min(1f, (count - i) / 300f); // 끝에서 "틱" 소리 방지
            data[i] = Mathf.Clamp(wave(i / (float)Rate), -1f, 1f) * fadeOut;
        }
        var clip = AudioClip.Create(name, count, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
