using System;
using System.Collections.Generic;
using System.Linq;
using CommonHouse.House;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using static CommonHouse.Editor.OfficeAssetKit;
using static CommonHouse.Editor.PlaceBuilder;

namespace CommonHouse.Editor
{
    /// <summary>The rest of the building: the stairs, the call floor, the switch hall, records, the cellar and the roof.</summary>
    internal static class HousePlaces
    {
        internal static readonly Vector3 North = Vector3.forward, South = Vector3.back, East = Vector3.right, West = Vector3.left;
        internal static readonly Color Warm = new Color(1f, 0.82f, 0.60f), Cold = new Color(0.62f, 0.76f, 1f), Red = new Color(1f, 0.16f, 0.09f);

        internal static Material Steel => Surface("steel", Ink);
        internal static Material Oak => Wood("old-oak", new Color(0.34f, 0.21f, 0.12f));
        internal static Material Brass => Surface("brass-metal", new Color(0.72f, 0.56f, 0.28f));
        internal static Material Paper => Surface("paper-sheet", new Color(0.86f, 0.83f, 0.72f));
        internal static Material Cream => Plaster("stair-plaster", new Color(0.72f, 0.68f, 0.56f));
        internal static Material Green => Surface("dado-shell", new Color(0.15f, 0.26f, 0.21f));
        internal static Material Concrete => Plaster("worn-concrete", new Color(0.47f, 0.47f, 0.45f));
        internal static Material Dark => Surface("dead-lamp", new Color(0.10f, 0.10f, 0.11f));

        public static IEnumerable<PlaceBuilder> Build(Transform root)
        {
            yield return Stairs(root, 1);
            yield return Calls(root, 2);
            yield return Hall(root, 3);
            yield return Records(root, 4);
            yield return Cellar(root, 5);
            yield return Roof(root, 6);
        }

        // ---- The back stairs ------------------------------------------------------------------------

        private const float Storey = 3.4f, Rise = 0.17f, Going = 0.36f;

        private static PlaceBuilder Stairs(Transform root, int slot)
        {
            var p = new PlaceBuilder(root, "stairs", "The back stairs", slot, new Vector3(0f, 8.2f, 0f), new Vector3(5.8f, 17.6f, 7.8f), true);
            p.Room(-2.6f, 2.6f, -3.6f, 3.6f, 16.8f, Concrete, Cream, Cream);
            var nosing = Surface("stair-nosing", new Color(0.20f, 0.20f, 0.20f));
            void Rail(float x, float z0, float y0, float z1, float y1)
            {
                Run(p.Root, "Handrail", 0.05f, Oak, new Vector3(x, y0 + 0.95f, z0), new Vector3(x, y1 + 0.95f, z1));
                for (var i = 0; i < 6; i++)
                {
                    var share = (i + 0.5f) / 6f;
                    p.Box("Baluster", x, Mathf.Lerp(y0, y1, share) + 0.47f, Mathf.Lerp(z0, z1, share), 0.025f, 0.94f, 0.025f, Steel);
                }
                var edge = p.Group("Unseen edge", x, (y0 + y1) / 2f + 0.55f, (z0 + z1) / 2f);
                edge.localRotation = Quaternion.LookRotation(new Vector3(0f, y1 - y0, z1 - z0));
                edge.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.05f, 1.1f, Vector3.Distance(new Vector3(0f, y0, z0), new Vector3(0f, y1, z1)));
            }
            void Flight(float x, float bottom, float direction)
            {
                var from = -1.8f * direction;
                for (var i = 0; i < 10; i++)
                {
                    var top = bottom + Rise * (i + 1);
                    var z = from + direction * Going * (i + 0.5f);
                    p.Box("Step", x, top - 0.1f, z, 1.9f, 0.2f, Going + 0.02f, Concrete, true);
                    p.Box("Nosing", x, top + 0.002f, z - direction * (Going / 2f - 0.02f), 1.9f, 0.012f, 0.05f, nosing);
                    // The gloss paint on the wall climbs with the steps.
                    p.Box("Dado", x > 0f ? 2.585f : -2.585f, top + 0.5f, z, 0.03f, 1.2f, Going, Green);
                }
                var under = p.Box("Underside", x, bottom + 0.66f, 0f, 1.9f, 0.06f, 3.98f, Cream);
                under.transform.localRotation = Quaternion.Euler(-25.3f * direction, 0f, 0f);
                Rail(Mathf.Sign(x) * 0.5f, from, bottom, -from, bottom + 1.7f);
            }
            for (var floor = 0; floor < 4; floor++)
            {
                var bottom = floor * Storey;
                Flight(1.45f, bottom, 1f);
                p.Box("Half landing", 0f, bottom + 1.6f, 2.7f, 5.2f, 0.2f, 1.8f, Concrete, true);
                p.Box("Dado", 0f, bottom + 1.7f + 0.6f, 3.585f, 5.2f, 1.2f, 0.03f, Green);
                foreach (var side in new[] { -1f, 1f }) p.Box("Dado", side * 2.585f, bottom + 1.7f + 0.6f, 2.7f, 0.03f, 1.2f, 1.8f, Green);
                Flight(-1.45f, bottom + 1.7f, -1f);
                p.Box("Landing", 0f, bottom + Storey - 0.1f, -2.7f, 5.2f, 0.2f, 1.8f, Concrete, true);
                RailAcross(p, -0.5f, 0.5f, bottom + 1.7f, 1.82f);
            }
            for (var floor = 0; floor <= 4; floor++)
            {
                var level = floor * Storey;
                if (floor > 0) RailAcross(p, -0.5f, floor == 4 ? 2.6f : 0.5f, level, -1.82f);
                foreach (var side in new[] { -1f, 1f }) p.Box("Dado", side * 2.585f, level + 0.6f, -2.7f, 0.03f, 1.2f, 1.8f, Green);
                p.Box("Dado", 0f, level + 0.6f, -3.585f, 5.2f, 1.2f, 0.03f, Green);
                Letters(p.Root, new[] { "G", "1", "2", "3", "R" }[floor], new Vector3(1.25f, level + 1.95f, -3.57f), 0.62f, Surface("stair-number", new Color(0.36f, 0.15f, 0.12f)), 0f);
            }
            var leaf = Surface("fire-door-shell", new Color(0.29f, 0.33f, 0.30f));
            var doors = new[] { ("ground", "GROUND", "house"), ("first", "CALLS", "calls"), ("second", "SWITCH HALL", "hall"), ("third", "RECORDS", "records"), ("roof", "ROOF", "roof") };
            for (var floor = 0; floor < doors.Length; floor++)
            {
                var (id, sign, place) = doors[floor];
                var level = floor * Storey;
                p.Door("Door " + id, -0.9f, level, -3.57f, 0f, floor == 2 ? Oak : leaf, floor == 2 ? Oak : Steel, floor < 2);
                Plate(p.Root, "stairs-" + id, new[] { sign }, new Vector3(-0.9f, level + 2.36f, -3.56f), 0.16f, Bone, new Color(0.10f, 0.13f, 0.14f), 0f);
                p.Target(id, -0.9f, level + 1.05f, -3.5f, 1f, 2.05f, 0.14f);
                p.Way(place, -0.9f, -2.6f, 0f, level);
            }
            Plate(p.Root, "switch-hall-visitors", new[] { "VISITORS BY", "APPOINTMENT" }, new Vector3(-0.9f, 2f * Storey + 1.5f, -3.5f), 0.17f, new Color(0.88f, 0.76f, 0.46f), new Color(0.16f, 0.09f, 0.05f), 0f);
            var shut = p.Group("Padlock", -0.5f, 2f * Storey + 0.98f, -3.44f);
            p.Box(shut, "Hasp", -0.03f, 0.03f, -0.03f, 0.16f, 0.04f, 0.015f, Surface("new-steel", new Color(0.66f, 0.70f, 0.74f)));
            p.Box(shut, "Padlock", 0f, -0.04f, 0.01f, 0.065f, 0.075f, 0.03f, Surface("new-steel", new Color(0.66f, 0.70f, 0.74f)));
            p.When("!HC-S03", shut);

            // The grey box on the second landing, and the cable that goes through the wall beside the door.
            var grey = Surface("grey-box-shell", new Color(0.42f, 0.44f, 0.45f));
            p.Box("Grey box", 0.45f, 2f * Storey + 1.45f, -3.5f, 0.42f, 0.55f, 0.18f, grey);
            p.Box("Grey box lid", 0.45f, 2f * Storey + 1.45f, -3.4f, 0.38f, 0.5f, 0.02f, Surface("grey-lid-shell", new Color(0.50f, 0.52f, 0.52f)));
            Plate(p.Root, "box-14", new[] { "14" }, new Vector3(0.45f, 2f * Storey + 1.58f, -3.385f), 0.08f, Ink, new Color(0.88f, 0.76f, 0.46f), 0f);
            var rubber = Surface("cable-rubber", new Color(0.06f, 0.06f, 0.065f));
            Run(p.Root, "Cable", 0.05f, rubber, new Vector3(0.45f, 2f * Storey + 1.18f, -3.5f), new Vector3(0.45f, 2f * Storey + 0.5f, -3.5f), new Vector3(-0.24f, 2f * Storey + 0.5f, -3.5f), new Vector3(-0.24f, 2f * Storey + 0.5f, -3.7f));
            Run(p.Root, "Cable riser", 0.035f, rubber, new Vector3(0.52f, 0f, -3.5f), new Vector3(0.52f, 2f * Storey + 1.2f, -3.5f));
            p.Target("box", 0.45f, 2f * Storey + 1.35f, -3.42f, 0.6f, 0.8f, 0.3f);

            // Nell's bucket, on its rope down the well.
            var rope = Surface("rope-cloth", new Color(0.62f, 0.54f, 0.38f));
            p.Box("Rope arm", 0f, 3f * Storey + 1.05f, -1.5f, 0.06f, 0.06f, 0.75f, Oak);
            Run(p.Root, "Rope", 0.016f, rope, new Vector3(0f, 3f * Storey + 1.03f, -1.2f), new Vector3(0f, 1.36f, -1.2f));
            p.Prop("wooden_bucket_01", 0f, 0.82f, -1.2f, South, 0.8f);
            Run(p.Root, "Bucket handle", 0.012f, Steel, new Vector3(-0.14f, 1.10f, -1.2f), new Vector3(-0.09f, 1.32f, -1.2f), new Vector3(0f, 1.37f, -1.2f), new Vector3(0.09f, 1.32f, -1.2f), new Vector3(0.14f, 1.10f, -1.2f));
            Round(p.Root, "Bell", new Vector3(0.1f, 1.26f, -1.24f), 0.05f, 0.05f, Brass, Quaternion.identity);
            p.Target("bucket", 0f, 1.08f, -1.2f, 0.5f, 0.6f, 0.45f, 180f);

            // Nine generations of pencil, on the first half landing.
            var pencil = Surface("pencil-marks", new Color(0.20f, 0.20f, 0.22f));
            foreach (var (text, x, y, size) in new[] { ("FAULTS ARE ON STRIKE", -0.7f, 3.55f, 0.085f), ("MOIRA IS A STAR", 0.5f, 3.38f, 0.06f), ("MIND THE STEP", -0.5f, 3.22f, 0.07f), ("MIND THE OTHER STEP", 0.35f, 3.09f, 0.05f), ("HELLO, IVO", -0.2f, 2.98f, 0.035f) })
                Letters(p.Root, text, new Vector3(x, y, 3.585f), size, pencil, 180f, 0.004f);
            p.Target("scrawl", 0f, 3.27f, 3.5f, 2.2f, 0.8f, 0.14f, 180f);

