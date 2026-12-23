using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static CommonHouse.Editor.HousePlaces;
using static CommonHouse.Editor.OfficeAssetKit;
using static CommonHouse.Editor.PlaceBuilder;

namespace CommonHouse.Editor
{
    /// <summary>
    /// The recordings that can be walked into. Each holds only what its microphone or camera caught: where
    /// that ends the floor stops and it is black, and people are held in the middle of a word.
    /// </summary>
    internal static class HouseRecordings
    {
        private static Material Nothing => Surface("beyond", Color.black);

        public static IEnumerable<PlaceBuilder> Build(Transform root, int slot)
        {
            yield return Steps(root, slot++);
            yield return Pumps(root, slot++);
            yield return Bedroom(root, slot++);
            yield return Studio(root, slot++);
            yield return Poles(root, slot++);
            yield return Floor(root, slot++);
            yield return Heard(root, slot++);
            yield return Desk64(root, slot++);
            yield return Desk91(root, slot);
        }

        private static PlaceBuilder Recording(Transform root, int slot, string id, string title, Vector3 middle, Vector3 size, float dark = 9f)
        {
            var p = new PlaceBuilder(root, "rec-" + id, title, slot, middle, size);
            var reach = size / 2f + new Vector3(dark, dark, dark);
            foreach (var side in new[] { -1f, 1f })
            {
                p.Box("Nothing", middle.x + side * reach.x, middle.y, middle.z, 0.2f, reach.y * 2f, reach.z * 2f, Nothing);
                p.Box("Nothing", middle.x, middle.y + side * reach.y, middle.z, reach.x * 2f, 0.2f, reach.z * 2f, Nothing);
                p.Box("Nothing", middle.x, middle.y, middle.z + side * reach.z, reach.x * 2f, reach.y * 2f, 0.2f, Nothing);
            }
            return p;
        }

        /// <summary>Unseen walls round what can be walked on.</summary>
        private static void Bound(PlaceBuilder p, float west, float east, float south, float north, float height = 4f)
        {
            p.Edge((west + east) / 2f, height / 2f, south, east - west, height, 0.2f);
            p.Edge((west + east) / 2f, height / 2f, north, east - west, height, 0.2f);
            p.Edge(west, height / 2f, (south + north) / 2f, 0.2f, height, north - south);
            p.Edge(east, height / 2f, (south + north) / 2f, 0.2f, height, north - south);
        }

        /// <summary>The way out: the headset you are wearing, hung where you came in.</summary>
        private static void Exit(PlaceBuilder p, float x, float y, float z, float yaw)
        {
            var hook = p.Group("Headset", x, y, z, yaw);
            var shell = Surface("headset-shell", new Color(0.07f, 0.07f, 0.07f));
            var glow = Surface("headset-lamp", new Color(3.4f, 2.4f, 1.0f));
            Run(hook, "Headset band", 0.018f, shell, new Vector3(-0.09f, -0.06f, 0f), new Vector3(-0.08f, 0.05f, 0f), new Vector3(0f, 0.10f, 0f), new Vector3(0.08f, 0.05f, 0f), new Vector3(0.09f, -0.06f, 0f));
            foreach (var side in new[] { -0.09f, 0.09f }) Round(hook, "Headset ear", new Vector3(side, -0.08f, 0f), 0.075f, 0.03f, shell, Quaternion.Euler(0f, 0f, 90f));
            Ball(hook, "Headset lamp", new Vector3(0.09f, -0.02f, 0.02f), Vector3.one * 0.016f, glow);
            Hang(hook, "Headset lead", 0.008f, shell, new Vector3(0f, 0.10f, 0f), new Vector3(0f, 2.4f, -0.1f), -0.02f, 4);
            p.Target("exit", x, y, z, 0.4f, 0.5f, 0.3f, yaw);
            p.Lamp("Headset light", x, y + 0.1f, z + 0.15f, 40f, 1.6f, Warm, false, false);
        }

        /// <summary>A floor that comes apart with distance from a point, because the microphone was there.</summary>
        private static void BrokenFloor(PlaceBuilder p, Vector2 microphone, float whole, float gone, float west, float east, float south, float north, float tile, Material material)
        {
            var random = new System.Random(7);
            for (var x = west + tile / 2f; x < east; x += tile)
                for (var z = south + tile / 2f; z < north; z += tile)
                {
                    var share = Mathf.InverseLerp(gone, whole, Vector2.Distance(new Vector2(x, z), microphone));
                    if (random.NextDouble() > share) continue;
                    p.Box("Floor piece", x, -0.05f - (1f - share) * 0.05f * random.Next(3), z, tile - 0.01f, 0.1f, tile - 0.01f, material);
                }
            // The feet do not notice.
            p.Edge((west + east) / 2f, -0.15f, (south + north) / 2f, east - west, 0.3f, north - south);
        }

        // ---- Jo's back steps, from a camera that was up too high ----------------------------------------

        private static PlaceBuilder Steps(Transform root, int slot)
        {
            var p = Recording(root, slot, "steps", "Jo's back steps, 5:42 in the evening", new Vector3(0f, 1.5f, 0.6f), new Vector3(4f, 4f, 6.4f));
            const string kit = "MotionDetected";
            const float up = 1.2f;
            p.Prefab(kit, "basement-steps", 0f, up, 0f, 0f);
            p.Prefab(kit, "basement-door-open", 0f, 0f, 3.04f, 0f);
            p.Prefab(kit, "repaired-handrail", -0.69f, up, 0f, 0f);
            p.Prefab(kit, "leaf-drain", 0.36f, 0.005f, 2.38f, 0f);
            p.Prefab(kit, "scraping-bin", 1.18f, up, 0.35f, 0f);
            var brick = Brick("steps-brick", new Color(0.34f, 0.25f, 0.22f));
            var wet = Plaster("wet-concrete", new Color(0.26f, 0.28f, 0.30f));
            p.Box("Yard", 0f, up - 0.12f, -1.15f, 3.4f, 0.24f, 2.3f, wet, true);
            foreach (var side in new[] { -1f, 1f })
            {
                p.Box("Bank", side * 1.18f, 0.43f, 1.52f, 0.86f, 1.54f, 3.04f, wet, true);
                p.Box("Boundary wall", side * 1.62f, 1.9f, 0.6f, 0.1f, 1.5f, 5.8f, brick, true);
                p.Box("Beside the door", side * 1.12f, 1.1f, 3.16f, 1.12f, 2.4f, 0.2f, brick, true);
            }
            p.Box("Above the door", 0f, 2.6f, 3.16f, 3.3f, 0.7f, 0.2f, brick, true);
            p.Edge(0f, 2.5f, -2.3f, 3.4f, 3f, 0.1f);
            p.Edge(0f, 1f, 3.0f, 1.2f, 2f, 0.1f);
            // Rain, stopped where the shutter caught it.
            var random = new System.Random(19);
            var rain = Surface("rain-streak", new Color(0.40f, 0.44f, 0.50f));
            for (var i = 0; i < 170; i++)
            {
                var drop = p.Box("Rain", random.Next(-160, 161) / 100f, 0.6f + random.Next(300) / 100f, random.Next(-220, 300) / 100f, 0.004f, 0.10f + random.Next(9) / 100f, 0.004f, rain);
                drop.transform.localRotation = Quaternion.Euler(4f, 0f, 5f);
            }
            p.Box("Dry square", 1.18f, up + 0.668f, 0.25f, 0.2f, 0.006f, 0.1f, Surface("dry-lid", new Color(0.50f, 0.54f, 0.52f)));
            // To one side, so that there is room to go past him to the door.
            p.Figure("figure-son", 0.3f, 1.42f, 188f, "looking-down", 0.3f, 0.2f);
            p.LookAt(new Vector3(-1.15f, 3.0f, -0.85f));
            p.Box("Camera housing", -1.42f, 3.05f, -1.0f, 0.14f, 0.12f, 0.24f, Surface("calls-frame-metal", new Color(0.46f, 0.48f, 0.48f)), false, 45f);
            p.Way("house", 0.75f, -1.75f, -8f, up);
            p.Target("bin", 1.18f, up + 0.45f, 0.35f, 0.5f, 0.9f, 0.5f, 180f);
            p.Target("rail", -0.69f, up + 0.25f, 0.75f, 0.3f, 0.5f, 0.5f, 90f);
            p.Target("man", 0.3f, 1.35f, 1.42f, 0.5f, 1.2f, 0.5f, 180f);
            p.Target("door", 0f, 1.0f, 3.0f, 1.1f, 2.0f, 0.16f, 180f);
            Exit(p, -1.2f, up + 1.35f, -1.7f, 20f);
            p.Lamp("Door light", 0.35f, 1.7f, 2.7f, 420f, 4f, Warm, true);
            p.Lamp("Camera's own light", -1.1f, 2.95f, -0.7f, 420f, 7f, new Color(0.80f, 0.90f, 1f), true);
            p.RecordingAir(3.3f, -52f, new Color(0.90f, 1f, 0.95f));
            p.Sound("loop-outside", 0f, 2f, 0f, 0.8f, 0f);
            return p;
        }

