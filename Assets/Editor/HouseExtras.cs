using System.Linq;
using CommonHouse.House;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using static CommonHouse.Editor.HousePlaces;
using static CommonHouse.Editor.OfficeAssetKit;
using static CommonHouse.Editor.PlaceBuilder;

namespace CommonHouse.Editor
{
    /// <summary>
    /// What the people have brought into the ground floor: the switchboard, the kitchen, the doors to the
    /// rest of the building. Outside: the step, the chalk, where the light stops, and the telephone box.
    /// </summary>
    internal static class HouseExtras
    {
        /// <summary>While nobody can pass the chalk.</summary>
        private const string Kept = "IN-S01 & !CC-END | IN-S01 & CC-O02";
        /// <summary>It is still night, in every ending but two.</summary>
        internal const string Night = "!CC-END | CC-O02", Morning = "CC-END & !CC-O02";
        /// <summary>From the evening they turn everything off to save the battery.</summary>
        internal const string Candles = "DR-S10 & !CC-END | DR-S10 & CC-O02";

        private const float Desk = 0.788f;
        private static Material Biro => Surface("biro-ink", new Color(0.12f, 0.17f, 0.45f));
        private static Material Chalk => Surface("chalk", new Color(0.86f, 0.86f, 0.80f));
        private static Material Crockery(int i) => Surface("crockery-shell-" + i % 6, new[]
        {
            new Color(0.80f, 0.78f, 0.70f), new Color(0.24f, 0.40f, 0.44f), new Color(0.62f, 0.28f, 0.22f), new Color(0.70f, 0.58f, 0.30f), new Color(0.36f, 0.45f, 0.32f), new Color(0.44f, 0.36f, 0.48f),
        }[i % 6]);

        // ---- Inside ---------------------------------------------------------------------------------

        public static void Inside(PlaceBuilder p)
        {
            Switchboard(p);
            RadioDesk(p);
            Corridor(p);
            Kitchen(p);
            Commons(p);
            QuietRoom(p);
            Workrooms(p);
        }

        /// <summary>The night desk's own board, brought down by six people and stood against the wall like a piano.</summary>
        private static void Switchboard(PlaceBuilder p)
        {
            var board = p.Group("Switchboard", -13.55f, 0f, 0.7f, 90f);
            var walnut = Wood("piano-walnut", new Color(0.27f, 0.15f, 0.08f));
            var shell = Surface("line-lamp-shell", new Color(0.44f, 0.38f, 0.28f));
            var glow = Surface("board-lamp", new Color(3.6f, 2.0f, 0.55f));
            var card = Surface("card-paper", new Color(0.84f, 0.80f, 0.66f));
            p.Box(board, "Board case", 0f, 0.38f, -0.03f, 1.9f, 0.76f, 0.46f, walnut, true);
            p.Box(board, "Key shelf", 0f, 0.785f, 0.17f, 1.9f, 0.05f, 0.5f, Wood("shelf-oak", new Color(0.42f, 0.27f, 0.15f)), true);
            p.Box(board, "Board back", 0f, 1.21f, -0.16f, 1.9f, 0.8f, 0.24f, walnut, true);
            p.Box(board, "Board top", 0f, 1.64f, -0.12f, 2.0f, 0.05f, 0.4f, walnut);
            foreach (var side in new[] { -0.92f, 0.92f }) p.Box(board, "Board cheek", side, 1.2f, 0.02f, 0.06f, 0.82f, 0.24f, walnut);
            p.Box(board, "Board panel", 0f, 1.22f, -0.034f, 1.78f, 0.7f, 0.014f, Surface("board-panel-shell", new Color(0.09f, 0.06f, 0.045f)));
            var lit = new GameObject[20];
            for (var i = 0; i < lit.Length; i++)
            {
                var x = 0.765f - i % 10 * 0.17f;
                var y = i < 10 ? 1.48f : 1.15f;
                Ball(board, "Board lamp glass", new Vector3(x, y, -0.022f), Vector3.one * 0.036f, shell);
                lit[i] = Ball(board, "Board lamp", new Vector3(x, y, -0.02f), Vector3.one * 0.040f, glow);
                Round(board, "Jack", new Vector3(x, y - 0.085f, -0.022f), 0.036f, 0.014f, Brass, Quaternion.Euler(90f, 0f, 0f));
                Round(board, "Jack hole", new Vector3(x, y - 0.085f, -0.018f), 0.015f, 0.014f, Steel, Quaternion.Euler(90f, 0f, 0f));
                Plate(board, "position-" + (i + 1), new[] { (i + 1).ToString() }, new Vector3(x, y + 0.055f, -0.024f), 0.034f, Ink, new Color(0.82f, 0.64f, 0.32f), 0f);
                if (i < 18) p.Box(board, "Line card", x, y - 0.15f, -0.024f, 0.13f, 0.042f, 0.006f, card);
            }
            board.gameObject.AddComponent<HouseBoard>().Configure(lit);
            for (var i = 0; i < 8; i++)
            {
                var x = 0.62f - i * 0.17f;
                Round(board, "Plug", new Vector3(x, 0.85f, 0.03f), 0.02f, 0.09f, Brass, Quaternion.identity);
                Round(board, "Plug sleeve", new Vector3(x, 0.822f, 0.03f), 0.03f, 0.04f, i % 2 == 0 ? Surface("cord-red-shell", new Color(0.45f, 0.09f, 0.07f)) : Steel, Quaternion.identity);
                p.Box(board, "Key", x, 0.82f, 0.2f, 0.018f, 0.04f, 0.018f, Steel);
            }
            // One ear, and a band mended with green wool.
            var headset = p.Group("Training headset", -12.98f, 0.812f, 0.12f, 30f);
            Round(headset, "Ear", new Vector3(0f, 0.02f, 0f), 0.08f, 0.035f, Steel, Quaternion.identity);
            for (var i = 0; i < 6; i++)
            {
                var piece = p.Box(headset, "Band", -0.06f - 0.055f * Mathf.Sin(i * 0.52f), 0.012f, 0.03f + i * 0.026f, 0.016f, 0.012f, 0.032f, i == 2 || i == 3 ? Surface("glove-fabric", new Color(0.17f, 0.36f, 0.20f)) : Steel);
                piece.transform.localRotation = Quaternion.Euler(0f, -40f + i * 16f, 0f);
            }
            p.Prop("painted_wooden_chair_02", -12.72f, 0f, 0.7f, West);
            p.Box("Cushion", -12.72f, 0.475f, 0.7f, 0.4f, 0.06f, 0.4f, Surface("sofa-cloth", new Color(0.46f, 0.26f, 0.32f), true));
            Plate(p.Root, "night-desk", new[] { "THE NIGHT DESK" }, new Vector3(-13.86f, 1.95f, 0.7f), 0.13f, Bone, new Color(0.12f, 0.27f, 0.21f), 90f);
        }