            // Under the stairs: what the building could not throw away.
            p.Edge(-1.05f, 1f, -0.35f, 3.1f, 2f, 0.1f);
            p.Prop("plastic_crate_01", -1.9f, 0f, 0.2f, South);
            p.Prop("cardboard_box_01", -1.2f, 0f, 0.3f, South);
            p.Prop("SchoolChair_01", -1.6f, 0f, 1.2f, South + East * 0.6f);
            p.Prop("SchoolChair_01", -0.5f, 0f, 1.5f, West);
            p.Prop("worn_metal_rack", -1.4f, 0f, 3.2f, South);
            p.Prop("metal_toolbox", 2.2f, Storey, -3.2f, West);
            p.Prop("watering_can_metal_01", -2.2f, 4f * Storey, -3.2f, East);
            p.Prop("potted_plant_02", 2.2f, 3f * Storey, -3.2f, West);

            for (var floor = 0; floor <= 4; floor++)
            {
                var level = floor * Storey;
                var lit = floor != 1;
                var bulkhead = p.Group("Bulkhead " + floor, 2.45f, level + 2.55f, -2.7f);
                p.Box(bulkhead, "Bulkhead back", 0.06f, 0f, 0f, 0.06f, 0.2f, 0.3f, Steel);
                p.Box(bulkhead, "Bulkhead glass", 0f, 0f, 0f, 0.09f, 0.13f, 0.22f, lit ? Surface("bulkhead-lit", new Color(3.4f, 2.7f, 1.7f)) : Dark);
                if (lit) p.Lamp("Landing light", 2.2f, level + 2.5f, -2.7f, floor == 3 ? 700f : 480f, 8f, Warm, floor == 0 || floor == 3);
                p.Lamp("Half landing light", 0f, level + 3.9f, 3.0f, lit ? 160f : 60f, 5f, Cold, false, floor < 4);
            }
            // What comes under the door of the call floor.
            p.Box("Red under the door", -0.9f, Storey + 0.012f, -3.42f, 0.86f, 0.012f, 0.2f, Surface("red-spill", new Color(1.6f, 0.12f, 0.07f)));
            p.Lamp("Red under the door", -0.9f, Storey + 0.25f, -3.2f, 60f, 2.4f, Red, false, false);
            p.Sound("loop-racks", 0f, 2f * Storey, -3f, 0.15f, 6f);
            return p;
        }

        private static void RailAcross(PlaceBuilder p, float x0, float x1, float level, float z)
        {
            Run(p.Root, "Handrail", 0.05f, Oak, new Vector3(x0, level + 0.95f, z), new Vector3(x1, level + 0.95f, z));
            for (var x = x0 + 0.12f; x < x1; x += 0.25f) p.Box("Baluster", x, level + 0.47f, z, 0.025f, 0.94f, 0.025f, Steel);
            p.Edge((x0 + x1) / 2f, level + 0.55f, z, x1 - x0, 1.1f, 0.06f);
        }

        // ---- The call floor -------------------------------------------------------------------------

        /// <summary>Forty desks in fours. Awake, it is the first day: lamps on, and the queue at 211.</summary>
        internal static void CallFloor(PlaceBuilder p, bool awake, float south = -8f)
        {
            var carpet = Surface("calls-carpet", new Color(0.22f, 0.25f, 0.31f), true);
            var wall = Plaster("calls-wall", new Color(0.62f, 0.63f, 0.60f));
            var tiles = Patterned("calls-ceiling", new Color(0.70f, 0.71f, 0.68f), 64, 64, 1.6f, (x, y) => x % 64 < 2 || y % 64 < 2 ? 0.5f : 0.84f + Noise(x * 3, y * 5) * 1.3f);
            p.Floor(-12f, 12f, -8f, 8f, 0f, carpet);
            p.Box("Ceiling", 0f, 3.1f, 0f, 24.4f, 0.2f, 16.4f, tiles);
            p.Wall("Wall", new Vector2(-12.1f, -8.1f), new Vector2(12.1f, -8.1f), 0f, 3f, wall);
            p.Wall("Wall", new Vector2(-12.1f, -8.1f), new Vector2(-12.1f, 8.1f), 0f, 3f, wall);
            p.Wall("Wall", new Vector2(12.1f, -8.1f), new Vector2(12.1f, 8.1f), 0f, 3f, wall);
            p.Wall("Window wall", new Vector2(-12.1f, 8.1f), new Vector2(12.1f, 8.1f), 0f, 3f, wall,
                Enumerable.Range(0, 7).Select(i => (0.9f + i * 3.3f, 3.5f + i * 3.3f, 0.95f, 2.45f)).ToArray());
            for (var i = 0; i < 7; i++)
            {
                var x = -12.1f + 2.2f + i * 3.3f;
                p.Box("Window bar", x, 1.7f, 8.1f, 0.05f, 1.5f, 0.06f, Steel);
                p.Box("Window sill", x, 0.93f, 7.95f, 2.7f, 0.05f, 0.3f, Surface("calls-sill-shell", Bone));
                for (var slat = 0; slat < (i * 5 + 2) % 7 + 2; slat++) p.Box("Blind", x, 2.42f - slat * 0.07f, 7.98f, 2.5f, 0.045f, 0.012f, Surface("calls-blind", new Color(0.55f, 0.54f, 0.48f)));
                // Night, a hand's breadth from the glass.
                p.Edge(x, 1.7f, 8.12f, 2.6f, 1.5f, 0.1f);
            }
            var lamp = Surface("calls-tube-lit", new Color(4.2f, 4.1f, 3.7f));
            for (var x = -9f; x <= 9f; x += 6f)
            foreach (var z in new[] { -5f, 0f, 5f })
            {
                var on = awake && !(Mathf.Approximately(x, 9f) && Mathf.Approximately(z, 0f)) && (x + z * 2f) % 9f != 1f;
                p.Box("Ceiling light", x, 2.985f, z, 1.2f, 0.04f, 0.6f, on ? lamp : Dark);
            }

            var random = new System.Random(14);
            var number = 0;
            foreach (var x in new[] { -8.2f, -4.1f, 0f, 4.1f })
            foreach (var z in new[] { -4.9f, 0f, 4.9f })
            {
                // The door is where one island would be, and the training room where another would.
                if (x < -8f && z != 0f) continue;
                Island(p, x, z, ref number, random, awake);
            }

            // The supervisor's glass office, at the end where everybody could be seen.
            var frame = Surface("calls-frame-metal", new Color(0.46f, 0.48f, 0.48f));
            foreach (var (x, z, w, d) in new[] { (7.6f, 0f, 0.08f, 6.6f), (9.8f, -3.3f, 4.4f, 0.08f), (9.8f, 3.3f, 4.4f, 0.08f) })
            {
                p.Box("Office panel", x, 0.45f, z, w, 0.9f, d, Surface("calls-panel-shell", new Color(0.52f, 0.52f, 0.47f)), true);
                p.Box("Office rail", x, 0.93f, z, w + 0.03f, 0.05f, d + 0.03f, frame);
                p.Box("Office rail", x, 2.5f, z, w + 0.03f, 0.06f, d + 0.03f, frame);
                p.Box("Office head", x, 2.75f, z, w, 0.46f, d, Surface("calls-panel-shell", Color.white), true);
                Glass(p, "Office glass", x, 1.72f, z, w * 0.3f, 1.54f, d * 0.995f);
            }
            for (var z = -3.3f; z <= 3.35f; z += 1.1f) p.Box("Office post", 7.6f, 1.72f, z, 0.09f, 1.6f, 0.05f, frame);
            var desk = Group(p.Root, "Supervisor's desk", new Vector3(9.9f, 0f, 0.4f), 90f);
            p.Box(desk, "Desk top", 0f, 0.74f, 0f, 1.9f, 0.05f, 0.9f, Surface("calls-desk", new Color(0.60f, 0.51f, 0.38f), true), true);
            foreach (var x in new[] { -0.85f, 0.85f }) p.Box(desk, "Desk side", x, 0.36f, 0f, 0.05f, 0.72f, 0.85f, frame, true);
            Screen(p, desk, 0.5f, 0.77f, 0.05f, 180f, awake ? "calls-green-screen" : null);
            p.Box(desk, "Ledger", -0.35f, 0.785f, -0.1f, 0.34f, 0.04f, 0.26f, Surface("ledger-cloth", new Color(0.30f, 0.12f, 0.12f)));
            for (var i = 0; i < 2; i++) TelephoneSet(p, desk, -0.7f + i * 0.28f, 0.765f, 0.2f, 180f);
            var tartan = Patterned("tartan-cloth", new Color(0.62f, 0.16f, 0.14f), 16, 16, 14f, (x, y) => (x % 8 < 2 ? 0.45f : 0.9f) * (y % 8 < 2 ? 0.55f : 1f));
            if (!awake)
                foreach (var side in new[] { -0.07f, 0.07f })
                {
                    p.Box("Slipper", 10.55f, 0.035f, 0.35f + side, 0.26f, 0.05f, 0.1f, tartan);
                    p.Box("Slipper toe", 10.46f, 0.075f, 0.35f + side, 0.12f, 0.05f, 0.1f, tartan);
                }
            p.OfficeChair(10.9f, 0.4f, awake ? 200f : 270f, Surface("calls-seat-cloth", new Color(0.20f, 0.23f, 0.29f), true));
            p.Prop("metal_toolbox", 11.6f, 0f, -2.8f, West);

            // The wallboard, over the glass, where nobody on the floor could help seeing it.
            p.Box("Wallboard case", 7.35f, 2.36f, 0f, 0.14f, 0.82f, 2.9f, Surface("wallboard-shell", new Color(0.05f, 0.05f, 0.055f)));
            Plate(p.Root, awake ? "wallboard-screen-day" : "wallboard-screen", awake ? new[] { "CALLS WAITING 211", "LONGEST WAIT  4:51:07" } : new[] { "CALLS WAITING     1", "LONGEST WAIT 124:11:22" },
                new Vector3(7.27f, 2.36f, 0f), 0.62f, new Color(1f, 0.10f, 0.05f), new Color(0.02f, 0.004f, 0.003f), 270f, 1.6f);
            p.Box("Wallboard clock case", 7.35f, 2.12f, -2.12f, 0.12f, 0.34f, 0.74f, Surface("wallboard-shell", new Color(0.05f, 0.05f, 0.055f)));
            Plate(p.Root, awake ? "wallboard-clock-day" : "wallboard-clock", new[] { awake ? "16:52" : "15:02" }, new Vector3(7.28f, 2.12f, -2.12f), 0.24f, new Color(1f, 0.10f, 0.05f), new Color(0.02f, 0.004f, 0.003f), 270f, 1.6f);
        }

