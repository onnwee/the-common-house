using System;
using System.Collections.Generic;
using static CommonHouse.Audio.Synth;

namespace CommonHouse.Audio
{
    /// <summary>Every sound by name. Cue names are the ones season content uses after "~".</summary>
    public static class SoundBank
    {
        private static readonly Dictionary<string, Func<float[]>> Recipes = new Dictionary<string, Func<float[]>>
        {
            // Cues named by season content.
            ["click"] = () => Click(1900f, 0.4f),
            ["key"] = () => Mix(Mix(Silence(0.5f), Click(1500f, 0.5f)), Click(1100f, 0.35f), 0.16f),
            ["dial"] = Dial,
            ["knock"] = () => { var s = Silence(1.1f); foreach (var at in new[] { 0f, 0.19f, 0.40f }) Mix(s, Knock((int)(at * 100) + 3), at); return Room(s, 0.4f); },
            ["door"] = Door,
            ["tune"] = Tune,
            ["tape"] = () => Mix(Fade(Gain(HighPass(Noise(2.4f, 21), 1400f), 0.10f), 0.15f, 0.7f), Click(900f, 0.5f)),
            ["scrape"] = Scrape,
            ["relay"] = () => Mix(Mix(Silence(0.4f), Click(2600f, 0.6f)), Click(1700f, 0.3f), 0.07f),
            ["tone"] = () => Fade(Gain(Tone(0.9f, 853f, (1f, 1f), (1.126f, 0.7f)), 0.25f), 0.01f, 0.03f),
            ["water"] = Water,
            ["paper"] = Paper,
            ["transmit"] = Transmit,
            ["printer"] = Printer,
            ["pan"] = () => Room(Pluck(Tone(1.8f, 612f, (1f, 1f), (2.41f, 0.6f), (3.87f, 0.4f), (5.6f, 0.2f)), 0.002f, 0.28f), 0.3f),
            ["song"] = () => Song(true),
            ["music"] = () => { var s = Song(false); Band(s, 1300f, 0.7f); return Fade(Mix(Level(s, 0.35f), Static(9f, 5), 0f, 0.35f), 0.8f, 1.5f); },
            ["unplug"] = () => Mix(Mix(Silence(0.5f), Click(700f, 0.7f)), Pluck(Band(Noise(0.2f, 9), 300f, 2f), 0.002f, 0.03f), 0.02f, 0.8f),
            ["stations"] = Stations,
            ["switchboard"] = Switchboard,
            ["radio"] = () => Mix(Fade(Static(1.6f, 14), 0.02f, 0.9f), Click(1300f, 0.4f)),
            ["plug"] = () => Mix(Mix(Mix(Silence(0.45f), Pluck(Band(Noise(0.12f, 12), 480f, 3f), 0.004f, 0.02f), 0f, 0.5f), Click(620f, 0.9f), 0.07f), Pluck(Tone(0.16f, 118f, (1f, 0.7f), (2.3f, 0.2f)), 0.002f, 0.022f), 0.07f),
            ["switch"] = () => Mix(Mix(Mix(Silence(1.5f), Click(1000f, 0.7f)), Pluck(Tone(0.3f, 74f, (1f, 0.9f)), 0.003f, 0.05f), 0.03f), Fade(Tone(1.4f, 100f, (1f, 0.16f), (2f, 0.08f), (3f, 0.05f)), 0.25f, 0.6f), 0.08f),
            ["ring-once"] = () => Room(Bell(Silence(2.6f), 0f), 0.7f),
            ["ring"] = () => Room(Bell(Bell(Silence(5.2f), 0f), 2.4f), 0.7f),
            ["clock"] = Clock,
            ["hold"] = Hold,
            ["pump"] = Pump,
            ["power"] = Power,
            ["fire"] = Fire,
            // Interface.
            ["ui-move"] = () => Pluck(Tone(0.05f, 660f, (1f, 0.5f)), 0.002f, 0.012f),
            ["ui-accept"] = () => Mix(Pluck(Tone(0.18f, 520f, (1f, 0.6f), (2f, 0.15f)), 0.002f, 0.03f), Pluck(Tone(0.14f, 780f, (1f, 0.5f)), 0.002f, 0.03f), 0.045f),
            ["ui-back"] = () => Pluck(Tone(0.14f, 390f, (1f, 0.6f), (2f, 0.1f)), 0.002f, 0.03f),
            ["ui-keep"] = () => Mix(Mix(Pluck(Tone(0.9f, Pitch(69), (1f, 0.5f), (2f, 0.12f)), 0.004f, 0.12f), Pluck(Tone(0.8f, Pitch(76), (1f, 0.5f), (2f, 0.1f)), 0.004f, 0.12f), 0.09f), Pluck(Tone(0.7f, Pitch(81), (1f, 0.4f)), 0.004f, 0.12f), 0.18f),
            ["step-soft"] = () => Pluck(LowPass(Noise(0.14f, 31), 420f), 0.006f, 0.022f),
            ["step-hard"] = () => Mix(Pluck(LowPass(Noise(0.14f, 33), 900f), 0.003f, 0.016f), Pluck(Band(Noise(0.05f, 34), 2200f, 1.2f), 0.001f, 0.007f), 0f, 0.5f),
            // Loops.
            ["loop-room"] = () => Mix(Loop(LowPass(LowPass(Noise(7f, 41), 170f), 170f), 1f), Tone(6f, 50f, (1f, 0.010f), (2f, 0.008f), (3f, 0.004f))),
            ["loop-radio"] = () => Loop(Mix(Static(9f, 43), Whistle(9f), 0f, 0.5f), 1f),
            ["loop-racks"] = () => Mix(Loop(Band(Noise(5f, 45), 420f, 0.8f), 1f), Tone(4f, 100f, (1f, 0.05f), (2.5f, 0.03f), (4f, 0.02f))),
            ["loop-outside"] = Wind,
            ["loop-morning"] = Birds,
            // Whole cycles of both notes fit in four seconds, so the loop has no seam.
            ["loop-tone"] = () => Tone(4f, 853f, (1f, 1f), (960f / 853f, 0.7f)),
            ["loop-title"] = Title,
        };