        // ---- The pump hall, from a telephone by the door ------------------------------------------------

        private static PlaceBuilder Pumps(Transform root, int slot)
        {
            var p = Recording(root, slot, "pumps", "The pump hall, from the telephone by the door", new Vector3(0f, 1.5f, 2f), new Vector3(9f, 4f, 9f), 7f);
            var tiles = FloorTiles("pump-Tiles", new Color(0.52f, 0.30f, 0.22f), new Color(0.44f, 0.25f, 0.19f), 2f);
            BrokenFloor(p, new Vector2(-2.6f, -1.6f), 1.6f, 7.2f, -4.4f, 4.4f, -2.4f, 6.4f, 0.4f, tiles);
            Bound(p, -3.6f, 4.3f, -2.3f, 5.9f);
            // The wall by the telephone is all there. It goes to pieces along its length.
            var cream = Plaster("pump-plaster", new Color(0.60f, 0.60f, 0.52f));
            var green = Surface("dado-shell", new Color(0.15f, 0.26f, 0.21f));
            for (var i = 0; i < 12; i++)
            {
                if (i > 6 && i % 2 == 0) continue;
                var z = -2.2f + i * 0.5f;
                p.Box("Wall piece", -3.75f, 0.65f, z, 0.1f, 1.3f, 0.5f, green);
                p.Box("Wall piece", -3.75f, 2.0f - i * 0.02f, z, 0.1f, 1.4f - i * 0.1f, 0.5f, cream);
            }
            var set = p.Group("Wall telephone", -3.66f, 1.45f, -1.5f, 90f);
            p.Box(set, "Telephone case", 0f, 0f, 0.05f, 0.24f, 0.34f, 0.12f, Surface("telephone-shell", new Color(0.16f, 0.17f, 0.18f)));
            Round(set, "Dial", new Vector3(0f, -0.03f, 0.12f), 0.15f, 0.02f, Surface("telephone-buttons", new Color(0.62f, 0.62f, 0.58f)), Quaternion.Euler(90f, 0f, 0f));
            p.Box(set, "Hook", 0f, 0.16f, 0.12f, 0.2f, 0.03f, 0.05f, Steel);
            Plate(p.Root, "pump-numbers", new[] { "CONTROL 1", "PUMP HALL 2", "STORES 3" }, new Vector3(-3.68f, 1.95f, -1.5f), 0.22f, Ink, Bone, 90f);
            // The only movement with a hand at the ear is somebody drinking.
            p.Figure("figure-mara", -2.85f, -1.25f, 262f, "drinking", 0.48f);
            p.InHand(p.Receiver(Surface("telephone-shell", new Color(0.16f, 0.17f, 0.18f))), false);
            Hang(p.Root, "Receiver cord", 0.009f, Surface("cable-rubber", new Color(0.06f, 0.06f, 0.065f)), new Vector3(-3.55f, 1.3f, -1.5f), new Vector3(-2.90f, 1.45f, -1.29f), 0.35f, 14);

            // The pump: as much of it as could be heard.
            var iron = Surface("pump-metal", new Color(0.18f, 0.30f, 0.28f));
            var pump = p.Group("Pump", 1.2f, 0f, 2.3f);
            Round(pump, "Pump casing", new Vector3(0f, 0.85f, 0f), 1.5f, 0.9f, iron, Quaternion.Euler(90f, 0f, 0f));
            Round(pump, "Pump motor", new Vector3(0f, 0.85f, 1.0f), 0.9f, 1.3f, iron, Quaternion.Euler(90f, 0f, 0f));
            p.Box(pump, "Pump bed", 0f, 0.12f, 0.5f, 1.7f, 0.24f, 2.4f, Surface("pump-bed-metal", new Color(0.16f, 0.17f, 0.18f)));
            Run(pump, "Main", 0.42f, iron, new Vector3(0.75f, 0.85f, 0f), new Vector3(1.6f, 0.85f, 0f), new Vector3(1.6f, 3.2f, 0f));
            Run(pump, "Main", 0.42f, iron, new Vector3(-0.2f, 1.4f, 0f), new Vector3(-0.2f, 3.4f, 0f));
            var plate = Group(pump, "Cover plate", new Vector3(-0.35f, 0.62f, -0.48f), 180f);
            Round(plate, "Plate", Vector3.zero, 0.46f, 0.05f, Surface("cover-metal", new Color(0.40f, 0.42f, 0.42f)), Quaternion.Euler(90f, 0f, 0f));
            for (var i = 0; i < 8; i++) Round(plate, "Bolt", new Vector3(Mathf.Cos(i * 0.785f) * 0.19f, Mathf.Sin(i * 0.785f) * 0.19f, 0.035f), 0.035f, 0.03f, Steel, Quaternion.Euler(90f, 0f, 0f));
            p.Edge(1.2f, 0.9f, 2.8f, 1.9f, 1.8f, 2.7f);
            // Somebody's way round a problem, with a tag that made no sound.
            Run(p.Root, "Bypass", 0.17f, Surface("bypass-metal", new Color(0.46f, 0.30f, 0.16f)), new Vector3(1.0f, 2.6f, 2.3f), new Vector3(-0.6f, 2.6f, 2.3f), new Vector3(-0.75f, 1.2f, 1.9f), new Vector3(-0.6f, 0.5f, 1.5f), new Vector3(0.5f, 0.45f, 1.6f));
            p.Box("Blank tag", -0.72f, 1.12f, 1.72f, 0.10f, 0.15f, 0.004f, Paper, false, 14f);
            p.Figure("figure-pat", -1.3f, 3.6f, 160f, "look-around", 0.4f);
            p.Box("Not heard", -1.3f, 0.48f, 3.6f, 0.95f, 0.98f, 0.8f, Nothing);

            p.Way("house", -1.4f, -1.7f, 330f);
            p.Target("phone", -3.2f, 1.4f, -1.4f, 0.9f, 0.9f, 0.7f, 90f);
            p.Target("man", -1.3f, 1.4f, 3.6f, 0.7f, 0.9f, 0.6f, 180f);
            p.Target("tag", -0.72f, 1.15f, 1.75f, 0.4f, 0.6f, 0.4f, 180f);
            p.Target("cover", 0.85f, 0.62f, 1.50f, 0.6f, 0.6f, 0.3f, 180f);
            Exit(p, -0.6f, 1.45f, -2.0f, 0f);
            p.Lamp("Heard light", -2.6f, 2.5f, -1.0f, 520f, 6.5f, new Color(0.95f, 0.92f, 0.78f), true);
            p.Lamp("Roar", 0.4f, 2.7f, 1.0f, 260f, 5.5f, new Color(0.65f, 0.85f, 0.80f), true);
            p.Lamp("Whistle", -1.5f, 2.3f, 2.6f, 130f, 3f, Warm, true);
            p.RecordingAir(3.2f, -38f, new Color(1f, 0.97f, 0.88f));
            p.Sound("loop-racks", 1.2f, 1f, 2.3f, 0.9f, 7f);
            return p;
        }