        private static void RadioDesk(PlaceBuilder p)
        {
            var ask = p.Group("Ask first", -10.62f, 0f, 3.13f);
            Plate(ask, "ask-first", new[] { "ASK FIRST" }, new Vector3(0f, Desk + 0.045f, 0f), 0.085f, new Color(0.45f, 0.10f, 0.10f), new Color(0.80f, 0.76f, 0.62f), 180f);
            // The answering machine, which nobody plugged in.
            var machine = p.Group("Answering machine", -7.72f, Desk, 3.35f, 180f);
            p.Box(machine, "Machine", 0f, 0.035f, 0f, 0.27f, 0.07f, 0.22f, Surface("machine-shell", new Color(0.20f, 0.19f, 0.18f)));
            p.Box(machine, "Cassette window", -0.04f, 0.072f, 0.02f, 0.11f, 0.006f, 0.07f, Surface("dead-lamp", new Color(0.10f, 0.10f, 0.11f)));
            for (var i = 0; i < 3; i++) p.Box(machine, "Machine key", 0.05f - i * 0.04f, 0.074f, 0.085f, 0.03f, 0.012f, 0.02f, Surface("keycaps", Ink));
            Ball(machine, "Message lamp glass", new Vector3(0.105f, 0.073f, 0.06f), Vector3.one * 0.016f, Surface("line-lamp-shell", new Color(0.44f, 0.38f, 0.28f)));
            var message = p.Group("Message lamp", -7.72f, Desk, 3.35f, 180f);
            Ball(message, "Message lamp lit", new Vector3(0.105f, 0.075f, 0.06f), Vector3.one * 0.022f, Surface("board-lamp", new Color(3.6f, 2.0f, 0.55f)));
            p.When("IN-S06 & !IN-S07", message);
            Mug(p.Root, new Vector3(-9.05f, Desk, 3.38f), 3, 40f);
            for (var i = 0; i < 5; i++)
                Round(p.Root, "Pencil", new Vector3(-9.05f + Mathf.Sin(i * 1.3f) * 0.018f, Desk + 0.1f, 3.38f + Mathf.Cos(i * 1.3f) * 0.018f), 0.008f, 0.15f, Surface(i % 2 == 0 ? "pencil-shell" : "biro-ink", i % 2 == 0 ? Yellow : Ink), Quaternion.Euler(6f * Mathf.Cos(i), 0f, 6f * Mathf.Sin(i)));
            // Sixty years of tapes, carried down three floors, for as long as they are wanted.
            var piles = p.Group("Tapes from the third floor", 0f, 0f, 0f);
            for (var i = 0; i < 9; i++)
            {
                var stack = p.Group("Pile of tapes", -13.0f + i * 0.36f + (i > 6 ? 3.6f : 0f), 0f, -3.62f + (i % 2) * 0.05f, i * 7f % 13f - 6f);
                stack.SetParent(piles, true);
                for (var k = 0; k < 3 + i * 5 % 4; k++)
                {
                    var box = p.Box(stack, "Tape box", 0f, 0.022f + k * 0.045f, 0f, 0.27f, 0.042f, 0.27f, Surface("archive-box", new Color(0.42f, 0.30f, 0.19f), true));
                    box.transform.localRotation = Quaternion.Euler(0f, (k * 31 + i * 17) % 15 - 7f, 0f);
                    p.Box(box.transform, "Label", 0f, 0f, 0.505f, 0.6f, 0.6f, 0.01f, Surface("tape-label", Bone));
                }
            }
            p.When("HC-END & !ND-S00", piles);
        }

        private static void Corridor(PlaceBuilder p)
        {
            var conversion = p.Root.parent.Find("OfficeConversion/OfficeConcourse");
            HouseSceneGenerator.Remove(conversion, "Closed upper-floor access");
            HouseSceneGenerator.Remove(conversion, "Sign: upper-access");
            var fire = Surface("fire-door-shell", new Color(0.29f, 0.33f, 0.30f));
            p.Door("Stairs door", 12.9f, 0f, -7.875f, 0f, fire, Steel, true);
            Plate(p.Root, "stairs-shut", new[] { "STAIRS", "KEEP SHUT" }, new Vector3(12.9f, 0.98f, -7.81f), 0.2f, Bone, new Color(0.12f, 0.27f, 0.21f), 0f);
            Letters(p.Root, "WHY", new Vector3(12.72f, 0.83f, -7.815f), 0.05f, Biro, 0f, 0.004f);
            p.Target("stairs-door", 12.9f, 1.05f, -7.78f, 1.0f, 2.1f, 0.14f);

            p.Door("Cellar door", -13.875f, 0f, -5.7f, 90f, Surface("cellar-door-shell", new Color(0.22f, 0.24f, 0.27f)), Steel);
            Plate(p.Root, "cable-chamber", new[] { "CABLE CHAMBER", "AUTHORISED STAFF", "NO NAKED LIGHTS" }, new Vector3(-13.82f, 1.5f, -5.7f), 0.26f, new Color(0.55f, 0.08f, 0.06f), Bone, 90f);
            p.Lamp("Cellar door light", -12.7f, 2.55f, -5.7f, 300f, 5f, Warm);
            p.Target("cellar-door", -13.78f, 1.05f, -5.7f, 1.0f, 2.1f, 0.14f, 90f);

            // The night desk, 1964: fourteen young women, and one who has seen somebody she knew.
            p.Box("Photograph frame", 4.6f, 1.6f, -4.142f, 0.78f, 0.60f, 0.03f, Oak);
            p.Box("Photograph", 4.6f, 1.6f, -4.16f, 0.70f, 0.52f, 0.012f, Picture("print-night-desk", "night-desk-1964"), false, 180f);
            p.Target("photo", 4.6f, 1.6f, -4.18f, 0.8f, 0.62f, 0.08f, 180f);

            // The noticeboard, whose two notices about one glove have been up for months.
            var board = p.Root.parent.Find("OfficeConversion/OfficeConcourse/Shared notice wall");
            HouseSceneGenerator.Remove(board, "Sign: notice");
            Plate(board, "notice-lost", new[] { "LOST", "ONE GLOVE, LEFT", "GREEN" }, new Vector3(0.3f, 0.26f, 0.03f), 0.26f, Ink, new Color(0.86f, 0.84f, 0.74f), 0f);
            Plate(board, "notice-found", new[] { "FOUND", "ONE GLOVE", "ASK REN" }, new Vector3(-0.33f, 0.24f, 0.034f), 0.3f, new Color(0.12f, 0.17f, 0.45f), new Color(0.90f, 0.86f, 0.56f), 0f);
            Plate(board, "notice-cook", new[] { "ANYONE CAN COOK", "ANYONE CAN STOP", "COOKING" }, new Vector3(0.08f, -0.24f, 0.03f), 0.33f, new Color(0.55f, 0.10f, 0.10f), Bone, 0f);
            Ball(board, "Drawing pin", new Vector3(0.0f, 0.36f, 0.045f), Vector3.one * 0.022f, Surface("cord-red-shell", new Color(0.45f, 0.09f, 0.07f)));
        }

