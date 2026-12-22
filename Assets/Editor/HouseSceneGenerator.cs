using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CommonHouse.Audio;
using CommonHouse.House;
using CommonHouse.Interaction;
using CommonHouse.Look;
using CommonHouse.Player;
using CommonHouse.Shell;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using static CommonHouse.Editor.OfficeAssetKit;

namespace CommonHouse.Editor
{
    /// <summary>
    /// Builds the two scenes of the season: the house itself, and the title screen outside it. The house
    /// uses the same shell as the Case 01 outpost, furnished for the season, with a front door.
    /// </summary>
    public static class HouseSceneGenerator
    {
        public const string HousePath = "Assets/CommonHouse/Scenes/House.unity";
        public const string TitlePath = "Assets/CommonHouse/Scenes/Title.unity";
        private const float Desk = 0.788f;
        private static readonly Vector3 North = Vector3.forward, South = Vector3.back, East = Vector3.right, West = Vector3.left;

        /// <summary>Where people can be: x, z, heading, seated, and what they do there.</summary>
        private static readonly (string Id, float X, float Z, float Heading, bool Seated, string Idle)[] Spots =
        {
            ("doorstep", 0.1f, -15.2f, 180f, false, null),
            ("reception-side", 1.2f, -13.3f, 200f, false, null),
            ("counter", 3.1f, -15.4f, 0f, false, "looking-down"),
            ("commons", -1.5f, -10.6f, 165f, false, null),
            ("sofa-a", -2.72f, -13.2f, 90f, true, null),
            ("kitchen-chair-a", -0.55f, 2.42f, 180f, true, null),
            ("kitchen-chair-b", 0.6f, 2.42f, 180f, true, null),
            ("kitchen-counter", 2.6f, 2.45f, 15f, false, "looking-down"),
            ("kitchen-side", -3.0f, 1.3f, 95f, false, null),
            ("kitchen-door", -1.9f, -2.7f, 30f, false, "arm-stretching"),
            ("kitchen-north", -2.3f, 3.0f, 140f, false, null),
            ("radio-seat", -10.4f, 2.32f, 0f, true, null),
            ("radio-stand", -6.9f, 2.5f, 300f, false, null),
            ("radio-west", -12.6f, 1.2f, 60f, false, null),
            ("radio-door", -6.1f, -1.9f, 320f, false, null),
            ("archive", 9.4f, -2.3f, 180f, false, "looking-down"),
            ("map-stand", -3.7f, -11.7f, 230f, false, "thinking"),
            ("map-side", -4.1f, -14.9f, 340f, false, null),
            ("bench", -7.45f, -10.5f, 90f, false, "looking-down"),
            ("repair", -8.3f, -13.3f, 190f, false, "happy-idle"),
            ("terminals", -12.0f, -13.2f, 180f, true, "typing"),
            ("racks", 7.0f, -13.6f, 180f, false, "thinking"),
        };

        private static readonly (string Id, string Name, string Character, string Idle)[] People =
        {
            ("ren", "Ren", "resident-ren", "neutral-idle"),
            ("ivo", "Ivo", "resident-ivo", "breathing-idle"),
            ("jo", "Jo", "resident-jo", "idle"),
            ("min", "Min", "resident-min", "idle"),
            ("dev", "Dev", "resident-dev", "happy-idle"),
            ("kit", "Kit", "resident-kit", "weight-shift"),
        };

        [UnityEditor.MenuItem("Common House/Generate Season Scenes")]
        public static void Generate()
        {
            RetroLook.Configure();
            SeasonImages.Import();
            Build(true);
            Build(false);
            // Tests load the older scenes from this list too. The game build names its own scenes.
            var own = new[] { TitlePath, HousePath };
            EditorBuildSettings.scenes = own.Select(path => new EditorBuildSettingsScene(path, true))
                .Concat(EditorBuildSettings.scenes.Where(item => !own.Contains(item.path))).ToArray();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Sitting poses fit the low kitchen chairs; other seats are a little higher.</summary>
        private static float Seat(string id) => id == "sofa-a" ? 0.1f : id == "kitchen-chair-b" ? 0.08f : 0f;

        private static void Build(bool playable)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject(playable ? "House" : "Title").transform;
            OutpostSceneGenerator.BuildShell(root);
            OutpostSceneGenerator.CreateLighting(root);
            OfficeComplex.Build(root);
            FrontDoor(root, playable);
            Furnish(root);
            Outside(root);
            Lights(root);
            var camera = playable ? Player(root) : TitleCamera(root);
            if (playable)
            {
                Targets(root);
                Traces(root);
                foreach (var (id, x, z, heading, seated, idle) in Spots) Spot(root, id, new Vector3(x, Seat(id), z), heading, seated, idle);
            }
            RetroLook.Apply(root, false);
            if (playable) Residents(root);
            SolidFurniture(root);
            root.gameObject.AddComponent<RetroSurfaces>();
            var lighting = root.GetComponentInChildren<RetroLighting>();
            lighting.ambient = playable ? new Color(0.36f, 0.35f, 0.37f) : new Color(0.27f, 0.30f, 0.38f);
            // Evening indoors: the same lamps as Case 01, seen a little brighter against a dark front.
            lighting.referenceLumens = 760f;
            lighting.fogColor = new Color(0.10f, 0.13f, 0.21f);
            lighting.fogStart = playable ? 12f : 26f;
            lighting.fogEnd = playable ? 62f : 95f;
            var data = camera.GetComponent<HDAdditionalCameraData>();
            data.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            data.backgroundColorHDR = lighting.fogColor.linear;
            if (playable) Direct(root, camera);
            if (!EditorSceneManager.SaveScene(scene, playable ? HousePath : TitlePath)) throw new InvalidOperationException("Could not save the season scene.");
        }

        // ---- Shell ----------------------------------------------------------------------------------

