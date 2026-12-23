using System;
using System.Collections.Generic;
using System.Linq;
using CommonHouse.Audio;
using CommonHouse.House;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using static CommonHouse.Editor.OfficeAssetKit;

namespace CommonHouse.Editor
{
    /// <summary>
    /// One floor of the building or one recording, built in its own space beside the house. Positions are
    /// in metres from the middle of its floor. Furniture is made at once, in the materials that RetroLook
    /// and RealLook convert; lamps, people and air wait for <see cref="Finish"/>, because those two
    /// steps would change them.
    /// </summary>
    internal sealed class PlaceBuilder
    {
        /// <summary>Metres between two places; the lamps of one never reach the next.</summary>
        public const float Apart = 150f;

        /// <summary>The movements everybody shares.</summary>
        public static RuntimeAnimatorController Movement { get; set; }
        private static readonly Dictionary<string, GameObject> Models = new Dictionary<string, GameObject>();

        public readonly string Id;
        public readonly Transform Root;
        private readonly string title;
        private readonly Transform props, targets, spots;
        private readonly List<Transform> ways = new List<Transform>();
        private readonly List<Action> later = new List<Action>();
        private Bounds area;
        private readonly bool bounced;
        private HouseFigure last;

        public PlaceBuilder(Transform house, string id, string shownName, int slot, Vector3 middle, Vector3 size, bool withBouncedLight = false)
        {
            Id = id;
            title = shownName;
            Root = Group(house, "Place: " + id, Vector3.right * Apart * slot);
            props = Group(Root, "Props", Vector3.zero);
            targets = Group(Root, "Targets", Vector3.zero);
            spots = Group(Root, "Spots", Vector3.zero);
            area = new Bounds(Root.position + middle, size);
            bounced = withBouncedLight;
        }

        // ---- Rooms ----------------------------------------------------------------------------------

        public GameObject Box(string name, float x, float y, float z, float width, float height, float depth, Material material, bool solid = false, float yaw = 0f)
            => Box(Root, name, x, y, z, width, height, depth, material, solid, yaw);

        public GameObject Box(Transform parent, string name, float x, float y, float z, float width, float height, float depth, Material material, bool solid = false, float yaw = 0f)
        {
            var item = OfficeAssetKit.Box(parent, name, new Vector3(x, y, z), new Vector3(width, height, depth), material, solid);
            if (yaw != 0f) item.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return item;
        }

        public Transform Group(string name, float x, float y, float z, float yaw = 0f) => OfficeAssetKit.Group(Root, name, new Vector3(x, y, z), yaw);

        private static Transform Group(Transform parent, string name, Vector3 position, float yaw = 0f) => OfficeAssetKit.Group(parent, name, position, yaw);