        private static void Kitchen(PlaceBuilder p)
        {
            var enamel = Surface("enamel-shell", new Color(0.78f, 0.77f, 0.70f));
            // The sink, and the window over it.
            p.Box("Sink unit", 2.55f, 0.43f, 3.56f, 1.9f, 0.86f, 0.6f, Wood("sink-boards", new Color(0.36f, 0.44f, 0.38f)), true);
            foreach (var x in new[] { 1.92f, 2.55f, 3.18f }) p.Box("Sink door", x, 0.42f, 3.25f, 0.58f, 0.7f, 0.02f, Surface("sink-door-shell", new Color(0.44f, 0.52f, 0.45f)));
            p.Box("Draining board", 2.55f, 0.88f, 3.56f, 1.94f, 0.04f, 0.64f, enamel);
            p.Box("Basin", 2.35f, 0.892f, 3.54f, 0.52f, 0.03f, 0.4f, Surface("basin-steel", new Color(0.30f, 0.32f, 0.33f)));
            Run(p.Root, "Tap", 0.028f, Surface("tap-metal", Bone), new Vector3(2.35f, 0.9f, 3.8f), new Vector3(2.35f, 1.13f, 3.8f), new Vector3(2.35f, 1.16f, 3.72f), new Vector3(2.35f, 1.10f, 3.62f));
            for (var i = 0; i < 7; i++) p.Box("Groove", 2.75f + i * 0.055f, 0.903f, 3.56f, 0.012f, 0.008f, 0.46f, Surface("crockery-shell-0", new Color(0.80f, 0.78f, 0.70f)));
            for (var i = 0; i < 5; i++)
                Round(p.Root, "Plate in the rack", new Vector3(2.78f + i * 0.055f, 1.01f, 3.62f), 0.2f, 0.012f, Crockery(i < 4 ? 0 : 2), Quaternion.Euler(0f, 0f, 82f));
            p.Box("Bread board", 1.86f, 0.91f, 3.5f, 0.34f, 0.02f, 0.24f, Oak);
            p.Box("Loaf", 1.88f, 0.975f, 3.5f, 0.22f, 0.11f, 0.12f, Surface("loaf-bark", new Color(0.52f, 0.33f, 0.16f), true));

            var frame = Surface("window-frame-shell", new Color(0.70f, 0.70f, 0.63f));
            p.Box("Window recess", 2.4f, 1.72f, 3.885f, 1.42f, 1.0f, 0.02f, Surface("dead-lamp", new Color(0.10f, 0.10f, 0.11f)));
            foreach (var x in new[] { 1.68f, 2.4f, 3.12f }) p.Box("Window frame", x, 1.72f, 3.86f, 0.06f, 1.06f, 0.07f, frame);
            foreach (var y in new[] { 1.2f, 1.95f, 2.24f }) p.Box("Window frame", 2.4f, y, 3.86f, 1.5f, 0.06f, 0.07f, frame);
            p.Box("Window sill", 2.4f, 1.16f, 3.80f, 1.56f, 0.04f, 0.2f, frame);
            var dark = p.Group("Night at the kitchen window", 0f, 0f, 0f);
            p.Box(dark, "Kitchen pane", 2.4f, 1.72f, 3.87f, 1.40f, 0.98f, 0.012f, Surface("terminal-black", new Color(0.012f, 0.014f, 0.022f)));
            p.When(Night, dark);

            // The number of days, which somebody corrects.
            foreach (var (condition, day) in new[] { ("!NR-S00", "124"), ("NR-S00 & !SW-S00", "125"), ("SW-S00 & !LS-S00", "127"), ("LS-S00 & !CC-END", "142") })
            {
                var number = p.Group("Day " + day, 0f, 0f, 0f);
                Letters(number, day, new Vector3(3.55f, 1.95f, 3.87f), 0.16f, Chalk, 180f, 0.006f);
                p.When(condition, number);
            }

            // Ten hooks, ten mugs, and one of them on the end by itself.
            p.Box("Hook rail", 4.18f, 1.72f, 3.86f, 1.24f, 0.07f, 0.03f, Oak);
            for (var i = 0; i < 10; i++)
            {
                var x = 3.63f + i * 0.108f + (i == 9 ? 0.06f : 0f);
                Round(p.Root, "Hook", new Vector3(x, 1.705f, 3.825f), 0.01f, 0.06f, Brass, Quaternion.Euler(90f, 0f, 0f));
                if (i < 9) Mug(p.Root, new Vector3(x, 1.60f, 3.81f), i, 80f + i * 11f);
            }
            Round(p.Root, "Saucer", new Vector3(4.62f, 1.19f, 3.42f), 0.15f, 0.012f, Crockery(3), Quaternion.identity);
            Mug(p.Root, new Vector3(4.62f, 1.195f, 3.42f), 5, 200f);
            p.Target("mugs", 4.15f, 1.62f, 3.78f, 1.3f, 0.34f, 0.2f, 180f);

            // The fridge has the rota on it.
            var fridge = p.Group("Fridge", -4.53f, 0f, 2.75f, 90f);
            p.Box(fridge, "Fridge body", 0f, 0.84f, 0f, 0.66f, 1.62f, 0.62f, Surface("fridge-shell", new Color(0.74f, 0.73f, 0.65f)), true);
            p.Box(fridge, "Fridge door", 0f, 1.02f, 0.325f, 0.64f, 1.2f, 0.03f, Surface("fridge-door-shell", new Color(0.80f, 0.79f, 0.71f)));
            p.Box(fridge, "Freezer door", 0f, 0.22f, 0.325f, 0.64f, 0.34f, 0.03f, Surface("fridge-door-shell", new Color(0.80f, 0.79f, 0.71f)));
            p.Box(fridge, "Fridge handle", 0.27f, 1.1f, 0.36f, 0.03f, 0.3f, 0.03f, Surface("tool-metal", Bone));
            Plate(fridge, "rota", new[] { "WASHING UP", "REN IVO", "JO MIN", "DEV KIT", "NELL" }, new Vector3(-0.03f, 1.16f, 0.345f), 0.5f, new Color(0.34f, 0.34f, 0.36f), new Color(0.88f, 0.86f, 0.76f), 0f);
            p.Box(fridge, "Pencil line under Jo", 0.105f, 1.115f, 0.353f, 0.09f, 0.008f, 0.004f, Surface("biro-ink", Ink));
            Round(fridge, "Rubber on a string", new Vector3(-0.23f, 0.88f, 0.35f), 0.03f, 0.05f, Surface("washing-1", Pink), Quaternion.identity);
            p.Target("rota", -4.16f, 1.15f, 2.75f, 0.6f, 0.62f, 0.1f, 90f);

            // Number nineteen cut a print out of this.
            p.Box("Missing lino", -3.75f, 0.003f, 2.2f, 0.42f, 0.006f, 0.42f, Boards("lino-boards", new Color(0.46f, 0.33f, 0.20f)));

            // A telephone on the wall.
            var phone = p.Group("Kitchen telephone", -4.89f, 1.45f, 1.62f, 90f);
            p.Box(phone, "Telephone", 0f, 0f, 0.05f, 0.2f, 0.24f, 0.1f, Surface("telephone-shell", new Color(0.52f, 0.47f, 0.36f)));
            Round(phone, "Dial", new Vector3(0f, -0.02f, 0.105f), 0.12f, 0.02f, Steel, Quaternion.Euler(90f, 0f, 0f));
            var hung = p.Group("Handset on its hook", -4.89f, 1.45f, 1.62f, 90f);
            p.Box(hung, "Handset", 0f, 0.145f, 0.07f, 0.23f, 0.045f, 0.05f, Surface("telephone-shell", new Color(0.52f, 0.47f, 0.36f)));
            foreach (var x in new[] { -0.1f, 0.1f }) p.Box(hung, "Handset end", x, 0.12f, 0.07f, 0.05f, 0.05f, 0.06f, Surface("telephone-shell", new Color(0.52f, 0.47f, 0.36f)));
            Hang(hung, "Cord", 0.014f, Steel, new Vector3(-0.1f, 0.1f, 0.06f), new Vector3(-0.05f, -0.12f, 0.05f), 0.24f);
            p.When("!MO-UP", hung);

            // It used to be a meeting room: the projector's bracket still hangs from the ceiling.
            p.Box("Projector bracket", -1.6f, 2.86f, 1.5f, 0.05f, 0.28f, 0.05f, Steel);
            p.Box("Projector plate", -1.6f, 2.72f, 1.5f, 0.34f, 0.02f, 0.24f, Steel);
            Round(p.Root, "Frying pan", new Vector3(-1.6f, 2.38f, 1.62f), 0.3f, 0.035f, Surface("pan-steel", new Color(0.09f, 0.09f, 0.10f)), Quaternion.Euler(86f, 0f, 0f));
            p.Box("Pan handle", -1.6f, 2.62f, 1.63f, 0.03f, 0.22f, 0.014f, Surface("pan-steel", new Color(0.09f, 0.09f, 0.10f)));

            // A shelf, with the wireless Jo listens to and never turns off.
            p.Box("Kitchen shelf", -0.9f, 1.52f, 3.76f, 1.7f, 0.04f, 0.26f, Oak);
            foreach (var x in new[] { -1.6f, -0.2f }) p.Box("Shelf bracket", x, 1.42f, 3.8f, 0.03f, 0.18f, 0.16f, Steel);
            p.Prop("boombox", -1.25f, 1.54f, 3.74f, South);
            var saucepan = Surface("saucepan-metal", new Color(0.55f, 0.56f, 0.55f));
            Round(p.Root, "Kit's saucepan", new Vector3(-0.62f, 1.61f, 3.74f), 0.19f, 0.13f, saucepan, Quaternion.identity);
            p.Box("Saucepan handle", -0.42f, 1.65f, 3.70f, 0.22f, 0.02f, 0.025f, Surface("tool-grip-1", Yellow), false, 12f);
            for (var i = 0; i < 4; i++)
            {
                var jar = new Vector3(-0.30f + i * 0.115f, 1.60f, 3.76f);
                Round(p.Root, "Jar", jar, 0.09f, 0.12f, Surface("jar-shell-" + i % 3, new[] { new Color(0.55f, 0.36f, 0.16f), new Color(0.66f, 0.60f, 0.42f), new Color(0.40f, 0.14f, 0.12f) }[i % 3]), Quaternion.identity);
                Round(p.Root, "Jar lid", jar + Vector3.up * 0.068f, 0.092f, 0.018f, Surface("jar-lid-metal", new Color(0.65f, 0.62f, 0.50f)), Quaternion.identity);
            }

            // Two tables, with a cloth over the place where they do not quite agree.
            p.Box("Second table", 1.62f, 0.695f, 1.5f, 1.0f, 0.04f, 0.86f, Wood("table-oak", new Color(0.45f, 0.29f, 0.16f)), true);
            foreach (var (x, z) in new[] { (1.2f, 1.15f), (2.04f, 1.15f), (1.2f, 1.85f), (2.04f, 1.85f) }) p.Box("Table leg", x, 0.34f, z, 0.06f, 0.68f, 0.06f, Oak);
            p.Target("kitchen-table", 0.55f, 0.82f, 1.5f, 3.0f, 0.2f, 0.95f);
            p.Prop("painted_wooden_chair_02", 2.42f, 0f, 1.5f, West);

            // The deputy regional director.
            var chair = p.Group("The bad chair, indoors", 0f, 0f, 0f);
            p.Prefab("SeasonOne", "folding-chair", -1.72f, 0f, 1.35f, 95f).transform.SetParent(chair, true);
            p.When("!MO-UP", chair);
            p.Target("bad-chair", -1.72f, 0.46f, 1.35f, 0.5f, 0.92f, 0.5f, 270f);
        }