        // Loudest sample of each kind of sound; anything not listed sits at 0.5.
        private static readonly Dictionary<string, float> Peaks = new Dictionary<string, float>
        {
            ["ui-move"] = 0.12f, ["ui-accept"] = 0.25f, ["ui-back"] = 0.2f, ["ui-keep"] = 0.35f,
            ["step-soft"] = 0.4f, ["step-hard"] = 0.35f, ["tone"] = 0.22f, ["click"] = 0.35f, ["key"] = 0.4f, ["relay"] = 0.35f,
            ["plug"] = 0.45f, ["clock"] = 0.35f, ["hold"] = 0.3f,
            ["loop-tone"] = 0.22f, ["loop-morning"] = 0.3f,
            ["loop-room"] = 0.10f, ["loop-radio"] = 0.3f, ["loop-racks"] = 0.35f, ["loop-outside"] = 0.35f, ["loop-title"] = 0.6f,
        };

        public static IEnumerable<string> Names => Recipes.Keys;
        public static bool Has(string name) => Recipes.ContainsKey(name);
        public static float[] Render(string name) => Level(Recipes[name](), Peaks.TryGetValue(name, out var peak) ? peak : 0.5f);

        /// <summary>One syllable of a voice heard as a tone, not words: pitch and colour differ by speaker.</summary>
        public static float[] Syllable(float pitch, float colour)
        {
            var samples = Tone(0.075f, pitch, (1f, 0.8f), (2f, 0.45f), (3f, 0.25f), (4f, 0.12f));
            Mix(samples, Band(Noise(0.075f, (int)pitch), 600f + 900f * colour, 1.5f), 0f, 0.12f);
            LowPass(samples, 700f + 1100f * colour);
            return Level(Fade(samples, 0.012f, 0.045f), 0.28f);
        }