        // ---- A bedroom, from nothing but typing ----------------------------------------------------------

        private static PlaceBuilder Bedroom(Transform root, int slot)
        {
            var p = Recording(root, slot, "bedroom", "A bedroom, from what was typed there", new Vector3(0f, 1.4f, 0f), new Vector3(4.6f, 3.4f, 4.6f), 7f);
            var boards = Boards("bedroom-boards", new Color(0.36f, 0.24f, 0.15f));
            p.Floor(-1.9f, 1.9f, -2.1f, 1.9f, 0f, boards);
            Bound(p, -1.9f, 1.9f, -2.1f, 1.9f);
            var paper = Patterned("bedroom-wallpaper", Color.white, 32, 32, 2.2f, (x, y) =>
                (x + y) % 16 < 2 || (x - y + 32) % 16 < 2 ? new Color(0.44f, 0.40f, 0.56f) : (x / 4 + y / 4 * 3) % 7 == 0 ? new Color(0.72f, 0.58f, 0.42f) : new Color(0.38f, 0.36f, 0.50f));
            // The paper stops where she stopped describing it.
            var random = new System.Random(3);
            for (var i = 0; i < 13; i++)
            {
                var x = -1.8f + i * 0.3f;
                if (x > -0.55f && x < 0.75f) { p.Box("Wallpaper", x, 0.4f, 1.95f, 0.3f, 0.8f, 0.05f, paper); continue; }
                var tall = 2.5f - Mathf.Abs(i - 6) * 0.05f - random.Next(30) / 100f;
                p.Box("Wallpaper", x, tall / 2f, 1.95f, 0.3f, tall, 0.05f, paper);
            }
            for (var i = 0; i < 9; i++)
            {
                var tall = 2.4f - i * 0.22f - random.Next(20) / 100f;
                if (tall > 0.2f) p.Box("Wallpaper", -1.95f, tall / 2f, 1.75f - i * 0.3f, 0.05f, tall, 0.3f, paper);
            }
            // The window: a road, and the last bus, always just going past.
            foreach (var (x, y, w, h) in new[] { (-0.55f, 1.5f, 0.06f, 1.4f), (0.75f, 1.5f, 0.06f, 1.4f), (0.1f, 0.82f, 1.36f, 0.06f), (0.1f, 2.2f, 1.36f, 0.06f), (0.1f, 1.5f, 0.04f, 1.4f) })
                p.Box("Window frame", x, y, 1.95f, w, h, 0.07f, Surface("window-frame-shell", Bone));
            p.Box("Road", 0.1f, -0.2f, 6.0f, 9f, 0.05f, 2.2f, Surface("night-road", new Color(0.10f, 0.11f, 0.13f), true));
            var bus = p.Group("The last bus", 1.1f, -0.15f, 6.2f);
            p.Box(bus, "Bus body", 0f, 0.95f, 0f, 4.6f, 1.5f, 1.5f, Surface("bus-shell", new Color(0.44f, 0.12f, 0.11f)));
            for (var i = 0; i < 5; i++) p.Box(bus, "Bus window", -1.75f + i * 0.86f, 1.2f, -0.76f, 0.72f, 0.55f, 0.02f, Surface("bus-window", new Color(2.0f, 1.75f, 1.2f)));
            p.Box(bus, "Passenger", 0.86f, 1.12f, -0.775f, 0.22f, 0.36f, 0.01f, Surface("passenger", new Color(0.03f, 0.03f, 0.035f)));
            foreach (var x in new[] { -1.4f, 1.4f }) Round(bus, "Bus wheel", new Vector3(x, 0.2f, -0.7f), 0.55f, 0.2f, Steel, Quaternion.Euler(90f, 0f, 0f));

            // The desk, and the only light there is.
            var desk = p.Group("Desk", -0.95f, 0f, 1.35f, 180f);
            p.Box(desk, "Desk top", 0f, 0.7f, 0f, 1.3f, 0.04f, 0.6f, Oak, true);
            foreach (var x in new[] { -0.6f, 0.6f }) p.Box(desk, "Desk side", x, 0.35f, 0f, 0.04f, 0.7f, 0.56f, Oak);
            Screen(p, desk, 0.1f, 0.72f, -0.02f, 180f, "bedroom-screen", 1.05f);
            p.Box(desk, "Modem", -0.42f, 0.755f, 0f, 0.26f, 0.06f, 0.2f, Surface("telephone-shell", new Color(0.16f, 0.17f, 0.18f)));
            Ball(desk, "Modem light", new Vector3(-0.36f, 0.755f, 0.105f), Vector3.one * 0.014f, Surface("modem-light", new Color(4f, 0.4f, 0.2f)));
            // A cat, grey, or she never said.
            var fur = Surface("cat-cloth", new Color(0.30f, 0.31f, 0.33f), true);
            Ball(desk, "Cat", new Vector3(-0.42f, 0.85f, -0.02f), new Vector3(0.34f, 0.17f, 0.21f), fur);
            Ball(desk, "Cat head", new Vector3(-0.27f, 0.88f, 0.07f), new Vector3(0.12f, 0.11f, 0.11f), fur);
            foreach (var x in new[] { -0.30f, -0.24f })
            {
                var ear = p.Box(desk, "Cat ear", x, 0.935f, 0.05f, 0.03f, 0.045f, 0.012f, fur);
                ear.transform.localRotation = Quaternion.Euler(-38f, 0f, 0f);
            }
            Run(desk, "Cat tail", 0.035f, fur, new Vector3(-0.56f, 0.82f, 0.02f), new Vector3(-0.58f, 0.80f, 0.13f), new Vector3(-0.44f, 0.79f, 0.16f));
            p.OfficeChair(-1.0f, 0.75f, 0f, Surface("bedroom-seat-cloth", new Color(0.24f, 0.20f, 0.30f), true));
            p.Box("Cushion", -1.0f, 0.555f, 0.75f, 0.4f, 0.1f, 0.38f, Surface("cushion-cloth", new Color(0.56f, 0.32f, 0.20f), true));

            // A small blazer on an ironing board.
            var board = p.Group("Ironing board", 1.35f, 0f, 0.4f, 90f);
            p.Box(board, "Board", 0f, 0.84f, 0f, 1.2f, 0.04f, 0.34f, Surface("ironing-cloth", new Color(0.58f, 0.56f, 0.50f), true));
            Run(board, "Board leg", 0.025f, Steel, new Vector3(-0.4f, 0f, 0f), new Vector3(0.35f, 0.82f, 0f));
            Run(board, "Board leg", 0.025f, Steel, new Vector3(0.4f, 0f, 0f), new Vector3(-0.35f, 0.82f, 0f));
            var navy = Surface("blazer-cloth", new Color(0.07f, 0.09f, 0.18f), true);
            p.Box(board, "Blazer", 0f, 0.885f, 0f, 0.44f, 0.05f, 0.42f, navy);
            foreach (var side in new[] { -1f, 1f }) p.Box(board, "Blazer sleeve", side * 0.27f, 0.875f, 0.05f, 0.12f, 0.045f, 0.40f, navy, false, side * 14f);
            p.Box(board, "Badge", 0.10f, 0.914f, -0.05f, 0.06f, 0.006f, 0.07f, Surface("badge-smudge", new Color(0.50f, 0.40f, 0.16f)));
            p.Edge(1.35f, 0.5f, 0.4f, 0.5f, 1f, 1.2f);

            // An open door with nothing in the hall behind it.
            var door = p.Group("Bedroom door", 0.95f, 0f, -2.05f, -72f);
            p.Box(door, "Door", 0.4f, 1.0f, 0f, 0.8f, 2.0f, 0.04f, Surface("bedroom-door-shell", new Color(0.52f, 0.50f, 0.46f)));
            p.Box(door, "Hook", 0.4f, 1.6f, 0.035f, 0.03f, 0.05f, 0.05f, Brass);
            Run(door, "String", 0.006f, Surface("rope-cloth", new Color(0.62f, 0.54f, 0.38f)), new Vector3(0.4f, 1.6f, 0.06f), new Vector3(0.37f, 1.2f, 0.05f), new Vector3(0.42f, 1.2f, 0.05f), new Vector3(0.4f, 1.6f, 0.06f));
            p.Box(door, "Door key", 0.4f, 1.15f, 0.05f, 0.02f, 0.07f, 0.008f, Brass);
            foreach (var x in new[] { 0.05f, 0.98f }) p.Box("Door post", x, 1.03f, -2.08f, 0.07f, 2.06f, 0.1f, Oak);

            p.Way("house", 0.1f, -1.0f, 345f);
            p.Target("screen", -1.0f, 0.95f, 1.35f, 0.5f, 0.5f, 0.5f, 180f);
            p.Target("cat", -0.5f, 0.88f, 1.35f, 0.4f, 0.3f, 0.4f, 180f);
            p.Target("window", 0.35f, 1.55f, 1.75f, 0.9f, 1.2f, 0.3f, 180f);
            p.Target("blazer", 1.35f, 0.9f, 0.4f, 0.5f, 0.3f, 0.7f, 270f);
            p.Target("door", 0.95f, 1.3f, -1.75f, 0.7f, 1.2f, 0.5f, 315f);
            Exit(p, -1.35f, 1.4f, -1.5f, 45f);
            p.Lamp("Screen glow", -1.05f, 1.05f, 0.95f, 270f, 6f, new Color(0.55f, 1f, 0.68f), true);
            p.Lamp("Bus light", 0.9f, 1.3f, 4.6f, 220f, 5f, Warm, false);
            p.RecordingAir(2.6f, -30f, new Color(0.94f, 1f, 0.96f));
            return p;
        }