        internal static void Mug(Transform parent, Vector3 at, int kind, float turn)
        {
            var mug = OfficeAssetKit.Group(parent, "Mug", at, turn);
            Round(mug, "Mug body", new Vector3(0f, 0.047f, 0f), 0.08f, 0.094f, Crockery(kind), Quaternion.identity);
            Round(mug, "Mug inside", new Vector3(0f, 0.0945f, 0f), 0.066f, 0.002f, Surface("dead-lamp", new Color(0.10f, 0.10f, 0.11f)), Quaternion.identity);
            foreach (var (x, y, w, h) in new[] { (0.053f, 0.072f, 0.03f, 0.012f), (0.053f, 0.024f, 0.03f, 0.012f), (0.066f, 0.048f, 0.012f, 0.06f) })
                Box(mug, "Mug handle", new Vector3(x, y, 0f), new Vector3(w, h, 0.012f), Crockery(kind));
        }

        private static void Commons(PlaceBuilder p)
        {
            // The counter: a log, a stack of bedding, and a bell nobody mentions.
            Ball(p.Root, "Counter bell", new Vector3(2.15f, 1.205f, -14.42f), new Vector3(0.1f, 0.07f, 0.1f), Brass);
            var cup = OfficeAssetKit.Group(p.Root, "Cup over the bell", new Vector3(2.15f, 1.30f, -14.42f));
            cup.localRotation = Quaternion.Euler(180f, 0f, 0f);
            Mug(cup, Vector3.zero, 1, 20f);
            p.Target("bell", 2.15f, 1.25f, -14.42f, 0.16f, 0.14f, 0.16f);
            p.Target("counter-log", 2.72f, 1.24f, -14.55f, 0.5f, 0.12f, 0.42f);
            for (var i = 0; i < 5; i++)
                p.Box("Bedding", 3.92f + i % 2 * 0.012f, 1.225f + i * 0.055f, -14.62f, 0.5f, 0.05f, 0.4f, Surface(new[] { "blanket", "linen", "bedding" }[i % 3], Bone, true), false, i * 2f - 3f);
            p.Box("Better pillow", 3.93f, 1.53f, -14.62f, 0.48f, 0.11f, 0.32f, Surface("linen", Bone, true), false, 6f);
            for (var i = 0; i < 6; i++) p.Box("Leaflets", 3.38f, 1.193f + i * 0.004f, -14.28f, 0.15f, 0.004f, 0.21f, Surface(i % 2 == 0 ? "leaflet-paper" : "leaflet-edge", i % 2 == 0 ? new Color(0.20f, 0.42f, 0.32f) : Bone), false, i * 4f - 10f);
            p.Prop("ArmChair_01", -3.95f, 0f, -8.85f, East + South * 1.2f);

            // MAKE ROOM, by number nineteen, over the old fire notice.
            var commons = p.Root.parent.Find("OfficeConversion/ReceptionCommons");
            HouseSceneGenerator.Remove(commons, "Sign: shared-print");
            Plate(p.Root, "fire-assembly", new[] { "IN CASE OF FIRE", "ASSEMBLE AT THE", "", "", "CAR PARK" }, new Vector3(-4.862f, 1.8f, -9.95f), 1.05f, new Color(0.42f, 0.10f, 0.09f), new Color(0.72f, 0.70f, 0.62f), 90f);
            Plate(p.Root, "make-room", new[] { "MAKE", "ROOM" }, new Vector3(-4.85f, 1.79f, -9.92f), 0.52f, new Color(0.80f, 0.77f, 0.66f), new Color(0.13f, 0.30f, 0.33f), 90f);
        }

