using UnityEngine;
using static CommonHouse.Editor.HouseExtras;
using static CommonHouse.Editor.HousePlaces;
using static CommonHouse.Editor.OfficeAssetKit;
using static CommonHouse.Editor.PlaceBuilder;

namespace CommonHouse.Editor
{
    /// <summary>What each decision leaves behind in the house, and the candles of the last few chapters.</summary>
    internal static class HouseTraces
    {
        private static readonly Color Sheet = new Color(0.88f, 0.86f, 0.76f), Pen = new Color(0.12f, 0.17f, 0.45f), RedPen = new Color(0.55f, 0.10f, 0.10f);

        public static void Build(PlaceBuilder p)
        {
            // Something on a wall, facing the way yaw points.
            void Paper(string outcome, float x, float y, float z, float yaw, float height, Color ink, Color paper, params string[] lines)
            {
                var sheet = p.Group("Trace: " + outcome, x, y, z, yaw);
                Plate(sheet, "trace-" + outcome.ToLowerInvariant(), lines, Vector3.zero, height, ink, paper, 0f);
                p.When(outcome, sheet);
            }
            Transform Thing(string outcome, float x, float y, float z, float yaw)
            {
                var thing = p.Group("Trace: " + outcome, x, y, z, yaw);
                return thing;
            }
            Transform Stand(string outcome, string prefab, float x, float y, float z, float yaw)
            {
                var thing = Thing(outcome, x, y, z, 0f);
                p.Prefab("SeasonOne", prefab, x, y, z, yaw).transform.SetParent(thing, true);
                return thing;
            }

            // 1. Jo has a chair beside the radio; or there is a rota for sitting up.
            p.When("MD-O01", Stand("MD-O01", "folding-chair", -7.0f, 0f, 1.75f, 330f));
            Paper("MD-O02", -12.4f, 1.6f, 3.86f, 180f, 0.42f, Pen, Sheet, "SITTING UP", "MIN", "JO", "MIN", "JO");
            // 2. Two mugs on the counter; or everybody's questions, on the back of a menu.
            var mugs = Thing("NR-O01", 3.36f, 1.19f, -14.86f, 0f);
            Mug(mugs, Vector3.zero, 1, 30f);
            Mug(mugs, new Vector3(0.14f, 0f, 0.03f), 4, 200f);
            p.When("NR-O01", mugs);
            Paper("NR-O02", 4.86f, 1.6f, 2.2f, 270f, 0.44f, Pen, Sheet, "124 DAYS", "WHO IS IT", "ASK NELL", "ASK IVO", "NOT AT TEA");
            // 3. A new rule about warnings; or the warning itself.
            Paper("SW-O01", -13.86f, 1.62f, -1.0f, 90f, 0.4f, RedPen, Sheet, "CHECKED?", "BY WHO?", "WHEN?");
            Paper("SW-O02", 2.62f, 1.62f, -7.86f, 0f, 0.3f, Bone, RedPen, "B IS NOT SAFE", "DO NOT DRINK B");
            // 4. The credit, read out; or written in.
            p.When("RR-O01", Stand("RR-O01", "station-card", -6.4f, 0.85f, -9.75f, 90f));
            var manual = Stand("RR-O02", "folder-open", 11.95f, 0.788f, 3.12f, 172f);
            Plate(manual, "credit", new[] { "INTERFACE BY DEV", "RECOVERY ROUTINE", "BY LATCHKEY" }, new Vector3(-0.02f, 0.03f, 0f), 0.09f, Pen, Sheet, 0f);
            manual.GetChild(1).localRotation = Quaternion.Euler(-90f, 172f, 0f);
            p.When("RR-O02", manual);
            // 5. Please don't; or a tape that nobody will play again.
            Paper("PA-O01", -8.9f, 1.62f, 3.86f, 180f, 0.3f, RedPen, Sheet, "PLEASE DO NOT", "PASS IT ON");
            var tin = Thing("PA-O02", -7.35f, 0.788f, 3.45f, 0f);
            Round(tin, "Tin", new Vector3(0f, 0.045f, 0f), 0.16f, 0.09f, Surface("tin-metal", new Color(0.52f, 0.50f, 0.44f)), Quaternion.identity);
            Round(tin, "Burnt tape", new Vector3(0f, 0.092f, 0f), 0.14f, 0.004f, Surface("ash-cloth", new Color(0.05f, 0.045f, 0.045f), true), Quaternion.identity);
            p.Box(tin, "Half a cassette", 0.01f, 0.10f, 0f, 0.075f, 0.012f, 0.05f, Surface("ash-shell", new Color(0.09f, 0.08f, 0.08f)), false, 24f);
            p.When("PA-O02", tin);
            // 6. The show, on the air or in the room.
            Paper("SB-O01", -7.3f, 1.62f, -15.84f, 0f, 0.62f, new Color(0.92f, 0.86f, 0.62f), new Color(0.40f, 0.12f, 0.22f), "SIDE B", "KIT AND SOL", "MUSIC CHANNEL", "11 P.M.");
            Paper("SB-O02", -7.3f, 1.62f, -15.84f, 0f, 0.62f, new Color(0.92f, 0.86f, 0.62f), new Color(0.12f, 0.27f, 0.32f), "SIDE B", "KIT AND SOL", "ONE NIGHT ONLY", "BRING A CUSHION");
            // 7. What is known, with the gap drawn in; and the ten words of hers that were for sharing.
            foreach (var outcome in new[] { "LS-O01", "LS-O02" })
            {
                var drawing = Thing(outcome, -4.85f, 1.55f, -14.72f, 90f);
                Gap(p, drawing);
                if (outcome == "LS-O02") Plate(drawing, "her-words", new[] { "I CAME THROUGH", "WITHOUT A SCRATCH", "AND COULD NOT GET BACK" }, new Vector3(0f, -0.38f, 0.004f), 0.2f, Pen, Sheet, 0f);
                p.When(outcome, drawing);
            }
            // 8. Eleven minutes, on a card on the counter; or the page, stuck back.
            var card = Thing("HC-O01", 2.62f, 1.19f, -14.18f, 0f);
            Plate(card, "eleven-minutes", new[] { "ASK ME ABOUT IT", "I. MAREK" }, new Vector3(0f, 0.075f, 0f), 0.13f, Ink, Sheet, 0f);
            p.When("HC-O01", card);
            var page = Thing("HC-O02", 2.72f, 1.262f, -14.55f, 4f);
            p.Box(page, "Page", 0.06f, 0f, 0f, 0.17f, 0.003f, 0.25f, Surface("card-paper", new Color(0.84f, 0.80f, 0.66f)));
            foreach (var z in new[] { -0.09f, 0f, 0.09f }) p.Box(page, "Sticky tape", -0.025f, 0.003f, z, 0.05f, 0.002f, 0.022f, Surface("sticky-tape-shell", new Color(0.74f, 0.64f, 0.38f)));
            for (var i = 0; i < 7; i++) p.Box(page, "Line of writing", 0.065f, 0.002f, 0.09f - i * 0.027f, 0.12f - i % 3 * 0.02f, 0.001f, 0.004f, Surface("biro-ink", Pen));
            p.When("HC-O02", page);
            // 9. One rule, on its screen; or a tea towel over every telephone.
            var rule = Thing("DR-O01", -10.80f, 1.34f, -14.42f, 0f);
            Plate(rule, "one-rule", new[] { "ASK FIRST" }, Vector3.zero, 0.075f, RedPen, Sheet, -12f);
            p.When("DR-O01", rule);
            var towels = Thing("DR-O02", 0f, 0f, 0f, 0f);
            foreach (var (x, y, z, w, h, d) in new[] { (-4.79f, 1.46f, 1.62f, 0.13f, 0.34f, 0.34f), (-7.72f, 0.865f, 3.35f, 0.36f, 0.09f, 0.32f) })
            {
                p.Box(towels, "Tea towel", x, y, z, w, h, d, Patterned("tea-towel-cloth", Color.white, 16, 16, 5f, (a, b) => a % 8 < 2 || b % 8 < 2 ? new Color(0.62f, 0.22f, 0.20f) : new Color(0.80f, 0.78f, 0.70f)));
            }
            p.When("DR-O02", towels);
            // 10. An envelope each; or the letters on the kitchen wall.
            var envelopes = Thing("ND-O01", 0f, 0f, 0f, 0f);
            foreach (var (x, y, z, yaw) in new[] { (3.05f, 1.194f, -14.62f, 8f), (4.18f, 1.187f, 3.36f, -14f) })
            {
                p.Box(envelopes, "Envelope", x, y, z, 0.2f, 0.004f, 0.12f, Surface("envelope-paper", new Color(0.74f, 0.66f, 0.48f)), false, yaw);
                p.Box(envelopes, "Slit edge", x, y + 0.003f, z, 0.19f, 0.002f, 0.012f, Surface("card-paper", new Color(0.84f, 0.80f, 0.66f)), false, yaw);
            }
            p.When("ND-O01", envelopes);
            var letters = Thing("ND-O02", 4.87f, 1.75f, 1.0f, 270f);
            for (var i = 0; i < 2; i++)
            {
                p.Box(letters, "Letter", -0.17f + i * 0.3f, i * 0.03f, 0f, 0.24f, 0.34f, 0.004f, Surface("card-paper", new Color(0.84f, 0.80f, 0.66f)));
                for (var row = 0; row < 11; row++) p.Box(letters, "Line of writing", -0.17f + i * 0.3f - row % 4 * 0.008f, 0.13f + i * 0.03f - row * 0.025f, 0.003f, 0.19f - row % 4 * 0.016f, 0.005f, 0.002f, Surface("biro-ink", Pen));
                Ball(letters, "Pin", new Vector3(-0.17f + i * 0.3f, 0.155f + i * 0.03f, 0.006f), Vector3.one * 0.016f, Brass);
            }
            p.When("ND-O02", letters);
            // 11. North Steps, told to everybody; or one tick at a time.
            Paper("TM-O01", -4.85f, 2.18f, -14.72f, 90f, 0.2f, RedPen, Sheet, "NORTH STEPS HAD A MORNING", "ASK SABLE");
            Paper("TM-O02", -13.86f, 1.62f, -1.75f, 90f, 0.5f, Pen, Sheet, "TELL THEM", "ORCHARD", "MILL LOCK", "GARAGE", "BOXES", "TERRACE");
            // 12. The ledger comes to the kitchen table for the last time.
            var ledger = Stand("CC-END", "contact-ledger", 1.6f, 0.718f, 1.36f, 182f);
            p.When("CC-END", ledger);

            CandleLight(p);
        }