        /// <summary>Four desks back to back, with screens, telephones, and whatever was left on them.</summary>
        private static void Island(PlaceBuilder p, float x, float z, ref int number, System.Random random, bool awake)
        {
            var top = Surface("calls-desk", new Color(0.60f, 0.51f, 0.38f), true);
            var cloth = Surface("calls-screen-fabric", new Color(0.30f, 0.38f, 0.40f), true);
            var island = p.Group("Island", x, 0f, z);
            p.Box(island, "Divider", 0f, 0.65f, 0f, 2.9f, 1.3f, 0.05f, cloth, true);
            p.Box(island, "Divider", 0f, 0.65f, 0f, 0.05f, 1.3f, 1.7f, cloth, true);
            foreach (var side in new[] { -1f, 1f })
            foreach (var end in new[] { -1f, 1f })
            {
                number++;
                var yaw = side > 0f ? 0f : 180f;
                var desk = Group(island, "Desk " + number, new Vector3(end * 0.74f, 0f, side * 0.42f), yaw);
                p.Box(desk, "Desk top", 0f, 0.72f, 0f, 1.4f, 0.04f, 0.78f, top, true);
                p.Box(desk, "Desk leg", 0.62f, 0.35f, 0.3f, 0.05f, 0.7f, 0.05f, Steel);
                p.Box(desk, "Desk leg", -0.62f, 0.35f, 0.3f, 0.05f, 0.7f, 0.05f, Steel);
                // The player's own side of the desk is +z here, so screens face that way.
                Screen(p, desk, -0.1f, 0.74f, -0.08f, 180f + random.Next(-12, 13), awake && random.Next(3) > 0 ? "calls-green-screen" : null);
                TelephoneSet(p, desk, 0.45f, 0.74f, 0.08f, 180f + random.Next(-20, 21));
                if (random.Next(3) > 0) p.Box(desk, "Pad", -0.48f, 0.745f, 0.18f, 0.21f, 0.01f, 0.29f, Paper, false, random.Next(-25, 26));
                if (random.Next(3) == 0) Round(desk, "Mug", new Vector3(0.24f, 0.785f, 0.22f), 0.08f, 0.09f, Surface("mug-" + random.Next(3) + "-shell", new[] { Bone, Pink, Teal }[random.Next(3)]), Quaternion.identity);
                if (random.Next(4) == 0) p.Box(desk, "Card on the screen", -0.36f, 1.08f, -0.36f, 0.14f, 0.1f, 0.01f, Surface("card-yellow", Yellow));
                Plate(desk, "desk-" + number, new[] { number.ToString("00") }, new Vector3(0.62f, 1.2f, -0.385f), 0.07f, Ink, Bone, 0f);
                var pushed = awake ? 0.68f : 0.75f + random.Next(70) / 100f;
                if (number == 14 && !awake) pushed = 0.72f;
                var at = desk.localPosition + island.localPosition + Quaternion.Euler(0f, yaw, 0f) * new Vector3(random.Next(-20, 21) / 100f, 0f, pushed);
                // Somebody has just got up from this one, and is standing where it was.
                if (awake && Vector3.Distance(at, new Vector3(-4.85f, 0f, -3.75f)) < 0.6f) at += new Vector3(-0.35f, 0f, 0.5f);
                p.OfficeChair(at.x, at.z, yaw + 180f + (number == 14 ? 12f : random.Next(awake ? -20 : -110, awake ? 21 : 111)), Surface("calls-seat-cloth", new Color(0.20f, 0.23f, 0.29f), true));
                if (awake) continue;
                if (number == 14)
                {
                    CoatOnChair(p, at.x, at.z, yaw + 192f);
                    p.Target("coat", at.x, 0.75f, at.z, 0.7f, 0.9f, 0.7f, yaw);
                }
                if (number == 22) p.Box("Cardigan", at.x, 0.78f, at.z, 0.44f, 0.5f, 0.16f, Surface("cardigan-cloth", new Color(0.52f, 0.30f, 0.36f), true), false, yaw + 160f);
            }
        }

        private static void CoatOnChair(PlaceBuilder p, float x, float z, float yaw)
        {
            var wool = Surface("green-coat-cloth", new Color(0.13f, 0.30f, 0.19f), true);
            var coat = p.Group("Green coat", x, 0f, z, yaw);
            p.Box(coat, "Shoulders", 0f, 1.02f, -0.25f, 0.5f, 0.1f, 0.15f, wool);
            p.Box(coat, "Collar", 0f, 1.08f, -0.23f, 0.24f, 0.08f, 0.13f, wool);
            p.Box(coat, "Back", 0f, 0.62f, -0.29f, 0.48f, 0.82f, 0.05f, wool);
            p.Box(coat, "Front", -0.15f, 0.70f, -0.17f, 0.18f, 0.62f, 0.04f, wool);
            p.Box(coat, "Front", 0.15f, 0.70f, -0.17f, 0.18f, 0.62f, 0.04f, wool);
            foreach (var side in new[] { -1f, 1f })
            {
                p.Box(coat, "Sleeve", side * 0.28f, 0.72f, -0.23f, 0.11f, 0.62f, 0.12f, wool);
                p.Box(coat, "Cuff", side * 0.28f, 0.42f, -0.23f, 0.13f, 0.06f, 0.14f, wool);
            }
        }

        /// <summary>A fat grey screen; lit when it has a picture.</summary>
        internal static void Screen(PlaceBuilder p, Transform desk, float x, float y, float z, float yaw, string picture, float size = 1f)
        {
            var set = Group(desk, "Screen", new Vector3(x, y, z), yaw);
            var shell = Surface("crt-shell", new Color(0.50f, 0.49f, 0.43f), true);
            p.Box(set, "Case", 0f, 0.2f * size, 0f, 0.36f * size, 0.33f * size, 0.30f * size, shell);
            p.Box(set, "Case back", 0f, 0.2f * size, 0.2f * size, 0.26f * size, 0.24f * size, 0.14f * size, shell);
            p.Box(set, "Foot", 0f, 0.02f, 0f, 0.24f * size, 0.04f, 0.22f * size, shell);
            Material face;
            if (picture == null) face = Surface("crt-dead-screen", new Color(0.035f, 0.045f, 0.045f));
            else
            {
                face = Surface("sign-" + picture, new Color(0.25f, 1.25f, 0.45f));
                face.SetTexture("_MainTex", OfficeAssetKit.Texture("sign-" + picture, 64, 64, (a, b) => a > 5 && a < 58 && b > 8 && b < 58 && b % 6 < 3 && a % 5 < 4 && a < 14 + (b / 6 * 29 % 44) ? Color.white : Color.white * 0.05f));
            }
            p.Box(set, "Face", 0f, 0.21f * size, -0.153f * size, 0.29f * size, 0.23f * size, 0.008f, face);
            p.Box(set, "Keys", 0f, 0.02f, -0.30f * size, 0.38f * size, 0.03f, 0.14f * size, shell);
            p.Box(set, "Key rows", 0f, 0.038f, -0.30f * size, 0.34f * size, 0.008f, 0.11f * size, Surface("keycaps", Ink));
        }

        internal static void TelephoneSet(PlaceBuilder p, Transform desk, float x, float y, float z, float yaw)
        {
            var set = Group(desk, "Telephone", new Vector3(x, y, z), yaw);
            var shell = Surface("telephone-shell", new Color(0.16f, 0.17f, 0.18f));
            p.Box(set, "Body", 0f, 0.035f, 0f, 0.18f, 0.06f, 0.2f, shell);
            p.Box(set, "Receiver", -0.05f, 0.085f, 0f, 0.05f, 0.04f, 0.21f, shell);
            p.Box(set, "Buttons", 0.045f, 0.069f, -0.01f, 0.07f, 0.008f, 0.11f, Surface("telephone-buttons", new Color(0.62f, 0.62f, 0.58f)));
        }

        private static PlaceBuilder Calls(Transform root, int slot)
        {
            var p = new PlaceBuilder(root, "calls", "First floor: the call floor", slot, new Vector3(0f, 1.5f, 0f), new Vector3(24f, 3f, 16f), true);
            CallFloor(p, false);
            p.Door("Stairs door", -10.4f, 0f, -7.97f, 0f, Surface("fire-door-shell", new Color(0.29f, 0.33f, 0.30f)), Steel, true);
            Plate(p.Root, "calls-stairs", new[] { "STAIRS" }, new Vector3(-10.4f, 2.36f, -7.98f), 0.16f, Bone, new Color(0.10f, 0.30f, 0.22f), 0f);
            p.Target("door", -10.4f, 1.05f, -7.9f, 1f, 2.05f, 0.14f);
            p.Way("stairs", -10.4f, -7.0f, 25f);
            p.Target("wallboard", 7.2f, 2.0f, 0f, 0.3f, 1.6f, 2.9f, 270f);

            // The training room: a corner with a glass front, and a chair for being somebody else in.
            var frame = Surface("calls-frame-metal", new Color(0.46f, 0.48f, 0.48f));
            var panel = Surface("calls-panel-shell", new Color(0.52f, 0.52f, 0.47f));
            p.Box("Training panel", -7.0f, 0.45f, 6.35f, 0.08f, 0.9f, 3.3f, panel, true);
            Glass(p, "Training glass", -7.0f, 1.7f, 6.35f, 0.02f, 1.6f, 3.3f);
            p.Box("Training head", -7.0f, 2.75f, 6.35f, 0.08f, 0.5f, 3.3f, panel, true);
            p.Box("Training rail", -7.0f, 0.93f, 6.35f, 0.11f, 0.05f, 3.33f, frame);
            Plate(p.Root, "training-turn", new[] { "YOUR TURN", "TO BE", "THE CALLER" }, new Vector3(-11.96f, 1.75f, 6.2f), 0.62f, Ink, Yellow, 90f);
            p.Prop("SchoolChair_01", -9.9f, 0f, 6.2f, West);
            p.Prop("SchoolChair_01", -8.8f, 0f, 6.2f, East);
            p.Prop("metal_stool_01", -9.35f, 0f, 6.2f, South);
            p.Prop("portable_cassette_player", -9.35f, 0.62f, 6.2f, South);
            p.Target("training", -9.35f, 0.75f, 6.2f, 1.6f, 0.7f, 0.7f, 180f);

            var poster = p.Box("Poster", -4.2f, 1.62f, -7.98f, 0.95f, 1.3f, 0.015f, Picture("print-smile", "poster-smile"));
            poster.transform.localRotation = Quaternion.identity;
            p.Target("poster", -4.2f, 1.62f, -7.95f, 0.95f, 1.3f, 0.1f);
            foreach (var (x, lines) in new[] { (1.0f, new[] { "HAVE YOU", "SAID", "SORRY?" }), (4.6f, new[] { "4 MINUTES", "IS A", "LONG TIME" }) })
                Plate(p.Root, "calls-slogan-" + x, lines, new Vector3(x, 1.75f, -7.98f), 0.7f, Bone, new Color(0.13f, 0.33f, 0.36f), 0f);

            // MUSIC ON HOLD, DO NOT ADJUST.
            p.Box("Hold box", 7.05f, 1.35f, -7.93f, 0.4f, 0.3f, 0.15f, Surface("grey-box-shell", new Color(0.42f, 0.44f, 0.45f)));
            Round(p.Root, "Knob", new Vector3(7.14f, 1.31f, -7.84f), 0.055f, 0.04f, Surface("knob-shell", Ink), Quaternion.Euler(90f, 0f, 0f));
            Plate(p.Root, "hold-box", new[] { "MUSIC ON HOLD", "DO NOT ADJUST" }, new Vector3(7.05f, 1.43f, -7.85f), 0.075f, Ink, Bone, 0f);
            Run(p.Root, "Hold box pipe", 0.03f, frame, new Vector3(7.05f, 1.5f, -7.95f), new Vector3(7.05f, 3f, -7.95f));
            p.Target("holdbox", 7.05f, 1.35f, -7.88f, 0.6f, 0.6f, 0.2f);
            p.Target("glass", 7.6f, 1.15f, -2.3f, 0.3f, 1.2f, 1.8f, 270f);
            p.Target("window", 1.1f, 1.7f, 7.98f, 2.6f, 1.5f, 0.12f, 180f);

            // Somebody's washing, hung from the floor above.
            Run(p.Root, "Washing line", 0.012f, Surface("washing-line", Yellow), new Vector3(-3f, 2.3f, 9f), new Vector3(5f, 2.2f, 9f));
            for (var i = 0; i < 7; i++) p.Box("Washing", -1.8f + i * 0.8f, 1.95f - i % 2 * 0.05f, 9f, 0.44f, 0.66f - i % 3 * 0.14f, 0.02f, Surface("washing-" + i % 3, new[] { Bone, Pink, Teal }[i % 3]));

            WallboardGlow(p, 620f, 17f);
            p.Lamp("Wallboard glow behind", 8.6f, 2.3f, 0f, 120f, 5f, Red, false, false);
            foreach (var x in new[] { -8f, 1.2f, 8f }) p.Lamp("Window light", x, 1.9f, 7.2f, 330f, 9f, Cold);
            p.Lamp("Stairs spill", -10.4f, 2.4f, -7.2f, 420f, 7f, Warm);
            p.Air("CallsAir", profile => RealLook.Override<Exposure>(profile, item => { item.mode.Override(ExposureMode.Fixed); item.fixedExposure.Override(2.6f); }));
            p.Sound("loop-room", 0f, 1f, 0f, 0.35f, 0f);
            p.Sound("loop-racks", 7.3f, 2.2f, 0f, 0.25f, 8f);
            return p;
        }