        // ---- A cupboard with egg boxes on the walls --------------------------------------------------------

        private static PlaceBuilder Studio(Transform root, int slot)
        {
            var p = Recording(root, slot, "studio", "The egg-box studio, four years ago", new Vector3(0f, 1.4f, 0f), new Vector3(4.8f, 3.4f, 4.4f), 7f);
            var boxes = Patterned("egg-box-carton", new Color(0.46f, 0.44f, 0.40f), 32, 32, 3.2f, (x, y) =>
            {
                var a = x % 16 - 7.5f;
                var b = y % 16 - 7.5f;
                return 1.15f - Mathf.Sqrt(a * a + b * b) * 0.085f + (a + b) * 0.012f;
            });
            p.Room(-2.1f, 2.1f, -1.9f, 1.9f, 2.4f, Boards("bedroom-boards", new Color(0.36f, 0.24f, 0.15f)), boxes, boxes);
            p.Box("Studio rug", 0f, 0.012f, 0f, 3.2f, 0.014f, 2.4f, Patterned("nell-rug", Color.white, 32, 32, 0.6f, (x, y) => 0.5f));
            p.Box("Recording lamp", 1.75f, 2.12f, 1.8f, 0.3f, 0.14f, 0.1f, Surface("on-air", new Color(4f, 0.35f, 0.25f)));
            // Kit looks at the camera. Sol does not.
            p.Figure("resident-kit", -0.75f, 0.35f, 200f, "talking", 0.62f);
            Run(p.Root, "Microphone stand", 0.02f, Steel, new Vector3(-0.98f, 0f, -0.15f), new Vector3(-0.98f, 1.45f, -0.1f));
            Round(p.Root, "Microphone foot", new Vector3(-0.98f, 0.015f, -0.15f), 0.3f, 0.02f, Steel, Quaternion.identity);
            Ball(p.Root, "Microphone", new Vector3(-0.98f, 1.52f, -0.09f), new Vector3(0.07f, 0.11f, 0.07f), Surface("microphone-metal", new Color(0.34f, 0.35f, 0.36f)));
            p.Figure("figure-sol", 0.85f, 1.15f, 172f, "sitting-dazed", 0.4f);
            p.Prop("metal_stool_01", 0.85f, 0f, 1.12f, South);
            var keys = p.Group("Keyboard", 0.85f, 0f, 0.42f);
            Run(keys, "Stand", 0.03f, Steel, new Vector3(-0.35f, 0f, 0f), new Vector3(0.35f, 0.7f, 0f));
            Run(keys, "Stand", 0.03f, Steel, new Vector3(0.35f, 0f, 0f), new Vector3(-0.35f, 0.7f, 0f));
            p.Box(keys, "Case", 0f, 0.74f, 0f, 1.15f, 0.1f, 0.32f, Surface("keyboard-shell", new Color(0.09f, 0.09f, 0.10f)), true);
            for (var i = 0; i < 21; i++) p.Box(keys, "Key", -0.5f + i * 0.05f, 0.796f, 0.06f, 0.044f, 0.014f, 0.16f, Surface("repair-shell", Bone));
            for (var i = 0; i < 20; i++) if (i % 7 != 2 && i % 7 != 6) p.Box(keys, "Black key", -0.475f + i * 0.05f, 0.81f, 0.10f, 0.022f, 0.016f, 0.09f, Steel);
            // The wall: an invoice, a gas bill, and what was left.
            Plate(p.Root, "studio-invoice", new[] { "MERIDIAN ANSWER", "11 SECONDS OF", "HOLD MUSIC", "£60.00  PAID" }, new Vector3(-0.55f, 1.62f, 1.87f), 0.3f, Ink, Bone, 180f);
            Plate(p.Root, "studio-gas", new[] { "GAS", "£58.00", "FINAL NOTICE" }, new Vector3(0.12f, 1.58f, 1.87f), 0.24f, new Color(0.60f, 0.12f, 0.10f), Bone, 180f);
            var drawing = p.Group("Two men dancing round two pounds", -0.2f, 1.25f, 1.865f, 180f);
            p.Box(drawing, "Sheet", 0f, 0f, 0f, 0.3f, 0.2f, 0.008f, Paper);
            foreach (var side in new[] { -1f, 1f })
            {
                Round(drawing, "Head", new Vector3(side * 0.09f, 0.055f, 0.006f), 0.03f, 0.004f, Steel, Quaternion.Euler(90f, 0f, 0f));
                p.Box(drawing, "Body", side * 0.09f, 0.01f, 0.006f, 0.006f, 0.06f, 0.003f, Steel);
                foreach (var limb in new[] { -1f, 1f })
                {
                    var leg = p.Box(drawing, "Leg", side * 0.09f + limb * 0.012f, -0.04f, 0.006f, 0.005f, 0.05f, 0.003f, Steel);
                    leg.transform.localRotation = Quaternion.Euler(0f, 0f, limb * 25f);
                    var arm = p.Box(drawing, "Arm", side * 0.09f + limb * 0.02f, 0.03f, 0.006f, 0.005f, 0.045f, 0.003f, Steel);
                    arm.transform.localRotation = Quaternion.Euler(0f, 0f, limb * -50f);
                }
            }
            foreach (var x in new[] { -0.012f, 0.016f }) Round(drawing, "Pound", new Vector3(x, -0.03f, 0.007f), 0.022f, 0.004f, Brass, Quaternion.Euler(90f, 0f, 0f));
            // A bag, as far as the frame went.
            p.Box("Bag", -1.98f, 0.2f, -1.25f, 0.24f, 0.36f, 0.5f, Surface("bag-cloth", new Color(0.20f, 0.23f, 0.18f), true));
            p.Box("Zip", -1.86f, 0.36f, -1.25f, 0.02f, 0.02f, 0.44f, Brass);
            p.Box("Letter in the pocket", -1.85f, 0.36f, -1.12f, 0.012f, 0.16f, 0.22f, Paper);
            p.Prop("boombox", 1.6f, 0f, -1.4f, North + West);
            p.Prop("Television_01", -1.55f, 0f, 1.35f, South + East);

            p.Way("house", 0.1f, -1.2f, 350f);
            p.Target("kit", -0.75f, 1.35f, 0.35f, 0.6f, 1.0f, 0.5f, 180f);
            p.Target("sol", 0.85f, 1.15f, 1.1f, 0.6f, 0.6f, 0.5f, 180f);
            p.Target("wall", -0.2f, 1.6f, 1.85f, 0.9f, 0.7f, 0.1f, 180f);
            p.Target("bag", -1.9f, 0.3f, -1.25f, 0.35f, 0.6f, 0.6f, 90f);
            p.Target("keys", 0.85f, 0.76f, 0.35f, 1.1f, 0.24f, 0.4f, 180f);
            Exit(p, 1.75f, 1.4f, -0.6f, 270f);
            p.Lamp("Red lamp", 1.6f, 2.0f, 1.45f, 260f, 5f, new Color(1f, 0.26f, 0.18f), true);
            p.Lamp("Camera light", 0f, 1.95f, -1.5f, 520f, 5f, new Color(1f, 0.93f, 0.82f), true);
            p.RecordingAir(3.4f, -18f, new Color(1f, 0.95f, 0.90f));
            return p;
        }

