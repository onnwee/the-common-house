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
            ("doorstep-b", -0.75f, -14.4f, 170f, false, null),
            ("reception-side", 1.2f, -13.3f, 200f, false, null),
            ("counter", 3.1f, -15.4f, 0f, false, "looking-down"),
            ("commons", -1.5f, -10.6f, 165f, false, null),
            ("commons-b", 0.9f, -10.3f, 200f, false, null),
            ("lounge-chair", -3.9f, -8.95f, 140f, true, null),
            ("sofa-a", -2.72f, -13.2f, 90f, true, null),
            ("kitchen-chair-a", -0.55f, 2.42f, 180f, true, null),
            ("kitchen-chair-b", 0.6f, 2.42f, 180f, true, null),
            ("kitchen-chair-c", 2.42f, 1.5f, 270f, true, null),
            ("kitchen-counter", 2.35f, 2.72f, 5f, false, "looking-down"),
            ("kitchen-counter-b", 4.0f, 2.6f, 0f, false, null),
            ("kitchen-side", -3.0f, 1.3f, 95f, false, null),
            ("kitchen-door", -1.9f, -2.7f, 30f, false, "arm-stretching"),
            ("radio-seat", -10.4f, 2.32f, 0f, true, null),
            ("radio-stand", -6.9f, 2.5f, 300f, false, null),
            ("radio-west", -12.1f, -1.6f, 45f, false, null),
            ("board-side", -12.7f, -0.6f, 320f, false, null),
            ("radio-door", -6.1f, -1.9f, 320f, false, null),
            ("archive", 9.4f, -2.3f, 180f, false, "looking-down"),
            ("map-stand", -3.7f, -11.7f, 230f, false, "thinking"),
            ("map-side", -4.1f, -14.9f, 340f, false, null),
            ("map-side-b", -3.8f, -11.2f, 225f, false, null),
            ("stairs-side", 11.7f, -6.7f, 110f, false, null),
            ("bench", -7.45f, -10.5f, 90f, false, "looking-down"),
            ("bench-b", -7.6f, -11.75f, 75f, false, null),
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
            ("nell", "Nell", "resident-nell", "breathing-idle"),
            ("sable", "Sable", "resident-sable", "neutral-idle"),
        };

        [UnityEditor.MenuItem("Common House/Generate Season Scenes")]
        public static void Generate()
        {
            RetroLook.Configure();
            RealLook.Configure();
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
            var house = new PlaceBuilder(root, Story.Places.House, "The house", 0, new Vector3(0f, 1f, -13.4f), new Vector3(30f, 4f, 40f));
            FrontDoor(root, playable);
            Furnish(root);
            Front(root);
            HouseExtras.Outside(house, playable);
            Lights(root);
            var camera = playable ? Player(root) : TitleCamera(root);
            foreach (var (from, x, z, heading) in Ways) house.Way(from, x, z, heading);
            var places = new List<PlaceBuilder> { house };
            if (playable)
            {
                Targets(root);
                HouseExtras.Inside(house);
                HouseTraces.Build(house);
                HouseMorning.House(house);
                foreach (var (id, x, z, heading, seated, idle) in Spots) house.Spot(id, x, z, heading, seated, idle, Seat(id));
                places.AddRange(HousePlaces.Build(root));
                places.AddRange(HouseRecordings.Build(root, places.Count));
            }
            RetroLook.Apply(root, false);
            RealLook.RestoreProps(root);
            if (playable) Residents(root);
            SolidFurniture(root.Find("Props"));
            foreach (var place in places) SolidFurniture(place.Root.Find("Props"));
            if (playable) Direct(root, camera);
            RealLook.Apply(root, camera);
            if (playable) ByChapter(root, house);
            foreach (var place in places) place.Finish();
            // Everything that is the house belongs to its place, so that it can be left behind.
            foreach (var item in root.Cast<Transform>().Where(item => item.GetComponent<HousePlace>() == null && !Everywhere.Contains(item.name) && item.GetComponent<Volume>() == null).ToList())
                item.SetParent(house.Root, true);
            if (!playable) FirstNight(root);
            RoomMerger.Merge(root, playable ? "House" : "Title");
            if (!EditorSceneManager.SaveScene(scene, playable ? HousePath : TitlePath)) throw new InvalidOperationException("Could not save the season scene.");
            if (!playable) return;
            RealLook.Bake(root, "House");
            foreach (var place in places.Where(item => item != house)) place.Root.gameObject.SetActive(false);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>What the player takes from place to place.</summary>
        private static readonly string[] Everywhere = { "Player", "Residents", "Arrival", "Step", "Bedside" };

        /// <summary>
        /// Ways in and out: the middle of the corridor first, then each doorway. People who must be somewhere
        /// else come and go through whichever of these the player cannot see.
        /// </summary>
        private static readonly (string From, float X, float Z, float Heading)[] Ways =
        {
            ("the corridor", 0f, -6f, 0f), ("stairs", 12.6f, -6.9f, 300f), ("cellar", -12.9f, -5.7f, 90f),
            ("the radio room", -9.5f, -6f, 0f), ("the archive", 9.5f, -6f, 0f), ("the west end", -13f, -5f, 90f), ("the east end", 13f, -5f, 270f), ("the store", 9.5f, -13f, 0f),
        };

        /// <summary>The electric light, which goes off to save the battery; and the moon, which is there while it is night.</summary>
        private static void ByChapter(Transform root, PlaceBuilder house)
        {
            var electric = Group(house.Root, "Electric light", Vector3.zero);
            foreach (var light in root.GetComponentsInChildren<Light>().Where(item => item.type != LightType.Directional && item.name != "Face light" && item.name != "Porch light" && item.name != "Street lamp").ToList())
                light.transform.SetParent(electric, true);
            foreach (var screen in root.GetComponentsInChildren<Transform>().Where(item => item.name == "Terminal screen").ToList()) screen.SetParent(electric, true);
            house.Switch("!DR-S10", electric.gameObject);
            var outdoors = Group(house.Root, "Night outdoors", Vector3.zero);
            foreach (var light in root.GetComponentsInChildren<Light>().Where(item => item.type == LightType.Directional || item.name == "Porch light" || item.name == "Street lamp").ToList())
                light.transform.SetParent(outdoors, true);
            house.Switch(HouseExtras.Night, outdoors.gameObject);
        }

        /// <summary>The title screen shows the house before anything has happened.</summary>
        private static void FirstNight(Transform root)
        {
            foreach (var trace in root.GetComponentsInChildren<HouseTrace>(true))
            {
                if (!Story.Condition.Parse(trace.Condition).Holds(flag => false)) UnityEngine.Object.DestroyImmediate(trace.Content.gameObject);
                UnityEngine.Object.DestroyImmediate(trace.gameObject);
            }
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
            // They hold two hinged leaves, so they keep out of the bounced light like everything that comes and goes.
            var house = root.Find("Place: house");
            Trace(house, "!IN-OPEN", closed);
            Trace(house, "IN-OPEN", open);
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

        internal static void Remove(Transform parent, string name)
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
            Place("painted_wooden_chair_01", -10.4f, 0f, 2.32f, North);
            Place("painted_wooden_cabinet", -13.3f, 0f, -2.6f, East);
            Place("cardboard_box_01", -12.6f, 0f, 3.35f, East);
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
            Place("painted_wooden_cabinet", 4.15f, 0f, 3.45f, South);
            Place("vintage_electric_kettle", 3.3f, 0.9f, 3.62f, South);
            Place("pot_enamel_01", 3.85f, 1.182f, 3.45f, South);
            Place("cardboard_box_01", 4.4f, 0f, -3.2f, North);
            Place("wall_clock", -2.5f, 1.94f, 3.85f, South);
            Season(root, "biscuit-tin", new Vector3(0.35f, 0.75f, 1.5f), 20f, "dining_table");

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
            var map = Box(root, "Service-area map", new Vector3(-4.86f, 1.65f, -12.75f), new Vector3(1.9f, 1.45f, 0.02f), HousePlaces.Picture("map-wall", "map"));
            map.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Season(root, "contact-ledger", new Vector3(2.7f, 1.19f, -14.55f), 180f);
            Place("cardboard_box_01", 1.4f, 0f, -8.6f, South);

            // The desk cables follow the desk to its new wall.
            var cables = root.Find("OfficeConversion/TelecommunicationsAdaptation");
            Remove(cables, "Cable route: radio branch");
            Remove(cables, "Junction: radio");
            TelecomAssetKit.Route(cables, "radio desk", new Vector3(-11.4f, 2.65f, -7.35f), new Vector3(-11.4f, 2.65f, 3.7f), new Vector3(-11.4f, 1.1f, 3.7f));
            TelecomAssetKit.Junction(cables, "radio", new Vector3(-11.4f, 1.1f, 3.72f), 180f);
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
            if (support != null) position.y = Top(root.Find("Props/Prop: " + support), position);
            item.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return item;
        }

        /// <summary>How high a prop's surface is under a point; a tablecloth is not flat.</summary>
        internal static float Top(Transform prop, Vector3 at)
        {
            var height = float.MinValue;
            Physics.SyncTransforms();
            foreach (var filter in prop.GetComponentsInChildren<MeshFilter>())
            {
                var surface = filter.gameObject.AddComponent<MeshCollider>();
                if (surface.Raycast(new Ray(new Vector3(at.x, 3f, at.z), Vector3.down), out var hit, 3f)) height = Mathf.Max(height, hit.point.y);
                UnityEngine.Object.DestroyImmediate(surface);
            }
            return height > 0f ? height : throw new InvalidOperationException(prop.name + " has nothing under " + at);
        }

        private static Bounds WorldBounds(Transform item)
        {
            var renderers = item.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        /// <summary>Gives standing furniture a box to walk round. Case 01 leaves its props without one.</summary>
        private static void SolidFurniture(Transform props)
        {
            foreach (Transform prop in props)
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

        // ---- Outside --------------------------------------------------------------------------------

        /// <summary>The front of the building, and the step.</summary>
        private static void Front(Transform root)
        {
            var massing = root.Find("OfficeExteriorMassing");
            var night = Surface("night-masonry", new Color(0.42f, 0.43f, 0.46f), true);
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
            CarvedName(massing);
            // The step itself, with something to stop at on each side.
            var landing = massing.Find("Entrance landing").gameObject;
            landing.transform.localScale = new Vector3(9.5f, 0.2f, 5f);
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

            Box(massing, "Lower step", new Vector3(0f, -0.2f, -20.75f), new Vector3(6f, 0.18f, 0.6f), kerb, true);
            // One lamp still works. The pole beside the step carries wires that go out into the dark.
            Prefab(massing, "CityKit", "streetlamp", new Vector3(5.25f, -0.27f, -19.4f), 200f);
            Prefab(massing, "CityKit", "utility-pole", new Vector3(-5.6f, -0.27f, -18.9f), 0f);
            foreach (var x in new[] { -0.85f, 0.85f }) PlaceBuilder.Hang(massing, "Line wire", 0.018f, Surface("steel", Ink), new Vector3(-5.6f + x, 6.3f, -18.9f), new Vector3(-9f + x, 6.6f, -52f), 1.1f, 14);
        }

        /// <summary>
        /// COMMON BATTERY EXCHANGE HOUSE, cut into the stone over the door, with the middle painted out: what
        /// is left was the only name anybody could see.
        /// </summary>
        private static void CarvedName(Transform massing)
        {
            const float dot = 0.033f, height = 3.42f;
            var stone = Surface("name-stone-masonry", new Color(0.56f, 0.55f, 0.52f), true);
            var cut = Surface("carved-ink", new Color(0.07f, 0.07f, 0.08f));
            Box(massing, "Stone over the door", new Vector3(0f, height, -18.3f), new Vector3(6.1f, 0.66f, 0.22f), stone);
            Box(massing, "Stone moulding", new Vector3(0f, height + 0.36f, -18.32f), new Vector3(6.3f, 0.08f, 0.30f), stone);
            // Twenty-nine letters, of which eleven can be read. Seen from the path, left is towards -x.
            PlaceBuilder.Letters(massing, "COMMON", new Vector3(-69f * dot, height, -18.416f), 7f * dot, cut, 180f);
            PlaceBuilder.Letters(massing, "HOUSE", new Vector3(72f * dot, height, -18.416f), 7f * dot, cut, 180f);
            var paint = Surface("painted-out", new Color(0.33f, 0.35f, 0.36f), true);
            for (var i = 0; i < 9; i++)
                Box(massing, "Painted-out name", new Vector3(-1.48f + i * 0.4f, height + Mathf.Sin(i * 2.3f) * 0.025f, -18.418f - i % 2 * 0.002f), new Vector3(0.44f, 0.36f + Mathf.Sin(i * 1.7f) * 0.05f, 0.012f), paint).transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(i * 3.1f) * 3f);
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
            // The tubes are still up there when they are off.
            foreach (var strip in root.GetComponentsInChildren<Transform>().Where(item => item.name == "Reused light strip").ToList())
                Box(root, "Dead light strip", strip.position + Vector3.up * 0.006f, new Vector3(1.49f, 0.08f, 0.19f), Surface("globe-shell", new Color(0.55f, 0.53f, 0.46f)));
            var warm = new Color(1f, 0.80f, 0.55f);
            Lamp("Porch light", 0f, 2.7f, -17.4f, 1700f, 7.5f, warm);
            Lamp("Street lamp", 5.05f, 4.2f, -19.2f, 1700f, 15f, new Color(0.72f, 0.84f, 1f));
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
            At("receiver", -8.45f, 1.05f, 3.3f, 0.9f, 0.55f, 0.7f, 180f);
            At("transmitter", -10.75f, 1.0f, 3.25f, 0.75f, 0.45f, 0.5f, 180f);
            At("board", -13.45f, 1.2f, 0.7f, 1.9f, 0.85f, 0.4f, 90f);
            At("map", -4.82f, 1.65f, -12.75f, 1.9f, 1.45f, 0.12f, 90f);
            At("reader", 11.5f, 0.95f, 3.3f, 1.5f, 0.45f, 0.75f, 180f);
            At("cot", 12.3f, 0.55f, -10f, 1.1f, 0.35f, 2.1f, 270f);
            At("noticeboard", -4.1f, 1.7f, -7.7f, 1.3f, 1.1f, 0.12f);
            At("print", -4.82f, 1.8f, -9.95f, 1.2f, 1.1f, 0.1f, 90f);
            At("clock", -2.5f, 2.1f, 3.8f, 0.5f, 0.5f, 0.15f, 180f);
            At("kettle", 3.3f, 1.05f, 3.6f, 0.34f, 0.36f, 0.4f, 180f);
            At("racks", 6.65f, 1.05f, -14.75f, 1.9f, 2.0f, 0.75f);
            At("battery", 11.1f, 0.7f, -14.8f, 1.0f, 1.4f, 0.66f);
            At("tools", -11.4f, 1.9f, -15.5f, 2.4f, 1.0f, 0.25f);
            At("tapes", 9.0f, 1.2f, -3.4f, 1.1f, 1.6f, 0.7f);
            At("locker", 11f, 0.95f, -11.5f, 0.7f, 1.8f, 0.6f);
            At("sofa", 2.8f, 0.6f, -10.3f, 0.95f, 0.8f, 2.2f, 270f);
            At("bench-desk", -6.4f, 1.0f, -10.2f, 0.95f, 0.45f, 1.3f, 270f);
            Sound(holder, "loop-radio", new Vector3(-8.45f, 1f, 3.3f), 0.35f, 7f);
            Sound(holder, "loop-outside", new Vector3(0f, 2f, -20f), 0.6f, 9f);
            // The mains hum goes when the mains does, and then the wind can be heard indoors.
            const string mains = "!DR-S10 | CC-END & !CC-O02";
            Trace(holder, mains, Sound(holder, "loop-racks", new Vector3(6.65f, 1f, -14.8f), 0.4f, 6f));
            Trace(holder, mains, Sound(holder, "loop-room", Vector3.zero, 0.5f, 0f));
            Trace(holder, HouseExtras.Candles, Sound(holder, "loop-outside", Vector3.zero, 0.14f, 0f));
            Trace(holder, HouseExtras.Morning, Sound(holder, "loop-morning", new Vector3(0f, 2f, -20f), 0.8f, 26f));
        }

        private static void Target(Transform item, string id, Vector3 centre, Vector3 size, Vector3 marker)
        {
            var box = item.gameObject.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
            item.gameObject.AddComponent<HouseTarget>().Configure(id, item.TransformVector(centre), marker);
        }

        private static GameObject Sound(Transform parent, string loop, Vector3 position, float volume, float range)
        {
            var source = Group(parent, "Sound: " + loop, position).gameObject;
            source.AddComponent<AmbientSound>().Configure(loop, volume, range);
            return source;
        }

        private static void Trace(Transform parent, string condition, GameObject content)
        {
            var trace = new GameObject("When " + condition).AddComponent<HouseTrace>();
            trace.transform.SetParent(parent, false);
            trace.Configure(condition, content);
        }

        // ---- People ---------------------------------------------------------------------------------

        private static void Residents(Transform root)
        {
            var holder = Group(root, "Residents", Vector3.zero);
            var animation = ResidentAnimation.Build() ?? throw new InvalidOperationException("No resident animations have been imported.");
            PlaceBuilder.Movement = animation;
            foreach (var (id, name, character, idle) in People)
            {
                var model = CharacterAssets.Prepare(character);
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
                    // Sitting and walking leave the imported bounds.
                    renderer.updateWhenOffscreen = true;
            }
        }

        private static Camera Player(Transform root)
        {
            var player = new GameObject("Player");
            player.transform.SetParent(root, false);
            player.transform.position = new Vector3(0f, 0f, -26.2f);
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
            // The kitchen, the step and the path; then the places that have no carpet.
            var hard = new List<Bounds> { new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(10f, 2f, 8f)), new Bounds(new Vector3(0f, 0.5f, -26f), new Vector3(12f, 2f, 20f)) };
            foreach (var slot in new[] { 1, 3, 4, 5, 6, 7 }) hard.Add(new Bounds(Vector3.right * PlaceBuilder.Apart * slot + Vector3.up * 8f, new Vector3(60f, 40f, 60f)));
            player.AddComponent<Footsteps>().Configure(hard.ToArray());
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
            camera.farClipPlane = 900f;
            camera.gameObject.AddComponent<HDAdditionalCameraData>();
            camera.gameObject.AddComponent<AudioListener>();
            return camera;
        }

        private static Camera TitleCamera(Transform root)
        {
            var camera = ViewCamera(root, new Vector3(-3.9f, 1.25f, -31.5f));
            camera.fieldOfView = 50f;
            camera.transform.LookAt(new Vector3(-1.9f, 3.6f, -16f));
            root.gameObject.AddComponent<TitleMenu>().Configure(camera.transform);
            Sound(root, "loop-outside", Vector3.zero, 0.25f, 0f);
            return camera;
        }

        private static void Direct(Transform root, Camera camera)
        {
            var player = camera.transform.parent.gameObject;
            Transform Point(string name, Vector3 position, float heading) => Group(root, name, position, heading);
            var lamp = Box(root, "On-air lamp", new Vector3(-9.4f, 2.35f, 3.82f), new Vector3(0.5f, 0.2f, 0.12f), Surface("on-air", new Color(4f, 0.35f, 0.25f)));
            root.gameObject.AddComponent<HouseRoutes>();
            // Clear of the telephone, and looking down at it.
            var arrival = Point("Arrival", new Vector3(0f, -0.1f, -26f), 180f);
            arrival.Rotate(30f, 0f, 0f);
            root.gameObject.AddComponent<HouseDirector>().Configure(player.GetComponent<FirstPersonMovement>(), player.GetComponent<ModalInputCoordinator>(), camera, player.GetComponent<PauseMenu>(),
                arrival, Point("Step", new Vector3(0f, 0.05f, -18.6f), 0f), Point("Bedside", new Vector3(11.1f, 0.05f, -9.6f), 300f), lamp);
            root.gameObject.AddComponent<HouseOverlay>().Configure(player.GetComponent<InspectionController>());
        }
    }
}
