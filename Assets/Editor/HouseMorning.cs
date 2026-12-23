using System.Linq;
using CommonHouse.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using static CommonHouse.Editor.HouseExtras;
using static CommonHouse.Editor.HousePlaces;
using static CommonHouse.Editor.OfficeAssetKit;
using static CommonHouse.Editor.PlaceBuilder;

namespace CommonHouse.Editor
{
    /// <summary>
    /// The first morning in five months: sun, a sky, and what was out there. Two endings have it. In one the
    /// other places are a walk away, and in the other there is a road and nobody on it.
    /// </summary>
    internal static class HouseMorning
    {
        private const string Neighbours = "CC-O01", Nobody = "CC-O03";
        private const float Ground = -0.22f, Rise = 0.14f, Foot = -130f;

        /// <summary>The land from the front step, and the light in the rooms.</summary>
        public static void House(PlaceBuilder p)
        {
            Land(p, Vector3.zero, 0f, "MorningAir");
            FrontGlass(p);

            // Through the window over the sink, on to the bread; and one long pale shape on the bedroom ceiling.
            var rooms = p.Group("Morning in the rooms", 0f, 0f, 0f);
            p.Box(rooms, "Kitchen pane", 2.4f, 1.72f, 3.87f, 1.40f, 0.98f, 0.012f, Surface("morning-window", new Color(5.2f, 5.0f, 4.6f)));
            Beam(p, rooms, "Kitchen sun", new Vector3(2.4f, 1.72f, 3.83f), new Vector3(-0.42f, -0.36f, -0.83f), new Vector2(1.32f, 0.9f), 230f, 7f);
            Beam(p, rooms, "Bedroom sun", new Vector3(9.3f, 2.55f, -7.7f), new Vector3(0.42f, 0.11f, -0.9f), new Vector2(1.5f, 0.3f), 260f, 6f);
            // Eyes get used to a room; the sunlight outside the door stays as bright as it is.
            p.AirIn("MorningIndoors", new Vector3(0f, 1.6f, -5.9f), new Vector3(28.4f, 3.6f, 20f), 1.2f, profile =>
            {
                RealLook.Override<Exposure>(profile, item => { item.mode.Override(ExposureMode.Fixed); item.fixedExposure.Override(3.7f); });
                RealLook.Override<IndirectLightingController>(profile, item => item.indirectDiffuseLightingMultiplier.Override(4.5f));
            }, rooms);
            p.When(Morning, rooms);

            // The telephone is off its hook, so that somebody can be told what it is like.
            var table = HouseSceneGenerator.Top(p.Root.parent.Find("Props/Prop: dining_table"), new Vector3(0.62f, 0f, 1.62f));
            var line = p.Group("Telephone on the table", 0f, 0f, 0f);
            var shell = Surface("telephone-shell", new Color(0.52f, 0.47f, 0.36f));
            Round(line, "Biscuit tin lid", new Vector3(0.62f, table + 0.012f, 1.62f), 0.24f, 0.02f, Surface("tin-metal", new Color(0.52f, 0.50f, 0.44f)), Quaternion.identity);
            var handset = p.Box(line, "Handset", 0.62f, table + 0.045f, 1.62f, 0.2f, 0.035f, 0.045f, shell, false, 25f);
            foreach (var x in new[] { -0.47f, 0.47f }) p.Box(handset.transform, "Handset end", x, -0.35f, 0f, 0.24f, 1.3f, 1.2f, shell);
            Run(line, "Long cord", 0.012f, Steel, new Vector3(-4.79f, 1.4f, 1.62f), new Vector3(-4.7f, 0.9f, 1.62f), new Vector3(-4.6f, 0.02f, 1.7f), new Vector3(-3.1f, 0.012f, 2.0f), new Vector3(-1.4f, 0.012f, 2.05f), new Vector3(-1.25f, 0.4f, 1.95f), new Vector3(-0.95f, table + 0.02f, 1.85f), new Vector3(0.1f, table + 0.012f, 1.75f), new Vector3(0.52f, table + 0.03f, 1.66f));
            p.When("MO-UP", line);

            // Somebody has taken the deputy regional director outside.
            var chair = p.Group("The bad chair, outdoors", 0f, 0f, 0f);
            p.Prefab("SeasonOne", "folding-chair", -1.5f, -0.02f, -16.95f, 188f).transform.SetParent(chair, true);
            p.When("MO-UP", chair);
        }