        /// <summary>Opens the glass front at the entrance, where the outpost has an unbroken wall.</summary>
        private static void FrontDoor(Transform root, bool playable)
        {
            var conversion = root.Find("OfficeConversion");
            var glass = conversion.Find("OfficeFrontBoundary").GetComponent<Renderer>().sharedMaterial;
            Remove(conversion, "OfficeFrontBoundary");
            Remove(conversion, "Curtain wall sill");
            Remove(conversion.Find("ReceptionCommons"), "Original broadcast-ring graphic: commons-wall");
            Remove(root.Find("OfficeExteriorMassing"), "Sign: exterior-house");
            const float half = 0.95f;
            var frame = Surface("steel", Ink);
            foreach (var side in new[] { -1f, 1f })
            {
                Box(conversion, "Front glass", new Vector3(side * (14f + half) / 2f, 1.5f, -16f), new Vector3(14f - half, 3f, 0.25f), glass, true);
                Box(conversion, "Front sill", new Vector3(side * (14f + half) / 2f, 0.45f, -15.8f), new Vector3(14f - half, 0.12f, 0.12f), Surface("pale-masonry", Bone, true));
                Box(conversion, "Front door frame", new Vector3(side * half, 1.25f, -16f), new Vector3(0.08f, 2.5f, 0.34f), frame);
            }
            Box(conversion, "Front door lintel", new Vector3(0f, 2.75f, -16f), new Vector3(half * 2f, 0.5f, 0.25f), glass, true);
            Box(conversion, "Front door head", new Vector3(0f, 2.47f, -16f), new Vector3(half * 2f, 0.07f, 0.34f), frame);
            Box(conversion, "Front threshold", new Vector3(0f, -0.06f, -16f), new Vector3(half * 2f, 0.12f, 0.6f), frame, true);
            // Closed until somebody answers the knock; pushed back against the glass afterwards.
            var closed = Leaf(conversion, "Front door closed", new Vector3(-half, 0f, -16f), 0f, half * 2f, true);
            var open = Leaf(conversion, "Front door open", new Vector3(-half, 0f, -15.9f), -100f, half * 2f, false);
            if (!playable) { UnityEngine.Object.DestroyImmediate(open); return; }
            Target(closed.transform, "entrance", new Vector3(half, 1.25f, 0f), new Vector3(half * 2f, 2.4f, 0.12f), Vector3.up * 0.3f);
            Target(open.transform, "door", new Vector3(half, 1.25f, 0f), new Vector3(half * 2f, 2.4f, 0.12f), Vector3.up * 0.3f);
            Trace(conversion, "!IN-OPEN", closed);
            Trace(conversion, "IN-OPEN", open);
        }

        private static GameObject Leaf(Transform parent, string name, Vector3 hinge, float yaw, float width, bool glowing)
        {
            var leaf = Group(parent, name, hinge, yaw);
            var frame = Surface("door-steel", new Color(0.24f, 0.30f, 0.32f));
            Box(leaf, "Door glass", new Vector3(width / 2f, 1.25f, 0f), new Vector3(width - 0.12f, 2.3f, 0.03f), glowing ? Surface("door-pane-lit", new Color(1.5f, 1.12f, 0.70f), true) : Surface("door-pane", new Color(0.26f, 0.33f, 0.40f), true));
            foreach (var x in new[] { 0.05f, width - 0.05f }) Box(leaf, "Door stile", new Vector3(x, 1.22f, 0f), new Vector3(0.1f, 2.42f, 0.06f), frame);
            foreach (var y in new[] { 0.09f, 1.0f, 2.38f }) Box(leaf, "Door rail", new Vector3(width / 2f, y, 0f), new Vector3(width, 0.12f, 0.06f), frame);
            Box(leaf, "Pull", new Vector3(width - 0.18f, 1.1f, 0f), new Vector3(0.04f, 0.5f, 0.16f), Surface("tool-metal", Bone));
            return leaf.gameObject;
        }

        private static void Remove(Transform parent, string name)
        {
            var item = parent.Find(name) ?? throw new InvalidOperationException("Missing shell part " + name);
            UnityEngine.Object.DestroyImmediate(item.gameObject);
        }

        // ---- Furniture ------------------------------------------------------------------------------