        // ---- The switch hall ------------------------------------------------------------------------

        internal const float Positions = -11.5f, PositionWidth = 1.15f;
        internal static float PositionZ(int number) => Positions + PositionWidth * (number - 0.5f);

        /// <summary>
        /// The dead machines in their cases on one side, and the 1934 switchboard on the other. In its working
        /// years the lamps are lit; at the end of them there are dust sheets.
        /// </summary>
        internal static void SwitchHall(PlaceBuilder p, bool working, Func<int, bool> sheeted, Func<int, bool> chair)
        {
            var parquet = Patterned("hall-parquet", new Color(0.46f, 0.31f, 0.18f), 32, 32, 1.4f, (x, y) =>
                (x / 8 + y / 8) % 2 == 0 ? (y % 4 == 0 ? 0.6f : 0.86f + Noise(x, y / 4)) : (x % 4 == 0 ? 0.6f : 0.80f + Noise(x / 4, y)));
            var upper = Plaster("hall-plaster", new Color(0.66f, 0.63f, 0.53f));
            var tiled = Patterned("hall-Tiles", new Color(0.20f, 0.33f, 0.28f), 32, 32, 3f, (x, y) => x % 16 == 0 || y % 8 == 0 ? 0.55f : 0.86f + Noise(x, y));
            p.Floor(-4.5f, 4.5f, -14f, 14f, 0f, parquet);
            p.Box("Ceiling", 0f, 5.5f, 0f, 9.4f, 0.2f, 28.4f, upper);
            p.Wall("Wall south", new Vector2(-4.6f, -14.1f), new Vector2(4.6f, -14.1f), 0f, 5.4f, upper);
            p.Wall("Wall west", new Vector2(-4.6f, -14.1f), new Vector2(-4.6f, 14.1f), 0f, 5.4f, upper);
            p.Wall("Wall east", new Vector2(4.6f, -14.1f), new Vector2(4.6f, 14.1f), 0f, 5.4f, upper);
            p.Wall("Wall north", new Vector2(-4.6f, 14.1f), new Vector2(4.6f, 14.1f), 0f, 5.4f, upper, (3.2f, 6.0f, 0.75f, 4.4f));
            p.Edge(0f, 2.5f, 14.1f, 2.8f, 3.8f, 0.1f);
            for (var i = 0; i < 4; i++) p.Box("Window bar", -1.4f + i * 0.933f, 2.57f, 14.1f, 0.06f, 3.65f, 0.08f, Steel);
            for (var i = 0; i < 6; i++) p.Box("Window bar", 0f, 0.75f + i * 0.73f, 14.1f, 2.8f, 0.05f, 0.08f, Steel);
            p.Box("Window sill", 0f, 0.72f, 13.92f, 3.1f, 0.07f, 0.4f, Oak);
            p.Strip("Dado", -4.485f, 0.75f, 0f, 28f, 1.5f, 0.03f, false, tiled);
            p.Strip("Dado", 0f, 0.75f, -13.985f, 9f, 1.5f, 0.03f, true, tiled);
            foreach (var x in new[] { -2.95f, 2.95f }) p.Box("Dado", x, 0.36f, 13.985f, 3.1f, 0.72f, 0.03f, tiled);
            for (var z = -11.2f; z <= 11.3f; z += 5.6f)
            {
                p.Box("Beam", 0f, 5.2f, z, 9f, 0.4f, 0.35f, upper);
                foreach (var x in new[] { -4.35f, 4.35f }) p.Box("Pilaster", x, 2.7f, z, 0.3f, 5.4f, 0.4f, upper);
                Run(p.Root, "Lamp rod", 0.025f, Brass, new Vector3(0f, 5.1f, z + 1.4f), new Vector3(0f, 4.0f, z + 1.4f));
                Ball(p.Root, "Globe", new Vector3(0f, 3.82f, z + 1.4f), Vector3.one * 0.42f, working ? Surface("globe-lit", new Color(3.6f, 3.1f, 2.3f)) : Surface("globe-shell", new Color(0.55f, 0.53f, 0.46f)));
            }

            // The automatic exchange that put the operators out of work, and was put out of work in turn.
            var selectors = Patterned("selector-metal", Color.white, 64, 64, 1.5f, (x, y) =>
            {
                if (y % 32 < 3) return new Color(0.16f, 0.17f, 0.18f);
                if (x % 16 < 2) return new Color(0.10f, 0.10f, 0.11f);
                var brass = (x % 16 > 4 && x % 16 < 13) && y % 32 > 6 && y % 32 < 20 && y % 3 != 0;
                return brass ? new Color(0.52f, 0.42f, 0.24f) * (0.85f + Noise(x, y)) : new Color(0.22f, 0.24f, 0.26f) * (0.8f + Noise(x, y) * 2f);
            });
            for (var bay = 0; bay < 11; bay++)
            {
                var z = -12.1f + bay * 2.42f;
                p.Box("Dead machine", -4.05f, 1.72f, z, 0.5f, 3.2f, 2.1f, selectors);
                p.Box("Case foot", -3.95f, 0.07f, z, 0.9f, 0.14f, 2.34f, Oak, true);
                p.Box("Case head", -3.95f, 3.4f, z, 0.9f, 0.16f, 2.34f, Oak);
                foreach (var end in new[] { -1.15f, 1.15f }) p.Box("Case post", -3.54f, 1.73f, z + end, 0.07f, 3.3f, 0.07f, Oak);
                Glass(p, "Case glass", -3.53f, 1.73f, z, 0.012f, 3.2f, 2.24f);
                p.Edge(-3.95f, 1.7f, z, 0.9f, 3.4f, 2.4f);
                for (var row = 0; row < 3; row++) p.Box("Cable shelf", -3.78f, 0.9f + row * 0.95f, z, 0.06f, 0.05f, 2.1f, Steel);
            }

            // Twenty positions in dark wood.
            var jacks = Patterned("jack-field", Color.white, 32, 32, 7f, (x, y) =>
            {
                var a = x % 8 - 3.5f;
                var b = y % 8 - 3.5f;
                var r = a * a + b * b;
                return y % 32 < 2 ? new Color(0.62f, 0.55f, 0.40f) : r < 2.6f ? new Color(0.01f, 0.01f, 0.01f) : r < 7f ? new Color(0.60f, 0.47f, 0.24f) : new Color(0.13f, 0.08f, 0.05f);
            });
            var length = PositionWidth * 20f;
            p.Box("Board plinth", 3.95f, 0.36f, 0f, 0.7f, 0.72f, length, Oak, true);
            p.Box("Board back", 4.15f, 1.55f, 0f, 0.55f, 1.7f, length, Oak, true);
            p.Box("Board cornice", 4.08f, 2.44f, 0f, 0.8f, 0.14f, length + 0.2f, Oak);
            p.Box("Key shelf", 3.52f, 0.77f, 0f, 0.62f, 0.05f, length, Wood("shelf-oak", new Color(0.42f, 0.27f, 0.15f)), true);
            for (var number = 1; number <= 20; number++)
            {
                var z = PositionZ(number);
                p.Box("Position side", 3.75f, 1.45f, z - PositionWidth / 2f, 0.3f, 1.5f, 0.05f, Oak);
                p.Box("Jacks", 3.86f, 1.6f, z, 0.03f, 1.05f, PositionWidth - 0.12f, jacks);
                p.Box("Lamp strip", 3.845f, 1.02f, z, 0.03f, 0.09f, PositionWidth - 0.12f, Steel);
                Plate(p.Root, "position-" + number, new[] { number.ToString() }, new Vector3(3.83f, 2.24f, z), 0.11f, Ink, new Color(0.82f, 0.64f, 0.32f), 270f);
                for (var i = 0; i < 6; i++)
                {
                    var at = z - 0.4f + i * 0.16f;
                    Round(p.Root, "Plug", new Vector3(3.62f, 0.835f, at), 0.022f, 0.09f, Brass, Quaternion.identity);
                    Round(p.Root, "Plug sleeve", new Vector3(3.62f, 0.80f, at), 0.032f, 0.05f, i % 2 == 0 ? Surface("cord-red-shell", new Color(0.45f, 0.09f, 0.07f)) : Steel, Quaternion.identity);
                    Ball(p.Root, "Line lamp", new Vector3(3.825f, 1.02f, at), Vector3.one * 0.03f, working && (number * 7 + i * 5) % 4 == 0 ? Surface("line-lamp-lit", new Color(3.4f, 2.3f, 0.7f)) : Surface("line-lamp-shell", new Color(0.44f, 0.38f, 0.28f)));
                }
                if (sheeted(number))
                {
                    var sheet = Surface("dust-sheet-cloth", new Color(0.66f, 0.65f, 0.60f), true);
                    p.Box("Dust sheet", 3.66f, 1.55f, z, 0.35f, 1.75f, PositionWidth - 0.02f, sheet);
                    p.Box("Dust sheet", 3.42f, 0.55f, z, 0.72f, 0.62f, PositionWidth - 0.02f, sheet);
                }
                if (chair(number)) OperatorChair(p, 2.62f, z, working || number == 9 ? 90f : 90f + (number * 37 % 40 - 20));
            }
            // It stopped when everything did.
            Clock(p, 4.44f, 3.35f, PositionZ(14), 270f, 0.75f, 3, 14);
        }

        private static void OperatorChair(PlaceBuilder p, float x, float z, float yaw)
        {
            var chair = p.Group("Operator's chair", x, 0f, z, yaw);
            var hide = Surface("chair-leather-shell", new Color(0.24f, 0.10f, 0.07f));
            Round(chair, "Seat", new Vector3(0f, 0.46f, 0f), 0.4f, 0.06f, hide, Quaternion.identity);
            Round(chair, "Post", new Vector3(0f, 0.23f, 0f), 0.05f, 0.42f, Steel, Quaternion.identity);
            foreach (var turn in new[] { 0f, 90f }) p.Box(chair, "Foot", 0f, 0.03f, 0f, 0.5f, 0.04f, 0.05f, Steel, false, turn + 45f);
            foreach (var side in new[] { -0.15f, 0.15f }) p.Box(chair, "Back post", side, 0.68f, -0.2f, 0.025f, 0.46f, 0.025f, Oak);
            p.Box(chair, "Back rail", 0f, 0.86f, -0.2f, 0.36f, 0.14f, 0.03f, Oak);
        }

        /// <summary>A round clock whose hands stay where they were put.</summary>
        internal static void Clock(PlaceBuilder p, float x, float y, float z, float yaw, float across, int hour, int minute)
        {
            var clock = p.Group("Stopped clock", x, y, z, yaw);
            var lay = Quaternion.Euler(90f, 0f, 0f);
            Round(clock, "Case", new Vector3(0f, 0f, -0.03f), across, 0.08f, Oak, lay);
            Round(clock, "Face", new Vector3(0f, 0f, 0.012f), across * 0.86f, 0.01f, Surface("clock-face-shell", new Color(0.84f, 0.81f, 0.70f)), lay);
            for (var i = 0; i < 12; i++)
            {
                var mark = p.Box(clock, "Hour mark", Mathf.Sin(i * 30f * Mathf.Deg2Rad) * across * 0.36f, Mathf.Cos(i * 30f * Mathf.Deg2Rad) * across * 0.36f, 0.02f, across * 0.018f, across * 0.07f, 0.004f, Steel);
                mark.transform.localRotation = Quaternion.Euler(0f, 0f, -i * 30f);
            }
            // Seen from the front, a hand that has gone clockwise has turned about the axis that points away.
            void Hand(string name, float degrees, float reach, float width)
            {
                var turn = Quaternion.Euler(0f, 0f, degrees);
                var hand = p.Box(clock, name, 0f, 0f, 0.024f, width, reach, 0.005f, Steel);
                hand.transform.localRotation = turn;
                hand.transform.localPosition += turn * Vector3.up * reach * 0.42f;
            }
            Hand("Minute hand", minute * 6f, across * 0.36f, across * 0.02f);
            Hand("Hour hand", hour * 30f + minute * 0.5f, across * 0.24f, across * 0.035f);
        }

