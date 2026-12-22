using System;
using System.IO;
using System.Linq;
using CommonHouse.Outpost;
using CommonHouse.Player;
using CommonHouse.Interaction;
using CommonHouse.Runtime;
using CommonHouse.Radio;
using CommonHouse.Notebook;
using CommonHouse.Dialogue;
using CommonHouse.Opening;
using CommonHouse.Content;
using CommonHouse.Aftermath;
using CommonHouse.Hints;
using CommonHouse.Persistence;
using CommonHouse.Audio;
using CommonHouse.Shell;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace CommonHouse.Editor
{
    /// <summary>Creates the Case 01 outpost from primitives, with CC0 materials and props, and the game's look (D-44).</summary>
    public static class OutpostSceneGenerator
    {
        private const float WallHeight = 3f;
        private const float WallThickness = 0.25f;
        private const float DoorHalfWidth = 1.3f;

        [UnityEditor.MenuItem("Common House/Generate Outpost Blockout")]
        public static void Generate()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(OutpostLayout.ScenePath) ?? "Assets");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("OutpostBlockout");
            var layout = root.AddComponent<OutpostLayout>();

            BuildShell(root.transform);

            AddAnchor(root.transform, OutpostLayout.RadioRoom, "radio-console", new Vector3(-11.5f, 0.5f, -2.5f));
            AddAnchor(root.transform, OutpostLayout.RadioRoom, "radio-receiver", new Vector3(-8f, 0.5f, -2.5f));
            AddAnchor(root.transform, OutpostLayout.Kitchen, "kitchen-table", new Vector3(0f, 0.5f, 1.5f));
            AddAnchor(root.transform, OutpostLayout.ArchiveWorkshop, "archive-roster", new Vector3(8f, 0.5f, -2.5f));
            AddAnchor(root.transform, OutpostLayout.ArchiveWorkshop, "workshop-bench", new Vector3(11.5f, 0.5f, 2.5f));
            AddAnchor(root.transform, OutpostLayout.ArchiveWorkshop, "routing-switch", new Vector3(7.5f, 0.5f, 2.5f));
            CreateCaseDocuments(root.transform);

            CreateLighting(root.transform);
            CreateCamera(root.transform);
            Furnish(root.transform);
            OfficeComplex.Build(root.transform);
            // The retro look makes the low-poly models and small textures; real light then replaces the rest of it.
            RetroLook.Configure();
            RealLook.Configure();
            RetroLook.Apply(root.transform);
            RealLook.RestoreProps(root.transform);
            PlaceResidents(root.transform);
            RealLook.Apply(root.transform, root.GetComponentInChildren<Camera>());
            if (!EditorSceneManager.SaveScene(scene, OutpostLayout.ScenePath))
                throw new InvalidOperationException("Could not save the outpost blockout scene.");
            EditorBuildSettings.scenes = EditorBuildSettings.scenes
                .Where(entry => entry.path != OutpostLayout.ScenePath)
                .Append(new EditorBuildSettingsScene(OutpostLayout.ScenePath, true))
                .ToArray();
            AssetDatabase.SaveAssets();
            RealLook.Bake(root.transform, "Outpost");
        }

        /// <summary>The three original rooms: floors, ceilings, walls, and doorways, without furniture or story.</summary>
        internal static void BuildShell(Transform root)
        {
            CreateRoom(root, OutpostLayout.RadioRoom, -9.5f, 9f);
            CreateRoom(root, OutpostLayout.Kitchen, 0f, 10f);
            CreateRoom(root, OutpostLayout.ArchiveWorkshop, 9.5f, 9f);
            CreateOuterWalls(root);
            CreateDoorwayWall(root, -5f);
            CreateDoorwayWall(root, 5f);
            ApplyMaterials(root, OutpostMaterials.Build());
        }

        private static void CreateRoom(Transform root, string roomId, float centerX, float width)
        {
            var room = new GameObject(roomId).transform;
            room.SetParent(root, false);
            CreatePrimitive(room, "Floor", PrimitiveType.Cube, new Vector3(centerX, -0.15f, 0f), new Vector3(width, 0.3f, 8f), true);
            CreatePrimitive(room, "Ceiling", PrimitiveType.Cube, new Vector3(centerX, WallHeight + 0.15f, 0f), new Vector3(width, 0.3f, 8f), false);
        }

        private static void CreateOuterWalls(Transform root)
        {
            CreatePrimitive(root, "NorthWall", PrimitiveType.Cube, new Vector3(0f, WallHeight / 2f, 4f), new Vector3(28f, WallHeight, WallThickness), true);
            CreatePrimitive(root, "SouthWall", PrimitiveType.Cube, new Vector3(0f, WallHeight / 2f, -4f), new Vector3(28f, WallHeight, WallThickness), true);
            CreatePrimitive(root, "WestWall", PrimitiveType.Cube, new Vector3(-14f, WallHeight / 2f, 0f), new Vector3(WallThickness, WallHeight, 8f), true);
            CreatePrimitive(root, "EastWall", PrimitiveType.Cube, new Vector3(14f, WallHeight / 2f, 0f), new Vector3(WallThickness, WallHeight, 8f), true);
        }

        private static void CreateDoorwayWall(Transform root, float x)
        {
            CreatePrimitive(root, "Partition-" + x + "-north", PrimitiveType.Cube, new Vector3(x, WallHeight / 2f, 2.65f), new Vector3(WallThickness, WallHeight, 2.7f), true);
            CreatePrimitive(root, "Partition-" + x + "-south", PrimitiveType.Cube, new Vector3(x, WallHeight / 2f, -2.65f), new Vector3(WallThickness, WallHeight, 2.7f), true);
            CreatePrimitive(root, "DoorLintel-" + x, PrimitiveType.Cube, new Vector3(x, 2.75f, 0f), new Vector3(WallThickness, 0.5f, DoorHalfWidth * 2f), true);
        }

        // Radio room and archive: ceiling panels; kitchen: a pendant over the table, lit at its bulb.
        // The panel lights sit 0.4 m below the fixture so that some light reaches the ceiling, standing
        // in for bounce light until the project has global illumination.
        private static readonly Vector3[] LampPositions =
        {
            new Vector3(-9.5f, WallHeight - 0.4f, 0f),
            new Vector3(0f, WallHeight - 1.2f, 1.1f),
            new Vector3(9.5f, WallHeight - 0.4f, 0f),
        };

        // Interaction targets and anchor markers whose grey placeholders are replaced by models. The
        // objects, positions, and colliders stay, because interaction and its tests depend on them.
        private static readonly string[] ReplacedPlaceholders =
        {
            "radio-console", "radio-receiver", "kitchen-table", "archive-roster", "workshop-bench", "routing-switch",
            "ResponseConsole", "WaitingFirstCall", "FoodAtRadioDesk", "AdaRepairFollowup", "HouseholdAftermath",
            "ArchiveTapeShelf", "RoutingConnectionDiagram",
        };

        /// <summary>Places CC0 models around the existing targets. Models have no colliders.</summary>
        private static void Furnish(Transform root)
        {
            var props = new GameObject("Props").transform;
            props.SetParent(root, false);
            var north = Vector3.forward;
            var south = Vector3.back;
            var west = Vector3.left;
            const float desk = 0.788f;
            void Place(string asset, float x, float y, float z, Vector3 facing) => OutpostProps.Place(props, asset, new Vector3(x, y, z), facing);

            // Radio room: two desks facing the room, a receiving set and a transmitting set, and care left by a resident.
            Place("metal_office_desk", -11.1f, 0f, -2.5f, north);
            Place("metal_office_desk", -9.0f, 0f, -2.5f, north);
            Place("vintage_radio_transceiver", -11.8f, desk, -2.6f, north);
            Place("vintage_radio_transceiver", -8.5f, desk, -2.6f, north);
            Place("pot_enamel_01", -11.1f, desk, -2.3f, north);
            Place("portable_cassette_player", -10.3f, desk, -2.7f, north + west * 0.3f);
            Place("clipboard", -9.5f, desk, -2.3f, north + west * 0.2f);
            Place("metal_stool_01", -9.8f, 0f, -1.6f, north);
            Place("painted_wooden_cabinet", -10f, 0f, 2.45f, south);
            Place("mounted_fluorescent_lights", -9.5f, WallHeight - 0.035f, 0f, north);

            // Kitchen: a shared table with mismatched chairs, a pendant, a kettle on the cabinet, a clock.
            Place("dining_table", 0f, 0f, 1.5f, south);
            Place("painted_wooden_chair_01", -0.5f, 0f, 0.55f, north);
            Place("painted_wooden_chair_02", 0.7f, 0f, 0.5f, north + west * 0.3f);
            Place("hanging_industrial_lamp", 0f, WallHeight - 1.355f, 1.1f, south);
            Place("painted_wooden_cabinet", 2.2f, 0f, 2.45f, south);
            Place("vintage_electric_kettle", 2f, 1.182f, 2.3f, south);
            Place("wall_clock", -2.5f, 1.94f, 3.85f, south);

            // Archive and workshop: tape shelving, a notice cabinet, the routing chalkboard, and a bench.
            Place("wooden_bookshelf_worn", 9.5f, 0f, -3.55f, north);
            Place("cardboard_box_01", 10.6f, 0f, -3.45f, north);
            Place("painted_wooden_cabinet", 8f, 0f, -2.85f, north);
            Place("standing_chalkboard_01", 7.5f, 0f, 2.75f, south);
            Place("metal_office_desk", 11.5f, 0f, 3.35f, south);
            Place("binder_notebook", 11.2f, desk, 3.3f, south);
            Place("metal_stool_01", 10.8f, 0f, 2.6f, south);
            Place("mounted_fluorescent_lights", 9.5f, WallHeight - 0.035f, 0f, north);

            // Where Ivo and Ren sit down between conversations; see PlaceResidents.
            Place("painted_wooden_chair_01", IvoSeat.x, 0f, IvoSeat.z, south);
            Place("painted_wooden_chair_01", RenSeat.x, 0f, RenSeat.z, south);

            foreach (var name in ReplacedPlaceholders)
            {
                var placeholder = root.GetComponentsInChildren<Transform>(true).SingleOrDefault(item => item.name == name)
                                  ?? throw new InvalidOperationException("Missing placeholder " + name);
                placeholder.GetComponent<MeshRenderer>().enabled = false;
            }
        }

        private static readonly Vector3 IvoSeat = new Vector3(-1f, 0f, 2f), RenSeat = new Vector3(12.4f, 0f, 2.5f);

        private static readonly (string Capsule, string Character, string Idle, Vector3 Seat, float StandingSeconds)[] Residents =
        {
            ("IvoConversation", "resident-ivo", "breathing-idle", IvoSeat, 20f),
            ("RenPrivateConversation", "resident-ren", "neutral-idle", RenSeat, 32f),
        };

        /// <summary>
        /// Stands the season's Ivo and Ren at their capsules. The capsules keep their colliders and
        /// dialogue targets; only their meshes are hidden.
        /// </summary>
        private static void PlaceResidents(Transform root)
        {
            var holder = new GameObject("Residents").transform;
            holder.SetParent(root, false);
            var animation = ResidentAnimation.Build() ?? throw new InvalidOperationException("No resident animations have been imported.");
            var dialogue = root.GetComponentInChildren<DialoguePresenter>();
            var modal = root.GetComponentInChildren<ModalInputCoordinator>();
            foreach (var (capsuleName, character, idle, seat, standingSeconds) in Residents)
            {
                var capsule = root.Find(capsuleName);
                capsule.GetComponent<MeshRenderer>().enabled = false;
                var resident = (GameObject)PrefabUtility.InstantiatePrefab(CharacterAssets.Prepare(character), holder);
                resident.name = "Resident " + character + " at " + capsuleName;
                // MPFB characters face +Z; turn them to face into the room.
                resident.transform.SetPositionAndRotation(new Vector3(capsule.position.x, 0f, capsule.position.z), Quaternion.Euler(0f, 180f, 0f));
                var animator = resident.GetComponent<Animator>();
                animator.runtimeAnimatorController = ResidentAnimation.ForResident(animation, character, idle);
                animator.applyRootMotion = false;
                resident.AddComponent<ResidentMotion>().Configure(dialogue, modal, capsule, capsule.GetComponent<ResidentDialogueTarget>().ResidentId, seat, standingSeconds);
                foreach (var renderer in resident.GetComponentsInChildren<SkinnedMeshRenderer>())
                    // Sitting and walking leave the imported bounds.
                    renderer.updateWhenOffscreen = true;
            }
        }

        private static void ApplyMaterials(Transform root, OutpostMaterials.Set materials)
        {
            foreach (var roomId in new[] { OutpostLayout.RadioRoom, OutpostLayout.Kitchen, OutpostLayout.ArchiveWorkshop })
            {
                var room = root.Find(roomId);
                Paint(room.Find("Floor"), roomId == OutpostLayout.Kitchen ? materials.KitchenTiles : materials.Floorboards);
                Paint(room.Find("Ceiling"), materials.Ceiling);
            }
            foreach (Transform child in root)
                if (child.name.EndsWith("Wall", StringComparison.Ordinal) || child.name.StartsWith("Partition-", StringComparison.Ordinal)
                    || child.name.StartsWith("DoorLintel-", StringComparison.Ordinal))
                    Paint(child, materials.Plaster);
        }

        private static void Paint(Transform item, Material material)
        {
            if (item == null) throw new InvalidOperationException("Missing generated surface for " + material.name);
            item.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void AddAnchor(Transform root, string roomId, string anchorId, Vector3 position)
        {
            var room = root.Find(roomId);
            if (room == null) throw new InvalidOperationException("Missing generated room " + roomId);
            var marker = CreatePrimitive(room, anchorId, PrimitiveType.Cylinder, position, new Vector3(0.45f, 1f, 0.45f), false);
            marker.AddComponent<OutpostAnchor>().Configure(anchorId, roomId);
        }

        private static void CreateCaseDocuments(Transform root)
        {
            var content = CaseContent.LoadBaseline();
            var note = CreatePrimitive(root, "RenRepairNote", PrimitiveType.Cube, new Vector3(-10f, 1.4f, 2.1f), new Vector3(1.2f, 0.8f, 0.08f), true);
            note.AddComponent<InspectionTarget>().Configure("case-d02", "Ren's repair note", content.Sources.Single(source => source.Id == "D02").Text, "D02");
            var roster = CreatePrimitive(root, "OldRoster", PrimitiveType.Cube, new Vector3(8f, 1.4f, -2.5f), new Vector3(1.1f, 0.7f, 0.08f), true);
            roster.AddComponent<InspectionTarget>().Configure("case-d01", "Old workshop roster", content.Sources.Single(source => source.Id == "D01").Text, "D01");
        }

        private static GameObject CreatePrimitive(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, bool collider)
        {
            var item = GameObject.CreatePrimitive(type);
            item.name = name;
            item.transform.SetParent(parent);
            item.transform.position = position;
            item.transform.localScale = scale;
            if (!collider)
            {
                var itemCollider = item.GetComponent<Collider>();
                if (itemCollider != null) UnityEngine.Object.DestroyImmediate(itemCollider);
            }
            return item;
        }

        internal static void CreateLighting(Transform root)
        {
            var light = AddLight("Temporary Directional Light", root, LightType.Directional);
            // HDRP uses physical units; pairs with the fixed exposure in OutpostVolume.
            light.lightUnit = UnityEngine.Rendering.LightUnit.Lux;
            light.intensity = 20f;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            // One ordinary lamp per room, roughly a household bulb, at the fixtures placed by Furnish.
            foreach (var position in LampPositions)
            {
                var lamp = AddLight("Temporary Room Lamp", root, LightType.Point);
                lamp.transform.position = position;
                lamp.lightUnit = UnityEngine.Rendering.LightUnit.Lumen;
                lamp.intensity = 1500f;
                lamp.range = 12f;
                lamp.color = new Color(1f, 0.9f, 0.78f);
            }
            // The kitchen pendant's shade blocks upward light, and HDRP here has no global illumination,
            // so an unshadowed fill stands in for light bounced off the table and floor.
            var fill = AddLight("Temporary Kitchen Bounce Fill", root, LightType.Point);
            fill.transform.position = new Vector3(0f, WallHeight - 0.5f, 0f);
            fill.lightUnit = UnityEngine.Rendering.LightUnit.Lumen;
            fill.intensity = 500f;
            fill.range = 10f;
            fill.color = new Color(1f, 0.88f, 0.74f);
            fill.shadows = LightShadows.None;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.2f, 0.2f, 0.25f);
            OutpostVolume.AddTo(root);
        }

        // HDRP resets a light without HDAdditionalLightData to its defaults (a 100000 lux sun) when the
        // scene loads, so add it before setting units and intensity. Shadows keep the sun out of rooms.
        private static Light AddLight(string name, Transform root, LightType type)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root);
            var light = go.AddComponent<Light>();
            light.type = type;
            go.AddComponent<HDAdditionalLightData>();
            light.shadows = LightShadows.Soft;
            return light;
        }

        private static void CreateCamera(Transform root)
        {
            var player = new GameObject("Player");
            player.transform.SetParent(root);
            player.transform.position = new Vector3(-10f, 0.05f, 0f);
            var capsule = player.AddComponent<CharacterController>();
            capsule.height = 1.8f;
            capsule.radius = 0.3f;
            capsule.center = new Vector3(0f, 0.9f, 0f);
            var movement = player.AddComponent<FirstPersonMovement>();
            var modalInput = player.AddComponent<ModalInputCoordinator>();
            var camera = new GameObject("PlayerCamera").AddComponent<Camera>();
            camera.transform.SetParent(player.transform, false);
            camera.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            camera.tag = "MainCamera";
            movement.SetViewTransform(camera.transform);
            var inspection = player.AddComponent<InspectionController>();
            inspection.Configure(camera, movement, modalInput);
            player.AddComponent<InspectionOverlay>();
            camera.gameObject.AddComponent<AudioListener>();
            player.AddComponent<PauseMenu>().Configure(ControlsReference.SharedText);
            var session = player.AddComponent<CaseSession>();
            var saves = player.AddComponent<CaseRuntimeSaveController>();
            saves.EnableDevelopmentEnvironment();
            player.AddComponent<CaseInspectionBinding>().Configure(session, inspection);
            var transmissionLog = player.AddComponent<TransmissionLog>();
            transmissionLog.Configure(session, modalInput);
            var tape = CreatePrimitive(root, "ArchiveTapeShelf", PrimitiveType.Cube, new Vector3(9.5f, 1.4f, -3f), new Vector3(1f, 0.6f, 0.1f), true);
            tape.AddComponent<ArchiveTapeTarget>().Configure(transmissionLog);
            player.AddComponent<TransmissionLogOverlay>();
            var routing = player.AddComponent<RouteInspectionController>();
            routing.Configure(session, modalInput);
            player.AddComponent<RouteInspectionOverlay>();
            var routeTarget = CreatePrimitive(root, "RoutingConnectionDiagram", PrimitiveType.Cube, new Vector3(7.5f, 1.4f, 2.5f), new Vector3(1.1f, 0.7f, 0.1f), true);
            routeTarget.AddComponent<RouteInspectionWorldTarget>().Configure(routing);
            player.AddComponent<NotebookController>().Configure(session, modalInput);
            player.AddComponent<NotebookOverlay>();
            var dialogue = player.AddComponent<DialoguePresenter>();
            dialogue.Configure(session, modalInput);
            var ren = CreatePrimitive(root, "RenPrivateConversation", PrimitiveType.Capsule, new Vector3(11.5f, 1.4f, 2.5f), new Vector3(0.6f, 0.6f, 0.6f), true);
            ren.AddComponent<ResidentDialogueTarget>().Configure(dialogue, "ren");
            var ivo = CreatePrimitive(root, "IvoConversation", PrimitiveType.Capsule, new Vector3(0f, 1.4f, 2.0f), new Vector3(0.6f, 0.6f, 0.6f), true);
            ivo.AddComponent<ResidentDialogueTarget>().Configure(dialogue, "ivo");
            var followup = CreatePrimitive(root, "AdaRepairFollowup", PrimitiveType.Cube, new Vector3(-9.5f, 1.4f, -2.5f), new Vector3(0.7f, 0.5f, 0.3f), true);
            followup.AddComponent<RepairFollowupTarget>().Configure(session, transmissionLog);
            player.AddComponent<DialogueOverlay>();
            var opening = player.AddComponent<OpeningHouseholdController>();
            opening.Configure(session, transmissionLog, modalInput);
            player.AddComponent<OpeningHouseholdOverlay>();
            var send = player.AddComponent<SendConfirmationController>();
            send.Configure(session, modalInput);
            send.ConfigureCheckpoint(saves);
            player.AddComponent<SendConfirmationOverlay>();
            var console = CreatePrimitive(root, "ResponseConsole", PrimitiveType.Cube, new Vector3(-12f, 1.4f, -2.5f), new Vector3(0.7f, 0.5f, 0.3f), true);
            console.AddComponent<SendConfirmationWorldTarget>().Configure(send);
            var aftermath = player.AddComponent<AftermathHouseholdController>();
            aftermath.Configure(session, modalInput);
            player.AddComponent<AftermathHouseholdOverlay>();
            var checkIn = CreatePrimitive(root, "HouseholdAftermath", PrimitiveType.Cube, new Vector3(2f, 1.4f, 2f), new Vector3(0.7f, 0.5f, 0.2f), true);
            checkIn.AddComponent<AftermathWorldTarget>().Configure(aftermath);
            player.AddComponent<InvestigationHintController>().Configure(session, modalInput);
            player.AddComponent<InvestigationHintOverlay>();
            var care = CreatePrimitive(root, "FoodAtRadioDesk", PrimitiveType.Cube, new Vector3(-11.5f, 1.1f, -2.5f), new Vector3(0.6f, 0.2f, 0.6f), true);
            care.AddComponent<OpeningWorldTarget>().Configure(opening, OpeningWorldAction.Care);
            var firstCall = CreatePrimitive(root, "WaitingFirstCall", PrimitiveType.Cube, new Vector3(-8f, 1.4f, -2.5f), new Vector3(0.7f, 0.5f, 0.3f), true);
            firstCall.AddComponent<OpeningWorldTarget>().Configure(opening, OpeningWorldAction.ReceiveFirstCall);
            foreach (var (loop, position, volume, range) in new[]
            {
                ("loop-room", Vector3.zero, 0.5f, 0f), ("loop-radio", new Vector3(-12f, 1f, -2.5f), 0.35f, 7f), ("loop-racks", new Vector3(6.65f, 1f, -14.8f), 0.4f, 6f),
            })
            {
                var sound = new GameObject("Sound: " + loop).AddComponent<AmbientSound>();
                sound.transform.SetParent(root, false);
                sound.transform.position = position;
                sound.Configure(loop, volume, range);
            }
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.04f, 0.05f, 0.08f);
        }
    }
}