        private static float[] Click(float frequency, float level)
            => Gain(Level(Pluck(Mix(Band(Noise(0.09f, (int)frequency), frequency, 1.4f), Tone(0.09f, frequency / 6f, (1f, 0.15f))), 0.001f, 0.007f), 1f), level);

        private static float[] Knock(int seed)
            => Mix(Pluck(Tone(0.25f, 170f, (1f, 0.8f), (1.9f, 0.4f)), 0.002f, 0.025f), Pluck(Band(Noise(0.1f, seed), 900f, 1f), 0.001f, 0.01f), 0f, 0.8f);

        private static float[] Dial()
        {
            var samples = Silence(2.2f);
            Mix(samples, Click(1000f, 0.6f));
            Mix(samples, Fade(Tone(1.0f, 350f, (1f, 0.18f), (1.257f, 0.18f)), 0.01f, 0.01f), 0.12f);
            Mix(samples, Fade(Gain(HighPass(Noise(1.0f, 17), 1500f), 0.10f), 0.05f, 0.4f), 1.15f);
            return Mix(samples, Click(900f, 0.4f), 1.12f);
        }

        private static float[] Door()
        {
            var samples = Silence(1.7f);
            Mix(samples, Click(1200f, 0.6f));
            Mix(samples, Click(800f, 0.7f), 0.11f);
            // Hinge: a slow, creaking ratchet that rises in pitch.
            for (var i = 0; i < 26; i++) Mix(samples, Pluck(Band(Noise(0.05f, 60 + i), 420f + i * 14f, 6f), 0.001f, 0.012f), 0.35f + i * 0.026f, 0.5f);
            Mix(samples, Knock(7), 1.25f, 0.7f);
            return Room(samples, 0.4f);
        }

        internal static float[] Static(float seconds, int seed)
        {
            var hiss = HighPass(LowPass(Noise(seconds, seed), 3800f), 300f);
            var swell = LowPass(Noise(seconds, seed + 1), 3f);
            Level(swell, 1f);
            for (var i = 0; i < hiss.Length; i++) hiss[i] *= 0.4f + 0.35f * swell[i];
            var crackle = Noise(seconds, seed + 2);
            for (var i = 0; i < hiss.Length; i++) if (crackle[i] > 0.9993f) hiss[i] += 0.8f;
            return hiss;
        }

        private static float[] Whistle(float seconds)
        {
            var samples = Silence(seconds);
            var phase = 0.0;
            for (var i = 0; i < samples.Length; i++)
            {
                var t = i / (float)Rate;
                phase += 2.0 * Math.PI * (900.0 + 500.0 * Math.Sin(t * 0.9) + 220.0 * Math.Sin(t * 2.3)) / Rate;
                samples[i] = 0.05f * (float)(Math.Sin(phase) * Math.Max(0.0, Math.Sin(t * 0.7)));
            }
            return samples;
        }

        private static float[] Tune()
        {
            var samples = Static(1.6f, 23);
            var phase = 0.0;
            for (var i = 0; i < samples.Length; i++)
            {
                var t = i / (float)samples.Length;
                phase += 2.0 * Math.PI * (2600.0 * Math.Pow(1.0 - t, 2) + 240.0 + 700.0 * Math.Sin(t * 9.0) * (1.0 - t)) / Rate;
                samples[i] = samples[i] * 0.7f + 0.22f * (float)Math.Sin(phase) * (1f - t);
            }
            return Fade(samples, 0.02f, 0.5f);
        }