        /// <summary>A round thing: a pipe, a wheel, a lamp glass.</summary>
        public static GameObject Round(Transform parent, string name, Vector3 position, float across, float length, Material material, Quaternion turn, bool solid = false)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localRotation = turn;
            item.transform.localScale = new Vector3(across, length / 2f, across);
            item.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());
            if (solid) item.AddComponent<BoxCollider>();
            return item;
        }

        public static GameObject Ball(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = size;
            item.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());
            return item;
        }

        /// <summary>A pipe or cable through a row of points.</summary>
        public static void Run(Transform parent, string name, float across, Material material, params Vector3[] points)
        {
            for (var i = 1; i < points.Length; i++)
            {
                var gap = points[i] - points[i - 1];
                if (gap.magnitude < 0.001f) continue;
                Round(parent, name, (points[i] + points[i - 1]) / 2f, across, gap.magnitude + across * 0.5f, material, Quaternion.FromToRotation(Vector3.up, gap));
            }
        }

        /// <summary>A cable that hangs between two points.</summary>
        public static void Hang(Transform parent, string name, float across, Material material, Vector3 from, Vector3 to, float sag, int pieces = 8)
            => Run(parent, name, across, material, Enumerable.Range(0, pieces + 1).Select(i =>
            {
                var share = i / (float)pieces;
                return Vector3.Lerp(from, to, share) + Vector3.down * sag * 4f * share * (1f - share);
            }).ToArray());

        /// <summary>
        /// A wall from one point to another, with openings given as the metres along it where each begins and
        /// ends and the heights between which it is open.
        /// </summary>
        public void Wall(string name, Vector2 from, Vector2 to, float bottom, float height, Material material, params (float A, float B, float Low, float High)[] openings)
        {
            var length = Vector2.Distance(from, to);
            var along = (to - from) / length;
            var yaw = Mathf.Atan2(-along.y, along.x) * Mathf.Rad2Deg;
            void Piece(float a, float b, float low, float high)
            {
                if (b - a < 0.005f || high - low < 0.005f) return;
                var middle = from + along * (a + b) / 2f;
                Box(name, middle.x, bottom + (low + high) / 2f, middle.y, b - a, high - low, 0.2f, material, true, yaw);
            }
            var at = 0f;
            foreach (var (a, b, low, high) in openings.OrderBy(item => item.A))
            {
                Piece(at, a, 0f, height);
                Piece(a, b, 0f, low);
                Piece(a, b, high, height);
                at = b;
            }
            Piece(at, length, 0f, height);
        }

        /// <summary>Floor, ceiling and four closed walls.</summary>
        public void Room(float west, float east, float south, float north, float height, Material floor, Material walls, Material ceiling)
        {
            Floor(west, east, south, north, 0f, floor);
            if (ceiling != null) Box("Ceiling", (west + east) / 2f, height + 0.1f, (south + north) / 2f, east - west + 0.4f, 0.2f, north - south + 0.4f, ceiling);
            if (walls == null) return;
            Wall("Wall south", new Vector2(west - 0.1f, south - 0.1f), new Vector2(east + 0.1f, south - 0.1f), 0f, height, walls);
            Wall("Wall north", new Vector2(west - 0.1f, north + 0.1f), new Vector2(east + 0.1f, north + 0.1f), 0f, height, walls);
            Wall("Wall west", new Vector2(west - 0.1f, south - 0.1f), new Vector2(west - 0.1f, north + 0.1f), 0f, height, walls);
            Wall("Wall east", new Vector2(east + 0.1f, south - 0.1f), new Vector2(east + 0.1f, north + 0.1f), 0f, height, walls);
        }

        public void Floor(float west, float east, float south, float north, float top, Material material)
            => Box("Floor", (west + east) / 2f, top - 0.15f, (south + north) / 2f, east - west, 0.3f, north - south, material, true);

        /// <summary>A strip along the foot or the middle of a wall.</summary>
        public void Strip(string name, float x, float y, float z, float length, float height, float depth, bool alongX, Material material)
            => Box(name, x, y, z, alongX ? length : depth, height, alongX ? depth : length, material);

        /// <summary>An unseen wall.</summary>
        public Transform Edge(float x, float y, float z, float width, float height, float depth)
        {
            var edge = Group("Unseen edge", x, y, z);
            edge.gameObject.AddComponent<BoxCollider>().size = new Vector3(width, height, depth);
            return edge;
        }

        /// <summary>A shut door on a wall, whose front faces the way <paramref name="yaw"/> points.</summary>
        public Transform Door(string name, float x, float y, float z, float yaw, Material leaf, Material frame, bool wired = false)
        {
            var door = Group(name, x, y, z, yaw);
            Box(door, "Leaf", 0f, 1.03f, 0.02f, 0.92f, 2.06f, 0.06f, leaf);
            foreach (var side in new[] { -0.51f, 0.51f }) Box(door, "Jamb", side, 1.07f, 0.03f, 0.1f, 2.14f, 0.12f, frame);
            Box(door, "Head", 0f, 2.13f, 0.03f, 1.12f, 0.12f, 0.12f, frame);
            Box(door, "Handle", 0.36f, 1.02f, 0.085f, 0.13f, 0.03f, 0.05f, Surface("brass-metal", new Color(0.72f, 0.56f, 0.28f)));
            if (wired) Box(door, "Pane", 0f, 1.5f, 0.052f, 0.5f, 0.62f, 0.012f, WiredGlass());
            return door;
        }

        // ---- Furniture ------------------------------------------------------------------------------

        /// <summary>A scanned model, standing on the given height, with a box to walk round unless it hangs or is small.</summary>
        public GameObject Prop(string asset, float x, float y, float z, Vector3 facing, float scale = 1f)
        {
            var item = OutpostProps.Place(props, asset, Root.position + new Vector3(x, y, z), facing);
            item.transform.localScale = Vector3.one * scale;
            return item;
        }

        public GameObject Prefab(string kit, string id, float x, float y, float z, float yaw)
        {
            var item = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CommonHouse/Art/" + kit + "/Prefabs/" + id + ".prefab")
                ?? throw new InvalidOperationException("Missing prefab " + id), Root);
            item.transform.localPosition = new Vector3(x, y, z);
            item.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return item;
        }

        /// <summary>A plain chair of boxes, for places with dozens of them.</summary>
        public void OfficeChair(float x, float z, float yaw, Material cloth)
        {
            var chair = Group("Office chair", x, 0f, z, yaw);
            var steel = Surface("chair-steel", new Color(0.12f, 0.13f, 0.15f));
            Box(chair, "Seat", 0f, 0.47f, 0f, 0.46f, 0.07f, 0.44f, cloth);
            var back = Box(chair, "Back", 0f, 0.82f, -0.22f, 0.42f, 0.42f, 0.06f, cloth);
            back.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            Box(chair, "Post", 0f, 0.27f, 0f, 0.05f, 0.36f, 0.05f, steel);
            Box(chair, "Foot", 0f, 0.06f, 0f, 0.56f, 0.04f, 0.06f, steel);
            Box(chair, "Foot", 0f, 0.06f, 0f, 0.06f, 0.04f, 0.56f, steel);
        }

        // ---- What the story uses --------------------------------------------------------------------

        /// <summary>Something to use. Its forward axis points to where the player would stand.</summary>
        public Transform Target(string id, float x, float y, float z, float width, float height, float depth, float yaw = 0f)
        {
            var item = Group(targets, "Target: " + Named(id), new Vector3(x, y, z), yaw);
            var box = item.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(width, height, depth);
            item.gameObject.AddComponent<HouseTarget>().Configure(Named(id), Vector3.zero, Vector3.up * (height / 2f + 0.2f));
            return item;
        }

        /// <summary>The house's own things are named without it.</summary>
        private string Named(string id) => Id == Story.Places.House ? id : Id + "." + id;

        public void Spot(string id, float x, float z, float heading, bool seated = false, string idle = null, float y = 0f)
            => Group(spots, "Spot: " + Named(id), new Vector3(x, y, z), heading).gameObject.AddComponent<HouseSpot>().Configure(Named(id), seated, idle);

        /// <summary>Where somebody from another place comes in, facing the way they walk.</summary>
        public void Way(string from, float x, float z, float heading, float y = 0f)
            => ways.Add(Group(Root, HousePlace.EntranceName(from), new Vector3(x, y + 0.05f, z), heading));

        public GameObject Sound(string loop, float x, float y, float z, float volume, float range)
        {
            var source = Group(targets, "Sound: " + loop, new Vector3(x, y, z)).gameObject;
            source.AddComponent<AmbientSound>().Configure(loop, volume, range);
            return source;
        }

        /// <summary>Shows a group only while a condition holds.</summary>
        public void When(string condition, Transform content)
        {
            var traces = Root.Find("Traces");
            if (traces == null) traces = Group(Root, "Traces", Vector3.zero);
            content.SetParent(traces, true);
            Switch(condition, content.gameObject);
        }

        /// <summary>
        /// The same for something that belongs to the room, such as its lamps: it stays where it is, and the
        /// room's bounced light is worked out with it switched on.
        /// </summary>
        public void Switch(string condition, GameObject content)
        {
            var trace = new GameObject("When " + condition).AddComponent<HouseTrace>();
            trace.transform.SetParent(Root, false);
            trace.Configure(condition, content);
        }

        // ---- After the materials --------------------------------------------------------------------

        /// <summary>
        /// A lamp that throws shadows. Most keep one picture of what stands still around them; a lamp with
        /// <paramref name="moving"/> set draws people's shadows too, which costs time in every frame.
        /// </summary>
        public void Lamp(string name, float x, float y, float z, float lumens, float range, Color color, bool moving = false, bool shadows = true, Transform parent = null)
            => later.Add(() => MakeLamp(parent != null ? parent : Root, name, new Vector3(x, y, z), lumens, range, color, moving, shadows));

        public static Light MakeLamp(Transform parent, string name, Vector3 position, float lumens, float range, Color color, bool moving, bool shadows)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            var data = light.gameObject.AddComponent<HDAdditionalLightData>();
            light.lightUnit = LightUnit.Lumen;
            light.intensity = lumens;
            light.range = range;
            light.color = color;
            RealLook.Shade(data, shadows, moving);
            return light;
        }

        /// <summary>Somebody in a recording, held at one moment of a movement.</summary>
        public void Figure(string character, float x, float z, float heading, string clip, float moment, float y = 0f, float scale = 1f, Transform parent = null)
            => later.Add(() =>
            {
                if (!Models.TryGetValue(character, out var model) || model == null) Models[character] = model = CharacterAssets.Prepare(character);
                var person = (GameObject)PrefabUtility.InstantiatePrefab(model, parent != null ? parent : Root);
                person.name = "Figure: " + character;
                person.transform.localPosition = new Vector3(x, y, z);
                person.transform.localRotation = Quaternion.Euler(0f, heading, 0f);
                person.transform.localScale = Vector3.one * scale;
                var animator = person.GetComponent<Animator>();
                animator.runtimeAnimatorController = Movement;
                animator.applyRootMotion = false;
                foreach (var renderer in person.GetComponentsInChildren<SkinnedMeshRenderer>()) renderer.updateWhenOffscreen = true;
                last = person.AddComponent<HouseFigure>();
                last.Configure(clip, moment);
            });

        /// <summary>Gives the figure before this a coat of another colour.</summary>
        public void Coat(string name, Color colour) => later.Add(() =>
        {
            foreach (var renderer in last.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var materials = renderer.sharedMaterials;
                for (var i = 0; i < materials.Length; i++) if (materials[i].name == "coat") materials[i] = RealLook.Dyed(materials[i], "Coat-" + name, colour);
                renderer.sharedMaterials = materials;
            }
        });

        /// <summary>A telephone receiver for <see cref="InHand"/>.</summary>
        public Transform Receiver(Material material)
        {
            var receiver = Group(Root, "Receiver", Vector3.zero);
            Box(receiver, RoomMerger.Held, 0f, 0f, 0f, 0.028f, 0.20f, 0.024f, material);
            foreach (var end in new[] { -0.085f, 0.085f }) Box(receiver, RoomMerger.Held, 0f, end, 0.022f, 0.052f, 0.05f, 0.03f, material);
            return receiver;
        }

        /// <summary>Puts something upright into a hand of the figure before this, so that it follows the pose.</summary>
        public void InHand(Transform item, bool right) => later.Add(() => Grip(last.GetComponent<Animator>(), item, right));

        internal static void Grip(Animator person, Transform item, bool right)
        {
            Vector3 At(HumanBodyBones ofRight, HumanBodyBones ofLeft) => person.GetBoneTransform(right ? ofRight : ofLeft).position;
            var hand = person.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            var index = At(HumanBodyBones.RightIndexProximal, HumanBodyBones.LeftIndexProximal);
            var little = At(HumanBodyBones.RightLittleProximal, HumanBodyBones.LeftLittleProximal);
            var across = (index - little).normalized;
            var knuckles = (index + little) / 2f;
            // The model stands with its arms out and its palms down.
            var palm = Vector3.Cross(across, knuckles - hand.position).normalized;
            if (palm.y > 0f) palm = -palm;
            item.SetPositionAndRotation(knuckles + palm * 0.035f, Quaternion.LookRotation(-palm, across));
            item.SetParent(hand, true);
        }

        /// <summary>Hangs a coat on the figure before this, with one arm in it.</summary>
        public void CoatHalfOn(Material cloth)
        {
            var coat = Box("Coat half on", 0f, 0f, 0f, 1f, 1f, 1f, cloth);
            later.Add(() =>
            {
                coat.transform.SetParent(last.transform, false);
                coat.transform.localScale = Vector3.one;
                coat.GetComponent<MeshFilter>().sharedMesh = LooseCoat.Cut(last);
            });
        }

        /// <summary>Turns the head of the figure before this towards a point in the place.</summary>
        public void LookAt(Vector3 point) => later.Add(() => last.LookAt(Root.TransformPoint(point)));

        /// <summary>Does something once the materials are final.</summary>
        public void Later(Action work) => later.Add(work);

        /// <summary>How this place looks through the air: brighter or darker, greyer, grainier.</summary>
        public void Air(string name, Action<VolumeProfile> settings, Transform parent = null)
            => later.Add(() => MakeAir(name, settings, parent).isGlobal = true);

        /// <summary>The same for a part of the place, coming in over the last metres before it.</summary>
        public void AirIn(string name, Vector3 middle, Vector3 size, float blend, Action<VolumeProfile> settings, Transform parent = null)
            => later.Add(() =>
            {
                var volume = MakeAir(name, settings, parent);
                volume.isGlobal = false;
                volume.blendDistance = blend;
                volume.priority = 11f;
                // A layer that nobody can walk into or look at.
                volume.gameObject.layer = RealLook.AirLayer;
                var box = volume.gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.center = middle;
                box.size = size;
            });

        private Volume MakeAir(string name, Action<VolumeProfile> settings, Transform parent)
        {
            var volume = Group(parent != null ? parent : Root, "Air", Vector3.zero).gameObject.AddComponent<Volume>();
            volume.priority = 10f;
            volume.sharedProfile = RealLook.Profile(name, settings);
            return volume;
        }

        /// <summary>The usual air of a recording: little colour, some grain, darkness where nothing was caught.</summary>
        public void RecordingAir(float exposure, float saturation, Color filter, float haze = 14f)
            => Air("Recording-" + Id, profile =>
            {
                RealLook.Override<Exposure>(profile, item => { item.mode.Override(ExposureMode.Fixed); item.fixedExposure.Override(exposure); });
                RealLook.Override<ColorAdjustments>(profile, item => { item.saturation.Override(saturation); item.colorFilter.Override(filter); item.contrast.Override(12f); });
                RealLook.Override<FilmGrain>(profile, item => { item.type.Override(FilmGrainLookup.Medium4); item.intensity.Override(0.42f); item.response.Override(0.6f); });
                RealLook.Override<Vignette>(profile, item => { item.intensity.Override(0.42f); item.smoothness.Override(0.6f); });
                RealLook.Override<IndirectLightingController>(profile, item => item.indirectDiffuseLightingMultiplier.Override(0.35f));
                RealLook.Override<UnityEngine.Rendering.HighDefinition.Fog>(profile, item => { item.enabled.Override(true); item.meanFreePath.Override(haze); item.albedo.Override(new Color(0.02f, 0.02f, 0.025f)); item.enableVolumetricFog.Override(false); });
            });

        public void Finish()
        {
            foreach (var work in later) work();
            if (ways.Count == 0) throw new InvalidOperationException(Id + " has no way in.");
            Root.gameObject.AddComponent<HousePlace>().Configure(Id, title, area, ways.ToArray());
            if (bounced) RealLook.Bounced(Root, Root.InverseTransformPoint(area.center), area.size);
        }

        // ---- Lettering ------------------------------------------------------------------------------

        /// <summary>
        /// A plate or sheet with square lettering. Its front is the way <paramref name="yaw"/> points. With a
        /// <paramref name="glow"/> above 1.2 the letters shine; an id that ends in "screen" shines hardest.
        /// </summary>
        public static void Plate(Transform parent, string id, string[] lines, Vector3 position, float height, Color ink, Color paper, float yaw, float glow = 1f)
        {
            var longest = lines.Max(line => line.Length);
            int width = longest * 6 + 7, tall = lines.Length * 10 + 5;
            var material = Surface("sign-" + id, Color.white * glow);
            material.SetTexture("_MainTex", OfficeAssetKit.Texture("sign-" + id, width, tall, (x, y) =>
            {
                var down = tall - 1 - y;
                var row = (down - 4) / 10;
                if (down < 4 || row >= lines.Length) return paper;
                var line = lines[row];
                var from = x - 4 - (longest - line.Length) * 3;
                return from >= 0 && from / 6 < line.Length && LetterPixel(line[from / 6], from % 6, (down - 4) % 10) ? ink : paper;
            }));
            EditorUtility.SetDirty(material);
            var plate = OfficeAssetKit.Box(parent, "Plate: " + id, position, new Vector3(height * width / tall, height, 0.012f), material);
            plate.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>Letters painted, chalked or scratched straight on to something, centred on a point.</summary>
        public static void Letters(Transform parent, string text, Vector3 position, float height, Material material, float yaw, float depth = 0.012f)
        {
            var writing = Group(parent, "Letters: " + text, position, yaw);
            var dot = height / 7f;
            // Whoever reads this looks along its back, so the line runs from its right to its left.
            var start = (text.Length * 6 - 1) * dot / 2f;
            for (var i = 0; i < text.Length; i++)
                for (var y = 0; y < 7; y++)
                    for (var x = 0; x < 5; x++)
                    {
                        if (!LetterPixel(text[i], x, y)) continue;
                        var run = 1;
                        while (LetterPixel(text[i], x + run, y)) run++;
                        OfficeAssetKit.Box(writing, "Stroke", new Vector3(start - (i * 6 + x + run / 2f) * dot, (3f - y) * dot, 0f), new Vector3(run * dot, dot, depth), material);
                        x += run;
                    }
        }

        // ---- Materials ------------------------------------------------------------------------------

        /// <summary>A material with a small repeating picture, laid on in metres.</summary>
        public static Material Patterned(string id, Color colour, int width, int height, float perMetre, Func<int, int, float> shade)
            => Patterned(id, colour, width, height, perMetre, (x, y) => Color.white * shade(x, y));

        public static Material Patterned(string id, Color colour, int width, int height, float perMetre, Func<int, int, Color> pixel)
        {
            var material = Surface(id, colour);
            if (material.GetFloat("_WorldUV") > 0.5f) return material;
            material.SetTexture("_MainTex", OfficeAssetKit.Texture(id, width, height, pixel));
            material.SetFloat("_WorldUV", 1f);
            material.SetFloat("_WorldUVScale", perMetre);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static float Noise(int x, int y) => ((x * 37 + y * 61 + x * y * 13) % 23) / 230f;

        public static Material WiredGlass() => Patterned("wired-pane", new Color(0.30f, 0.36f, 0.35f), 32, 32, 4f, (x, y) => (x + y) % 8 == 0 || (x - y + 32) % 8 == 0 ? 0.45f : 0.9f + Noise(x, y));
        public static Material Brick(string id, Color colour) => Patterned(id, colour, 64, 64, 1.1f, (x, y) =>
        {
            var row = y / 8;
            return y % 8 == 0 || (x + row % 2 * 8) % 16 == 0 ? 0.52f : 0.80f + Noise(x / 2 + row * 5, row * 3) * 1.4f + Noise(x, y) * 0.6f;
        });
        public static Material Plaster(string id, Color colour) => Patterned(id, colour, 64, 64, 0.5f, (x, y) => 0.90f + Noise(x, y) * 0.55f + Noise(x / 9, y / 7) * 0.35f);
        public static Material Boards(string id, Color colour) => Patterned(id, colour, 64, 64, 0.8f, (x, y) =>
            y % 8 == 0 || (x + y / 8 * 23) % 64 == 0 ? 0.55f : 0.78f + Noise(x / 5, y / 8 * 7) * 1.6f + Noise(x, y) * 0.5f);
        /// <summary>Planed wood in one piece, for furniture: long grain, and no joints.</summary>
        public static Material Wood(string id, Color colour) => Patterned(id, colour, 64, 64, 1.3f, (x, y) =>
        {
            var line = y + Mathf.RoundToInt(Mathf.Sin(x / 64f * Mathf.PI * 2f) * 1.5f);
            return 0.80f + Noise(x / 16 + line * 3, line * 7) * 1.5f + Noise(x, y) * 0.3f - ((line + 64) % 16 == 5 ? 0.16f : 0f) - ((line + 64) % 32 == 12 ? 0.10f : 0f);
        });
        public static Material FloorTiles(string id, Color light, Color dark, float perMetre) => Patterned(id, Color.white, 32, 32, perMetre, (x, y) =>
            (x % 16 == 0 || y % 16 == 0 ? new Color(0.35f, 0.35f, 0.33f) : (x / 16 + y / 16) % 2 == 0 ? light : dark) * (0.9f + Noise(x, y)));
    }
}
