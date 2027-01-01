using UnityEngine;

// Synthesised sounds, so the prototype needs no audio files.
public class BusAudio : MonoBehaviour
{
    public BusController bus;
    const int Rate = 22050;
    AudioSource engine, effects;
    AudioClip horn, hiss, clunk, grind;

    static AudioClip Make(string name, float seconds, System.Func<float, float> wave)
    {
        var data = new float[(int)(Rate * seconds)];
        for (int i = 0; i < data.Length; i++) data[i] = wave((float)i / Rate);
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Recorded(string name) => Resources.Load<AudioClip>("Audio/" + name);

    void Start()
    {
        var random = new System.Random(1);
        System.Func<float> noise = () => (float)random.NextDouble() * 2f - 1f;
        engine = gameObject.AddComponent<AudioSource>();
        effects = gameObject.AddComponent<AudioSource>();
        engine.clip = Recorded("diesel") ? Recorded("diesel") : Make("diesel", 1f, t =>
            (Mathf.Sin(2 * Mathf.PI * 40 * t) + 0.5f * Mathf.Sin(2 * Mathf.PI * 80 * t)) *
            (0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * 20 * t)) * 0.3f + noise() * 0.03f);
        engine.loop = true;
        engine.Play();
        horn = Recorded("horn") ? Recorded("horn") : Make("horn", 0.7f, t => (Mathf.Sin(2 * Mathf.PI * 350 * t) + Mathf.Sin(2 * Mathf.PI * 440 * t)) * 0.3f);
        hiss = Recorded("air") ? Recorded("air") : Make("air", 0.8f, t => noise() * 0.3f * (1f - t / 0.8f));
        clunk = Recorded("shift") ? Recorded("shift") : Make("shift", 0.12f, t => Mathf.Sin(2 * Mathf.PI * 110 * t) * (1f - t / 0.12f));
        grind = Recorded("grind") ? Recorded("grind") : Make("grind", 0.35f, t => noise() * Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 60 * t)) * 0.4f);
        bus.Shifted += () => effects.PlayOneShot(clunk);
        bus.Grind += () => effects.PlayOneShot(grind);
        bus.AirRelease += () => effects.PlayOneShot(hiss);
    }

    public void Horn() => effects.PlayOneShot(horn);

    void Update()
    {
        engine.pitch = bus.Rpm / bus.idleRpm;
        engine.volume = 0.4f + bus.throttle * 0.6f;
    }
}