        private static void Furnish(Transform root)
        {
            var props = new GameObject("Props").transform;
            props.SetParent(root, false);
            void Place(string asset, float x, float y, float z, Vector3 facing) => OutpostProps.Place(props, asset, new Vector3(x, y, z), facing);

            // Radio room: the sets stand along the north wall, so whoever comes in sees the desk.
            Place("metal_office_desk", -10.4f, 0f, 3.35f, South);
            Place("metal_office_desk", -8.4f, 0f, 3.35f, South);
            Place("vintage_radio_transceiver", -10.75f, Desk, 3.4f, South);
            Place("vintage_radio_transceiver", -8.45f, Desk, 3.4f, South);
            Place("portable_cassette_player", -9.45f, Desk, 3.35f, South + East * 0.3f);
            Place("pot_enamel_01", -7.65f, Desk, 3.3f, South);
            Place("painted_wooden_chair_01", -10.4f, 0f, 2.32f, North);
            Place("painted_wooden_cabinet", -13.3f, 0f, -2.6f, East);
            Place("cardboard_box_01", -13.2f, 0f, 3.2f, East);
            Place("metal_stool_01", -12.9f, 0f, 2.3f, South);
            Place("mounted_fluorescent_lights", -9.5f, 2.965f, 0f, North);
            Season(root, "station-card", new Vector3(-9.15f, Desk, 3.1f), 190f);
            Season(root, "folder-open", new Vector3(-9.85f, Desk, 3.12f), 175f);
            Season(root, "contact-ledger", new Vector3(11.0f, Desk, 3.25f), 185f);
            Season(root, "folder-closed", new Vector3(12.0f, Desk, 3.3f), 170f);
            Season(root, "label-printer", new Vector3(11.55f, Desk, 3.45f), 180f);
            Season(root, "diagnostic-microphone", new Vector3(-10.1f, Desk, 3.42f), 0f);

            // Kitchen: people sit on the far side of the table, facing the door.
            Place("dining_table", 0f, 0f, 1.5f, South);
            Place("painted_wooden_chair_01", -0.55f, 0f, 2.42f, South);
            Place("painted_wooden_chair_02", 0.6f, 0f, 2.42f, South);
            Place("painted_wooden_chair_02", -0.65f, 0f, 0.45f, North);
            Place("painted_wooden_chair_01", 0.75f, 0f, 0.4f, North + West * 0.3f);
            Place("hanging_industrial_lamp", 0f, 1.645f, 1.1f, South);
            Place("painted_wooden_cabinet", 2.6f, 0f, 3.45f, South);
            Place("painted_wooden_cabinet", 4.05f, 0f, 3.45f, South);
            Place("vintage_electric_kettle", 2.35f, 1.182f, 3.4f, South);
            Place("pot_enamel_01", 4.1f, 1.182f, 3.4f, South);
            Place("cardboard_box_01", 4.4f, 0f, -3.2f, North);
            Place("wall_clock", -2.5f, 1.94f, 3.85f, South);
            Season(root, "biscuit-tin", new Vector3(0.35f, 0.75f, 1.5f), 20f, "dining_table");
            Season(root, "saved-meal", new Vector3(2.95f, 1.182f, 3.3f), 0f);

            // Archive: tapes to the south, the reading desk on the north wall.
            Place("wooden_bookshelf_worn", 9.0f, 0f, -3.55f, North);
            Tapes(root, root.Find("Props/Prop: wooden_bookshelf_worn"));
            Place("cardboard_box_01", 7.7f, 0f, -3.4f, North);
            Place("painted_wooden_cabinet", 6.3f, 0f, -3.3f, North);
            Place("standing_chalkboard_01", 7.2f, 0f, 3.0f, South);
            Place("metal_office_desk", 11.5f, 0f, 3.35f, South);
            Place("metal_stool_01", 11.5f, 0f, 2.35f, South);
            Place("mounted_fluorescent_lights", 9.5f, 2.965f, 0f, North);
            Season(root, "chess-board", new Vector3(13.2f, Shelf(root, new Vector3(13.2f, 0f, -0.6f)), -0.6f), 90f);

            // Repair room: Dev's bench, the terminals, and a corner for music.
            Place("painted_wooden_chair_02", -12.0f, 0f, -13.2f, South);
            Place("metal_stool_01", -7.9f, 0f, -9.3f, East);
            var music = Group(root, "Music corner", new Vector3(-8.4f, 0f, -14.9f));
            Box(music, "Amplifier", new Vector3(-0.75f, 0.35f, 0f), new Vector3(0.6f, 0.7f, 0.4f), Surface("parts-bin", new Color(0.45f, 0.37f, 0.27f), true), true);
            Box(music, "Amplifier grille", new Vector3(-0.75f, 0.3f, 0.205f), new Vector3(0.5f, 0.46f, 0.01f), Surface("steel", Ink));
            Box(music, "Keyboard stand", new Vector3(0.25f, 0.36f, 0f), new Vector3(1.0f, 0.72f, 0.06f), Surface("steel", Ink), true);
            Box(music, "Keyboard", new Vector3(0.25f, 0.78f, 0.05f), new Vector3(1.25f, 0.11f, 0.34f), Surface("terminal-shell", new Color(0.40f, 0.43f, 0.40f), true), true);
            for (var i = 0; i < 14; i++) Box(music, "Key", new Vector3(-0.28f + i * 0.08f, 0.84f, 0.12f), new Vector3(0.07f, 0.02f, 0.18f), Surface(i % 7 == 2 || i % 7 == 5 ? "keycaps" : "repair-shell", i % 7 == 2 || i % 7 == 5 ? Ink : Bone));
            Place("portable_cassette_player", -9.15f, 0.7f, -14.9f, North);

            // Commons: reception, and the map everybody argues over.
            var map = Box(root, "Service-area map", new Vector3(-4.86f, 1.65f, -12.75f), new Vector3(1.9f, 1.45f, 0.02f), Picture("map-wall", "map"));
            map.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var print = root.Find("OfficeConversion/ReceptionCommons/Sign: shared-print");
            print.localPosition = new Vector3(-4.85f, 1.8f, -9.7f);
            Season(root, "contact-ledger", new Vector3(2.7f, 1.19f, -14.55f), 180f);
            Season(root, "folder-closed", new Vector3(3.7f, 1.19f, -14.6f), 165f);
            Season(root, "folding-chair", new Vector3(4.3f, 0f, -12.4f), 60f);
            Place("cardboard_box_01", 1.4f, 0f, -8.6f, South);

            // The desk cables follow the desk to its new wall.
            var cables = root.Find("OfficeConversion/TelecommunicationsAdaptation");
            Remove(cables, "Cable route: radio branch");
            Remove(cables, "Junction: radio");
            TelecomAssetKit.Route(cables, "radio desk", new Vector3(-11.4f, 2.65f, -7.35f), new Vector3(-11.4f, 2.65f, 3.7f), new Vector3(-11.4f, 1.1f, 3.7f));
            TelecomAssetKit.Junction(cables, "radio", new Vector3(-11.4f, 1.1f, 3.72f), 180f);
            Sign(root, "house-rota", new[] { "WASHING", "UP", "ROTA" }, new Vector3(-4.86f, 1.6f, 2.6f), new Vector2(0.9f, 0.62f), Yellow, 90f);
        }

        private static float Shelf(Transform root, Vector3 at)
        {
            Box(root, "Side table", at + Vector3.up * 0.34f, new Vector3(0.7f, 0.68f, 0.7f), Surface("plywood", new Color(0.58f, 0.40f, 0.24f), true), true);
            return 0.68f;
        }