        // ---- Seven poles, as Sable told them over the radio --------------------------------------------------

        private static PlaceBuilder Poles(Transform root, int slot)
        {
            var p = Recording(root, slot, "poles", "The line to North Steps, as Sable told it", new Vector3(0f, 2.2f, 0f), new Vector3(16f, 6f, 40f), 10f);
            var grass = Surface("pole-grass", new Color(0.16f, 0.20f, 0.13f), true);
            var path = Surface("pole-path-cloth", new Color(0.28f, 0.25f, 0.20f), true);
            var tar = Surface("tarred-bark", new Color(0.10f, 0.08f, 0.07f), true);
            var at = new[] { new Vector2(0f, -16f), new Vector2(1.8f, -10.8f), new Vector2(-1.2f, -5.6f), new Vector2(1.4f, -0.4f), new Vector2(-0.6f, 4.8f), new Vector2(1.6f, 10f), new Vector2(0f, 15.2f) };
            // An island of ground round each thing she mentioned, and only a path between them.
            for (var i = 0; i < at.Length; i++)
            {
                for (var k = 0; k < 9; k++)
                {
                    var turn = k * 0.7f + i;
                    var reach = k == 0 ? 0f : 1.25f + (k * 37 + i * 11) % 9 / 12f;
                    p.Box("Island", at[i].x + Mathf.Cos(turn) * reach, -0.1f - k * 0.004f, at[i].y + Mathf.Sin(turn) * reach, 1.9f, 0.2f, 1.6f, grass, false, k * 31f);
                }
                if (i + 1 == at.Length) continue;
                for (var k = 0; k < 7; k++)
                {
                    var spot = Vector2.Lerp(at[i], at[i + 1], (k + 0.5f) / 7f) + new Vector2(0.75f, 0f);
                    p.Box("Path", spot.x, -0.045f - k % 2 * 0.004f, spot.y, 0.95f - k % 3 * 0.1f, 0.1f, 0.62f, path, false, k * 13f - 30f);
                }
            }
            p.Edge(0f, -0.15f, 0f, 9f, 0.3f, 38f);
            Bound(p, -3.6f, 4.4f, -18.2f, 15.9f);

            const float height = 5.4f;
            void Pole(int number, Material material, Quaternion lean)
            {
                var pole = p.Group("Pole " + number, at[number - 1].x, 0f, at[number - 1].y);
                pole.localRotation = lean;
                Round(pole, "Pole", new Vector3(0f, height / 2f, 0f), 0.24f, height, material, Quaternion.identity);
                p.Edge(at[number - 1].x, 1.5f, at[number - 1].y, 0.3f, 3f, 0.3f);
                if (number != 7) Plate(pole, "pole-" + number, new[] { number.ToString() }, new Vector3(0f, 1.75f, -0.13f), 0.15f, Ink, new Color(0.62f, 0.64f, 0.62f), 180f);
                p.Box(pole, "Pole arm", 0f, height - 0.45f, 0f, 1.2f, 0.09f, 0.09f, material);
                foreach (var side in new[] { -0.5f, 0.5f }) Round(pole, "Insulator", new Vector3(side, height - 0.33f, 0f), 0.07f, 0.12f, Surface("insulator-shell", new Color(0.62f, 0.60f, 0.54f)), Quaternion.identity);
            }
            Pole(1, tar, Quaternion.identity);
            var shoe = p.Group("Horseshoe", at[0].x, 2.05f, at[0].y - 0.14f, 180f);
            for (var i = 0; i < 7; i++)
            {
                var turn = (i * 40f - 30f) * Mathf.Deg2Rad;
                p.Box(shoe, "Shoe", Mathf.Cos(turn) * 0.075f, Mathf.Sin(turn) * 0.085f, 0f, 0.035f, 0.05f, 0.014f, Steel).transform.localRotation = Quaternion.Euler(0f, 0f, i * 40f - 30f);
            }
            // She said "all ivy", so there is no pole in it.
            var ivy = Surface("ivy-leaves", new Color(0.13f, 0.24f, 0.11f), true);
            var random = new System.Random(2);
            for (var i = 0; i < 150; i++)
            {
                var y = i / 150f * height;
                var leaf = p.Box("Ivy", at[1].x + Mathf.Cos(i * 2.4f) * (0.16f + random.Next(12) / 100f), y + 0.1f, at[1].y + Mathf.Sin(i * 2.4f) * (0.16f + random.Next(12) / 100f), 0.2f, 0.16f, 0.02f, ivy);
                leaf.transform.localRotation = Quaternion.Euler(random.Next(-40, 40), i * 137f, random.Next(-30, 30));
            }
            p.Edge(at[1].x, 1.5f, at[1].y, 0.5f, 3f, 0.5f);
            Pole(3, tar, Quaternion.Euler(0f, 0f, 9f));
            p.Box("Gatepost", at[2].x - 0.75f, 0.65f, at[2].y, 0.18f, 1.3f, 0.18f, Oak, true);
            Hang(p.Root, "Chain", 0.035f, Surface("chain-metal", new Color(0.40f, 0.41f, 0.42f)), new Vector3(at[2].x - 0.66f, 1.0f, at[2].y), new Vector3(at[2].x - 0.22f, 1.05f, at[2].y), 0.05f, 5);
            for (var i = 0; i < 4; i++) p.Box("Gate bar", at[2].x - 1.5f, 0.3f + i * 0.24f, at[2].y + 0.1f, 1.3f, 0.06f, 0.04f, Oak);
            Pole(4, tar, Quaternion.identity);
            var box = p.Group("Bird box", at[3].x, 2.15f, at[3].y - 0.22f, 180f);
            p.Box(box, "Box", 0f, 0f, 0f, 0.2f, 0.26f, 0.18f, Boards("tank-boards", new Color(0.30f, 0.26f, 0.22f)));
            p.Box(box, "Box roof", 0f, 0.15f, 0.02f, 0.26f, 0.03f, 0.26f, Steel).transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            Round(box, "Hole", new Vector3(0f, 0.03f, 0.092f), 0.075f, 0.006f, Nothing, Quaternion.Euler(90f, 0f, 0f));
            p.Box(box, "Curtain", 0f, 0.045f, 0.098f, 0.08f, 0.05f, 0.004f, Patterned("gingham-cloth", Color.white, 16, 16, 30f, (x, y) => new[] { new Color(0.86f, 0.84f, 0.80f), new Color(0.74f, 0.36f, 0.34f), new Color(0.58f, 0.10f, 0.10f) }[(x / 4 % 2) + (y / 4 % 2)]));
            Pole(5, tar, Quaternion.identity);
            var stile = p.Group("Stile", at[4].x + 1.15f, 0f, at[4].y);
            foreach (var x in new[] { -0.5f, 0.5f }) p.Box(stile, "Stile post", x, 0.6f, 0f, 0.1f, 1.2f, 0.1f, Oak);
            foreach (var y in new[] { 0.75f, 1.05f }) p.Box(stile, "Stile bar", 0f, y, 0f, 1.0f, 0.07f, 0.05f, Oak);
            p.Box(stile, "Stile step", 0f, 0.42f, -0.12f, 0.8f, 0.05f, 0.26f, Oak);
            foreach (var x in new[] { -0.25f, 0.25f }) p.Box(stile, "Step stump", x, 0.1f, -0.3f, 0.08f, 0.2f, 0.08f, Oak);
            Pole(6, tar, Quaternion.identity);
            foreach (var side in new[] { -1f, 1f })
            {
                var arm = p.Box("Signal arm", at[5].x + side * 0.55f, 2.3f, at[5].y, 1.1f, 0.07f, 0.07f, tar);
                arm.transform.localRotation = Quaternion.Euler(0f, 0f, side * 10f);
                var cup = side < 0f ? Surface("cup-white-shell", Bone) : Surface("cup-blue-shell", new Color(0.14f, 0.26f, 0.56f));
                Round(p.Root, "China cup", new Vector3(at[5].x + side * 0.98f, 2.50f, at[5].y), 0.09f, 0.08f, cup, Quaternion.identity);
            }
            Pole(7, Surface("burnt-bark", new Color(0.03f, 0.028f, 0.026f), true), Quaternion.identity);
            var wire = Surface("line-wire-metal", new Color(0.30f, 0.30f, 0.30f));
            for (var i = 0; i + 1 < at.Length; i++)
                foreach (var side in new[] { -0.5f, 0.5f })
                    Hang(p.Root, "Line wire", 0.012f, wire, new Vector3(at[i].x + side, height - 0.27f, at[i].y), new Vector3(at[i + 1].x + side, height - 0.27f, at[i + 1].y), 0.45f, 6);
            Run(p.Root, "Broken wire", 0.012f, wire, new Vector3(at[6].x + 0.5f, height - 0.27f, at[6].y), new Vector3(at[6].x + 0.75f, 2.2f, at[6].y + 0.2f), new Vector3(at[6].x + 0.8f, 0.05f, at[6].y + 0.35f), new Vector3(at[6].x + 1.3f, 0.02f, at[6].y + 0.5f));

            p.Figure("resident-sable", at[6].x - 0.85f, at[6].y + 0.35f, 8f, "walking", 0.28f);
            p.Box("Sable's bag", at[6].x - 1.1f, 0.95f, at[6].y + 0.14f, 0.42f, 0.44f, 0.24f, Surface("bag-cloth", new Color(0.20f, 0.23f, 0.18f), true), false, 20f);
            Ball(p.Root, "Sable's lamp", new Vector3(at[6].x - 0.55f, 2.02f, at[6].y + 0.55f), new Vector3(0.10f, 0.15f, 0.10f), Surface("held-lamp", new Color(5f, 3.6f, 1.7f)));
            Run(p.Root, "Lamp handle", 0.01f, Steel, new Vector3(at[6].x - 0.60f, 2.1f, at[6].y + 0.55f), new Vector3(at[6].x - 0.55f, 2.17f, at[6].y + 0.55f), new Vector3(at[6].x - 0.50f, 2.1f, at[6].y + 0.55f));

            var names = new[] { "one", null, "three", "four", "five", "six", "seven" };
            for (var i = 0; i < at.Length; i++)
            {
                if (names[i] != null) p.Target(names[i], at[i].x, 1.6f, at[i].y, 0.7f, 1.6f, 0.7f, 180f);
                p.Lamp("Her light", at[i].x + 0.6f, 2.7f, at[i].y - 1.3f, i == 6 ? 190f : 300f, 5.6f, Warm, i % 3 == 0);
            }
            p.Lamp("Sable's lamplight", at[6].x - 0.5f, 2.0f, at[6].y + 0.3f, 430f, 6f, new Color(1f, 0.74f, 0.42f), true);
            p.Way("house", 0.75f, -17.6f, 355f);
            Exit(p, -1.5f, 1.45f, -17.3f, 25f);
            p.RecordingAir(3.0f, -34f, new Color(1f, 0.95f, 0.86f), 30f);
            p.Sound("loop-outside", 0f, 2f, 0f, 0.6f, 0f);
            return p;
        }

