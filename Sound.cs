using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Cadence;

public enum Snd { Key, Space, Enter, Back, Error, Finish, Best, Tick }

/// Every sound in Cadence is synthesized at startup from noise, resonators and envelopes —
/// no recordings. Played through a low-latency WASAPI mixer.
public static class Sound
{
    const int SR = 48000;
    static IWavePlayer player;
    static MixingSampleProvider mixer;
    static readonly Random R = new();
    static Dictionary<Snd, float[][]> bank = new();
    public static string Pack { get; private set; } = "Creamy";
    public static float Volume = 0.6f;
    public static bool ErrorSound = true, UiSounds = true;

    public static readonly (string Name, string Blurb)[] Packs =
    {
        ("Off", "Silence. Just you and the keys."),
        ("Creamy", "Smooth, rounded, freshly lubed linears."),
        ("Thock", "Deep and muted, like a dense metal board."),
        ("Clicky", "Crisp click-jacket tactiles. Loud and proud."),
        ("Typewriter", "Metal, springs and a little bell."),
        ("Bubble", "Soft pops. Strangely satisfying."),
        ("Whisper", "Barely there. Library friendly."),
    };

    public static void Init(string pack)
    {
        mixer = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(SR, 2)) { ReadFully = true };
        try
        {
            var w = new WasapiOut(AudioClientShareMode.Shared, true, 25);
            w.Init(mixer); w.Play(); player = w;
        }
        catch
        {
            try { var w = new WaveOutEvent { DesiredLatency = 70, NumberOfBuffers = 3 }; w.Init(mixer); w.Play(); player = w; }
            catch { player = null; }
        }
        SetPack(pack);
    }

    public static void SetPack(string pack)
    {
        Pack = pack;
        bank = Build(pack);
    }

    public static void Play(Snd s, float gain = 1f)
    {
        if (player == null || Volume <= 0.001f) return;
        if ((s == Snd.Tick || s == Snd.Finish || s == Snd.Best) && !UiSounds) return;
        if (s == Snd.Error && !ErrorSound) return;
        if (!bank.TryGetValue(s, out var v) || v.Length == 0) return;
        try { mixer.AddMixerInput(new Voice(v[R.Next(v.Length)], Volume * gain, mixer.WaveFormat)); } catch { }
    }

    public static void Dispose()
    {
        try { player?.Stop(); player?.Dispose(); } catch { }
    }

    sealed class Voice : ISampleProvider
    {
        readonly float[] d; readonly float g; int p;
        public Voice(float[] data, float gain, WaveFormat f) { d = data; g = gain; WaveFormat = f; }
        public WaveFormat WaveFormat { get; }
        public int Read(float[] buffer, int offset, int count)
        {
            int frames = Math.Min(count / 2, d.Length - p);
            for (int i = 0; i < frames; i++)
            {
                float s = d[p++] * g;
                buffer[offset + 2 * i] = s;
                buffer[offset + 2 * i + 1] = s;
            }
            return frames * 2;
        }
    }

    // ===================== synthesis =====================
    static Dictionary<Snd, float[][]> Build(string pack)
    {
        var b = new Dictionary<Snd, float[][]>
        {
            [Snd.Tick] = new[] { Tick() },
            [Snd.Finish] = new[] { pack == "Typewriter" ? Bell() : Chime() },
            [Snd.Best] = new[] { Arpeggio() },
            [Snd.Error] = Enumerable.Range(0, 3).Select(_ => Thud()).ToArray(),
        };
        if (pack == "Off") return b;
        b[Snd.Key] = Variants(pack, 1.0, 1.0, 12);
        b[Snd.Space] = Variants(pack, 0.72, 1.4, 6);
        b[Snd.Enter] = Variants(pack, 0.84, 1.25, 4);
        b[Snd.Back] = Variants(pack, 1.1, 0.9, 4);
        return b;
    }

    static float[][] Variants(string pack, double pitch, double len, int n) =>
        Enumerable.Range(0, n).Select(_ => KeySound(pack, pitch * (0.94 + R.NextDouble() * 0.12), len, 0.88 + R.NextDouble() * 0.24)).ToArray();

    static float[] KeySound(string pack, double p, double L, double a)
    {
        var buf = new double[(int)(SR * 0.17 * L) + 1];
        switch (pack)
        {
            case "Thock":
                Noise(buf, 0, 0.004 * L, 0.6 * a, Biquad.LP(1700 * p, 0.7));
                Tone(buf, 0.0005, 185 * p, 0.024 * L, 0.55 * a);
                Tone(buf, 0.0005, 410 * p, 0.009 * L, 0.22 * a);
                Noise(buf, 0.002, 0.010 * L, 0.32 * a, Biquad.BP(850 * p, 1.8));
                break;
            case "Clicky":
                Noise(buf, 0, 0.0012, 0.9 * a, Biquad.BP(4300 * p, 2.5));
                Noise(buf, 0.009, 0.0010, 0.55 * a, Biquad.BP(5200 * p, 2.5));
                Noise(buf, 0.022, 0.005 * L, 0.42 * a, Biquad.LP(2600 * p, 0.7));
                Tone(buf, 0.022, 270 * p, 0.012 * L, 0.22 * a);
                break;
            case "Typewriter":
                Noise(buf, 0, 0.003, 0.8 * a, Biquad.HP(1400 * p, 0.7));
                Tone(buf, 0, 1240 * p, 0.035 * L, 0.16 * a);
                Tone(buf, 0, 2790 * p, 0.024 * L, 0.11 * a);
                Tone(buf, 0.001, 150 * p, 0.03 * L, 0.5 * a);
                Noise(buf, 0.003, 0.016 * L, 0.35 * a, Biquad.BP(620 * p, 1.0));
                break;
            case "Bubble":
                Tone(buf, 0, 950 * p, 0.03 * L, 0.6 * a, 320 * p, 0.028 * L);
                Noise(buf, 0, 0.0008, 0.12 * a, Biquad.HP(3000, 0.7));
                break;
            case "Whisper":
                Noise(buf, 0, 0.006 * L, 0.35 * a, Biquad.LP(1150 * p, 0.7));
                Tone(buf, 0.0005, 165 * p, 0.015 * L, 0.2 * a);
                break;
            default: // Creamy
                Noise(buf, 0, 0.003 * L, 0.45 * a, Biquad.LP(3100 * p, 0.7));
                Tone(buf, 0.0005, 330 * p, 0.014 * L, 0.36 * a);
                Tone(buf, 0.0005, 760 * p, 0.007 * L, 0.17 * a);
                Noise(buf, 0.0015, 0.007 * L, 0.30 * a, Biquad.BP(1400 * p, 1.5));
                break;
        }
        double gain = pack switch { "Whisper" => 0.4, "Clicky" => 0.75, "Typewriter" => 0.8, _ => 0.85 };
        return Normalize(buf, gain);
    }

    static float[] Chime()
    {
        var b = new double[(int)(SR * 1.1)];
        Tone(b, 0.000, 880.0, 0.22, 0.30);
        Tone(b, 0.075, 1318.5, 0.26, 0.24);
        Tone(b, 0.150, 1760.0, 0.30, 0.16);
        Tone(b, 0.150, 2637.0, 0.12, 0.05);
        return Normalize(b, 0.45);
    }

    static float[] Arpeggio()
    {
        var b = new double[(int)(SR * 1.2)];
        double[] f = { 659.25, 880.0, 1108.7, 1318.5, 1760.0 };
        for (int i = 0; i < f.Length; i++) Tone(b, i * 0.065, f[i], 0.28, 0.24);
        return Normalize(b, 0.5);
    }

    static float[] Bell()
    {
        var b = new double[(int)(SR * 1.3)];
        Tone(b, 0, 2093, 0.5, 0.3);
        Tone(b, 0, 5340, 0.22, 0.12);
        Tone(b, 0, 3100, 0.35, 0.1);
        Noise(b, 0, 0.002, 0.3, Biquad.HP(3000, 0.7));
        return Normalize(b, 0.45);
    }

    static float[] Thud()
    {
        var b = new double[(int)(SR * 0.25)];
        double p = 0.97 + R.NextDouble() * 0.06;
        Tone(b, 0, 150 * p, 0.05, 0.4);
        Tone(b, 0, 157 * p, 0.05, 0.3);
        Noise(b, 0, 0.008, 0.25, Biquad.LP(600, 0.7));
        return Normalize(b, 0.5);
    }

    static float[] Tick()
    {
        var b = new double[(int)(SR * 0.03)];
        Tone(b, 0, 2300, 0.0025, 0.2);
        Noise(b, 0, 0.0007, 0.15, Biquad.HP(2500, 0.7));
        return Normalize(b, 0.25);
    }

    static void Tone(double[] buf, double t0, double f, double decay, double amp, double f2 = 0, double sweep = 0)
    {
        int s0 = (int)(t0 * SR);
        int n = (int)(decay * 7 * SR);
        double ph = 0;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            double t = i / (double)SR;
            double env = Math.Exp(-t / decay) * Math.Min(1, t / 0.0006);
            double freq = f2 > 0 ? f * Math.Pow(f2 / f, Math.Min(1, t / sweep)) : f;
            ph += 2 * Math.PI * freq / SR;
            buf[s0 + i] += amp * env * Math.Sin(ph);
        }
    }

    static void Noise(double[] buf, double t0, double decay, double amp, Biquad filter)
    {
        int s0 = (int)(t0 * SR);
        int n = (int)(decay * 7 * SR) + 64;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            double t = i / (double)SR;
            double x = (R.NextDouble() * 2 - 1) * Math.Exp(-t / decay);
            buf[s0 + i] += amp * filter.P(x);
        }
    }

    static float[] Normalize(double[] b, double gain)
    {
        double peak = 1e-9;
        foreach (var v in b) peak = Math.Max(peak, Math.Abs(v));
        var o = new float[b.Length];
        for (int i = 0; i < b.Length; i++) o[i] = (float)Math.Tanh(b[i] / peak * 1.2) * (float)gain;
        // tiny fade-out to avoid clicks
        int fade = Math.Min(200, o.Length);
        for (int i = 0; i < fade; i++) o[o.Length - 1 - i] *= i / (float)fade;
        return o;
    }

    sealed class Biquad
    {
        double b0, b1, b2, a1, a2, x1, x2, y1, y2;

        static Biquad Make(double b0, double b1, double b2, double a0, double a1, double a2) =>
            new() { b0 = b0 / a0, b1 = b1 / a0, b2 = b2 / a0, a1 = a1 / a0, a2 = a2 / a0 };

        static (double cos, double alpha) W(double f, double q)
        {
            double w0 = 2 * Math.PI * Math.Min(f, SR * 0.45) / SR;
            return (Math.Cos(w0), Math.Sin(w0) / (2 * q));
        }

        public static Biquad LP(double f, double q) { var (c, a) = W(f, q); return Make((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + a, -2 * c, 1 - a); }
        public static Biquad HP(double f, double q) { var (c, a) = W(f, q); return Make((1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + a, -2 * c, 1 - a); }
        public static Biquad BP(double f, double q) { var (c, a) = W(f, q); return Make(a, 0, -a, 1 + a, -2 * c, 1 - a); }

        public double P(double x)
        {
            double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            return y;
        }
    }
}