        /// <summary>Rows of boxed tapes on whatever shelves the bookcase has, with a gap where one is out on loan.</summary>
        private static void Tapes(Transform root, Transform bookcase)
        {
            var bounds = WorldBounds(bookcase);
            var shelves = new List<float>();
            foreach (var filter in bookcase.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                var points = mesh.vertices.Select(filter.transform.TransformPoint).ToArray();
                var corners = mesh.triangles;
                for (var i = 0; i < corners.Length; i += 3)
                {
                    var face = Vector3.Cross(points[corners[i + 1]] - points[corners[i]], points[corners[i + 2]] - points[corners[i]]);
                    var height = points[corners[i]].y;
                    if (face.magnitude > 0.04f && face.normalized.y > 0.95f && height < bounds.max.y - 0.25f && !shelves.Any(item => Mathf.Abs(item - height) < 0.1f)) shelves.Add(height);
                }
            }
            var holder = Group(root, "Tapes", Vector3.zero);
            var spines = new[] { new Color(0.55f, 0.24f, 0.20f), new Color(0.24f, 0.40f, 0.44f), new Color(0.62f, 0.52f, 0.30f), new Color(0.30f, 0.30f, 0.34f) };
            var random = new System.Random(3);
            foreach (var shelf in shelves)
                for (var x = bounds.min.x + 0.12f; x < bounds.max.x - 0.12f; x += 0.052f)
                {
                    if (random.Next(7) == 0) continue;
                    var height = 0.19f + 0.02f * random.Next(3);
                    var colour = random.Next(spines.Length);
                    var tape = Box(holder, "Tape box", new Vector3(x, shelf + height / 2f, bounds.center.z + 0.06f), new Vector3(0.045f, height, 0.19f), Surface("tape-box-" + colour, spines[colour], true));
                    Box(tape.transform, "Label", new Vector3(0f, 0.12f, 0.503f), new Vector3(0.72f, 0.42f, 0.01f), Surface("tape-label", Bone));
                }
        }

        /// <summary>Places a small season prop; with a support named, it stands on that prop's top.</summary>
        private static GameObject Season(Transform root, string id, Vector3 position, float yaw, string support = null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SeasonOneAssetKit.Root + "/Prefabs/" + id + ".prefab") ?? throw new InvalidOperationException("Missing season prop " + id);
            var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            if (support != null) position.y = WorldBounds(root.Find("Props/Prop: " + support)).max.y;
            item.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return item;
        }