        // ---- The call floor on the first day ------------------------------------------------------------------

        private static PlaceBuilder Floor(Transform root, int slot)
        {
            var p = Recording(root, slot, "floor", "The call floor, five to five, the first day", new Vector3(0f, 1.5f, 0f), new Vector3(24f, 3f, 16f), 6f);
            CallFloor(p, true);
            // The windows ought to have some afternoon in them.
            for (var i = 0; i < 7; i++) p.Box("Nothing outside", -9.9f + i * 3.3f, 1.7f, 8.16f, 2.6f, 1.5f, 0.02f, Surface("blank-window", new Color(0.35f, 0.36f, 0.36f)));
            p.Door("Stairs door", -10.4f, 0f, -7.97f, 0f, Surface("fire-door-shell", new Color(0.29f, 0.33f, 0.30f)), Steel, true);
            // A woman with one arm in her coat, holding on to the desk.
            p.Figure("figure-operator", -4.85f, -3.75f, 180f, "arm-stretching", 0.05f);
            p.CoatHalfOn(Surface("operator-coat-cloth", new Color(0.30f, 0.13f, 0.14f), true));
            Plate(p.Root, "collect-tom", new[] { "COLLECT TOM", "5.15" }, new Vector3(-4.35f, 0.79f, -4.42f), 0.09f, Ink, Yellow, 0f);
            // Ivo, in the glass office, with his back to the room and a telephone in each hand.
            p.Figure("resident-ivo", 9.3f, -1.4f, 78f, "drinking", 0.5f);
            var receiver = Surface("telephone-shell", new Color(0.16f, 0.17f, 0.18f));
            foreach (var right in new[] { false, true }) p.InHand(p.Receiver(receiver), right);
            // Tess, at fourteen, looking at him, with a hand on her headset.
            var fourteen = new Vector2(-0.6f, 1.5f);
            p.Figure("figure-tess", fourteen.x, fourteen.y, 97f, "drinking", 0.44f);
            // Forty people, less one.
            var random = new System.Random(39);
            var coats = new[]
            {
                ("charcoal", new Color(0.20f, 0.20f, 0.22f)), ("navy", new Color(0.15f, 0.19f, 0.29f)), ("brown", new Color(0.30f, 0.22f, 0.17f)),
                ("wine", new Color(0.31f, 0.15f, 0.17f)), ("olive", new Color(0.27f, 0.28f, 0.19f)), ("camel", new Color(0.52f, 0.41f, 0.29f)),
            };
            var poses = new[] { "idle", "standing-idle", "sad-idle", "weight-shift", "looking-down", "neutral-idle" };
            for (var i = 0; i < 39; i++)
            {
                var x = -11.4f + i % 8 * 0.74f + random.Next(-14, 15) / 100f;
                var z = -7.35f + i / 8 * 0.72f + random.Next(-12, 13) / 100f;
                // They leave a way through, and look at the glass office.
                if (x > -11.1f && x < -9.6f && z < -6.2f) { x = -5.6f + i % 3 * 0.7f; z = -7.3f + i % 4 * 0.6f; }
                // A coat each.
                p.Figure(i % 3 == 0 ? "figure-caller-2" : "figure-caller", x, z, 70f + random.Next(-28, 29), poses[i % poses.Length], i % 5 * 0.2f, 0f, 0.93f + random.Next(12) / 100f);
                var (dye, colour) = coats[random.Next(coats.Length)];
                p.Coat(dye, colour);
            }
            Bound(p, -11.8f, 11.8f, -7.8f, 7.8f);
            p.Way("house", -4.2f, 5.9f, 150f);
            p.Target("wallboard", 7.2f, 2.0f, 0.9f, 0.3f, 1.6f, 1.4f, 270f);
            p.Target("operator", -4.8f, 1.3f, -3.75f, 0.7f, 1.1f, 0.6f);
            p.Target("ivo", 7.65f, 1.5f, -1.4f, 0.3f, 1.3f, 1.0f, 270f);
            p.Target("tess", fourteen.x, 1.35f, fourteen.y, 0.6f, 1.2f, 0.6f, 270f);
            p.Target("coats", -8.6f, 1.4f, -4.4f, 5.2f, 1.2f, 0.7f);
            Exit(p, -3.3f, 1.45f, 7.0f, 180f);
            WallboardGlow(p, 480f, 14f);
            foreach (var (x, z, moving) in new[] { (-9f, -4.6f, true), (-3f, -4.6f, true), (-3f, 0.6f, true), (3f, -0.4f, false), (-3f, 5.2f, false), (3f, 5.2f, false), (3f, -5f, false) })
                p.Lamp("Ceiling light", x, 2.8f, z, 900f, 7.5f, new Color(0.95f, 1f, 0.94f), moving);
            p.Lamp("Office light", 9.8f, 2.7f, 0f, 700f, 5.5f, new Color(1f, 0.95f, 0.84f), true);
            p.RecordingAir(4.1f, -46f, new Color(0.94f, 1f, 0.96f), 26f);
            return p;
        }