        private static void QuietRoom(PlaceBuilder p)
        {
            foreach (var x in new[] { 11.72f, 12.44f }) Locker(p.Root, new Vector3(x, 0f, -11.5f), 180f);
            p.Prop("ClassicNightstand_01", 13.42f, 0f, -9.25f, West);
            p.Prop("alarm_clock_01", 13.36f, 0.55f, -9.05f, West);
            var kindness = p.Group("On the pillow", 12.3f, 0.66f, -9.33f, 25f);
            Round(kindness, "Torch", new Vector3(0f, 0.022f, 0f), 0.042f, 0.17f, Surface("torch-metal", new Color(0.35f, 0.36f, 0.35f)), Quaternion.Euler(0f, 0f, 90f));
            Round(kindness, "Torch head", new Vector3(0.1f, 0.026f, 0f), 0.056f, 0.045f, Surface("torch-metal", new Color(0.35f, 0.36f, 0.35f)), Quaternion.Euler(0f, 0f, 90f));
            Round(kindness, "Biscuit", new Vector3(-0.02f, 0.005f, 0.13f), 0.07f, 0.012f, Surface("loaf-bark", new Color(0.52f, 0.33f, 0.16f), true), Quaternion.identity);
            p.When("IN-S08 & !MD-S00", kindness);
        }