        private static Bounds WorldBounds(Transform item)
        {
            var renderers = item.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        /// <summary>Gives standing furniture a box to walk round. Case 01 leaves its props without one.</summary>
        private static void SolidFurniture(Transform root)
        {
            foreach (Transform prop in root.Find("Props"))
            {
                var bounds = WorldBounds(prop);
                if (bounds.min.y > 0.2f || bounds.size.y < 0.25f) continue;
                // A chair's back must not hide the person sitting in it from the player's aim.
                if (prop.name.Contains("chair")) bounds.max = new Vector3(bounds.max.x, 0.5f, bounds.max.z);
                var solid = new GameObject("Furniture collider").AddComponent<BoxCollider>();
                solid.transform.SetParent(prop, false);
                solid.transform.SetPositionAndRotation(bounds.center, Quaternion.identity);
                solid.size = bounds.size;
            }
        }

        private static Material Picture(string id, string image)
        {
            var material = Surface(id, Color.white);
            material.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(SeasonImages.Root + "/" + image + ".png")
                ?? throw new InvalidOperationException("Generate the season images first."));
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---- Outside --------------------------------------------------------------------------------

        private static void Outside(Transform root)
        {
            var massing = root.Find("OfficeExteriorMassing");
            var night = Surface("night-masonry", new Color(0.46f, 0.54f, 0.70f), true);
            var dark = Surface("night-window", new Color(0.13f, 0.18f, 0.27f), true);
            foreach (var renderer in massing.GetComponentsInChildren<Renderer>())
            {
                if (renderer.sharedMaterial.name == "exterior-masonry") renderer.sharedMaterial = night;
                else if (renderer.sharedMaterial.name == "exterior-glass") renderer.sharedMaterial = dark;
                else if (renderer.sharedMaterial.name == "facade-aluminium") renderer.sharedMaterial = Surface("night-aluminium", new Color(0.24f, 0.29f, 0.36f));
            }
            // A few rooms upstairs have somebody in them.
            var warm = Surface("night-window-lit", new Color(3.1f, 2.3f, 1.25f), true);
            var dim = Surface("night-window-dim", new Color(1.25f, 1.05f, 0.80f), true);
            foreach (var (floor, x, bright) in new[] { (1, -7.7f, true), (1, -6.3f, true), (1, 4.9f, false), (2, 9.1f, true), (3, -2.1f, false), (4, 6.3f, false), (2, -10.5f, false), (5, -9.1f, false) })
                Box(massing, "Lit window", new Vector3(x, 1.6f + floor * 3.2f, -16.21f), new Vector3(1.3f, 2.3f, 0.02f), bright ? warm : dim);
            // The commons, seen from the step: lamplight behind the glass, and nothing you can make out.
            var glow = Surface("night-window-commons", new Color(1.7f, 1.2f, 0.66f), true);
            for (var x = -4.2f; x <= 4.3f; x += 1.4f)
                if (Mathf.Abs(x) > 1f) Box(massing, "Commons window", new Vector3(x + Mathf.Sign(x) * 0.7f, 1.6f, -16.14f), new Vector3(1.32f, 2.1f, 0.02f), glow);
            // The bar that runs down the middle of the front stops above the door.
            var bar = massing.Cast<Transform>().Single(item => item.name == "Facade mullion" && Mathf.Abs(item.position.x) < 0.1f);
            bar.position = new Vector3(0f, 11.55f, bar.position.z);
            bar.localScale = new Vector3(bar.localScale.x, 16.9f, bar.localScale.z);
            // Washing hung in an upstairs window, and a plant on the step.
            Box(massing, "Washing line", new Vector3(-7.0f, 5.75f, -16.45f), new Vector3(2.6f, 0.02f, 0.02f), Surface("washing-line", Yellow));
            for (var i = 0; i < 5; i++)
                Box(massing, "Washing", new Vector3(-8.0f + i * 0.5f, 5.42f - i % 2 * 0.06f, -16.45f), new Vector3(0.34f, 0.62f - i % 3 * 0.12f, 0.02f), Surface("washing-" + i % 3, new[] { Bone, Pink, Teal }[i % 3]));
            // The company's name, painted out; the house's own name, painted on.
            Box(massing, "Painted-out company sign", new Vector3(0f, 3.42f, -18.3f), new Vector3(4.6f, 0.62f, 0.08f), Surface("painted-out", new Color(0.30f, 0.33f, 0.34f), true));
            Sign(massing, "house-name", new[] { "COMMON", "HOUSE" }, new Vector3(-2.6f, 1.75f, -16.24f), new Vector2(1.9f, 0.95f), Teal, 180f);
            // The step itself, with something to stop at on each side.
            var landing = massing.Find("Entrance landing").gameObject;
            landing.AddComponent<BoxCollider>();
            var kerb = Surface("night-kerb", new Color(0.42f, 0.46f, 0.50f), true);
            foreach (var x in new[] { -4.6f, 4.6f }) Box(massing, "Planter wall", new Vector3(x, 0.32f, -18.2f), new Vector3(0.35f, 0.65f, 4.4f), kerb);
            var plant = Group(massing, "Tomato plant", new Vector3(1.75f, -0.02f, -16.9f));
            Box(plant, "Pot", new Vector3(0f, 0.17f, 0f), new Vector3(0.34f, 0.34f, 0.34f), Surface("terracotta", new Color(0.62f, 0.32f, 0.22f), true));
            Box(plant, "Cane", new Vector3(0f, 0.75f, 0f), new Vector3(0.02f, 0.95f, 0.02f), Surface("plywood", Yellow, true));
            for (var i = 0; i < 9; i++)
            {
                var leaf = Box(plant, "Leaves", new Vector3(Mathf.Sin(i * 2.1f) * 0.13f, 0.45f + i * 0.085f, Mathf.Cos(i * 2.1f) * 0.13f), new Vector3(0.24f, 0.05f, 0.16f), Surface("leaves", new Color(0.24f, 0.46f, 0.24f), true));
                leaf.transform.localRotation = Quaternion.Euler(18f, i * 121f, 24f);
                if (i % 3 == 1) Box(plant, "Tomato", new Vector3(Mathf.Cos(i * 2.1f) * 0.14f, 0.42f + i * 0.08f, Mathf.Sin(i * 2.1f) * 0.14f), Vector3.one * 0.065f, Surface("tomato", new Color(0.86f, 0.20f, 0.14f)));
            }
            Prefab(massing, "CityKit", "bench", new Vector3(-3.1f, -0.02f, -17.1f), 0f);

            // Beyond the step there is ground, a fence, and then nothing anyone agrees about.
            Box(massing, "Ground", new Vector3(0f, -0.42f, -46f), new Vector3(120f, 0.3f, 62f), Surface("night-grass", new Color(0.17f, 0.24f, 0.20f), true));
            Box(massing, "Front path", new Vector3(0f, -0.26f, -31f), new Vector3(2.4f, 0.06f, 21f), Surface("night-path", new Color(0.36f, 0.39f, 0.42f), true));
            Box(massing, "Lower step", new Vector3(0f, -0.2f, -20.75f), new Vector3(6f, 0.18f, 0.6f), kerb);
            var post = Surface("night-post", new Color(0.20f, 0.19f, 0.18f), true);
            for (var x = -40f; x <= 40f; x += 2.5f)
            {
                if (Mathf.Abs(x) < 1.6f) continue;
                Box(massing, "Fence post", new Vector3(x, 0.25f, -34f), new Vector3(0.12f, 1.15f, 0.12f), post);
            }
            foreach (var side in new[] { -1f, 1f })
                foreach (var y in new[] { 0.3f, 0.65f })
                    Box(massing, "Fence rail", new Vector3(side * 21f, y, -34f), new Vector3(38f, 0.07f, 0.05f), post);
            var trees = new[] { (-13f, -27f, 6.5f), (-19f, -31f, 8f), (12f, -28f, 7f), (18f, -25f, 5.5f), (-27f, -24f, 7.5f), (25f, -36f, 9f), (-8f, -41f, 8f), (7f, -43f, 9f), (-22f, -45f, 10f), (16f, -47f, 10f), (-34f, -38f, 9f), (33f, -30f, 8f) };
            var bark = Surface("night-bark", new Color(0.20f, 0.17f, 0.15f), true);
            var crown = Surface("night-crown", new Color(0.13f, 0.20f, 0.18f), true);
            foreach (var (x, z, height) in trees)
            {
                var tree = Group(massing, "Tree", new Vector3(x, -0.3f, z), x * 17f);
                Box(tree, "Trunk", new Vector3(0f, height * 0.2f, 0f), new Vector3(0.3f, height * 0.4f, 0.3f), bark);
                for (var i = 0; i < 4; i++)
                {
                    var layer = Box(tree, "Crown", new Vector3(0f, height * (0.34f + i * 0.18f), 0f), new Vector3(1f, 0.55f, 1f) * (height * (0.42f - i * 0.085f)), crown);
                    layer.transform.localRotation = Quaternion.Euler(6f * (i % 2 == 0 ? 1 : -1), i * 38f, 5f);
                }
            }
            Prefab(massing, "CityKit", "streetlamp", new Vector3(6.4f, -0.27f, -22.4f), 200f);
            Prefab(massing, "CityKit", "utility-pole", new Vector3(-10.5f, -0.27f, -23.5f), 0f);
        }

        private static GameObject Prefab(Transform parent, string kit, string id, Vector3 position, float yaw)
        {
            var item = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CommonHouse/Art/" + kit + "/Prefabs/" + id + ".prefab")
                ?? throw new InvalidOperationException("Missing prefab " + id), parent);
            item.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return item;
        }

