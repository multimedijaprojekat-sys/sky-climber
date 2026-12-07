using UnityEngine;

namespace SkyClimber
{
    /// <summary>
    /// Generiše zvuk skoka žabe u kodu (nije potreban audio fajl):
    ///  1) "lepljivi" početak – mokro "thwip/squish" kao kad se šape odlepe od podloge,
    ///  2) kratko žablje kreketanje "rib-bit" (hrapav, krckav ton sa rezonancom).
    /// </summary>
    public static class FrogSoundSynth
    {
        const int SampleRate = 44100;

        // Chamberlin state-variable filter (daje low-pass i band-pass)
        struct Svf
        {
            float low, band;
            public float BandPass(float x, float fc, float q)
            {
                float f = 2f * Mathf.Sin(Mathf.PI * Mathf.Min(fc, SampleRate / 6f) / SampleRate);
                low += f * band;
                float high = x - low - q * band;
                band += f * high;
                return band;
            }
            public float Low => low;
        }

        /// <summary>
        /// "Arkadni" žablji skok, kao iz retro igrice:
        ///  1) "blup" – pulsni (8-bit) ton koji brzo klizne naviše (osećaj skoka),
        ///  2) "rrri-bit" – dubok kvadratni ton koji "krčka" (brzo se pali/gasi ~38 puta u sekundi),
        ///  3) blagi "bitcrush" (manja rezolucija) da zvuči kao stara konzola.
        /// </summary>
        public static AudioClip CreateArcadeFrogJump()
        {
            const float duration = 0.25f;
            int count = (int)(SampleRate * duration);
            var data = new float[count];

            double phase = 0;
            float lowpass = 0f;
            float held = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float freq = 0f, duty = 0.5f, amp = 0f;

                if (t < 0.065f)
                {
                    // 1) "blup" naviše
                    float u = t / 0.065f;
                    freq = 180f * Mathf.Pow(4f, u);                 // 180 -> 720 Hz
                    duty = 0.25f;
                    amp = Mathf.Min(1f, t / 0.002f) * (1f - 0.6f * u);
                }
                else if (t < 0.140f)
                {
                    // 2a) "rrri" – dubok, krčav ton
                    float u = (t - 0.065f) / 0.075f;
                    freq = Mathf.Lerp(130f, 175f, u);
                    duty = 0.5f;
                    amp = Rattle(t - 0.065f) * Mathf.Min(1f, u / 0.1f) * (1f - 0.4f * u);
                }
                else if (t >= 0.155f && t < 0.240f)
                {
                    // 2b) "bit" – malo viši pa pada naniže
                    float u = (t - 0.155f) / 0.085f;
                    freq = Mathf.Lerp(200f, 140f, u * u);
                    duty = 0.5f;
                    amp = Rattle(t - 0.155f) * Mathf.Min(1f, u / 0.08f) * Mathf.Pow(1f - u, 1.2f);
                }

                float s = 0f;
                if (amp > 0f)
                {
                    phase += freq / SampleRate;
                    float frac = (float)(phase - System.Math.Floor(phase));
                    s = (frac < duty ? 1f : -1f) * amp;
                }

                // omekšavanje da ne "pišti" (low-pass ~4.5 kHz)
                lowpass += 0.48f * (s - lowpass);

                // bitcrush: sample-and-hold (~14.7 kHz) + 5-bitni nivoi
                if (i % 3 == 0) held = Mathf.Round(lowpass * 16f) / 16f;
                data[i] = held;
            }