        private static PlaceBuilder Hall(Transform root, int slot)
        {
            var p = new PlaceBuilder(root, "hall", "Second floor: the switch hall", slot, new Vector3(0f, 2.6f, 0f), new Vector3(9f, 5.2f, 28f), true);
            SwitchHall(p, false, number => false, number => true);
            p.Door("Stairs door", -1.6f, 0f, -13.97f, 0f, Oak, Oak);
            p.Target("door", -1.6f, 1.05f, -13.9f, 1f, 2.05f, 0.14f);
            p.Way("stairs", -1.6f, -12.9f, 12f);

            // A little rope, for visitors, and a card about it.
            foreach (var z in new[] { -12.6f, -11.2f, -9.8f })
            {
                Round(p.Root, "Rope post", new Vector3(1.35f, 0.45f, z), 0.04f, 0.9f, Brass, Quaternion.identity);
                Round(p.Root, "Rope foot", new Vector3(1.35f, 0.02f, z), 0.28f, 0.03f, Brass, Quaternion.identity);
            }
            var rope = Surface("red-rope-cloth", new Color(0.48f, 0.08f, 0.09f));
            Hang(p.Root, "Visitors' rope", 0.03f, rope, new Vector3(1.35f, 0.86f, -12.6f), new Vector3(1.35f, 0.86f, -11.2f), 0.22f);
            Hang(p.Root, "Visitors' rope", 0.03f, rope, new Vector3(1.35f, 0.86f, -11.2f), new Vector3(1.35f, 0.86f, -9.8f), 0.22f);
            Plate(p.Root, "hall-card", new[] { "THE NIGHT DESK", "1934 - 1967", "PLEASE DO NOT TOUCH" }, new Vector3(1.6f, 1.75f, -13.97f), 0.42f, new Color(0.16f, 0.09f, 0.05f), new Color(0.84f, 0.78f, 0.60f), 0f);

            // Position 14: one lamp, a headset, a pencil, and a cord that might have been swinging.
            var at = PositionZ(14);
            Ball(p.Root, "Lamp fourteen", new Vector3(3.81f, 1.02f, at), Vector3.one * 0.055f, Surface("lamp-fourteen", new Color(4.6f, 2.9f, 0.7f)));
            var band = Surface("headset-shell", new Color(0.07f, 0.07f, 0.07f));
            Run(p.Root, "Headset band", 0.012f, band, new Vector3(3.40f, 0.81f, at + 0.18f), new Vector3(3.36f, 0.87f, at + 0.24f), new Vector3(3.36f, 0.88f, at + 0.32f), new Vector3(3.40f, 0.81f, at + 0.38f));
            foreach (var z in new[] { 0.18f, 0.38f }) Round(p.Root, "Headset ear", new Vector3(3.40f, 0.81f, at + z), 0.06f, 0.03f, band, Quaternion.identity);
            Run(p.Root, "Pencil", 0.009f, Surface("pencil-yellow", Yellow), new Vector3(3.36f, 0.80f, at - 0.12f), new Vector3(3.44f, 0.80f, at - 0.28f));
            Run(p.Root, "Hanging cord", 0.014f, Surface("cord-green-cloth", new Color(0.10f, 0.22f, 0.15f)), new Vector3(3.30f, 0.80f, at + 0.02f), new Vector3(3.20f, 0.74f, at + 0.02f), new Vector3(3.18f, 0.20f, at + 0.05f));
            Round(p.Root, "Brass end", new Vector3(3.18f, 0.14f, at + 0.05f), 0.02f, 0.1f, Brass, Quaternion.Euler(4f, 0f, 3f));
            p.Target("board14", 3.55f, 1.15f, at, 0.7f, 0.9f, 0.95f, 270f);
            p.Prop("garden_gloves_01", 3.42f, 0.80f, at - PositionWidth, West, 0.8f);
            p.Target("glove", 3.42f, 0.88f, at - PositionWidth, 0.5f, 0.3f, 0.5f, 270f);
            p.Target("window", 0f, 2.3f, 13.9f, 2.8f, 2.6f, 0.2f, 180f);
            p.Spot("ivo", -0.2f, -9.2f, 60f, false, "looking-down");
            // Everybody's own position, on the last night.
            foreach (var (seat, number) in new[] { (1, 1), (9, 9), (5, 13), (6, 15), (4, 11), (2, 5), (3, 17), (7, 7) })
                p.Spot("seat-" + seat, 2.62f, PositionZ(number), 90f, true);

            // Candles in jars, all the way along, on the night that everybody sits down.
            var candles = p.Group("Candles", 0f, 0f, 0f);
            var wax = Surface("candle-wax", new Color(0.82f, 0.76f, 0.60f));
            var flame = Surface("candle-flame", new Color(6f, 3.4f, 1.1f));
            for (var number = 1; number <= 20; number++)
            {
                var z = PositionZ(number) + 0.42f;
                Round(candles, "Candle", new Vector3(3.40f, 0.84f, z), 0.045f, 0.09f, wax, Quaternion.identity);
                Ball(candles, "Flame", new Vector3(3.40f, 0.915f, z), new Vector3(0.018f, 0.045f, 0.018f), flame);
                if (number % 3 == 1) p.Lamp("Candlelight", 3.15f, 1.12f, z, 170f, 6.5f, new Color(1f, 0.66f, 0.34f), number % 6 == 1, true, candles);
            }
            p.When("CC-S02", candles);
            // Eyes close a little: whoever sits down at fourteen is an arm's length from two of them.
            p.AirIn("HallCandleAir", new Vector3(0f, 2.6f, 0f), new Vector3(9.4f, 5.6f, 28.4f), 0f, profile => RealLook.Override<Exposure>(profile, item => { item.mode.Override(ExposureMode.Fixed); item.fixedExposure.Override(3.6f); }), candles);

            p.Lamp("Lamp fourteen glow", 3.35f, 1.15f, at, 150f, 5.5f, new Color(1f, 0.70f, 0.30f), true);
            p.Lamp("Window light", 0f, 2.9f, 12.6f, 520f, 13f, Cold);
            p.Lamp("Door light", -1.6f, 2.9f, -12.6f, 330f, 8f, Warm);
            p.Lamp("High light", 0f, 4.7f, 0f, 260f, 13f, Cold, false, false);
            p.Air("HallAir", profile => RealLook.Override<Exposure>(profile, item => { item.mode.Override(ExposureMode.Fixed); item.fixedExposure.Override(2.7f); }));
            p.Sound("loop-room", 0f, 1f, 0f, 0.25f, 0f);
            return p;
        }

        // ---- Records --------------------------------------------------------------------------------