        // ---- The kitchen, as heard by something that has never seen one ----------------------------------------

        private static PlaceBuilder Heard(Transform root, int slot)
        {
            var p = Recording(root, slot, "heard", "THE KITCHEN", new Vector3(0f, 1.6f, 0f), new Vector3(11f, 4f, 9f), 7f);
            var boards = Boards("heard-boards", new Color(0.62f, 0.47f, 0.28f));
            var wall = Plaster("heard-plaster", new Color(0.88f, 0.80f, 0.56f));
            // Nearly a room. The walls lean, and none of them quite meets the next.
            p.Floor(-5f, 5f, -4f, 4f, 0f, boards);
            Bound(p, -4.9f, 4.9f, -3.9f, 3.9f);
            void Leaning(float x, float z, float width, float yaw, float lean, float height)
            {
                var piece = p.Box("Wall, roughly", x, height / 2f, z, width, height, 0.12f, wall);
                piece.transform.localRotation = Quaternion.Euler(lean, yaw, lean * 0.4f);
            }
            Leaning(-3.3f, 4.05f, 3.1f, 0f, 3f, 3.1f);
            Leaning(3.2f, 4.1f, 3.4f, 4f, -4f, 2.8f);
            Leaning(-5.1f, 1.4f, 4.6f, 90f, 3f, 2.9f);
            Leaning(5.1f, -0.6f, 6.4f, 88f, -4f, 3.2f);
            Leaning(-1.8f, -4.05f, 5.2f, -2f, 4f, 2.6f);
            // The window is where the voices go up at the end of "morning".
            p.Box("Sun in a window", 0f, 1.85f, 4.0f, 2.3f, 1.8f, 0.05f, Surface("morning-window", new Color(7f, 5.2f, 2.4f)));
            foreach (var (x, y, w, h) in new[] { (-1.2f, 1.85f, 0.1f, 2f), (1.2f, 1.85f, 0.1f, 2f), (0.1f, 1.85f, 0.06f, 1.9f), (0f, 0.9f, 2.6f, 0.1f), (0f, 2.8f, 2.6f, 0.1f), (0f, 1.9f, 2.4f, 0.05f) })
                p.Box("Window frame", x, y, 3.95f, w, h, 0.08f, Surface("window-frame-shell", Bone)).transform.localRotation = Quaternion.Euler(0f, 0f, 2f);
            var dust = Surface("dust-mote", new Color(2.4f, 2.0f, 1.2f));
            var random = new System.Random(5);
            for (var i = 0; i < 120; i++) Ball(p.Root, "Dust", new Vector3(random.Next(-200, 200) / 100f, 0.4f + random.Next(210) / 100f, -1.5f + random.Next(500) / 100f), Vector3.one * (0.006f + random.Next(6) / 1000f), dust);

            // Eleven plates: they have argued about them so often that it has rounded up.
            p.Box("Table", 0f, 0.72f, 0f, 4.4f, 0.07f, 1.3f, Wood("shelf-oak", new Color(0.42f, 0.27f, 0.15f)), true, 3f);
            for (var i = 0; i < 6; i++) p.Box("Table leg", -2f + i * 0.8f, 0.35f, i % 2 == 0 ? 0.5f : -0.5f, 0.08f, 0.7f, 0.08f, Oak);
            for (var i = 0; i < 11; i++)
            {
                var side = i % 2 == 0 ? 1f : -1f;
                var x = -1.9f + i * 0.38f;
                Round(p.Root, "Plate", new Vector3(x, 0.765f + i % 3 * 0.003f, side * 0.4f), 0.26f, 0.012f, Surface("plate-shell", new Color(0.82f, 0.82f, 0.78f)), Quaternion.identity);
                p.Prop(i % 3 == 0 ? "painted_wooden_chair_01" : "painted_wooden_chair_02", x + (i % 3 - 1) * 0.12f, 0f, side * (1.35f + i % 4 * 0.12f), side > 0f ? South + East * 0.4f * (i % 3 - 1) : North + West * 0.4f * (i % 3 - 1));
            }
            // It knows somebody is there from how the others talk. It has not known what to put.
            p.Prop("painted_wooden_chair_01", -2.95f, 0f, -0.1f, East + South * 0.35f);
            p.Box("Your cushion", -2.93f, 0.52f, -0.1f, 0.36f, 0.09f, 0.36f, Surface("cushion-cloth", new Color(0.56f, 0.32f, 0.20f), true), false, 20f);
            Round(p.Root, "The mug that doesn't leak", new Vector3(-2.0f, 0.81f, -0.12f), 0.085f, 0.1f, Surface("mug-1-shell", Pink), Quaternion.identity);
            Ball(p.Root, "Egg", new Vector3(-1.98f, 0.80f, 0.12f), new Vector3(0.045f, 0.06f, 0.045f), Surface("egg-shell", new Color(0.80f, 0.60f, 0.44f)));

            // The deputy regional director, folded, in the corner where he was put.
            p.Figure("figure-director", 3.9f, -2.9f, 312f, "kneeling-inspecting", 0.5f);
            // Jo: a cardigan, a voice, and two very good hands.
            p.Figure("figure-jo-heard", 2.9f, 2.85f, 12f, "looking-down", 0.4f);
            p.Box("Sink", 2.95f, 0.45f, 3.45f, 1.8f, 0.9f, 0.6f, Surface("kitchenette-shell", new Color(0.62f, 0.66f, 0.55f)), true, 3f);
            p.Box("Sink bowl", 2.95f, 0.905f, 3.42f, 0.7f, 0.03f, 0.4f, Surface("sink-metal", new Color(0.50f, 0.52f, 0.52f)), false, 3f);
            p.Prop("vintage_electric_kettle", 3.55f, 0.92f, 3.4f, South);
            p.Prop("wall_clock", -3.3f, 2.0f, 3.85f, South);

            p.Way("house", -1.2f, -3.1f, 15f);
            p.Target("window", 0f, 1.7f, 3.6f, 2.2f, 1.7f, 0.5f, 180f);
            p.Target("director", 3.8f, 0.7f, -2.85f, 0.9f, 1.3f, 0.9f, 315f);
            p.Target("jo", 2.9f, 1.25f, 2.8f, 0.7f, 1.1f, 0.6f, 180f);
            p.Target("chairs", 0.9f, 0.9f, 0f, 2.2f, 0.45f, 1.2f, 180f);
            p.Target("you", -2.45f, 0.8f, -0.05f, 1.2f, 0.7f, 0.7f, 270f);
            Exit(p, -4.4f, 1.45f, -2.9f, 60f);
            p.Lamp("Sun", 0f, 2.5f, 3.5f, 5200f, 13f, new Color(1f, 0.84f, 0.52f), true);
            p.Lamp("Sun on the floor", 0f, 2.7f, 0f, 900f, 9f, new Color(1f, 0.88f, 0.62f), false, false);
            p.RecordingAir(4.6f, 12f, new Color(1f, 0.96f, 0.84f), 60f);
            return p;
        }