        /// <summary>The same land from the roof.</summary>
        public static void Roof(PlaceBuilder p) => Land(p, new Vector3(0f, -20.4f, -8f), 180f, "MorningRoofAir");

        /// <summary>Glass that was as good as a wall while there was nothing behind it.</summary>
        private static void FrontGlass(PlaceBuilder p)
        {
            var conversion = p.Root.parent.Find("OfficeConversion");
            var night = OfficeAssetKit.Group(conversion, "Dark glass", Vector3.zero);
            foreach (var pane in conversion.Cast<Transform>().Where(item => item.name == "Front glass" || item.name == "Front door lintel").ToList())
            {
                pane.SetParent(night, true);
                // The wall stays where it is, whatever it looks like.
                Object.DestroyImmediate(pane.GetComponent<Collider>());
                p.Edge(pane.position.x, pane.position.y, pane.position.z, pane.localScale.x, pane.localScale.y, 0.2f);
            }
            foreach (var window in p.Root.parent.Find("OfficeExteriorMassing").Cast<Transform>().Where(item => item.name == "Commons window" || item.name == "Lit window").ToList()) window.SetParent(night, true);
            p.Switch(Night, night.gameObject);
            var day = p.Group("Clear glass", 0f, 0f, 0f);
            // Upstairs the windows have the sky in them.
            var upstairs = p.Root.parent.Find("OfficeExteriorMassing").GetComponentsInChildren<Renderer>().Where(item => item.sharedMaterial.name.EndsWith("night-window") && item.bounds.min.y > 2.9f && item.bounds.center.z < -15.5f).Select(item => item.bounds).ToArray();
            p.Later(() =>
            {
                foreach (var window in upstairs)
                    p.Box(day, "Sky in the glass", window.center.x, window.center.y, window.min.z - 0.012f, window.size.x, window.size.y, 0.01f, RealLook.Mirror(new Color(0.42f, 0.48f, 0.54f)));
                foreach (var (x, y, width, height) in new[] { (-7.475f, 1.5f, 13.05f, 3f), (7.475f, 1.5f, 13.05f, 3f), (0f, 2.75f, 1.9f, 0.5f) })
                {
                    var pane = p.Box(day, "Clear pane", x, y, -16f, width, height, 0.03f, RealLook.ClearGlass(new Color(0.62f, 0.72f, 0.70f, 0.10f)));
                    pane.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            });
            p.When(Morning, day);
        }

        /// <summary>Sunlight with square edges, falling through a window that is only painted on the wall.</summary>
        private static void Beam(PlaceBuilder p, Transform parent, string name, Vector3 from, Vector3 towards, Vector2 size, float lux, float range)
            => p.Later(() =>
            {
                var light = new GameObject(name).AddComponent<Light>();
                light.transform.SetParent(parent, false);
                light.transform.localPosition = from;
                light.transform.localRotation = Quaternion.LookRotation(towards);
                light.type = LightType.Box;
                var data = light.gameObject.AddComponent<HDAdditionalLightData>();
                data.SetBoxSpotSize(size);
                light.lightUnit = LightUnit.Lux;
                light.intensity = lux;
                light.range = range;
                light.color = new Color(1f, 0.87f, 0.68f);
                RealLook.Shade(data, true, true);
                data.volumetricDimmer = 1f;
            });

        // ---- The land -------------------------------------------------------------------------------

        private static float Height(float z) => Ground + Mathf.Max(0f, Foot - z) * Rise;

        private static void Land(PlaceBuilder p, Vector3 at, float yaw, string air)
        {
            var land = p.Group("The morning", at.x, at.y, at.z, yaw);
            Material Field(string id, float r, float g, float b, float across = 0.8f) => Patterned("day-" + id, new Color(r, g, b), 32, 32, across, (x, y) => 0.86f + Noise(x, y) * 1.3f);
            var grass = Field("grass", 0.31f, 0.44f, 0.17f);
            var fields = new[] { Field("meadow-grass", 0.40f, 0.50f, 0.20f), Field("stubble-grass", 0.62f, 0.54f, 0.30f), Field("plough-bark", 0.36f, 0.26f, 0.18f), Field("clover-grass", 0.24f, 0.40f, 0.18f), Field("barley-grass", 0.56f, 0.58f, 0.28f) };
            var hedge = Field("hedge-leaves", 0.16f, 0.27f, 0.10f, 1.6f);
            var crown = new[] { Field("crown-a", 0.22f, 0.36f, 0.13f, 1.4f), Field("crown-b", 0.30f, 0.42f, 0.15f, 1.4f), Field("crown-c", 0.42f, 0.38f, 0.14f, 1.4f) };
            var bark = Surface("day-bark", new Color(0.30f, 0.23f, 0.17f));
            var tar = Surface("day-road", new Color(0.30f, 0.30f, 0.31f), true);
            var paint = Surface("road-paint", new Color(0.88f, 0.87f, 0.80f));
            var post = Surface("day-post", new Color(0.86f, 0.85f, 0.78f));

            // Flat as far as a stream, and then a long hill.
            p.Box(land, "Ground", 0f, Ground - 0.2f, -58f, 900f, 0.4f, 146f, grass);
            var hill = OfficeAssetKit.Group(land, "Hill", new Vector3(0f, Ground, Foot));
            hill.localRotation = Quaternion.Euler(Mathf.Atan(Rise) * Mathf.Rad2Deg, 0f, 0f);
            p.Box(hill, "Hillside", 0f, -0.3f, -120f, 900f, 0.6f, 241f, grass);
            foreach (var (x, z, width, height) in new[] { (-190f, -360f, 330f, 74f), (150f, -375f, 380f, 96f), (-20f, -390f, 300f, 60f), (-330f, -210f, 190f, 66f), (340f, -190f, 200f, 78f) })
                Ball(land, "Far hill", new Vector3(x, 0f, z), new Vector3(width, height, 120f), Field("far-hill", 0.34f, 0.44f, 0.30f, 0.1f));
            foreach (var (x, z, width, depth, kind) in new[]
            {
                (-34f, -62f, 46f, 42f, 0), (30f, -58f, 34f, 36f, 4), (72f, -66f, 40f, 50f, 1), (-86f, -72f, 48f, 56f, 3), (-44f, -108f, 60f, 34f, 1), (22f, -106f, 26f, 36f, 3), (66f, -114f, 54f, 26f, 2), (-120f, -118f, 60f, 24f, 4), (120f, -100f, 46f, 52f, 0),
            }) Plot(land, x, z, width, depth, kind);
            foreach (var (x, z, width, depth, kind) in new[]
            {
                (-40f, -34f, 58f, 44f, 4), (44f, -30f, 46f, 40f, 0), (-104f, -46f, 58f, 60f, 2), (104f, -42f, 60f, 54f, 1), (-30f, -88f, 50f, 48f, 0), (48f, -84f, 54f, 52f, 3), (-96f, -112f, 70f, 50f, 1), (120f, -108f, 70f, 56f, 4), (0f, -140f, 90f, 40f, 2),
            }) Plot(hill, x, z, width, depth, kind);
            void Plot(Transform on, float x, float z, float width, float depth, int kind)
            {
                var top = on == land ? Ground : 0f;
                p.Box(on, "Field", x, top + 0.012f, z, width, 0.03f, depth, fields[kind]);
                foreach (var side in new[] { -0.5f, 0.5f })
                {
                    p.Box(on, "Hedge", x + side * width, top + 0.6f, z, 1.1f, 1.4f, depth, hedge);
                    p.Box(on, "Hedge", x, top + 0.6f, z + side * depth, width, 1.4f, 1.1f, hedge);
                }
            }

            // The hedge at the end of the path, with a way through it.
            for (var i = 0; i < 74; i++)
            {
                var x = -37f + i;
                if (x > -0.1f && x < 3.3f) continue;
                p.Box(land, "Front hedge", x, Ground + 0.62f + Mathf.Sin(i * 1.9f) * 0.09f, -34.2f + Mathf.Sin(i * 2.7f) * 0.12f, 1.25f, 1.35f, 0.95f, hedge, false, Mathf.Sin(i * 3.1f) * 9f);
            }
            p.Box(land, "Path to the road", 1.6f, Ground + 0.01f, -29.8f, 1.3f, 0.04f, 13f, Surface("day-path", new Color(0.52f, 0.48f, 0.40f), true));
            foreach (var x in new[] { 0.35f, 2.85f }) p.Box(land, "Gatepost", x, Ground + 0.65f, -34.2f, 0.16f, 1.35f, 0.16f, post);
            var gate = OfficeAssetKit.Group(land, "Gate", new Vector3(2.8f, Ground, -34.3f), 72f);
            for (var i = 0; i < 4; i++) p.Box(gate, "Gate bar", -1.15f, 0.3f + i * 0.24f, 0f, 2.2f, 0.07f, 0.04f, post);
            foreach (var x in new[] { -0.1f, -2.2f }) p.Box(gate, "Gate end", x, 0.65f, 0f, 0.08f, 1.0f, 0.05f, post);

            // A road, with a white line down the middle.
            var route = new[] { new Vector2(1.6f, -36f), new Vector2(3f, -58f), new Vector2(7.5f, -84f), new Vector2(6f, -108f), new Vector2(-1f, -130f), new Vector2(-6f, -160f), new Vector2(3f, -196f), new Vector2(18f, -232f), new Vector2(12f, -290f), new Vector2(26f, -355f) };
            for (var i = 1; i < route.Length; i++)
            {
                Vector3 On(Vector2 point) => new Vector3(point.x, Height(point.y) + 0.03f, point.y);
                var gap = On(route[i]) - On(route[i - 1]);
                var piece = OfficeAssetKit.Group(land, "Road", (On(route[i]) + On(route[i - 1])) / 2f);
                piece.localRotation = Quaternion.LookRotation(gap);
                p.Box(piece, "Tarmac", 0f, 0f, 0f, 5.2f, 0.05f, gap.magnitude + 0.9f, tar);
                Round(piece, "Tarmac bend", new Vector3(0f, -0.002f, gap.magnitude / 2f), 5.2f, 0.05f, tar, Quaternion.identity);
                for (var along = -gap.magnitude / 2f + 1.5f; along < gap.magnitude / 2f - 1f; along += 4.5f) p.Box(piece, "White line", 0f, 0.028f, along, 0.13f, 0.006f, 2.4f, paint);
            }

            // Trees where nobody has ploughed.
            var trees = new System.Random(11);
            foreach (var (x, z) in new[]
            {
                (-14f, -38f), (13f, -40f), (-27f, -44f), (24f, -38f), (-10f, -70f), (18f, -76f), (-58f, -84f), (50f, -84f), (-8f, -112f), (38f, -124f), (-70f, -128f), (92f, -88f), (-22f, -150f), (30f, -158f), (-62f, -170f), (74f, -176f), (-14f, -205f), (46f, -214f), (-90f, -220f), (110f, -224f), (-40f, -250f), (20f, -262f), (70f, -270f), (-110f, -150f), (140f, -140f), (-34f, -92f),
            })
            {
                var height = 5.5f + (float)trees.NextDouble() * 4.5f;
                var tree = OfficeAssetKit.Group(land, "Tree", new Vector3(x, Height(z), z), (float)trees.NextDouble() * 360f);
                Round(tree, "Trunk", new Vector3(0f, height * 0.22f, 0f), height * 0.055f, height * 0.44f, bark, Quaternion.identity);
                for (var i = 0; i < 4; i++)
                {
                    var spread = height * (0.52f - i * 0.075f);
                    Ball(tree, "Crown", new Vector3(Mathf.Sin(i * 2.3f) * height * 0.11f, height * (0.48f + i * 0.14f), Mathf.Cos(i * 2.3f) * height * 0.11f), new Vector3(spread, spread * 0.72f, spread), crown[trees.Next(3)]);
                }
            }

            // A signpost.
            p.Box(land, "Signpost", 4.1f, Ground + 1.35f, -32.9f, 0.13f, 2.7f, 0.13f, post);
            Ball(land, "Signpost top", new Vector3(4.1f, Ground + 2.76f, -32.9f), Vector3.one * 0.17f, post);
            void Arms(string when, params (string Text, float Yaw)[] arms)
            {
                var names = OfficeAssetKit.Group(land, "Signpost arms " + when, new Vector3(4.1f, Ground, -32.9f));
                for (var i = 0; i < arms.Length; i++)
                {
                    var arm = OfficeAssetKit.Group(names, "Arm", new Vector3(0f, 2.45f - i * 0.29f, 0f), arms[i].Yaw);
                    p.Box(arm, "Arm board", -0.66f, 0f, 0f, 1.24f, 0.21f, 0.035f, post);
                    foreach (var face in new[] { 0f, 180f }) Plate(arm, "arm-" + arms[i].Text.Replace(' ', '-').ToLowerInvariant(), new[] { arms[i].Text }, new Vector3(-0.66f, 0f, face > 0f ? -0.02f : 0.02f), 0.165f, Ink, new Color(0.88f, 0.87f, 0.80f), face);
                }
                p.When(Morning + " & " + when, names);
            }
            Arms(Neighbours, ("NORTH STEPS 4", 64f), ("SOUTH RELAY 1", 152f), ("ORCHARD 3", -14f));
            Arms(Nobody, ("HALDER 2", 64f), ("UNDERSTOW 5", 152f), ("WEST MARLE 7", -14f));

            Places(p, land);
            Sky(p, land, yaw, air);
            p.When(Morning, land);
        }

        /// <summary>Everybody who was on the board, a walk away: roofs, washing, thirteen chimneys and one place that stayed.</summary>
        private static void Places(PlaceBuilder p, Transform land)
        {
            var there = OfficeAssetKit.Group(land, "The neighbours", Vector3.zero);
            var walls = new[] { Surface("cottage-wall-a", new Color(0.78f, 0.74f, 0.64f), true), Surface("cottage-wall-b", new Color(0.66f, 0.46f, 0.36f), true) };
            var slate = new[] { Surface("cottage-slate", new Color(0.30f, 0.31f, 0.35f), true), Surface("cottage-tiles", new Color(0.50f, 0.27f, 0.20f), true) };
            var smoke = Surface("chimney-smoke-cloth", new Color(0.86f, 0.86f, 0.88f));
            var glass = Surface("cottage-glass", new Color(0.20f, 0.26f, 0.32f));
            var number = 0;
            foreach (var (x, z, turn, size) in new[]
            {
                (-17f, -56f, 20f, 1f), (-25f, -60f, -30f, 1.1f), (21f, -88f, 80f, 1f), (30f, -92f, 10f, 1.2f), (-36f, -86f, 45f, 1f), (14f, -142f, 15f, 1.1f), (22f, -148f, 70f, 1f), (7f, -152f, -20f, 1.1f), (-52f, -138f, 30f, 1.3f), (60f, -152f, -15f, 1.2f), (-20f, -190f, 60f, 1.3f), (44f, -196f, 25f, 1.2f), (84f, -122f, 50f, 1.2f),
            })
            {
                var house = OfficeAssetKit.Group(there, "House", new Vector3(x, Height(z), z), turn);
                house.localScale = Vector3.one * size;
                p.Box(house, "Walls", 0f, 1.5f, 0f, 7f, 3.2f, 4.6f, walls[number % 2]);
                foreach (var side in new[] { -1f, 1f })
                {
                    var roof = p.Box(house, "Roof", 0f, 4.0f, side * 1.32f, 7.6f, 0.18f, 3.5f, slate[number % 2]);
                    roof.transform.localRotation = Quaternion.Euler(side * 38f, 0f, 0f);
                    p.Box(house, "Window", side * 2f, 1.7f, 2.32f, 1.1f, 1.1f, 0.04f, glass);
                    p.Box(house, "Window", side * 2f, 1.7f, -2.32f, 1.1f, 1.1f, 0.04f, glass);
                    var gable = p.Box(house, "Gable", side * 3.4f, 3.1f, 0f, 0.2f, 3.2f, 3.2f, walls[number % 2]);
                    gable.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
                }
                p.Box(house, "Door", 0f, 1.0f, 2.32f, 0.9f, 2f, 0.05f, Surface("cottage-door-" + number % 3, new[] { new Color(0.20f, 0.32f, 0.40f), new Color(0.55f, 0.20f, 0.16f), new Color(0.62f, 0.52f, 0.26f) }[number % 3]));
                p.Box(house, "Chimney", 2.4f, 5.4f, 0f, 0.7f, 1.8f, 0.7f, walls[1]);
                for (var i = 0; i < 6; i++) Ball(house, "Smoke", new Vector3(2.4f + i * i * 0.13f, 6.7f + i * 1.05f, i * 0.2f), Vector3.one * (0.55f + i * 0.24f), smoke);
                number++;
            }
            // Somebody has hung out some washing.
            foreach (var x in new[] { -13f, -7.5f }) p.Box(there, "Washing post", x, Ground + 1.0f, -50f, 0.09f, 2.1f, 0.09f, Oak);
            p.Box(there, "Washing line", -10.25f, Ground + 1.95f, -50f, 5.5f, 0.02f, 0.02f, Surface("washing-line", Yellow));
            for (var i = 0; i < 8; i++) p.Box(there, "Washing", -12.5f + i * 0.64f, Ground + 1.62f - i % 3 * 0.06f, -50f + Mathf.Sin(i) * 0.04f, 0.46f, 0.66f - i % 3 * 0.14f, 0.02f, Surface("washing-" + i % 3, new[] { Bone, Pink, Teal }[i % 3]), false, Mathf.Sin(i * 2f) * 14f);

            // South Relay is a tower with a green door.
            var tower = OfficeAssetKit.Group(there, "South Relay", new Vector3(36f, Ground, -74f), -24f);
            var brick = Brick("tower-brick", new Color(0.56f, 0.40f, 0.32f));
            Round(tower, "Tower", new Vector3(0f, 9f, 0f), 7f, 18f, brick, Quaternion.identity);
            Round(tower, "Tower head", new Vector3(0f, 19.4f, 0f), 9.6f, 3.6f, Surface("tower-tank-shell", new Color(0.42f, 0.46f, 0.44f)), Quaternion.identity);
            Ball(tower, "Tower cap", new Vector3(0f, 21.2f, 0f), new Vector3(9.4f, 3.2f, 9.4f), slate[0]);
            p.Box(tower, "Green door", 0f, 1.5f, 3.46f, 1.7f, 3f, 0.16f, Surface("green-door", new Color(0.10f, 0.42f, 0.22f)));
            for (var i = 0; i < 4; i++) p.Box(tower, "Tower window", 0f, 5.2f + i * 3f, 3.42f, 0.7f, 1.2f, 0.16f, glass);
            // The water it looks after.
            Round(there, "Reservoir", new Vector3(74f, Ground + 0.03f, -92f), 44f, 0.06f, Surface("reservoir-screen", new Color(0.42f, 0.55f, 0.66f)), Quaternion.identity);

            // Golden Sands said no.
            var sands = OfficeAssetKit.Group(there, "Golden Sands", new Vector3(-74f, Ground, -66f));
            var night = Surface("held-night", new Color(0.008f, 0.009f, 0.014f));
            Ball(sands, "Still dark", Vector3.zero, new Vector3(34f, 15f, 34f), night);
            for (var i = 0; i < 15; i++)
            {
                var turn = (i * 7f - 20f) * Mathf.Deg2Rad;
                var out17 = 17.4f;
                Ball(sands, "Coloured bulb", new Vector3(Mathf.Cos(turn) * out17, 4.2f + Mathf.Abs(i % 5 - 2f) * 0.45f, Mathf.Sin(turn) * out17), Vector3.one * 0.62f,
                    Surface("bulb-" + i % 4, new[] { new Color(6f, 1.0f, 0.7f), new Color(5.4f, 3.9f, 0.9f), new Color(0.8f, 4.6f, 1.8f), new Color(0.9f, 2.0f, 6f) }[i % 4]));
            }
            p.When(Morning + " & " + Neighbours, there);

            // In the other morning there is only somebody else's smoke, right on the edge of it.
            var alone = OfficeAssetKit.Group(land, "Somebody's smoke", new Vector3(-88f, Height(-318f), -318f));
            for (var i = 0; i < 8; i++) Ball(alone, "Smoke", new Vector3(i * i * 0.35f, 2f + i * 3.2f, 0f), Vector3.one * (1.4f + i * 0.6f), smoke);
            p.When(Morning + " & " + Nobody, alone);

            if (p.Id != Story.Places.House) return;
            // A small figure with a keyboard under one arm, and somebody with a bag who isn't hurrying.
            var walkers = p.Group("On the road", 0f, 0f, 0f);
            p.Figure("resident-kit", 6.4f, -103f, 176f, "walking", 0.28f, Ground + 0.05f, 1f, walkers);
            p.Figure("resident-sable", 7.3f, -86f, 180f, "walking", 0.62f, Ground + 0.05f, 1f, walkers);
            p.When("MO-S01 & CC-O01 & !MO-S03", walkers);
        }

        private static void Sky(PlaceBuilder p, Transform land, float yaw, string air)
        {
            var painted = Surface("sign-morning-sky", Color.white * 4.4f);
            painted.SetTexture("_MainTex", OfficeAssetKit.Texture("sign-morning-sky", 512, 256, (x, y) =>
            {
                var up = Mathf.Clamp01((y - 128f) / 110f);
                var sky = Color.Lerp(Color.Lerp(new Color(1f, 0.80f, 0.60f), new Color(0.80f, 0.86f, 0.92f), Mathf.Clamp01(up * 5f)), new Color(0.38f, 0.58f, 0.86f), Mathf.Clamp01(up * 1.5f - 0.1f));
                // Long thin clouds, low down.
                var round = x / 512f * Mathf.PI * 2f;
                var streak = Mathf.Sin(round * 3f + Mathf.Sin(y * 0.31f) * 1.7f) + Mathf.Sin(round * 7f + y * 0.52f) * 0.6f + Mathf.Sin(y * 0.9f + Mathf.Sin(round * 2f) * 3f) * 0.9f;
                var cloud = Mathf.Clamp01((streak - 0.75f) * 0.7f) * Mathf.Clamp01(up * 9f) * Mathf.Clamp01(1.25f - up * 1.9f);
                return Color.Lerp(sky, new Color(1f, 0.93f, 0.85f), cloud * 0.8f);
            }));
            // Seen from the inside.
            painted.SetFloat("_Cull", 0f);
            UnityEditor.EditorUtility.SetDirty(painted);
            var dome = Ball(land, "Sky", Vector3.zero, Vector3.one * 860f, painted);
            var turned = Quaternion.Euler(19f, -52f, 0f);
            var disc = Ball(land, "Sun in the sky", turned * Vector3.back * 405f, Vector3.one * 15f, Surface("sun-disc", new Color(60f, 48f, 32f)));
            p.Later(() =>
            {
                foreach (var item in new[] { dome, disc })
                {
                    item.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    item.GetComponent<Renderer>().receiveShadows = false;
                }
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.transform.SetParent(land, false);
                sun.transform.localRotation = turned;
                sun.type = LightType.Directional;
                var data = sun.gameObject.AddComponent<HDAdditionalLightData>();
                sun.lightUnit = LightUnit.Lux;
                sun.intensity = 95f;
                sun.color = new Color(1f, 0.86f, 0.66f);
                data.EnableShadows(true);
                data.SetShadowResolutionOverride(true);
                data.SetShadowResolution(2048);
                data.angularDiameter = 1.2f;
                data.interactsWithSky = false;
                data.volumetricDimmer = 0.6f;
                data.lightlayersMask |= (UnityEngine.Rendering.HighDefinition.RenderingLayerMask)RealLook.People;
            });
            p.Air(air, profile =>
            {
                RealLook.Override<Exposure>(profile, item => { item.mode.Override(ExposureMode.Fixed); item.fixedExposure.Override(4.7f); });
                RealLook.Override<GradientSky>(profile, item =>
                {
                    item.top.Override(new Color(0.42f, 0.60f, 0.95f));
                    item.middle.Override(new Color(0.86f, 0.84f, 0.82f));
                    item.bottom.Override(new Color(0.46f, 0.44f, 0.32f));
                    item.exposure.Override(3.1f);
                });
                RealLook.Override<HDShadowSettings>(profile, item =>
                {
                    item.maxShadowDistance.Override(110f);
                    item.cascadeShadowSplitCount.Override(4);
                });
                RealLook.Override<IndirectLightingController>(profile, item => item.indirectDiffuseLightingMultiplier.Override(1.7f));
                RealLook.Override<UnityEngine.Rendering.HighDefinition.Fog>(profile, item => { item.enabled.Override(true); item.meanFreePath.Override(1400f); item.maximumHeight.Override(80f); item.albedo.Override(new Color(1f, 0.93f, 0.84f)); });
            }, land);
        }
    }
}