        private static PlaceBuilder Records(Transform root, int slot)
        {
            var p = new PlaceBuilder(root, "records", "Third floor: Records", slot, new Vector3(0f, 1.5f, 2f), new Vector3(14f, 3f, 14f), true);
            var lino = FloorTiles("records-Tiles", new Color(0.46f, 0.40f, 0.30f), new Color(0.30f, 0.22f, 0.17f), 1.1f);
            var paper = Patterned("records-wallpaper", Color.white, 32, 32, 2.4f, (x, y) =>
            {
                var a = (x + y / 16 * 8) % 16 - 8;
                var b = y % 16 - 8;
                return Mathf.Abs(a) + Mathf.Abs(b) < 4 ? new Color(0.50f, 0.36f, 0.30f) : x % 8 == 0 ? new Color(0.56f, 0.53f, 0.42f) : new Color(0.66f, 0.62f, 0.49f);
            });
            var bare = Plaster("records-plaster", new Color(0.52f, 0.52f, 0.47f));
            p.Floor(-7f, 7f, -5f, 9f, 0f, lino);
            p.Box("Ceiling", 0f, 3.1f, 2f, 14.4f, 0.2f, 14.4f, bare);
            p.Wall("Wall south", new Vector2(-7.1f, -5.1f), new Vector2(7.1f, -5.1f), 0f, 3f, paper);
            p.Wall("Wall north", new Vector2(-7.1f, 9.1f), new Vector2(7.1f, 9.1f), 0f, 3f, bare);
            p.Wall("Wall west", new Vector2(-7.1f, -5.1f), new Vector2(-7.1f, 9.1f), 0f, 3f, bare);
            p.Wall("Wall east", new Vector2(7.1f, -5.1f), new Vector2(7.1f, 9.1f), 0f, 3f, paper, (2.6f, 4.4f, 0.95f, 2.35f));
            p.Edge(7.1f, 1.6f, -1.6f, 0.1f, 1.5f, 1.9f);
            p.Box("Window bar", 7.1f, 1.65f, -1.6f, 0.06f, 1.4f, 0.05f, Surface("window-frame-shell", Bone));
            p.Box("Window bar", 7.1f, 1.65f, -1.6f, 0.06f, 0.05f, 1.8f, Surface("window-frame-shell", Bone));
            p.Box("Window sill", 6.88f, 0.93f, -1.6f, 0.36f, 0.05f, 2f, Surface("window-frame-shell", Bone));
            foreach (var z in new[] { -2.75f, -0.45f })
                for (var fold = 0; fold < 4; fold++) p.Box("Curtain", 6.93f - fold % 2 * 0.04f, 1.5f, z - 0.17f + fold * 0.11f, 0.05f, 1.95f, 0.12f, Surface("curtain-cloth", new Color(0.46f, 0.22f, 0.20f), true));
            p.Door("Stairs door", -4.9f, 0f, -4.97f, 0f, Surface("records-door-shell", new Color(0.36f, 0.29f, 0.22f)), Oak);
            p.Target("door", -4.9f, 1.05f, -4.9f, 1f, 2.05f, 0.14f);
            p.Way("stairs", -4.9f, -4.0f, 30f);

            // Twenty lockers against the west wall. Fourteen is shut.
            var body = Surface("night-locker", new Color(0.24f, 0.31f, 0.27f));
            var inside = Surface("night-locker-inside", new Color(0.09f, 0.10f, 0.09f));
            for (var number = 1; number <= 20; number++)
            {
                var z = -3.6f + (number - 1) % 10 * 0.42f;
                var row = Group(p.Root, "Locker " + number, new Vector3(-6.98f, (number - 1) / 10 * 1.32f, z), 90f);
                p.Box(row, "Locker back", 0f, 0.66f, 0.03f, 0.4f, 1.3f, 0.03f, inside);
                foreach (var side in new[] { -0.2f, 0.2f }) p.Box(row, "Locker side", side, 0.66f, 0.22f, 0.02f, 1.3f, 0.42f, body);
                foreach (var y in new[] { 0.01f, 1.31f }) p.Box(row, "Locker shelf", 0f, y, 0.22f, 0.4f, 0.02f, 0.42f, body);
                void LockerDoor(Transform parent, float open)
                {
                    var door = Group(parent, "Locker door", new Vector3(-0.19f, 0.66f, 0.44f), -open);
                    p.Box(door, "Door", 0.19f, 0f, 0f, 0.38f, 1.27f, 0.018f, body);
                    Plate(door, "locker-" + number, new[] { number.ToString() }, new Vector3(0.19f, 0.42f, 0.013f), 0.075f, Ink, new Color(0.82f, 0.64f, 0.32f), 0f);
                    p.Box(door, "Handle", 0.33f, 0f, 0.02f, 0.02f, 0.12f, 0.03f, Brass);
                }
                if (number != 14) { LockerDoor(row, new[] { 8f, 74f, 25f, 100f, 0f, 48f, 90f, 15f, 65f, 112f }[number % 10]); continue; }
                var shut = Group(row, "Shut", Vector3.zero);
                LockerDoor(shut, 0f);
                p.Box(shut, "Luggage label", 0.12f, 0.50f, 0.462f, 0.07f, 0.13f, 0.004f, Surface("label-brown", new Color(0.56f, 0.43f, 0.26f)));
                p.When("!ND-LOCKER", shut);
                var opened = Group(row, "Opened", Vector3.zero);
                LockerDoor(opened, 105f);
                p.When("ND-LOCKER", opened);
            }
            p.Edge(-6.78f, 1.4f, -1.7f, 0.45f, 2.8f, 4.3f);
            p.Target("lockers", -6.6f, 1.65f, PositionLocker(14), 0.5f, 1.5f, 1.2f, 90f);

            // Pigeonholes full of call tickets.
            var holes = p.Group("Pigeonholes", -2.0f, 0f, -4.8f);
            p.Box(holes, "Pigeonhole back", 0f, 1.3f, -0.15f, 2.6f, 2.3f, 0.03f, Oak);
            for (var i = 0; i <= 8; i++) p.Box(holes, "Upright", -1.3f + i * 0.325f, 1.3f, 0f, 0.022f, 2.3f, 0.3f, Oak);
            for (var j = 0; j <= 8; j++) p.Box(holes, "Shelf", 0f, 0.15f + j * 0.2875f, 0f, 2.6f, 0.022f, 0.3f, Oak);
            var random = new System.Random(64);
            for (var i = 0; i < 8; i++)
            for (var j = 0; j < 8; j++)
            {
                if (random.Next(6) == 0) continue;
                var height = 0.08f + random.Next(14) / 100f;
                p.Box(holes, "Tickets", -1.3f + (i + 0.5f) * 0.325f, 0.165f + j * 0.2875f + height / 2f, 0.01f, 0.24f, height, 0.22f, random.Next(3) == 0 ? Surface("ticket-buff", new Color(0.66f, 0.54f, 0.36f), true) : Surface("ticket-paper", new Color(0.76f, 0.70f, 0.54f), true));
                p.Box(holes, "Tape round tickets", -1.3f + (i + 0.5f) * 0.325f, 0.165f + j * 0.2875f + height / 2f, 0.01f, 0.03f, height + 0.006f, 0.226f, Surface("ticket-tape-cloth", new Color(0.46f, 0.20f, 0.36f)));
            }
            p.Edge(-2.0f, 1.3f, -4.8f, 2.6f, 2.4f, 0.4f);
            p.Target("pigeonholes", -2.0f, 1.4f, -4.7f, 2.4f, 1.7f, 0.4f);

            // Shelf after shelf of tapes, going back until nobody has bothered with a lamp.
            var spines = new[] { new Color(0.36f, 0.25f, 0.15f), new Color(0.44f, 0.32f, 0.19f), new Color(0.30f, 0.20f, 0.13f) };
            for (var aisle = 0; aisle < 6; aisle++)
            {
                var z = 2.4f + aisle * 1.12f;
                foreach (var (from, to) in new[] { (-6.6f, -0.9f), (0.5f, 6.6f) })
                {
                    p.Edge((from + to) / 2f, 1.4f, z, to - from, 2.8f, 0.4f);
                    for (var level = 0; level < 6; level++)
                    {
                        var y = 0.12f + level * 0.47f;
                        p.Box("Tape shelf", (from + to) / 2f, y, z, to - from, 0.03f, 0.38f, Oak);
                        for (var x = from + 0.1f; x < to - 0.3f;)
                        {
                            // Runs of boxes rather than single ones: there are two thousand.
                            var run = 0.25f + random.Next(9) / 10f;
                            if (x + run > to) run = to - x;
                            var tall = 0.29f + random.Next(4) / 50f;
                            var age = aisle < 2 ? random.Next(3) : aisle < 4 ? 3 : 4;
                            var look = age < 3 ? TapeBoxes("tape-run-" + age, spines[age]) : age == 3 ? TapeBoxes("tape-run-plastic", new Color(0.22f, 0.24f, 0.28f)) : TapeBoxes("tape-run-disc", new Color(0.50f, 0.53f, 0.55f));
                            p.Box("Tapes", x + run / 2f, y + 0.015f + tall / 2f, z, run - 0.01f, tall, 0.3f, look);
                            x += run + (random.Next(5) == 0 ? 0.2f : 0f);
                        }
                    }
                }
            }
            foreach (var (x, text) in new[] { (-3.7f, "1964 - 1979"), (3.5f, "1980 - 1996") })
                Plate(p.Root, "tapes-" + text.Substring(0, 4), new[] { "QUALITY AND TRAINING", text }, new Vector3(x, 2.88f, 2.18f), 0.2f, new Color(0.16f, 0.09f, 0.05f), new Color(0.80f, 0.72f, 0.52f), 180f);
            p.Box("Flat grey box", -0.2f, 0.6f, 8.6f, 0.5f, 1.2f, 0.4f, Surface("grey-lid-shell", new Color(0.50f, 0.52f, 0.52f)));
            p.Box("Flat grey box light", -0.2f, 1.02f, 8.39f, 0.03f, 0.03f, 0.01f, Surface("archive-light", new Color(0.6f, 4f, 1.4f)));
            p.Target("tapes", -1.6f, 1.2f, 2.2f, 1.6f, 1.9f, 0.5f, 180f);

            // Nell's end of the room.
            p.Box("Rug", 3.6f, 0.012f, -2.2f, 3.6f, 0.014f, 2.9f, Patterned("nell-rug", Color.white, 32, 32, 0.6f, (x, y) =>
                Mathf.Min(Mathf.Min(x, 31 - x), Mathf.Min(y, 31 - y)) < 3 ? new Color(0.20f, 0.13f, 0.11f) : (Mathf.Abs(x - 16) + Mathf.Abs(y - 16)) % 9 < 4 ? new Color(0.48f, 0.17f, 0.14f) : new Color(0.24f, 0.24f, 0.30f)));
            p.Prop("ArmChair_01", 4.1f, 0f, -1.7f, South + West * 0.35f);
            p.Prop("round_wooden_table_01", 5.4f, 0f, -2.6f, South, 0.75f);
            p.Prop("tea_set_01", 5.35f, 0.56f, -2.6f, West, 0.8f);
            p.Prop("vintage_day_bed", 2.4f, 0f, 1.15f, South);
            p.Prop("ClassicNightstand_01", 4.0f, 0f, 1.4f, South);
            p.Prop("alarm_clock_01", 4.0f, 0.62f, 1.35f, South);
            p.Prop("vintage_wooden_drawer_01", 1.2f, 0f, -4.7f, North);
            p.Prop("mantel_clock_01", 1.2f, 0.86f, -4.75f, North);
            p.Prop("vintage_suitcase", -0.2f, 0f, 1.2f, South + East * 0.4f);
            p.Prop("potted_plant_01", 6.86f, 0.955f, -1.55f, West, 0.5f);
            p.Prop("Television_01", 2.4f, 0f, -4.6f, North);
            // A sink, a ring, and a shelf: enough to make a pie in.
            p.Box("Kitchenette", 5.4f, 0.44f, -4.7f, 2.4f, 0.88f, 0.55f, Surface("kitchenette-shell", new Color(0.62f, 0.66f, 0.55f)), true);
            p.Box("Kitchenette top", 5.4f, 0.90f, -4.68f, 2.46f, 0.04f, 0.62f, Wood("shelf-oak", new Color(0.42f, 0.27f, 0.15f)));
            p.Box("Kitchenette shelf", 5.4f, 1.75f, -4.85f, 2.2f, 0.03f, 0.24f, Oak);
            p.Prop("vintage_electric_kettle", 6.2f, 0.92f, -4.65f, North);
            p.Prop("pot_enamel_01", 4.7f, 0.92f, -4.68f, North);
            for (var i = 0; i < 6; i++) Round(p.Root, "Jar", new Vector3(4.6f + i * 0.28f, 1.84f, -4.85f), 0.12f, 0.17f, Surface("jar-" + i % 3 + "-shell", new[] { new Color(0.52f, 0.30f, 0.14f), Bone, new Color(0.42f, 0.14f, 0.14f) }[i % 3]), Quaternion.identity);
            Plate(p.Root, "nell-sampler", new[] { "SMILE", "THEY CAN HEAR IT" }, new Vector3(3.4f, 1.85f, -4.97f), 0.4f, new Color(0.40f, 0.12f, 0.14f), new Color(0.82f, 0.78f, 0.66f), 0f);
            p.Target("window", 6.95f, 1.55f, -1.6f, 0.2f, 1.4f, 1.8f, 270f);
            p.Spot("chair", 4.02f, -1.95f, 200f, true, null, 0.02f);
            p.Spot("lockers-side", -5.5f, -0.3f, 235f, false, "looking-down");

            p.Prop("hanging_industrial_lamp", 3.9f, 1.9f, -2.2f, South);
            p.Lamp("Nell's light", 3.9f, 2.05f, -2.2f, 900f, 8f, Warm, true);
            p.Lamp("Kitchenette light", 5.4f, 1.62f, -4.6f, 210f, 3.5f, Warm);
            p.Lamp("Door light", -4.6f, 2.6f, -3.6f, 420f, 7f, Warm, true);
            p.Lamp("Aisle light", -0.2f, 2.7f, 2.9f, 260f, 5.5f, Warm);
            p.Lamp("Far aisle light", -0.2f, 2.5f, 6.6f, 60f, 4.5f, Cold);
            p.Sound("loop-room", 0f, 1f, 0f, 0.4f, 0f);
            return p;
        }

        private static float PositionLocker(int number) => -3.6f + (number - 1) % 10 * 0.42f;

        private static Material TapeBoxes(string id, Color colour) => Patterned(id, colour, 32, 32, 3.4f, (x, y) =>
            x % 4 == 0 ? 0.4f : y > 9 && y < 17 && x % 4 != 1 ? 1.35f + Noise(x / 4, y) : 0.8f + Noise(x / 4 * 7, 3) * 2f);

        // ---- The cellar -----------------------------------------------------------------------------