        private static float[] Scrape()
        {
            var samples = Mix(Band(Noise(1.3f, 27), 1150f, 5f), Band(Noise(1.3f, 28), 2700f, 7f), 0f, 0.6f);
            for (var i = 0; i < samples.Length; i++)
            {
                var t = i / (float)Rate;
                samples[i] *= (0.55f + 0.45f * (float)Math.Sin(t * 2.0 * Math.PI * 23.0)) * (float)Math.Abs(Math.Sin(t * 3.4));
            }
            return Room(Fade(samples, 0.05f, 0.3f), 0.5f);
        }

        private static float[] Water()
        {
            var samples = Mix(Band(Noise(3f, 71), 520f, 0.7f), Band(Noise(3f, 72), 1700f, 0.9f), 0f, 0.4f);
            for (var i = 0; i < 40; i++) Mix(samples, Pluck(Tone(0.08f, 500f + i * 37 % 700, (1f, 0.25f)), 0.004f, 0.012f), 0.1f + i * 0.067f, 0.4f);
            return Fade(samples, 0.4f, 1.0f);
        }

        private static float[] Paper()
        {
            var samples = Silence(1.6f);
            for (var i = 0; i < 4; i++)
                Mix(samples, Fade(HighPass(Noise(0.22f + i % 2 * 0.1f, 80 + i), 1800f), 0.05f, 0.12f), i * 0.38f, i % 2 == 0 ? 0.8f : 0.5f);
            return samples;
        }

        private static float[] Transmit()
        {
            var samples = Silence(1.5f);
            Mix(samples, Click(1500f, 0.7f));
            Mix(samples, Fade(Tone(0.35f, 1000f, (1f, 0.25f)), 0.01f, 0.02f), 0.12f);
            return Mix(samples, Fade(Static(1.0f, 51), 0.05f, 0.6f), 0.45f, 0.4f);
        }

        private static float[] Printer()
        {
            var samples = Silence(1.9f);
            for (var line = 0; line < 3; line++)
            {
                for (var pin = 0; pin < 15; pin++)
                    if ((pin * 7 + line * 5) % 9 != 0) Mix(samples, Pluck(Band(Noise(0.03f, pin + line * 20), 2400f, 2.5f), 0.001f, 0.005f), line * 0.6f + pin * 0.03f);
                Mix(samples, Fade(Band(Noise(0.09f, 95 + line), 700f, 2f), 0.01f, 0.03f), line * 0.6f + 0.47f, 0.7f);
            }
            return Mix(samples, Fade(Tone(1.9f, 120f, (1f, 0.06f), (3f, 0.03f)), 0.02f, 0.05f));
        }

        private static float[] Stations()
        {
            var samples = Gain(Static(6f, 61), 0.35f);
            var pitches = new[] { 520f, 390f, 650f, 460f, 580f, 350f, 700f };
            for (var i = 0; i < pitches.Length; i++)
                for (var beat = 0; beat < 2 + i % 3; beat++)
                    Mix(samples, Fade(Band(Tone(0.12f, pitches[i], (1f, 0.5f), (2f, 0.3f)), pitches[i] * 1.5f, 1f), 0.01f, 0.04f), 0.3f + i * 0.72f + beat * 0.17f, 0.35f + 0.08f * i);
            return Fade(samples, 1f, 1.2f);
        }

        private static float[] Switchboard()
        {
            var samples = Silence(3.2f);
            for (var line = 0; line < 5; line++)
            {
                var bell = Tone(0.7f, 1050f + line * 143f, (1f, 0.5f), (2.7f, 0.2f));
                for (var i = 0; i < bell.Length; i++) bell[i] *= (float)Math.Abs(Math.Sin(i * Math.PI * 20.0 / Rate));
                Fade(bell, 0.01f, 0.25f);
                for (var ring = 0; ring < 3; ring++) Mix(samples, bell, line * 0.17f + ring * 1.05f, 0.5f);
            }
            return Fade(Room(samples, 0.4f), 0.01f, 0.4f);
        }