        /// <summary>Two circles, a line, and the place where the line isn't.</summary>
        private static void Gap(PlaceBuilder p, Transform sheet)
        {
            var ink = Surface("biro-ink", Pen);
            p.Box(sheet, "Sheet", 0f, 0f, 0f, 0.78f, 0.5f, 0.008f, Surface("card-paper", new Color(0.84f, 0.80f, 0.66f)));
            p.Box(sheet, "Line", 0.17f, 0.04f, 0.006f, 0.24f, 0.01f, 0.004f, ink);
            p.Box(sheet, "Line", -0.23f, 0.04f, 0.006f, 0.06f, 0.01f, 0.004f, ink);
            for (var pole = 0; pole < 7; pole++) p.Box(sheet, "Pole", 0.27f - pole * 0.034f, 0.075f, 0.006f, 0.006f, 0.08f, 0.004f, ink);
            foreach (var x in new[] { 0.32f, -0.3f })
                for (var i = 0; i < 12; i++)
                    p.Box(sheet, "Circle", x + Mathf.Cos(i * 0.524f) * 0.04f, 0.04f + Mathf.Sin(i * 0.524f) * 0.04f, 0.006f, 0.024f, 0.009f, 0.004f, ink).transform.localRotation = Quaternion.Euler(0f, 0f, i * 30f + 90f);
        }