        private static void Workrooms(PlaceBuilder p)
        {
            // The tool board: one outline is empty.
            var paint = Surface("outline-paint", Bone);
            var gap = p.Group("Missing pliers", -10.32f, 1.72f, -15.553f);
            foreach (var (x, y, w, h) in new[] { (-0.05f, 0.05f, 0.012f, 0.24f), (0.05f, 0.05f, 0.012f, 0.24f), (0f, 0.17f, 0.11f, 0.012f), (-0.075f, -0.12f, 0.012f, 0.14f), (0.075f, -0.12f, 0.012f, 0.14f) }) p.Box(gap, "Outline", x, y, 0f, w, h, 0.006f, paint);
            Plate(p.Root, "who-you-are", new[] { "YOU KNOW", "WHO YOU ARE" }, new Vector3(-9.72f, 1.95f, -15.84f), 0.22f, new Color(0.55f, 0.10f, 0.10f), Bone, 0f);

            // Eleven pieces of a kettle, in order.
            for (var i = 0; i < 11; i++)
            {
                var at = new Vector3(-6.72f, 0.858f, -11.42f + i * 0.13f);
                if (i % 3 == 0) Round(p.Root, "Kettle piece", at + Vector3.up * 0.02f, 0.05f + i * 0.006f, 0.04f, Surface("tap-metal", Bone), Quaternion.identity);
                else p.Box("Kettle piece", at.x, at.y + 0.012f, at.z, 0.05f, 0.024f, 0.035f + i % 2 * 0.03f, i % 2 == 0 ? Steel : Surface("tap-metal", Bone), false, i * 23f);
            }

            // The meter, in chalk. It goes down.
            foreach (var (text, y) in new[] { ("49.2", 1.30f), ("49.1", 0.85f), ("49.0", 0.40f) }) Letters(p.Root, text, new Vector3(11.1f, y - 0.05f, -14.488f), 0.13f, Chalk, 0f, 0.006f);
            var arrow = p.Group("Encouraging arrow", 11.44f, 0.42f, -14.488f);
            p.Box(arrow, "Shaft", 0f, 0f, 0f, 0.012f, 0.16f, 0.006f, Chalk);
            foreach (var side in new[] { -1f, 1f }) p.Box(arrow, "Head", side * 0.022f, 0.06f, 0f, 0.012f, 0.07f, 0.006f, Chalk).transform.localRotation = Quaternion.Euler(0f, 0f, side * 40f);

            // The reading desk: two lamps, two stands, one chair.
            foreach (var x in new[] { 10.85f, 12.15f })
            {
                p.Prop("desk_lamp_arm_01", x, Desk, 3.52f, South);
                var stand = p.Box("Reading stand", x + (x < 11.5f ? 0.22f : -0.22f), Desk + 0.13f, 3.36f, 0.34f, 0.26f, 0.012f, Oak);
                stand.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            }
        }

        // ---- Outside --------------------------------------------------------------------------------

        /// <summary>How far from the front door the light has reached, and when a ring was drawn. A pace is 0.75 m.</summary>
        private static readonly (float Radius, string Date, string Drawn)[] Rings =
        {
            (9.0f, "30 OCT", null), (8.6f, "12 NOV", null), (8.2f, "27 NOV", null), (7.9f, "13 DEC", null), (7.6f, "2 JAN", null),
            (7.3f, "20 JAN", null), (7.0f, "8 FEB", null), (6.75f, "25 FEB", null), (6.0f, "14 MAR", "LS-S01"), (5.25f, "21 MAR", "ND-S08"),
        };
        private static readonly Vector2 FrontDoor = new Vector2(0f, -16f);
        private const float Ground = -0.22f;

        /// <summary>No sky, and so no light from one.</summary>
        internal static void NoSky(VolumeProfile profile) => RealLook.Override<GradientSky>(profile, item =>
        {
            item.top.Override(new Color(0.030f, 0.036f, 0.060f));
            item.middle.Override(new Color(0.008f, 0.009f, 0.014f));
            item.bottom.Override(new Color(0.004f, 0.004f, 0.006f));
        });

        /// <summary>The step, and as much of the ground as anybody can still see.</summary>
        public static void Outside(PlaceBuilder p, bool playable)
        {
            var grass = Surface("night-grass", new Color(0.17f, 0.24f, 0.20f), true);
            // The light does not fade. It stops, like a carpet, and it stops nearer than it did.
            foreach (var (radius, condition) in new[] { (5.4f, null), (6.2f, "!ND-S08 | " + Morning), (6.95f, "!LS-S01 | " + Morning) })
            {
                var disc = p.Group("Lit ground", FrontDoor.x, Ground - 0.05f - radius * 0.001f, FrontDoor.y);
                foreach (var turn in new[] { 0f, 9f }) Round(disc, "Ground", Vector3.zero, radius * 2f, 0.1f, grass, Quaternion.Euler(0f, turn, 0f));
                if (condition != null) p.When(condition, disc);
            }
            var paving = Surface("night-path", new Color(0.36f, 0.39f, 0.42f), true);
            p.Box("Front path", 0f, Ground, -23.4f, 1.5f, 0.05f, 5.2f, paving);
            var floor = p.Edge(0f, Ground - 0.1f, -27f, 9.8f, 0.2f, 13f);
            floor.name = "Unseen ground";

            foreach (var (radius, date, drawn) in Rings)
            {
                var ring = p.Group("Chalk ring " + date, 0f, 0f, 0f);
                var step = 0.28f / radius * Mathf.Rad2Deg;
                var count = 0;
                for (var angle = -86f; angle <= 86f; angle += step, count++)
                {
                    // Nobody's hand is that steady.
                    var wobble = radius + Mathf.Sin(angle * 0.21f + radius * 5f) * 0.035f;
                    var x = FrontDoor.x + Mathf.Sin(angle * Mathf.Deg2Rad) * wobble;
                    var z = FrontDoor.y - Mathf.Cos(angle * Mathf.Deg2Rad) * wobble;
                    if (Mathf.Abs(Mathf.Abs(x) - 4.6f) < 0.25f || z > -16.3f) continue;
                    p.Box(ring, "Chalk", x, Height(x, z), z, 0.265f, 0.006f, 0.032f + count % 3 * 0.006f, Chalk, false, -angle + count % 2 * 2f);
                }
                var side = Mathf.Repeat(radius * 10f, 2f) < 1f ? 1f : -1f;
                var at = new Vector2(side * (1.15f + radius * 0.06f), FrontDoor.y - radius + 0.2f);
                var writing = OfficeAssetKit.Group(ring, "Date", new Vector3(at.x, Height(at.x, at.y) + 0.002f, at.y));
                writing.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                Letters(writing, date, Vector3.zero, 0.13f, Chalk, 0f, 0.005f);
                if (drawn != null) p.When(drawn, ring);
            }
            PhoneBox(p, playable);
            if (!playable) return;

            // Past the edge there is nothing, not even weather.
            var dark = p.Group("The dark outside", 0f, 0f, 0f);
            p.AirIn("DarkOutside", new Vector3(0f, 2f, -26.4f), new Vector3(24f, 9f, 20f), 1f, profile => RealLook.Override<UnityEngine.Rendering.HighDefinition.Fog>(profile, item =>
            {
                item.colorMode.Override(FogColorMode.ConstantColor);
                item.color.Override(new Color(0.004f, 0.005f, 0.009f));
                item.meanFreePath.Override(24f);
                item.maximumHeight.Override(200f);
                item.albedo.Override(new Color(0.34f, 0.38f, 0.46f));
                item.globalLightProbeDimmer.Override(0f);
            }), dark);
            p.When(Night, dark);

            // Where feet can go. Until they knock, the path; afterwards nobody passes the step until there is a morning.
            foreach (var x in new[] { -4.9f, 4.9f }) p.Edge(x, 1.2f, -26.8f, 0.3f, 3.4f, 13f);
            p.Edge(0f, 1.2f, -33.2f, 10f, 3.4f, 0.3f);
            var way = p.Group("Unseen edges of the path", 0f, 0f, 0f);
            foreach (var side in new[] { -1f, 1f })
            {
                p.Edge(side * 1.0f, 1.2f, -23.4f, 0.3f, 3.4f, 5.6f).SetParent(way, true);
                p.Edge(side * 2.9f, 1.2f, -20.75f, 3.6f, 3.4f, 0.3f).SetParent(way, true);
            }
            p.When("!IN-S01", way);
            // The middle of this edge is where to look at the telephone box from.
            var stop = p.Group("Step edge", 0f, 0f, 0f);
            foreach (var side in new[] { -1f, 1f }) p.Edge(side * 2.9f, 1.5f, -20.6f, 4.2f, 3.4f, 0.25f).SetParent(stop, true);
            p.When(Kept, stop);
        }