        /// <summary>One double ring of an old desk telephone: two gongs and a clapper.</summary>
        private static float[] Bell(float[] into, float at)
        {
            foreach (var burst in new[] { 0f, 0.6f })
                for (var stroke = 0; stroke < 10; stroke++)
                {
                    var gong = stroke % 2 == 0 ? 1180f : 1420f;
                    Mix(into, Pluck(Tone(0.5f, gong, (1f, 0.6f), (2.76f, 0.35f), (5.4f, 0.12f)), 0.001f, stroke == 9 ? 0.13f : 0.05f), at + burst + stroke * 0.04f, 0.5f);
                }
            return into;
        }

        /// <summary>Three ticks, then the minute hand going over.</summary>
        private static float[] Clock()
        {
            var samples = Silence(3.4f);
            for (var i = 0; i < 6; i++) if (i != 3) Mix(samples, Click(i % 2 == 0 ? 2300f : 1900f, 0.3f), i * 0.5f);
            Mix(samples, Click(700f, 0.9f), 1.46f);
            Mix(samples, Click(1500f, 0.6f), 1.52f);
            return Room(samples, 0.5f);
        }

        /// <summary>The waiting music: once round Side B's figure in eleven seconds, on a small organ down a bad line.</summary>
        private static float[] Hold()
        {
            const float note = 11f / 16f;
            var samples = Silence(11.6f);
            var figure = new[] { 62, 69, 74, 72, 69, 65, 67, 69, 58, 65, 70, 69, 65, 62, 64, 65 };
            for (var i = 0; i < 16; i++)
            {
                Mix(samples, Fade(Tone(note * 0.92f, Pitch(figure[i] + 12), (1f, 0.5f), (3f, 0.16f), (5f, 0.07f)), 0.02f, 0.12f), i * note);
                if (i % 4 == 0) Mix(samples, Fade(Tone(note * 3.6f, Pitch(new[] { 50, 53, 46, 53 }[i / 4]), (1f, 0.3f), (2f, 0.18f)), 0.05f, 0.4f), i * note);
            }
            samples = Wobble(samples, 0.0016f, 1.3f);
            HighPass(LowPass(samples, 2600f), 330f);
            return Fade(Mix(samples, Static(11.6f, 19), 0f, 0.05f), 0.02f, 0.3f);
        }

        /// <summary>A motor winding up from nothing, and three knocks and a gap under it.</summary>
        private static float[] Pump()
        {
            var samples = Silence(5.5f);
            var phase = 0.0;
            for (var i = 0; i < samples.Length; i++)
            {
                var t = i / (float)Rate;
                var speed = 1.0 - Math.Exp(-t * 0.9);
                phase += 2.0 * Math.PI * (18.0 + 92.0 * speed) / Rate;
                samples[i] = (float)(speed * (0.5 * Math.Sin(phase) + 0.3 * Math.Sin(phase * 2.0) + 0.2 * Math.Sin(phase * 5.0) + 0.1 * Math.Sin(phase * 9.0)));
            }
            Mix(samples, Fade(Band(Noise(5.5f, 53), 540f, 0.8f), 3f, 0.4f), 0f, 0.7f);
            for (var i = 0; i < 9; i++) Mix(samples, Knock(40 + i), 1.4f + i * 0.24f + i / 3 * 0.55f, 0.9f);
            return Fade(Room(samples, 0.35f), 0.05f, 0.7f);
        }

        /// <summary>The mains sagging and coming back: a hum that drops in pitch and level, then climbs.</summary>
        private static float[] Power()
        {
            var samples = Silence(3.2f);
            var phase = 0.0;
            for (var i = 0; i < samples.Length; i++)
            {
                var t = i / (double)Rate;
                var dip = Math.Exp(-Math.Pow((t - 1.4) / 0.55, 2));
                phase += 2.0 * Math.PI * (100.0 - 46.0 * dip) / Rate;
                samples[i] = (float)((0.35 + 0.65 * dip) * (0.6 * Math.Sin(phase) + 0.3 * Math.Sin(2.0 * phase) + 0.25 * Math.Sin(3.0 * phase) + 0.1 * Math.Sin(7.0 * phase)));
            }
            Mix(samples, Click(500f, 0.8f), 2.25f);
            return Fade(samples, 0.3f, 0.6f);
        }