        /// <summary>Everything off, to save the battery: jam jars, a storm lantern and the good candlestick.</summary>
        private static void CandleLight(PlaceBuilder p)
        {
            var candles = p.Group("Candlelight", 0f, 0f, 0f);
            var flame = new Color(1f, 0.62f, 0.30f);
            void Candle(float x, float y, float z, float lumens, float range, bool moving = false)
            {
                Round(candles, "Candle jar", new Vector3(x, y + 0.012f, z), 0.085f, 0.024f, Surface("jar-lid-metal", new Color(0.65f, 0.62f, 0.50f)), Quaternion.identity);
                Round(candles, "Candle", new Vector3(x, y + 0.055f, z), 0.045f, 0.085f, Surface("candle-wax", new Color(1.5f, 1.05f, 0.62f)), Quaternion.identity);
                Ball(candles, "Flame", new Vector3(x, y + 0.122f, z), new Vector3(0.014f, 0.036f, 0.014f), Surface("candle-flame-window", new Color(9f, 6f, 2.4f)));
                p.Lamp("Candle flame", x, y + 0.17f, z, lumens, range, flame, moving, true, candles);
            }
            Candle(0.15f, 0.76f, 1.45f, 330f, 7.5f, true);
            Candle(3.35f, 0.9f, 3.52f, 150f, 4.5f);
            Candle(-9.75f, 0.788f, 3.35f, 260f, 6.5f, true);
            Candle(-13.35f, 1.665f, 1.35f, 150f, 4.5f);
            Candle(0.1f, 0.58f, -12.1f, 260f, 7f, true);
            Candle(2.42f, 1.19f, -14.32f, 160f, 4.5f);
            Candle(-6.55f, 0.85f, -9.55f, 200f, 6f);
            Candle(-11.4f, 0.85f, -14.25f, 170f, 5f);
            Candle(12.2f, 0.788f, 3.2f, 210f, 6f);
            Candle(13.5f, 0.56f, -9.42f, 150f, 4.5f);
            Candle(11.1f, 1.33f, -14.8f, 140f, 5f);
            // In the corridor they stand on the floor, against the wall.
            foreach (var (x, z) in new[] { (-6.6f, -7.7f), (2.2f, -4.35f), (8.0f, -7.7f) }) Candle(x, 0.01f, z, 190f, 6f);
            p.When(Candles, candles);
            p.Air("CandleAir", profile =>
            {
                RealLook.Override<UnityEngine.Rendering.HighDefinition.Exposure>(profile, item => { item.mode.Override(UnityEngine.Rendering.HighDefinition.ExposureMode.Fixed); item.fixedExposure.Override(2.7f); });
                RealLook.Override<UnityEngine.Rendering.HighDefinition.IndirectLightingController>(profile, item => item.indirectDiffuseLightingMultiplier.Override(0.28f));
                RealLook.Override<UnityEngine.Rendering.HighDefinition.Vignette>(profile, item => { item.intensity.Override(0.3f); item.smoothness.Override(0.7f); });
            }, candles);
        }
    }
}