        private static float Height(float x, float z)
            => Mathf.Abs(x) < 4.6f && z > -20.5f ? -0.017f : Mathf.Abs(x) < 3f && z > -21.05f ? -0.107f : Mathf.Abs(x) < 0.75f ? Ground + 0.028f : Ground + 0.003f;

        /// <summary>
        /// The telephone box at the end of the path. It is lit, with somebody ringing, until the player has been
        /// let in; from then on it has been derelict for months.
        /// </summary>
        private static void PhoneBox(PlaceBuilder p, bool playable)
        {
            const float z = -26.25f;
            var shell = Surface("kiosk-shell", new Color(0.05f, 0.19f, 0.12f));
            var kiosk = p.Group("Telephone box", 0f, Ground, z);
            p.Box(kiosk, "Kiosk floor", 0f, 0.03f, 0f, 1.08f, 0.1f, 1.08f, Concrete, true);
            foreach (var x in new[] { -0.5f, 0.5f })
            foreach (var y in new[] { -0.5f, 0.5f }) p.Box(kiosk, "Kiosk post", x, 1.18f, y, 0.09f, 2.24f, 0.09f, shell, true);
            p.Box(kiosk, "Kiosk head", 0f, 2.42f, 0f, 1.12f, 0.3f, 1.12f, shell);
            p.Box(kiosk, "Kiosk roof", 0f, 2.60f, 0f, 1.22f, 0.07f, 1.22f, shell);
            p.Box(kiosk, "Kiosk roof", 0f, 2.67f, 0f, 0.98f, 0.08f, 0.98f, shell);
            p.Box(kiosk, "Kiosk ceiling", 0f, 2.262f, 0f, 0.92f, 0.02f, 0.92f, Surface("kiosk-ceiling-shell", new Color(0.66f, 0.66f, 0.58f)));
            void Side(Transform side, bool broken)
            {
                p.Box(side, "Kiosk panel", 0f, 0.34f, 0f, 0.92f, 0.5f, 0.05f, shell);
                p.Box(side, "Kiosk rail", 0f, 2.2f, 0f, 0.92f, 0.12f, 0.05f, shell);
                foreach (var x in new[] { -0.155f, 0.155f }) p.Box(side, "Glazing bar", x, 1.36f, 0f, 0.022f, 1.6f, 0.03f, shell);
                foreach (var x in new[] { -0.44f, 0.44f }) p.Box(side, "Kiosk stile", x, 1.36f, 0f, 0.05f, 1.6f, 0.05f, shell);
                for (var i = 0; i < 6; i++) p.Box(side, "Glazing bar", 0f, 0.6f + i * 0.305f, 0f, 0.9f, 0.022f, 0.03f, shell);
                p.Later(() =>
                {
                    for (var column = 0; column < 3; column++)
                    for (var row = 0; row < 5; row++)
                    {
                        // The one that is out.
                        if (broken && column == 0 && row == 3) continue;
                        var pane = p.Box(side, "Kiosk pane", (column - 1) * 0.297f, 0.755f + row * 0.305f, 0f, 0.28f, 0.29f, 0.006f, RealLook.ClearGlass(new Color(0.62f, 0.72f, 0.70f, 0.10f)));
                        pane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                });
            }
            foreach (var yaw in new[] { 90f, 180f, 270f })
            {
                var side = OfficeAssetKit.Group(kiosk, "Kiosk side", Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.5f, yaw);
                Side(side, false);
                side.gameObject.AddComponent<BoxCollider>().center = Vector3.up * 1.2f;
                side.GetComponent<BoxCollider>().size = new Vector3(0.96f, 2.3f, 0.06f);
            }

            // The telephone itself is on the far side, so whoever answers it has the building behind them.
            var set = OfficeAssetKit.Group(kiosk, "Telephone in the box", new Vector3(0f, 0f, -0.44f));
            p.Box(set, "Back board", 0f, 1.3f, 0.02f, 0.62f, 1.2f, 0.03f, Surface("back-board-shell", new Color(0.10f, 0.11f, 0.12f)));
            p.Box(set, "Coin box", 0f, 1.14f, 0.12f, 0.34f, 0.42f, 0.2f, Surface("coin-box-metal", new Color(0.30f, 0.31f, 0.32f)));
            p.Box(set, "Coin box lip", 0f, 1.36f, 0.12f, 0.36f, 0.03f, 0.22f, Steel);
            Round(set, "Dial", new Vector3(0f, 1.20f, 0.225f), 0.17f, 0.02f, Surface("tap-metal", Bone), Quaternion.Euler(90f, 0f, 0f));
            Round(set, "Dial middle", new Vector3(0f, 1.20f, 0.232f), 0.075f, 0.02f, Steel, Quaternion.Euler(90f, 0f, 0f));
            for (var i = 0; i < 10; i++) Round(set, "Finger hole", new Vector3(Mathf.Sin(0.9f + i * 0.53f) * 0.062f, 1.20f + Mathf.Cos(0.9f + i * 0.53f) * 0.062f, 0.2345f), 0.022f, 0.006f, Surface("dead-lamp", new Color(0.10f, 0.10f, 0.11f)), Quaternion.Euler(90f, 0f, 0f));
            p.Box(set, "Cradle", 0f, 1.40f, 0.13f, 0.1f, 0.05f, 0.08f, Steel);
            p.Box(set, "Handset", 0f, 1.455f, 0.14f, 0.25f, 0.04f, 0.045f, Steel);
            foreach (var x in new[] { -0.115f, 0.115f }) Round(set, "Handset end", new Vector3(x, 1.43f, 0.145f), 0.062f, 0.05f, Steel, Quaternion.identity);
            // It hangs down as far as your elbow and stops.
            Hang(set, "Cord", 0.013f, Steel, new Vector3(0.115f, 1.41f, 0.15f), new Vector3(0.24f, 1.03f, 0.2f), 0.05f, 5);
            p.Box(set, "Notice", 0f, 1.72f, 0.045f, 0.5f, 0.2f, 0.01f, Surface("kiosk-notice", new Color(0.36f, 0.36f, 0.30f)));
            Plate(set, "vale-telephones", new[] { "THE VALE TELEPHONE CO.", "LIFT RECEIVER", "SPEAK CLEARLY" }, new Vector3(0f, 1.72f, 0.052f), 0.17f, new Color(0.03f, 0.12f, 0.07f), new Color(0.36f, 0.36f, 0.30f), 0f);
            p.Box(set, "Shelf", 0f, 0.90f, 0.14f, 0.8f, 0.03f, 0.26f, shell);

            var ringing = p.Group("Telephone box, lit", 0f, Ground, z);
            var derelict = p.Group("Telephone box, dark", 0f, Ground, z);
            for (var i = 0; i < 4; i++)
            {
                var yaw = i * 90f;
                var at = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.566f + Vector3.up * 2.42f;
                Plate(ringing, "telephone-lit", new[] { "TELEPHONE" }, at, 0.19f, new Color(0.03f, 0.10f, 0.06f), new Color(1f, 0.97f, 0.80f), yaw, 1.5f);
                Plate(derelict, "telephone-dark", new[] { "TELEPHONE" }, at, 0.19f, new Color(0.03f, 0.10f, 0.06f), new Color(0.42f, 0.42f, 0.35f), yaw);
            }
            p.Box(ringing, "Kiosk light", 0f, 2.245f, 0f, 0.3f, 0.02f, 0.3f, Surface("kiosk-light", new Color(4.2f, 4.1f, 3.2f)));
            p.Lamp("Kiosk lamp", 0f, 2.12f, 0.05f, 520f, 7f, new Color(0.96f, 1f, 0.84f), false, true, ringing);
            var open = OfficeAssetKit.Group(ringing, "Kiosk door, open", new Vector3(0.47f, 0f, 0.5f));
            open.localRotation = Quaternion.Euler(0f, 104f, 0f);
            Side(OfficeAssetKit.Group(open, "Kiosk side", new Vector3(-0.47f, 0f, 0f)), false);
            Side(OfficeAssetKit.Group(derelict, "Kiosk side", new Vector3(0f, 0f, 0.5f)), true);

            // Something has been growing up the inside.
            var stem = Surface("bindweed-stem-bark", new Color(0.20f, 0.26f, 0.12f));
            var leaf = Surface("bindweed-leaves", new Color(0.20f, 0.36f, 0.14f));
            var flowers = p.Group("Bindweed in flower", 0f, Ground, z);
            for (var vine = 0; vine < 9; vine++)
            {
                var outside = vine % 3 == 0 ? 0.56f : 0.45f;
                var turn = vine * 47f;
                var from = -0.42f + vine * 37 % 90 / 100f;
                var points = Enumerable.Range(0, 9).Select(i =>
                {
                    var side = Quaternion.Euler(0f, Mathf.Round(turn / 90f) * 90f, 0f);
                    return side * new Vector3(Mathf.Clamp(from + Mathf.Sin(i * 0.9f + vine) * 0.13f, -0.46f, 0.46f), 0.08f + i * (0.19f + vine % 4 * 0.025f), outside);
                }).ToArray();
                Run(derelict, "Bindweed", 0.012f, stem, points);
                for (var i = 1; i < points.Length; i++)
                    for (var k = 0; k < 2; k++)
                    {
                        var blade = p.Box(derelict, "Bindweed leaf", points[i].x + (k - 0.5f) * 0.09f, points[i].y + k * 0.07f, points[i].z, 0.085f, 0.1f, 0.006f, leaf);
                        blade.transform.localRotation = Quaternion.Euler(20f + i * 13f, turn + k * 140f + i * 31f, 45f);
                        if ((i + vine) % 4 == 0 && k == 0 && outside > 0.5f) Ball(flowers, "Bindweed flower", points[i] + points[i].normalized * 0.04f, new Vector3(0.075f, 0.075f, 0.05f), Surface("bindweed-flower", new Color(0.92f, 0.90f, 0.88f)));
                    }
            }
            p.When("!IN-S01", ringing);
            p.When("IN-S01", derelict);
            p.When(Morning, flowers);

            if (!playable) return;
            // Up close it is the telephone; from the step it is the whole box, seen past the chalk.
            var target = p.Target("phonebox", 0f, Ground + 1.3f, z - 0.3f, 0.5f, 0.75f, 0.26f);
            var whole = OfficeAssetKit.Group(target, "The whole box", new Vector3(0f, 0f, 0.3f));
            whole.gameObject.AddComponent<BoxCollider>().size = new Vector3(1.14f, 2.6f, 1.14f);
            p.Switch("IN-S01", whole.gameObject);
            var glance = OfficeAssetKit.Group(target, "A look from the step", new Vector3(0f, 0.2f, -20.6f - z + 0.3f));
            glance.gameObject.AddComponent<BoxCollider>().size = new Vector3(1.6f, 3.4f, 0.25f);
            p.Switch(Kept, glance.gameObject);
        }
    }
}