            float peak = 0f;
            for (int i = 0; i < count; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            float gain = peak > 0f ? 0.5f / peak : 1f; // kvadratni talas je glasan, pa je nivo niži
            int fade = SampleRate / 200;
            for (int i = 0; i < count; i++)
            {
                float f = i > count - fade ? (float)(count - i) / fade : 1f;
                data[i] *= gain * f;
            }

            var clip = AudioClip.Create("FrogJumpArcade", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Arkadni "gulp + ding" kad se uhvati muva.</summary>
        public static AudioClip CreateCatchSound()
        {
            const float duration = 0.16f;
            int count = (int)(SampleRate * duration);
            var data = new float[count];
            double phase = 0;
            float lowpass = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float freq, amp;
                if (t < 0.06f)
                {
                    float u = t / 0.06f;                       // "gulp": 1000 -> 250 Hz
                    freq = 1000f * Mathf.Pow(0.25f, u);
                    amp = Mathf.Min(1f, t / 0.002f) * (1f - 0.5f * u);
                }
                else if (t > 0.07f)
                {
                    float u = (t - 0.07f) / 0.09f;             // "ding": 880 -> 1320 Hz
                    freq = u < 0.4f ? 880f : 1320f;
                    amp = Mathf.Pow(1f - u, 1.5f) * 0.8f;
                }
                else { freq = 0f; amp = 0f; }

                float s = 0f;
                if (amp > 0f)
                {
                    phase += freq / SampleRate;
                    float frac = (float)(phase - System.Math.Floor(phase));
                    s = (frac < 0.5f ? 1f : -1f) * amp;
                }
                lowpass += 0.45f * (s - lowpass);
                data[i] = lowpass * 0.45f;
            }
            int fade = SampleRate / 200;
            for (int i = count - fade; i < count; i++) data[i] *= (float)(count - i) / fade;

            var clip = AudioClip.Create("FlyCatch", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // "Krčanje" žabljeg kreketa: ton se pali/gasi ~38 puta u sekundi
        static float Rattle(float t)
        {
            float p = t * 38f;
            float frac = p - Mathf.Floor(p);
            return frac < 0.6f ? 1f : 0.15f;
        }

        public static AudioClip CreateFrogJump()
        {
            const float duration = 0.27f;
            int count = (int)(SampleRate * duration);
            var data = new float[count];
            var rng = new System.Random(1234);

            Svf wetNoise = default, croakFilter = default, clickFilter = default;
            double thwipPhase = 0, popPhase = 0, croakPhase = 0;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float s = 0f;

                // --- 1) Lepljivo "thwip": brzi pad tona + mokri šum + mekani "pop" ---
                if (t < 0.08f)
                {
                    float attack = Mathf.Min(1f, t / 0.002f);
                    float thwipFreq = 1400f * Mathf.Exp(-t / 0.012f) + 220f;
                    thwipPhase += 2.0 * Mathf.PI * thwipFreq / SampleRate;
                    s += 0.45f * Mathf.Sin((float)thwipPhase) * Mathf.Exp(-t / 0.018f) * attack;

                    float wet = wetNoise.BandPass(noise, 2200f - 12000f * t, 0.35f);
                    s += 0.5f * wet * Mathf.Exp(-t / 0.012f) * attack;

                    popPhase += 2.0 * Mathf.PI * 95.0 / SampleRate;
                    s += 0.35f * Mathf.Sin((float)popPhase) * Mathf.Exp(-t / 0.02f) * attack;
                }

                // --- 2) Kreketanje "rib" + "bit" ---
                s += Croak(t, 0.045f, 0.10f, 160f, 205f, 650f, 950f, noise, ref croakPhase, ref croakFilter);
                s += Croak(t, 0.165f, 0.10f, 215f, 165f, 950f, 750f, noise, ref croakPhase, ref croakFilter);

                // --- mali mokri "klik" između slogova (lepljivo "k") ---
                float tc = t - 0.150f;
                if (tc > 0f && tc < 0.02f)
                    s += 0.25f * clickFilter.BandPass(noise, 3200f, 0.5f) * Mathf.Exp(-tc / 0.004f);

                data[i] = s;
            }

            // Blaga saturacija, normalizacija i kratko utišavanje na kraju
            float peak = 0f;
            for (int i = 0; i < count; i++)
            {
                data[i] = (float)System.Math.Tanh(data[i] * 1.6f);
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }
            float gain = peak > 0f ? 0.85f / peak : 1f;
            int fade = SampleRate / 100;
            for (int i = 0; i < count; i++)
            {
                float f = i > count - fade ? (float)(count - i) / fade : 1f;
                data[i] *= gain * f;
            }

            var clip = AudioClip.Create("FrogJump", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Jedan slog kreketanja: hrapav "sawtooth" ton isprekidan brzim pulsevima (~55 Hz "rrr"),
        // provučen kroz rezonantni filter da zvuči "šupljije" i vlažnije.
        static float Croak(float t, float start, float length, float f0Start, float f0End,
                           float formantStart, float formantEnd, float noise,
                           ref double phase, ref Svf filter)
        {
            float u = (t - start) / length;
            if (u < 0f || u > 1f) return 0f;

            float env = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, u / 0.15f)) * Mathf.Pow(1f - u, 1.5f);
            float f0 = Mathf.Lerp(f0Start, f0End, u);
            phase += f0 / SampleRate;
            float frac = (float)(phase - System.Math.Floor(phase));
            float saw = 2f * frac - 1f;

            float pulse = 0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * 55f * (t - start));
            float gate = 0.3f + 0.7f * pulse * pulse * pulse * pulse;
            float source = (saw + 0.15f * noise) * gate;

            float formant = Mathf.Lerp(formantStart, formantEnd, u);
            float band = filter.BandPass(source, formant, 0.25f);
            float body = 0.55f * band + 0.35f * filter.Low;
            return body * env * 0.9f;
        }
    }
}