        // ---- Light ----------------------------------------------------------------------------------

        private static void Lights(Transform root)
        {
            void Lamp(string name, float x, float y, float z, float lumens, float range, Color color)
            {
                var light = new GameObject(name).AddComponent<Light>();
                light.transform.SetParent(root, false);
                light.transform.position = new Vector3(x, y, z);
                light.type = LightType.Point;
                light.gameObject.AddComponent<HDAdditionalLightData>();
                light.lightUnit = LightUnit.Lumen;
                light.intensity = lumens;
                light.range = range;
                light.color = color;
                light.shadows = LightShadows.None;
            }
            var warm = new Color(1f, 0.80f, 0.55f);
            Lamp("Porch light", 0f, 2.7f, -17.4f, 1700f, 7.5f, warm);
            Lamp("Street lamp", 6.2f, 4.2f, -22.2f, 1700f, 15f, new Color(0.72f, 0.84f, 1f));
            Lamp("Radio desk lamp", -8.9f, 1.75f, 2.4f, 800f, 4.2f, new Color(0.55f, 0.95f, 0.88f));
            Lamp("Reading desk lamp", 11.5f, 1.7f, 2.5f, 900f, 4.2f, warm);
            Lamp("Worktop lamp", 3.2f, 2.0f, 2.6f, 700f, 4f, warm);
            Lamp("Bedside lamp", 13.3f, 1.1f, -9.1f, 700f, 4f, new Color(1f, 0.66f, 0.42f));
            Lamp("Bench lamp", -7.0f, 1.9f, -10.6f, 900f, 4f, warm);
        }

        // ---- Things to use --------------------------------------------------------------------------

        private static void Targets(Transform root)
        {
            var holder = Group(root, "Targets", Vector3.zero);
            void At(string id, float x, float y, float z, float width, float height, float depth, float yaw = 0f)
            {
                var item = Group(holder, "Target: " + id, new Vector3(x, y, z), yaw);
                Target(item, id, Vector3.zero, new Vector3(width, height, depth), Vector3.up * (height / 2f + 0.2f));
            }
            // Each forward axis points to where the player would stand.
            At("receiver", -8.45f, 1.05f, 3.3f, 1.0f, 0.55f, 0.7f, 180f);
            At("map", -4.82f, 1.65f, -12.75f, 1.9f, 1.45f, 0.12f, 90f);
            At("reader", 11.5f, 0.95f, 3.3f, 1.5f, 0.45f, 0.75f, 180f);
            At("cot", 12.3f, 0.55f, -10f, 1.1f, 0.35f, 2.1f, 270f);
            At("noticeboard", -4.1f, 1.7f, -7.7f, 1.3f, 1.1f, 0.12f);
            At("print", -4.82f, 1.8f, -9.7f, 2.0f, 1.4f, 0.1f, 90f);
            At("clock", -2.5f, 2.1f, 3.8f, 0.5f, 0.5f, 0.15f, 180f);
            At("kettle", 2.35f, 1.3f, 3.4f, 0.4f, 0.4f, 0.45f, 180f);
            At("rota", -4.82f, 1.6f, 2.6f, 0.9f, 0.62f, 0.1f, 90f);
            At("racks", 6.65f, 1.05f, -14.75f, 1.9f, 2.0f, 0.75f);
            At("battery", 11.1f, 0.7f, -14.8f, 1.0f, 1.4f, 0.66f);
            At("tools", -11.4f, 1.9f, -15.5f, 2.4f, 1.0f, 0.25f);
            At("tapes", 9.0f, 1.2f, -3.4f, 1.1f, 1.6f, 0.7f);
            At("locker", 11f, 0.95f, -11.5f, 0.7f, 1.8f, 0.6f);
            At("sofa", 2.8f, 0.6f, -10.3f, 0.95f, 0.8f, 2.2f, 270f);
            At("bench-desk", -6.4f, 1.0f, -10.2f, 0.95f, 0.45f, 1.3f, 270f);
            Sound(holder, "loop-radio", new Vector3(-8.45f, 1f, 3.3f), 0.35f, 7f);
            Sound(holder, "loop-racks", new Vector3(6.65f, 1f, -14.8f), 0.4f, 6f);
            Sound(holder, "loop-outside", new Vector3(0f, 2f, -20f), 0.6f, 9f);
            Sound(holder, "loop-room", Vector3.zero, 0.5f, 0f);
        }

        private static void Target(Transform item, string id, Vector3 centre, Vector3 size, Vector3 marker)
        {
            var box = item.gameObject.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
            item.gameObject.AddComponent<HouseTarget>().Configure(id, item.TransformVector(centre), marker);
        }

        private static void Sound(Transform parent, string loop, Vector3 position, float volume, float range)
            => Group(parent, "Sound: " + loop, position).gameObject.AddComponent<AmbientSound>().Configure(loop, volume, range);