        private static float[] Fire()
        {
            var samples = Fade(Gain(Band(Noise(3.6f, 57), 380f, 0.6f), 0.22f), 0.8f, 1f);
            var when = Noise(0.02f, 58);
            for (var i = 0; i < 90; i++)
                Mix(samples, Pluck(Band(Noise(0.03f, 300 + i), 1800f + 1500f * Math.Abs(when[i]), 1.8f), 0.001f, 0.004f), 0.2f + 3f * Math.Abs(when[i + 100]), 0.3f + 0.6f * Math.Abs(when[i + 200]));
            return samples;
        }

        /// <summary>A light wind and a hedge full of birds: a blackbird's phrases, and small ones answering.</summary>
        private static float[] Birds()
        {
            const float length = 24f;
            var samples = Silence(length);
            var chance = Noise(0.1f, 63);
            for (var phrase = 0; phrase < 9; phrase++)
            {
                var at = phrase * length / 9f + 0.8f * Math.Abs(chance[phrase]);
                for (var i = 0; i < 4 + phrase % 3; i++)
                {
                    float from = 1500f + 900f * Math.Abs(chance[phrase * 9 + i + 20]), to = from * (0.8f + 0.5f * Math.Abs(chance[phrase * 9 + i + 200]));
                    MixLoop(samples, Chirp(0.10f + 0.12f * Math.Abs(chance[phrase * 9 + i + 400]), from, to), at + i * 0.19f, 0.5f);
                }
            }
            for (var call = 0; call < 14; call++)
                for (var i = 0; i < 3 + call % 4; i++)
                    MixLoop(samples, Chirp(0.05f, 4300f - 300f * (call % 3), 3500f), call * length / 14f + 1.1f * Math.Abs(chance[call + 700]) + i * 0.11f, 0.14f);
            samples = Room(samples, 0.5f, true);
            var wind = Wind();
            for (var at = 0f; at < length; at += wind.Length / (float)Rate) MixLoop(samples, Fade((float[])wind.Clone(), 0.5f, 0.5f), at, 0.10f);
            return samples;
        }

        private static float[] Chirp(float seconds, float from, float to)
        {
            var samples = Silence(seconds);
            var phase = 0.0;
            for (var i = 0; i < samples.Length; i++)
            {
                phase += 2.0 * Math.PI * (from + (to - from) * i / samples.Length) / Rate;
                samples[i] = (float)Math.Sin(phase);
            }
            return Fade(samples, seconds * 0.3f, seconds * 0.5f);
        }

        /// <summary>Ten seconds by Kit and Sol: a guitar figure, a bass, and a borrowed drum machine.</summary>
        private static float[] Song(bool countedClicks)
        {
            const float beat = 60f / 104f;
            var samples = Silence(countedClicks ? 11.5f : 9f);
            var figure = new[] { 62, 69, 74, 72, 69, 65, 67, 69, 58, 65, 70, 69, 65, 62, 64, 65 };
            for (var i = 0; i < 28; i++) Mix(samples, String(0.9f, Pitch(figure[i % 16]), 0.994f, 100 + i), i * beat / 2f, i % 4 == 0 ? 0.9f : 0.6f);
            var bass = new[] { 38, 38, 45, 41, 34, 34, 41, 36 };
            for (var i = 0; i < 14; i++) Mix(samples, Pluck(Tone(0.6f, Pitch(bass[i % 8]), (1f, 0.8f), (2f, 0.3f)), 0.006f, 0.16f), i * beat, 0.55f);
            for (var i = 2; i < 14; i++)
            {
                if (i % 2 == 0) Mix(samples, Pluck(Tone(0.18f, 58f, (1f, 1f)), 0.002f, 0.035f), i * beat, 0.8f);
                else Mix(samples, Pluck(Band(Noise(0.16f, 130), 1700f, 0.8f), 0.001f, 0.03f), i * beat, 0.6f);
                Mix(samples, Pluck(HighPass(Noise(0.05f, 131), 5000f), 0.001f, 0.008f), (i + 0.5f) * beat, 0.3f);
            }
            if (countedClicks) for (var i = 0; i < 4; i++) Mix(samples, Click(2200f, 0.7f), 14 * beat + 0.35f + i * beat);
            return Room(LowPass(samples, 5200f), 0.25f);
        }