        // ---- The switch hall in 1964, and in 1991 ---------------------------------------------------------------

        private static PlaceBuilder Desk64(Transform root, int slot)
        {
            var p = Recording(root, slot, "desk64", "The night desk, October 1964", new Vector3(0f, 2.6f, 0f), new Vector3(9f, 5.2f, 28f), 6f);
            SwitchHall(p, true, number => false, number => number != 9);
            p.Door("Stairs door", -1.6f, 0f, -13.97f, 0f, Oak, Oak);
            var poses = new[] { "typing", "sitting-talking", "sitting-idle", "typing", "sit-to-type" };
            for (var number = 1; number <= 20; number++)
            {
                if (number == 9) continue;
                p.Figure("figure-operator", 2.62f, PositionZ(number), 90f, poses[number % poses.Length], number == 5 || number % 5 == 4 ? 0.9f : number % 7 / 8f);
            }
            // Miss Pike, at a table by nine, with a microphone in front of her.
            var z = PositionZ(9);
            var table = p.Group("Microphone table", 1.15f, 0f, z, 0f);
            p.Box(table, "Table top", 0f, 0.74f, 0f, 0.6f, 0.04f, 0.8f, Oak, true);
            foreach (var x in new[] { -0.25f, 0.25f }) foreach (var d in new[] { -0.34f, 0.34f }) p.Box(table, "Table leg", x, 0.37f, d, 0.05f, 0.74f, 0.05f, Oak);
            Microphone(p, table, 0f, 0.76f, 0f, 90f);
            var recorder = Group(table, "Tape recorder", new Vector3(-0.05f, 0.2f, 0.6f));
            p.Box(recorder, "Recorder case", 0f, 0.14f, 0f, 0.46f, 0.28f, 0.4f, Surface("recorder-shell", new Color(0.36f, 0.38f, 0.32f)), true);
            foreach (var d in new[] { -0.1f, 0.1f }) Round(recorder, "Spool", new Vector3(0f, 0.30f, d), 0.17f, 0.015f, Surface("spool-shell", new Color(0.62f, 0.56f, 0.40f)), Quaternion.identity);
            p.Figure("figure-nell-1964", 1.85f, z, 270f, "standing-idle", 0.2f);
            p.Figure("figure-hallam-1964", 1.55f, PositionZ(14), 205f, "neutral-idle", 0.3f);
            p.Box("Her pencil", 1.62f, 1.66f, PositionZ(14) + 0.09f, 0.008f, 0.008f, 0.13f, Surface("pencil-yellow", Yellow), false, 30f);
            Bound(p, -3.4f, 3.0f, -13.8f, 13.8f);
            p.Way("house", -1.2f, -4.6f, 25f);
            p.Target("girls", 2.6f, 1.15f, -3.4f, 0.8f, 1.0f, 4.4f, 270f);
            p.Target("nell", 1.6f, 1.25f, z, 0.9f, 1.0f, 0.7f, 270f);
            p.Target("hallam", 1.55f, 1.3f, PositionZ(14), 0.6f, 1.2f, 0.6f, 230f);
            Exit(p, -2.4f, 1.45f, -5.2f, 50f);
            for (var i = 0; i < 5; i++) p.Lamp("Globe light", 0f, 3.5f, -9.8f + i * 5.6f, 1500f, 10f, Warm, i > 0 && i < 4);
            p.RecordingAir(4.4f, -78f, new Color(1f, 0.92f, 0.78f), 40f);
            p.Sound("loop-racks", -3.5f, 1.5f, 0f, 0.4f, 12f);
            return p;
        }

        internal static void Microphone(PlaceBuilder p, Transform parent, float x, float y, float z, float yaw)
        {
            var stand = Group(parent, "Microphone", new Vector3(x, y, z), yaw);
            Round(stand, "Microphone foot", new Vector3(0f, 0.01f, 0f), 0.13f, 0.02f, Steel, Quaternion.identity);
            Run(stand, "Microphone stem", 0.014f, Brass, new Vector3(0f, 0.01f, 0f), new Vector3(0f, 0.2f, 0f));
            p.Box(stand, "Microphone head", 0f, 0.26f, 0f, 0.08f, 0.13f, 0.05f, Surface("microphone-metal", new Color(0.34f, 0.35f, 0.36f)));
        }

        private static PlaceBuilder Desk91(Transform root, int slot)
        {
            var p = Recording(root, slot, "desk91", "Position fourteen, 1991", new Vector3(0f, 2.6f, 0f), new Vector3(9f, 5.2f, 28f), 6f);
            SwitchHall(p, false, number => number != 14, number => number == 14);
            var at = PositionZ(14);
            p.Figure("figure-hallam-1991", 2.62f, at, 90f, "sitting-idle", 0.3f);
            Microphone(p, p.Root, 3.42f, 0.795f, at + 0.18f, 250f);
            Round(p.Root, "Cup of tea", new Vector3(3.40f, 0.835f, at - 0.30f), 0.08f, 0.075f, Surface("cup-white-shell", Bone), Quaternion.identity);
            Round(p.Root, "Tea", new Vector3(3.40f, 0.872f, at - 0.30f), 0.066f, 0.004f, Surface("tea-surface", new Color(0.30f, 0.14f, 0.06f)), Quaternion.identity);
            var wool = Surface("green-coat-cloth", new Color(0.13f, 0.30f, 0.19f), true);
            var knitting = p.Group("Knitting", 2.98f, 0.68f, at - 0.2f, 12f);
            p.Box(knitting, "Glove", 0f, 0f, 0f, 0.10f, 0.02f, 0.16f, wool);
            p.Box(knitting, "Thumb", 0.06f, 0.005f, 0.02f, 0.03f, 0.02f, 0.06f, wool);
            Run(knitting, "Needle", 0.006f, Brass, new Vector3(-0.12f, 0.02f, 0.09f), new Vector3(0.12f, 0.05f, 0.07f));
            Run(knitting, "Needle", 0.006f, Brass, new Vector3(-0.11f, 0.05f, 0.06f), new Vector3(0.12f, 0.02f, 0.10f));
            Ball(p.Root, "Wool", new Vector3(2.95f, 0.05f, at + 0.45f), Vector3.one * 0.1f, wool);
            Ball(p.Root, "Lamp fourteen", new Vector3(3.81f, 1.02f, at), Vector3.one * 0.055f, Surface("lamp-fourteen", new Color(4.6f, 2.9f, 0.7f)));
            Bound(p, -3.4f, 3.7f, -13.8f, 13.8f);
            p.Way("house", 0.4f, at - 3.0f, 30f);
            p.Target("hallam", 2.6f, 1.15f, at, 0.7f, 0.8f, 0.55f, 270f);
            p.Target("knitting", 2.88f, 0.72f, at - 0.38f, 0.5f, 0.26f, 0.36f, 270f);
            p.Target("microphone", 3.20f, 1.0f, at + 0.50f, 0.6f, 0.4f, 0.4f, 270f);
            Exit(p, -0.6f, 1.45f, at - 3.2f, 45f);
            p.Prop("desk_lamp_arm_01", 3.55f, 0.79f, at + 0.62f, West);
            p.Lamp("Desk light", 3.15f, 1.55f, at + 0.35f, 520f, 6.5f, Warm, true);
            p.Lamp("Hall light", 0f, 3.8f, at - 2f, 160f, 9f, Cold, true);
            p.RecordingAir(3.4f, -40f, new Color(1f, 0.94f, 0.84f), 24f);
            return p;
        }
    }
}