        private static PlaceBuilder Cellar(Transform root, int slot)
        {
            var p = new PlaceBuilder(root, "cellar", "The cable chamber", slot, new Vector3(0f, 1.4f, 0.5f), new Vector3(10f, 2.8f, 19f), true);
            var brick = Brick("cellar-brick", new Color(0.46f, 0.36f, 0.30f));
            p.Floor(-5f, 5f, -9f, 10f, 0f, Concrete);
            p.Wall("Wall south", new Vector2(-5.1f, -9.1f), new Vector2(5.1f, -9.1f), 0f, 2.9f, brick);
            p.Wall("Wall north", new Vector2(-5.1f, 10.1f), new Vector2(5.1f, 10.1f), 0f, 2.9f, brick, (6.1f, 7.7f, 0.5f, 2.1f));
            p.Wall("Wall west", new Vector2(-5.1f, -9.1f), new Vector2(-5.1f, 10.1f), 0f, 2.9f, brick);
            p.Wall("Wall east", new Vector2(5.1f, -9.1f), new Vector2(5.1f, 10.1f), 0f, 2.9f, brick);
            p.Box("Ceiling", 0f, 3.0f, 0.5f, 10.4f, 0.2f, 19.4f, brick);
            for (var z = -7.5f; z < 10f; z += 2.5f)
            {
                p.Box("Arch", 0f, 2.78f, z, 10f, 0.24f, 0.45f, brick);
                foreach (var x in new[] { -4.7f, 4.7f }) p.Box("Pier", x, 1.45f, z, 0.6f, 2.9f, 0.6f, brick, true);
            }
            // Steps up to the corridor.
            for (var i = 0; i < 6; i++) p.Box("Cellar step", -3.2f, 0.09f + i * 0.18f, -7.6f - i * 0.24f, 1.4f, 0.18f + i * 0.0f, 0.3f, Concrete, i < 1);
            p.Edge(-3.2f, 1f, -7.85f, 1.4f, 2f, 0.3f);
            p.Door("Cellar door", -3.2f, 0.86f, -8.97f, 0f, Surface("cellar-door-shell", new Color(0.28f, 0.31f, 0.33f)), Steel);
            p.Target("door", -3.2f, 1.2f, -7.8f, 1.4f, 2.1f, 0.6f);
            p.Way("house", -3.2f, -6.7f, 25f);

            // The common battery. Twenty-four cells, and something quiet moving in each.
            var lead = Patterned("battery-plates", Color.white, 32, 32, 2.2f, (x, y) => y > 26 ? new Color(0.30f, 0.31f, 0.33f) : x % 4 < 2 ? new Color(0.10f, 0.12f, 0.15f) : new Color(0.17f, 0.13f, 0.11f) * (0.9f + Noise(x, y) * 2f));
            var acid = Surface("battery-acid-pane", new Color(0.13f, 0.24f, 0.26f));
            for (var i = 0; i < 24; i++)
            {
                var x = i % 2 == 0 ? -2.05f : 2.05f;
                var z = -4.4f + i / 2 * 0.98f;
                var cell = p.Group("Cell " + (i + 1), x, 0f, z);
                p.Box(cell, "Cell stand", 0f, 0.14f, 0f, 1.0f, 0.28f, 0.9f, Oak, true);
                p.Box(cell, "Plates", 0f, 1.02f, 0f, 0.74f, 1.3f, 0.66f, lead);
                Glass(p, "Cell glass", x, 1.12f, z, 0.92f, 1.66f, 0.84f, new Color(0.30f, 0.62f, 0.58f, 0.22f));
                p.Box(cell, "Cell lid", 0f, 1.98f, 0f, 0.96f, 0.05f, 0.88f, Surface("cell-lid-shell", new Color(0.12f, 0.12f, 0.12f)));
                foreach (var side in new[] { -0.25f, 0.25f }) Round(cell, "Terminal post", new Vector3(side, 2.05f, 0f), 0.06f, 0.12f, Surface("lead-metal", new Color(0.42f, 0.43f, 0.45f)), Quaternion.identity);
                p.Box(cell, "Acid line", 0f, 1.74f, 0f, 0.86f, 0.012f, 0.78f, acid);
                if (i < 22) p.Box("Bus bar", x + (i / 2 % 2 == 0 ? 0.25f : -0.25f), 2.11f, z + 0.49f, 0.09f, 0.02f, 1.05f, Surface("copper", new Color(0.68f, 0.36f, 0.20f)));
                p.Edge(x, 1.1f, z, 0.96f, 2.2f, 0.9f);
            }
            Plate(p.Root, "common-battery", new[] { "COMMON BATTERY", "ALL LINES" }, new Vector3(-1.56f, 1.35f, -4.4f), 0.24f, new Color(0.14f, 0.09f, 0.04f), new Color(0.80f, 0.62f, 0.30f), 90f);
            p.Target("battery", -1.7f, 1.1f, -4.0f, 0.5f, 1.7f, 1.6f, 90f);
            p.Spot("battery-side", -0.1f, -3.3f, 215f, false, "thinking");

            // The log: a pen on a drum of paper, the only thing down here that moves.
            var bench = p.Group("Log bench", 3.4f, 0f, -7.6f, 0f);
            p.Box(bench, "Bench top", 0f, 0.82f, 0f, 1.6f, 0.06f, 0.7f, Oak, true);
            foreach (var x in new[] { -0.7f, 0.7f }) p.Box(bench, "Bench leg", x, 0.4f, 0f, 0.08f, 0.8f, 0.6f, Oak);
            Round(bench, "Log drum", new Vector3(-0.1f, 1.05f, 0f), 0.34f, 0.62f, Paper, Quaternion.Euler(0f, 0f, 90f));
            for (var i = 0; i < 9; i++) p.Box(bench, "Log line", -0.38f + i * 0.07f, 1.05f + (i == 6 ? 0.03f : 0.09f) + (i % 3) * 0.006f, 0.153f, 0.072f, 0.006f, 0.006f, Surface("log-ink", new Color(0.42f, 0.06f, 0.08f)));
            foreach (var x in new[] { -0.44f, 0.24f }) p.Box(bench, "Drum stand", x, 0.98f, 0f, 0.03f, 0.3f, 0.3f, Brass);
            Run(bench, "Pen arm", 0.012f, Brass, new Vector3(0.42f, 0.88f, 0.24f), new Vector3(0.42f, 1.13f, 0.24f), new Vector3(0.18f, 1.13f, 0.18f));
            p.Prop("desk_lamp_arm_01", 4.0f, 0.85f, -7.7f, North);
            p.Target("log", 3.35f, 1.05f, -7.5f, 1.1f, 0.6f, 0.7f);

            // The machine's end of it: a terminal, on a tea trolley.
            var trolley = p.Group("Tea trolley", 0.2f, 0f, 8.6f);
            var chrome = Surface("trolley-metal", new Color(0.62f, 0.60f, 0.52f));
            foreach (var y in new[] { 0.32f, 0.80f }) p.Box(trolley, "Trolley shelf", 0f, y, 0f, 1.1f, 0.03f, 0.55f, Surface("trolley-shell", new Color(0.60f, 0.24f, 0.18f)), y > 0.5f);
            foreach (var x in new[] { -0.53f, 0.53f })
            foreach (var z in new[] { -0.26f, 0.26f })
            {
                p.Box(trolley, "Trolley post", x, 0.48f, z, 0.025f, 0.8f, 0.025f, chrome);
                Round(trolley, "Trolley wheel", new Vector3(x, 0.05f, z), 0.1f, 0.03f, Steel, Quaternion.Euler(0f, 0f, 90f));
            }
            var glow = Surface("sign-kitchen-screen", new Color(0.25f, 1.25f, 0.45f));
            Screen(p, trolley, -0.12f, 0.815f, 0.02f, 0f, "cellar-green-screen", 1.35f);
            Plate(trolley, "cellar-prompt-screen", new[] { "FOR TRAINING", "AND QUALITY.", "IS THIS RIGHT?" }, new Vector3(-0.12f, 1.10f, -0.197f), 0.2f, new Color(0.3f, 1f, 0.45f), new Color(0.01f, 0.05f, 0.02f), 180f, 1.35f);
            p.Box(trolley, "Warm box", 0.4f, 0.9f, 0f, 0.22f, 0.16f, 0.28f, Surface("warm-box", new Color(0.54f, 0.42f, 0.27f), true));
            Plate(trolley, "warm-box", new[] { "THE", "KITCHEN" }, new Vector3(0.4f, 0.91f, -0.146f), 0.07f, Ink, Bone, 180f);
            var maintenance = Group(p.Root, "Crooked plate", new Vector3(0.2f, 1.86f, 9.98f), 180f);
            maintenance.localRotation = Quaternion.Euler(0f, 180f, 5f);
            Plate(maintenance, "maintenance-14", new[] { "MAINTENANCE", "NM-14" }, Vector3.zero, 0.22f, new Color(0.14f, 0.09f, 0.04f), new Color(0.88f, 0.72f, 0.40f), 0f);
            p.Target("terminal", 0.15f, 1.05f, 8.45f, 1.3f, 0.75f, 0.7f, 180f);
            p.Spot("terminal-side", -1.2f, 7.7f, 55f, false, "looking-down");

            // Every line in the Vale comes in through one hole.
            var rubber = Surface("cable-rubber", new Color(0.06f, 0.06f, 0.065f));
            var leadCable = Surface("cable-lead-metal", new Color(0.30f, 0.31f, 0.33f));
            for (var i = 0; i < 9; i++)
            {
                var y = 0.75f + i % 3 * 0.42f;
                var z = 9.6f;
                var x = 1.35f + i / 3 * 0.45f;
                Run(p.Root, "Line cable", i % 2 == 0 ? 0.13f : 0.09f, i % 3 == 0 ? leadCable : rubber, new Vector3(x, y, 12.2f), new Vector3(x, y, z), new Vector3(4.3f, y + 0.15f, z - 0.3f), new Vector3(4.32f, y + 0.4f, 6f), new Vector3(4.32f, y + 0.4f, -8.8f));
            }
            Run(p.Root, "Arm-thick cable", 0.12f, rubber, new Vector3(-0.1f, 0.9f, 8.9f), new Vector3(-0.1f, 0.5f, 9.4f), new Vector3(1.5f, 0.6f, 9.7f), new Vector3(1.9f, 0.9f, 10.4f));
            p.Box("Dark beyond the hole", 1.8f, 1.3f, 12.3f, 2.4f, 2.4f, 0.1f, Surface("beyond", Color.black));
            p.Edge(1.8f, 1.3f, 10.1f, 1.6f, 1.6f, 0.1f);
            p.Prop("power_box_01", -4.85f, 1.1f, -5.0f, East);
            p.Prop("utility_box_01", -4.8f, 0f, 1.3f, East);
            p.Prop("cardboard_box_01", -4.2f, 0f, 6.2f, East);
            p.Prop("rubber_boots", -1.9f, 0f, -8.5f, North);
            // Day by day, in chalk.
            for (var i = 0; i < 8; i++) Letters(p.Root, new[] { "48.1", "47.6", "47.0", "46.6", "46.1", "45.7", "45.2", "44.9" }[i], new Vector3(0.3f + i % 4 * 0.55f, 1.9f - i / 4 * 0.24f, -8.975f), 0.13f, Surface("chalk", new Color(0.80f, 0.80f, 0.76f)), 0f, 0.006f);

            foreach (var (z, lumens, moving) in new[] { (-6.6f, 420f, true), (-1.8f, 300f, false), (3.2f, 260f, false) })
            {
                p.Prop("caged_hanging_light", 0f, 2.32f, z, South, 0.8f);
                p.Lamp("Cellar light", 0f, 2.25f, z, lumens, 7f, Warm, moving);
            }
            p.Lamp("Screen glow", 0.05f, 1.2f, 7.75f, 80f, 5f, new Color(0.50f, 1f, 0.62f), true);
            foreach (var x in new[] { -3.6f, 3.6f }) p.Lamp("Behind the cells", x, 0.9f, 0.6f, 150f, 6f, new Color(0.45f, 0.85f, 0.80f), false, false);
            p.Sound("loop-racks", 0f, 1f, 0f, 0.55f, 14f);
            p.Air("CellarAir", profile => RealLook.Override<Exposure>(profile, item => { item.mode.Override(ExposureMode.Fixed); item.fixedExposure.Override(3.3f); }));
            return p;
        }

        // ---- The roof -------------------------------------------------------------------------------