        /// <summary>Four slow chords and a wandering string figure, on a tape that is not quite steady.</summary>
        private static float[] Title()
        {
            const float bar = 3.75f;
            var samples = Silence(bar * 8f);
            var chords = new[]
            {
                new[] { 41, 53, 57, 60, 64 }, new[] { 41, 53, 57, 60, 64 }, new[] { 38, 53, 57, 60, 64 }, new[] { 38, 53, 57, 60, 65 },
                new[] { 34, 53, 58, 62, 65 }, new[] { 34, 53, 57, 62, 65 }, new[] { 36, 55, 58, 62, 65 }, new[] { 36, 52, 58, 60, 67 },
            };
            for (var step = 0; step < chords.Length; step++)
            {
                for (var voice = 0; voice < 5; voice++)
                    foreach (var detune in new[] { -0.06f, 0.05f })
                    {
                        var pad = Tone(bar + 2.2f, Pitch(chords[step][voice] + detune), (1f, 0.5f), (2f, voice == 0 ? 0.25f : 0.10f), (3f, 0.03f));
                        MixLoop(samples, Fade(pad, 1.6f, 2.1f), step * bar, voice == 0 ? 0.20f : 0.10f);
                    }
                var order = new[] { 1, 3, 4, 2, 3, 1 };
                for (var i = 0; i < 6; i++)
                    if ((step * 5 + i * 3) % 7 != 0)
                        MixLoop(samples, String(2.4f, Pitch(chords[step][order[(i + step) % 6]] + 12), 0.9975f, 200 + step * 10 + i), step * bar + i * bar / 6f, 0.95f);
            }
            MixLoop(samples, Gain(LowPass(HighPass(Noise(bar * 8f, 77), 900f), 4000f), 0.012f), 0f, 1f);
            // The drift completes whole cycles, so the loop has no seam.
            samples = Wobble(samples, 0.0011f, 12f / (bar * 8f));
            return Room(LowPass(samples, 4200f), 0.55f, true);
        }

        private static float[] Wind()
        {
            var samples = Mix(Band(Noise(9f, 47), 260f, 0.9f), Band(Noise(9f, 48), 610f, 1.6f), 0f, 0.35f);
            var swell = LowPass(LowPass(Noise(9f, 49), 0.6f), 0.6f);
            Level(swell, 1f);
            for (var i = 0; i < samples.Length; i++) samples[i] *= 0.55f + 0.45f * swell[i];
            return Loop(samples, 1f);
        }

        /// <summary>Folds the last part of a sound over its start, so that it repeats without a seam.</summary>
        private static float[] Loop(float[] samples, float overlap)
        {
            var fold = (int)(overlap * Rate);
            var result = new float[samples.Length - fold];
            Array.Copy(samples, result, result.Length);
            for (var i = 0; i < fold; i++)
            {
                var t = i / (float)fold;
                result[i] = samples[i] * (float)Math.Sqrt(t) + samples[result.Length + i] * (float)Math.Sqrt(1f - t);
            }
            return result;
        }
    }
}