        /// <summary>What each decision leaves behind in the house.</summary>
        private static void Traces(Transform root)
        {
            var holder = Group(root, "Traces", Vector3.zero);
            Transform Made(string outcome, float x, float y, float z, float yaw, Vector3 size, Vector3 centre)
            {
                var content = Group(holder, "Trace: " + outcome, new Vector3(x, y, z), yaw);
                Target(content, "trace-" + outcome.ToLowerInvariant(), centre, size, Vector3.up * (size.y / 2f + 0.2f));
                Trace(holder, outcome, content.gameObject);
                return content;
            }
            void Paper(string outcome, float x, float y, float z, float yaw, Color accent, params string[] lines)
            {
                // The forward axis faces the reader; the sheet's readable side is its front too.
                var content = Made(outcome, x, y, z, yaw, new Vector3(0.8f, 0.55f, 0.08f), Vector3.zero);
                Sign(content, "trace-" + outcome.ToLowerInvariant(), lines, Vector3.zero, new Vector2(0.78f, 0.52f), accent);
            }
            Transform Small(string outcome, string prop, float x, float y, float z, float yaw)
            {
                var content = Made(outcome, x, y, z, yaw, new Vector3(0.45f, 0.3f, 0.45f), Vector3.up * 0.15f);
                Prefab(content, "SeasonOne", prop, content.position, yaw + 180f);
                return content;
            }
            var chair = Made("MD-O01", -7.35f, 0f, 2.35f, 200f, new Vector3(0.5f, 0.95f, 0.5f), Vector3.up * 0.48f);
            Prefab(chair, "SeasonOne", "folding-chair", chair.position, 20f);
            Paper("MD-O02", -12.4f, 1.6f, 3.84f, 180f, Teal, "SHIFTS", "MIN", "JO");
            Paper("SW-O01", -13.84f, 1.6f, 1.4f, 90f, Pink, "SECOND", "PAIR OF", "EARS");
            Paper("SW-O02", -2.2f, 1.6f, -7.84f, 0f, Yellow, "REPORTED", "CHECKED", "UNKNOWN");
            Small("RR-O01", "station-card", -6.4f, 0.85f, -11.4f, 270f);
            Small("RR-O02", "folder-open", -6.4f, 0.85f, -11.4f, 270f);
            Paper("PA-O01", -9.4f, 1.65f, 3.84f, 180f, Pink, "PRIVATE", "PUBLIC");
            Paper("PA-O02", -9.4f, 1.65f, 3.84f, 180f, Yellow, "REPLAYS", "WITHHELD");
            Paper("SB-O01", -7.4f, 1.6f, -15.83f, 0f, Teal, "NEW SHOW", "KIT", "SOL");
            Paper("SB-O02", -7.4f, 1.6f, -15.83f, 0f, Pink, "REHEARSAL", "ALL", "WELCOME");
            var gap = Made("LS-O01", -4.84f, 1.55f, -14.7f, 90f, new Vector3(0.8f, 0.55f, 0.08f), Vector3.zero);
            GapDrawing(gap);
            var sentence = Made("LS-O02", -4.84f, 1.55f, -14.7f, 90f, new Vector3(0.8f, 0.55f, 0.08f), Vector3.zero);
            GapDrawing(sentence);
            Box(sentence, "Added sentence", new Vector3(0f, -0.19f, 0.012f), new Vector3(0.6f, 0.05f, 0.005f), Surface("steel", Ink));
            Paper("HC-O01", -5.6f, 1.6f, -7.84f, 0f, Pink, "WHAT", "HAPPENED", "HERE");
            Paper("HC-O02", -5.6f, 1.6f, -7.84f, 0f, Yellow, "ONE", "CALL", "ANSWERED");
            Small("DR-O01", "restricted-input-card", -11.05f, 0.85f, -14.0f, 0f);
            Small("DR-O02", "loose-patch-lead", -11.05f, 0.85f, -14.0f, 0f);
            foreach (var outcome in new[] { "CC-O01", "CC-O02" })
            {
                var ledger = Made(outcome, -0.15f, 0.76f, 1.35f, 180f, new Vector3(0.55f, 0.2f, 0.4f), Vector3.up * 0.1f);
                Prefab(ledger, "SeasonOne", "contact-ledger", ledger.position, 0f);
                if (outcome == "CC-O02") Prefab(ledger, "SeasonOne", "folder-closed", ledger.position + new Vector3(-0.45f, 0f, 0f), 12f);
            }
        }

        /// <summary>A line, two circles, and a space, drawn on one sheet.</summary>
        private static void GapDrawing(Transform sheet)
        {
            var ink = Surface("steel", Ink);
            Box(sheet, "Sheet edge", Vector3.back * 0.003f, new Vector3(0.81f, 0.55f, 0.012f), Surface("sheet-edge", Yellow));
            Box(sheet, "Sheet", Vector3.zero, new Vector3(0.78f, 0.52f, 0.012f), Surface("sheet-paper", new Color(1.15f, 1.1f, 0.95f), true));
            Box(sheet, "Line", new Vector3(-0.17f, 0.04f, 0.01f), new Vector3(0.2f, 0.014f, 0.005f), ink);
            Box(sheet, "Line", new Vector3(0.21f, 0.04f, 0.01f), new Vector3(0.12f, 0.014f, 0.005f), ink);
            foreach (var x in new[] { -0.3f, 0.3f })
                for (var i = 0; i < 10; i++)
                {
                    var dot = Box(sheet, "Circle", new Vector3(x + Mathf.Cos(i * 0.628f) * 0.05f, 0.04f + Mathf.Sin(i * 0.628f) * 0.05f, 0.01f), new Vector3(0.034f, 0.012f, 0.005f), ink);
                    dot.transform.localRotation = Quaternion.Euler(0f, 0f, i * 36f + 90f);
                }
        }

        private static void Trace(Transform parent, string condition, GameObject content)
        {
            var trace = new GameObject("When " + condition).AddComponent<HouseTrace>();
            trace.transform.SetParent(parent, false);
            trace.Configure(condition, content);
        }

        private static void Spot(Transform root, string id, Vector3 position, float heading, bool seated, string idle)
        {
            var holder = root.Find("Spots");
            if (holder == null) holder = Group(root, "Spots", Vector3.zero);
            Group(holder, "Spot: " + id, position, heading).gameObject.AddComponent<HouseSpot>().Configure(id, seated, idle);
        }

