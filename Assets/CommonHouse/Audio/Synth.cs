using System;

namespace CommonHouse.Audio
{
    /// <summary>
    /// Small, repeatable signal building blocks. Every sound in the game is made from these at run time,
    /// so the project carries no recordings. Samples are mono floats at <see cref="Rate"/>.
    /// </summary>
    public static class Synth
    {
        /// <summary>The usual rate of a PlayStation-era effect bank.</summary>
        public const int Rate = 22050;

        public static float[] Silence(float seconds) => new float[Math.Max(1, (int)(seconds * Rate))];

        /// <summary>White noise from a fixed seed.</summary>
        public static float[] Noise(float seconds, int seed)
        {
            var samples = Silence(seconds);
            var state = (uint)(seed * 747796405 + 2891336453);
            for (var i = 0; i < samples.Length; i++)
            {
                state ^= state << 13; state ^= state >> 17; state ^= state << 5;
                samples[i] = state / 2147483648f - 1f;
            }
            return samples;
        }

        /// <summary>A sum of partials, each a frequency ratio and a level.</summary>
        public static float[] Tone(float seconds, float frequency, params (float Ratio, float Level)[] partials)
        {
            var samples = Silence(seconds);
            if (partials.Length == 0) partials = new[] { (1f, 1f) };
            foreach (var (ratio, level) in partials)
            {
                var step = 2.0 * Math.PI * frequency * ratio / Rate;
                for (var i = 0; i < samples.Length; i++) samples[i] += level * (float)Math.Sin(step * i);
            }
            return samples;
        }

        public static float[] LowPass(float[] samples, float cutoff)
        {
            var a = 1f - (float)Math.Exp(-2.0 * Math.PI * cutoff / Rate);
            var y = 0f;
            for (var i = 0; i < samples.Length; i++) samples[i] = y += a * (samples[i] - y);
            return samples;
        }

        public static float[] HighPass(float[] samples, float cutoff)
        {
            var a = 1f - (float)Math.Exp(-2.0 * Math.PI * cutoff / Rate);
            var y = 0f;
            for (var i = 0; i < samples.Length; i++) { y += a * (samples[i] - y); samples[i] -= y; }
            return samples;
        }

        /// <summary>A resonant band around one frequency; higher <paramref name="q"/> rings longer.</summary>
        public static float[] Band(float[] samples, float frequency, float q)
        {
            var w = 2.0 * Math.PI * frequency / Rate;
            var alpha = Math.Sin(w) / (2.0 * q);
            double a0 = 1 + alpha, b0 = alpha / a0, b2 = -alpha / a0, a1 = -2 * Math.Cos(w) / a0, a2 = (1 - alpha) / a0;
            double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            for (var i = 0; i < samples.Length; i++)
            {
                double x = samples[i], y = b0 * x + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                samples[i] = (float)y;
            }
            return samples;
        }

        /// <summary>Linear attack, then an exponential fall with the given half-life.</summary>
        public static float[] Pluck(float[] samples, float attack, float halfLife)
        {
            var rise = Math.Max(1f, attack * Rate);
            for (var i = 0; i < samples.Length; i++)
                samples[i] *= i < rise ? i / rise : (float)Math.Pow(0.5, (i - rise) / (halfLife * Rate));
            return samples;
        }

        public static float[] Fade(float[] samples, float fadeIn, float fadeOut)
        {
            int first = (int)(fadeIn * Rate), last = (int)(fadeOut * Rate);
            for (var i = 0; i < first && i < samples.Length; i++) samples[i] *= i / (float)first;
            for (var i = 0; i < last && i < samples.Length; i++) samples[samples.Length - 1 - i] *= i / (float)last;
            return samples;
        }

        public static float[] Gain(float[] samples, float gain)
        {
            for (var i = 0; i < samples.Length; i++) samples[i] *= gain;
            return samples;
        }

        /// <summary>Mixes <paramref name="part"/> into <paramref name="into"/> from a start time; the overhang is dropped.</summary>
        public static float[] Mix(float[] into, float[] part, float at = 0f, float gain = 1f)
        {
            var offset = (int)(at * Rate);
            for (var i = 0; i < part.Length; i++)
            {
                var target = offset + i;
                if (target >= into.Length) break;
                if (target >= 0) into[target] += part[i] * gain;
            }
            return into;
        }

        /// <summary>Like <see cref="Mix"/>, but the overhang wraps to the start, for loops without a seam.</summary>
        public static float[] MixLoop(float[] into, float[] part, float at, float gain)
        {
            var offset = (int)(at * Rate);
            for (var i = 0; i < part.Length; i++) into[(offset + i) % into.Length] += part[i] * gain;
            return into;
        }

        /// <summary>A plucked string: a burst of noise in a short, averaging delay line.</summary>
        public static float[] String(float seconds, float frequency, float damping, int seed)
        {
            var samples = Silence(seconds);
            var line = LowPass(Noise(1f / frequency, seed), 3200f);
            var index = 0;
            for (var i = 0; i < samples.Length; i++)
            {
                var next = (index + 1) % line.Length;
                samples[i] = line[index];
                line[index] = (line[index] + line[next]) * 0.5f * damping;
                index = next;
            }
            return Fade(samples, 0.002f, Math.Min(0.05f, seconds / 4f));
        }

        /// <summary>Slow speed drift, as from a worn tape or an off-centre record.</summary>
        public static float[] Wobble(float[] samples, float depthSeconds, float rate)
        {
            var result = new float[samples.Length];
            for (var i = 0; i < samples.Length; i++)
            {
                var at = i + depthSeconds * Rate * (1.0 + Math.Sin(2.0 * Math.PI * rate * i / Rate));
                var whole = (int)at;
                var part = (float)(at - whole);
                float a = samples[whole % samples.Length], b = samples[(whole + 1) % samples.Length];
                result[i] = a + (b - a) * part;
            }
            return result;
        }

        /// <summary>A small room: four damped echoes fed back into the sound. Loops keep their length.</summary>
        public static float[] Room(float[] samples, float amount, bool loop = false)
        {
            var wet = new float[samples.Length];
            foreach (var (delay, feedback) in new[] { (0.0297f, 0.72f), (0.0371f, 0.70f), (0.0411f, 0.68f), (0.0437f, 0.66f) })
            {
                var line = new float[(int)(delay * Rate)];
                var index = 0;
                var low = 0f;
                for (var pass = loop ? 0 : 1; pass < 2; pass++)
                    for (var i = 0; i < samples.Length; i++)
                    {
                        var output = line[index];
                        low += 0.45f * (output - low);
                        line[index] = samples[i] + low * feedback;
                        index = (index + 1) % line.Length;
                        if (pass == 1) wet[i] += output * 0.25f;
                    }
            }
            return Mix(samples, wet, 0f, amount);
        }

        /// <summary>Scales the loudest sample to the given level.</summary>
        public static float[] Level(float[] samples, float peak)
        {
            var most = 0f;
            foreach (var sample in samples) most = Math.Max(most, Math.Abs(sample));
            return most < 1e-6f ? samples : Gain(samples, peak / most);
        }

        /// <summary>Equal-tempered pitch from a MIDI note number.</summary>
        public static float Pitch(float note) => 440f * (float)Math.Pow(2.0, (note - 69f) / 12.0);
    }
}