        private static PlaceBuilder Roof(Transform root, int slot)
        {
            var p = new PlaceBuilder(root, "roof", "The roof", slot, new Vector3(0f, 1.5f, 0f), new Vector3(26f, 4f, 16f));
            var felt = Surface("roof-felt", new Color(0.24f, 0.26f, 0.27f), true);
            var stone = Plaster("roof-stone", new Color(0.44f, 0.45f, 0.44f));
            p.Floor(-13f, 13f, -8f, 8f, 0f, felt);
            for (var x = -11f; x <= 11f; x += 2.2f) p.Box("Roof seam", x, 0.006f, 0f, 0.06f, 0.012f, 16f, Surface("roof-seam", new Color(0.16f, 0.17f, 0.18f)));
            foreach (var z in new[] { -8.1f, 8.1f })
            {
                p.Box("Parapet", 0f, 0.4f, z, 26.4f, 0.8f, 0.3f, stone, true);
                p.Box("Coping", 0f, 0.83f, z, 26.6f, 0.07f, 0.42f, stone);
                p.Edge(0f, 1.6f, z, 26.4f, 3f, 0.25f);
            }
            foreach (var x in new[] { -13.1f, 13.1f })
            {
                p.Box("Parapet", x, 0.4f, 0f, 0.3f, 0.8f, 16f, stone, true);
                p.Box("Coping", x, 0.83f, 0f, 0.42f, 0.07f, 16.4f, stone);
                p.Edge(x, 1.6f, 0f, 0.25f, 3f, 16f);
            }
            Run(p.Root, "Roof rail", 0.05f, Steel, new Vector3(-13f, 1.2f, 8.05f), new Vector3(13f, 1.2f, 8.05f));
            for (var x = -13f; x <= 13f; x += 2.6f) p.Box("Rail post", x, 1.0f, 8.05f, 0.04f, 0.4f, 0.04f, Steel);
            // What the building itself looks like from up here: straight down.
            p.Box("Front of the building", 0f, -10.4f, 8.2f, 26.4f, 19.6f, 0.1f, Surface("night-masonry", new Color(0.42f, 0.43f, 0.46f), true));

            // The head of the stairs.
            var brick = Brick("roof-brick", new Color(0.40f, 0.33f, 0.30f));
            p.Box("Stair head", -8.5f, 1.35f, -6.2f, 3f, 2.7f, 3f, brick, true);
            p.Box("Stair head roof", -8.5f, 2.75f, -6.2f, 3.3f, 0.12f, 3.3f, felt);
            p.Door("Roof door", -8.5f, 0f, -4.67f, 0f, Surface("fire-door-shell", new Color(0.29f, 0.33f, 0.30f)), Steel);
            p.Target("door", -8.5f, 1.05f, -4.6f, 1f, 2.05f, 0.16f);
            p.Way("stairs", -8.5f, -3.6f, 20f);

            // The mast.
            var mast = p.Group("Mast", 6.5f, 0f, -3.4f);
            foreach (var (x, z) in new[] { (-0.35f, -0.35f), (0.35f, -0.35f), (0f, 0.4f) }) Run(mast, "Mast leg", 0.05f, Steel, new Vector3(x, 0f, z), new Vector3(x * 0.25f, 12f, z * 0.25f));
            for (var i = 0; i < 11; i++)
            {
                var share = 1f - i / 11f * 0.75f;
                Run(mast, "Mast rung", 0.025f, Steel, new Vector3(-0.35f * share, 1f + i, -0.35f * share), new Vector3(0.35f * share, 1.6f + i, -0.35f * share), new Vector3(0f, 1f + i, 0.4f * share), new Vector3(-0.35f * share, 1f + i, -0.35f * share));
            }
            foreach (var y in new[] { 8.2f, 9.6f }) p.Box(mast, "Mast crossbar", 0f, y, 0f, 2.6f, 0.05f, 0.05f, Steel);
            Ball(mast, "Mast lamp", new Vector3(0f, 12.15f, 0f), Vector3.one * 0.22f, Surface("mast-lamp", new Color(6f, 0.5f, 0.3f)));
            p.Edge(6.5f, 1.5f, -3.4f, 0.9f, 3f, 0.9f);
            foreach (var (x, z) in new[] { (12.6f, -7.6f), (12.6f, 5f), (0.5f, -7.6f) }) Run(p.Root, "Guy wire", 0.012f, Steel, new Vector3(6.5f, 9f, -3.4f), new Vector3(x, 0.8f, z));

            // The water tank.
            Round(p.Root, "Water tank", new Vector3(10.6f, 1.75f, -5.6f), 2.6f, 1.9f, Boards("tank-boards", new Color(0.30f, 0.26f, 0.22f)), Quaternion.identity, true);
            foreach (var (x, z) in new[] { (9.8f, -6.4f), (11.4f, -6.4f), (9.8f, -4.8f), (11.4f, -4.8f) }) p.Box("Tank leg", x, 0.4f, z, 0.14f, 0.8f, 0.14f, Steel, true);

            // Lettuces, in filing drawers, with the labels still on.
            var drawer = Surface("filing-drawer-metal", new Color(0.33f, 0.38f, 0.36f));
            var leaves = new[] { Surface("lettuce-leaves", new Color(0.30f, 0.50f, 0.20f), true), Surface("lettuce-dark-leaves", new Color(0.24f, 0.36f, 0.20f), true) };
            for (var row = 0; row < 3; row++)
            for (var i = 0; i < 6; i++)
            {
                var bed = p.Group("Filing drawer", -4.6f + i * 1.15f, 0f, 1.4f + row * 1.35f);
                p.Box(bed, "Drawer", 0f, 0.15f, 0f, 1.0f, 0.3f, 0.5f, drawer, true);
                p.Box(bed, "Soil", 0f, 0.302f, 0f, 0.94f, 0.012f, 0.44f, Surface("soil-cloth", new Color(0.13f, 0.09f, 0.07f), true));
                Plate(bed, "drawer-" + (char)('A' + (row * 6 + i)), new[] { ((char)('A' + row * 6 + i)).ToString() }, new Vector3(0f, 0.18f, -0.258f), 0.09f, Ink, Bone, 180f);
                for (var k = 0; k < 3; k++)
                    for (var leaf = 0; leaf < 5; leaf++)
                    {
                        var blade = p.Box(bed, "Lettuce", -0.3f + k * 0.3f + Mathf.Sin(leaf * 1.26f) * 0.05f, 0.37f, Mathf.Cos(leaf * 1.26f) * 0.05f, 0.13f, 0.13f, 0.02f, leaves[(row + k) % 2]);
                        blade.transform.localRotation = Quaternion.Euler(-28f, leaf * 72f, 0f);
                    }
            }
            p.Prop("watering_can_metal_01", 2.8f, 0f, 1.5f, South + East);
            p.Prop("planter_box_01", -8.5f, 0f, 3.6f, East);
            p.Prop("garden_gloves_01", -8.5f, 0.0f, 2.2f, South);
            p.Prop("plastic_crate_01", 2.9f, 0f, 3.0f, South);

            // One deckchair, turned to where the view would be.
            var canvas = Patterned("deckchair-cloth", Color.white, 16, 16, 6f, (x, y) => x % 8 < 4 ? new Color(0.70f, 0.66f, 0.54f) : new Color(0.55f, 0.18f, 0.16f));
            var deck = p.Group("Deckchair", 5.2f, 0f, 4.7f, 0f);
            var sling = p.Box(deck, "Canvas", 0f, 0.42f, -0.12f, 0.52f, 0.02f, 0.62f, canvas);
            sling.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            var rest = p.Box(deck, "Canvas back", 0f, 0.74f, -0.60f, 0.52f, 0.02f, 0.72f, canvas);
            rest.transform.localRotation = Quaternion.Euler(52f, 0f, 0f);
            foreach (var side in new[] { -0.29f, 0.29f })
            {
                Run(deck, "Deckchair frame", 0.035f, Oak, new Vector3(side, 0.02f, 0.35f), new Vector3(side, 1.05f, -0.86f));
                Run(deck, "Deckchair frame", 0.035f, Oak, new Vector3(side, 0.02f, -0.75f), new Vector3(side, 0.52f, 0.25f));
            }
            p.Spot("bench", 7.0f, 6.6f, 345f, false, "look-around");
            p.Target("edge", 1.0f, 1.0f, 7.9f, 5f, 0.9f, 0.4f, 180f);

            // Fourteen lights, a long way down or a long way off, and one place that is only less dark.
            var coins = p.Group("Lights in the dark", 0f, 0f, 0f);
            Material Pool(string id, Color middle, float firm)
            {
                var material = Surface("print-" + id, Color.white * 2.4f);
                material.SetTexture("_MainTex", OfficeAssetKit.Texture("print-" + id, 128, 128, (x, y) =>
                    middle * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - new Vector2(x - 63.5f, y - 63.5f).magnitude / 63.5f) * firm))));
                UnityEditor.EditorUtility.SetDirty(material);
                return material;
            }
            var pale = Pool("refuge", new Color(0.42f, 0.35f, 0.22f), 1.1f);
            var lit = Pool("refuge-window", new Color(1f, 0.88f, 0.60f), 40f);
            p.Box(coins, "The dark", 0f, -24.4f, 300f, 900f, 0.1f, 900f, Surface("the-dark", Color.black));
            foreach (var (x, z, size) in Refuges)
            {
                p.Box(coins, "Refuge", x, -24f, z, size * 1.7f, 0.02f, size * 1.7f, pale);
                p.Box(coins, "House in it", x, -23.2f, z, size * 0.16f, 1.2f, size * 0.12f, lit, false, x * 7f);
            }
            p.Box(coins, "Grey place", -62f, -24f, 92f, 52f, 0.02f, 52f, Pool("grey-place", new Color(0.035f, 0.04f, 0.05f), 1f));
            p.When("!CC-END | CC-O02", coins);

            p.Lamp("Stair head light", -8.5f, 2.55f, -4.2f, 620f, 9f, Warm, true);
            p.Lamp("Mast glow", 6.5f, 11.6f, -3.4f, 900f, 17f, Red, false, false);
            p.Lamp("Roof light", 0f, 5.5f, 3f, 1500f, 17f, Cold, true);
            p.Lamp("Roof light", 9f, 4.5f, 5f, 700f, 12f, Cold);
            p.Sound("loop-outside", 0f, 1f, 0f, 0.7f, 0f);
            p.Switch(HouseExtras.Morning, p.Sound("loop-morning", 0f, 1f, 0f, 0.45f, 0f));
            p.Air("RoofAir", profile =>
            {
                RealLook.Override<Exposure>(profile, item => { item.mode.Override(ExposureMode.Fixed); item.fixedExposure.Override(2.7f); });
                HouseExtras.NoSky(profile);
                RealLook.Override<UnityEngine.Rendering.HighDefinition.Fog>(profile, item => { item.meanFreePath.Override(400f); item.enableVolumetricFog.Override(false); });
            }, coins);
            HouseMorning.Roof(p);
            return p;
        }

        /// <summary>Where the other places lie, seen from the roof: x, z and how far their light goes.</summary>
        internal static readonly (float X, float Z, float Size)[] Refuges =
        {
            (6f, 46f, 7f), (-22f, 52f, 5f), (30f, 58f, 6f), (-8f, 72f, 5f), (52f, 70f, 7f), (18f, 86f, 5f), (-44f, 70f, 6f),
            (70f, 96f, 6f), (40f, 106f, 5f), (-20f, 104f, 6f), (4f, 122f, 5f), (-78f, 116f, 6f), (88f, 128f, 5f), (26f, 140f, 5f),
        };

        // ---- Shared pieces --------------------------------------------------------------------------

        /// <summary>Red light from the letters. It must not shine back off the glass that they are behind.</summary>
        internal static void WallboardGlow(PlaceBuilder p, float lumens, float range)
            => p.Later(() => MakeLamp(p.Root, "Wallboard glow", new Vector3(6.2f, 2.25f, 0f), lumens, range, Red, true, true).GetComponent<HDAdditionalLightData>().affectSpecular = false);

        internal static Material Picture(string id, string image)
        {
            var material = Surface(id, Color.white);
            material.SetTexture("_MainTex", UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(SeasonImages.Root + "/" + image + ".png")
                ?? throw new InvalidOperationException("Missing picture " + image + "; run tools/season/draw_images.py."));
            UnityEditor.EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Clear glass with a collider. It waits for the materials, because the two looks only know solid surfaces.</summary>
        internal static void Glass(PlaceBuilder p, string name, float x, float y, float z, float width, float height, float depth, Color? tint = null)
            => p.Later(() =>
            {
                var pane = p.Box(name, x, y, z, width, height, depth, RealLook.ClearGlass(tint ?? new Color(0.62f, 0.72f, 0.70f, 0.10f)), true);
                pane.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            });
    }
}