        // ---- People ---------------------------------------------------------------------------------

        private static void Residents(Transform root)
        {
            var holder = Group(root, "Residents", Vector3.zero);
            var shader = Shader.Find("CommonHouse/Retro");
            var animation = ResidentAnimation.Build() ?? throw new InvalidOperationException("No resident animations have been imported.");
            foreach (var (id, name, character, idle) in People)
            {
                var model = RetroLook.RetroCharacter(character, shader) ?? throw new InvalidOperationException("Missing character " + character);
                var person = (GameObject)PrefabUtility.InstantiatePrefab(model, holder);
                person.name = "Resident: " + id;
                var animator = person.GetComponent<Animator>();
                animator.runtimeAnimatorController = animation;
                animator.applyRootMotion = false;
                var body = person.AddComponent<CapsuleCollider>();
                body.radius = 0.28f;
                body.height = 1.8f;
                body.center = Vector3.up * 0.9f;
                person.AddComponent<HouseResident>().Configure(id, name, idle);
                person.AddComponent<HouseTarget>().Configure(id, Vector3.up * 1.3f, Vector3.up * 0.75f);
                foreach (var renderer in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    // Sitting and walking leave the imported bounds.
                    renderer.updateWhenOffscreen = true;
                }
            }
        }

        private static Camera Player(Transform root)
        {
            var player = new GameObject("Player");
            player.transform.SetParent(root, false);
            player.transform.position = new Vector3(0f, 0.05f, -19.4f);
            var body = player.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.28f;
            body.stepOffset = 0.25f;
            body.center = new Vector3(0f, 0.9f, 0f);
            var camera = ViewCamera(player.transform, new Vector3(0f, 1.6f, 0f));
            var movement = player.AddComponent<FirstPersonMovement>();
            movement.SetViewTransform(camera.transform);
            movement.MovementSpeed = 3.2f;
            var modal = player.AddComponent<ModalInputCoordinator>();
            player.AddComponent<InspectionController>().Configure(camera, movement, modal);
            player.AddComponent<PauseMenu>().Configure(HouseControls);
            player.AddComponent<Footsteps>().Configure(new[]
            {
                new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(10f, 2f, 8f)),
                new Bounds(new Vector3(0f, 0.5f, -18.5f), new Vector3(10f, 2f, 5f)),
            });
            // Unseen edges to the step: the house asks people to stay where they can see it.
            foreach (var (name, centre, size) in new[]
            {
                ("Step edge south", new Vector3(0f, 1.5f, -20.5f), new Vector3(10f, 3f, 0.2f)),
                ("Step edge west", new Vector3(-4.6f, 1.5f, -18.3f), new Vector3(0.35f, 3f, 4.6f)),
                ("Step edge east", new Vector3(4.6f, 1.5f, -18.3f), new Vector3(0.35f, 3f, 4.6f)),
            })
            {
                var edge = Group(root, name, centre).gameObject.AddComponent<BoxCollider>();
                edge.size = size;
            }
            return camera;
        }

        private const string HouseControls =
            "WASD  Walk\nMouse or arrow keys  Look\nE  Use, talk, go on\n1-9 or arrows  Choose an answer\nN  Notebook\nH  Show me where to go\nL  What was said, during a conversation\nEsc  This menu";

        private static Camera ViewCamera(Transform parent, Vector3 position)
        {
            var camera = new GameObject("View").AddComponent<Camera>();
            camera.transform.SetParent(parent, false);
            camera.transform.localPosition = position;
            camera.tag = "MainCamera";
            camera.fieldOfView = 62f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 160f;
            camera.gameObject.AddComponent<HDAdditionalCameraData>();
            camera.gameObject.AddComponent<AudioListener>();
            return camera;
        }

        private static Camera TitleCamera(Transform root)
        {
            var camera = ViewCamera(root, new Vector3(-9.5f, 1.35f, -31f));
            camera.fieldOfView = 50f;
            camera.transform.LookAt(new Vector3(-6.0f, 5.2f, -16f));
            root.gameObject.AddComponent<TitleMenu>().Configure(camera.transform);
            Sound(root, "loop-outside", Vector3.zero, 0.25f, 0f);
            return camera;
        }

        private static void Direct(Transform root, Camera camera)
        {
            var player = camera.transform.parent.gameObject;
            Transform Point(string name, Vector3 position, float heading) => Group(root, name, position, heading);
            var lamp = Box(root, "On-air lamp", new Vector3(-9.4f, 2.35f, 3.82f), new Vector3(0.5f, 0.2f, 0.12f), Surface("on-air", new Color(4f, 0.35f, 0.25f)));
            var routes = root.gameObject.AddComponent<HouseRoutes>();
            routes.Configure(new Bounds(new Vector3(0f, 1f, -8f), new Vector3(30f, 4f, 28f)));
            var director = root.gameObject.AddComponent<HouseDirector>();
            director.Configure(player.GetComponent<FirstPersonMovement>(), player.GetComponent<ModalInputCoordinator>(), camera, player.GetComponent<PauseMenu>(),
                Point("Arrival", new Vector3(0f, 0.05f, -19.4f), 0f), Point("Bedside", new Vector3(11.1f, 0.05f, -9.6f), 300f), lamp,
                new[] { new Vector3(0f, 0f, -6f), new Vector3(-9.5f, 0f, -6f), new Vector3(9.5f, 0f, -6f), new Vector3(-13f, 0f, -5f), new Vector3(13f, 0f, -5f), new Vector3(9.5f, 0f, -13f) }
                    .Select((point, index) => Point("Doorway " + index, point, 0f)).ToArray());
            root.gameObject.AddComponent<HouseOverlay>().Configure(player.GetComponent<InspectionController>());
        }
    }
}
