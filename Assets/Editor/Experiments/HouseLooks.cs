using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CommonHouse.Experiments.Looks;
using CommonHouse.House;
using CommonHouse.Look;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace CommonHouse.Editor.Experiments
{
    /// <summary>
    /// Pictures of the current house in six looks, for choosing an art direction. Everything is changed
    /// in memory after opening the scene; nothing is saved. See docs/experiments/house-looks.md.
    /// </summary>
    public static class HouseLooks
    {
        private const string Folder = "Assets/CommonHouse/Experiments/Looks";
        private static readonly (string Name, Vector3 Eye, Vector3 Target, string[] People)[] Views =
        {
            ("step", new Vector3(0.9f, 1.65f, -21.6f), new Vector3(-0.4f, 2.1f, -16f), new string[0]),
            ("commons", new Vector3(3.8f, 1.65f, -9.0f), new Vector3(-3f, 1.1f, -14f), new[] { "ivo counter", "ren map-stand", "min map-side", "kit sofa-a", "dev commons" }),
            ("kitchen", new Vector3(3.4f, 1.65f, -0.6f), new Vector3(-3f, 1.0f, 1.6f), new[] { "ivo kitchen-chair-a", "jo kitchen-chair-b", "dev kitchen-side", "min kitchen-north", "kit kitchen-door" }),
            ("radio", new Vector3(-7.2f, 1.65f, -0.6f), new Vector3(-9.6f, 0.95f, 3f), new[] { "ren radio-seat", "jo radio-stand", "min radio-west" }),
            ("repair", new Vector3(-9.6f, 1.65f, -8.6f), new Vector3(-8.2f, 0.9f, -14.8f), new[] { "dev bench", "kit repair", "min terminals" }),
            ("ren", new Vector3(-1.05f, 1.57f, -11.75f), new Vector3(-1.5f, 1.45f, -10.6f), new[] { "ren commons" }),
        };

        private static readonly Dictionary<Material, Material> Made = new Dictionary<Material, Material>();

        /// <summary>COMMON_HOUSE_LOOKS and COMMON_HOUSE_VIEWS choose some of each, separated by commas.</summary>
        public static void Capture()
        {
            var output = System.Environment.GetEnvironmentVariable("COMMON_HOUSE_TEST_DATA_PATH");
            if (string.IsNullOrEmpty(output) || System.Environment.GetEnvironmentVariable("COMMON_HOUSE_ENV") != "test")
                throw new InvalidOperationException("Use the disposable verification environment.");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) throw new InvalidOperationException("A graphics device is required.");
            output = Path.Combine(output, "looks");
            Directory.CreateDirectory(output);
            Prepare();
            bool Wanted(string variable, string name)
            {
                var only = System.Environment.GetEnvironmentVariable(variable);
                return string.IsNullOrEmpty(only) || only.Split(',').Contains(name);
            }
            foreach (var look in new[] { "now", "clean", "anime", "lit", "real", "mix" })
            {
                if (!Wanted("COMMON_HOUSE_LOOKS", look)) continue;
                Made.Clear();
                EditorSceneManager.OpenScene(HouseSceneGenerator.HousePath);
                var root = GameObject.Find("House").transform;
                var camera = Camera.main;
                var residents = UnityEngine.Object.FindObjectsByType<HouseResident>(FindObjectsSortMode.None).ToDictionary(item => item.Id, item => item.gameObject);
                var idles = residents.ToDictionary(pair => pair.Key, pair => new SerializedObject(pair.Value.GetComponent<HouseResident>()).FindProperty("standingIdle").stringValue);
                var volume = root.GetComponentsInChildren<Volume>(true).Single(item => item.isGlobal);
                var lighting = root.GetComponentInChildren<RetroLighting>();
                var data = camera.GetComponent<HDAdditionalCameraData>();
                if (look == "now") root.GetComponent<RetroSurfaces>().Apply();
                if (look == "anime" || look == "real") DetailedProps(root);
                if (look == "anime" || look == "real" || look == "mix")
                {
                    foreach (var id in residents.Keys.ToList()) residents[id] = Detailed(id, residents[id]);
                }
                if (look == "clean" || look == "anime")
                {
                    Convert(root, material => Surface(material, look == "anime"));
                    volume.sharedProfile = Painted(look == "anime");
                    if (look == "anime")
                    {
                        lighting.ambient = new Color(0.40f, 0.38f, 0.46f);
                        lighting.fogColor = new Color(0.12f, 0.14f, 0.34f);
                        data.backgroundColorHDR = lighting.fogColor.linear;
                    }
                }
                if (look == "lit" || look == "real" || look == "mix")
                {
                    Convert(root, material => Lit(material, look == "real" || look == "mix" && IsPerson(material)));
                    RealLights(root);
                    volume.sharedProfile = RealAir(look == "real");
                    data.backgroundColorHDR = new Color(0.02f, 0.03f, 0.07f) * 3f;
                }
                lighting.Apply();
                foreach (var (name, eye, target, people) in Views)
                {
                    if (!Wanted("COMMON_HOUSE_VIEWS", name)) continue;
                    Pose(name, people, residents, idles);
                    camera.transform.position = eye;
                    camera.transform.LookAt(target);
                    if (name == "ren") camera.fieldOfView = 46f; else camera.fieldOfView = 62f;
                    Save(camera, look, Path.Combine(output, look + "-" + name + ".png"));
                    Debug.Log("[looks] " + look + " " + name);
                }
                if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
            }
        }

        // ---- Scene ----------------------------------------------------------------------------------

        private static void Pose(string view, string[] people, Dictionary<string, GameObject> residents, Dictionary<string, string> idles)
        {
            foreach (var trace in UnityEngine.Object.FindObjectsByType<HouseTrace>(FindObjectsSortMode.None))
            {
                var before = trace.Condition.StartsWith("!");
                var content = (GameObject)new SerializedObject(trace).FindProperty("content").objectReferenceValue;
                content.SetActive(view == "step" ? before : !before && !trace.Condition.EndsWith("O02"));
            }
            var spots = UnityEngine.Object.FindObjectsByType<HouseSpot>(FindObjectsSortMode.None).ToDictionary(spot => spot.Id);
            if (!AnimationMode.InAnimationMode()) AnimationMode.StartAnimationMode();
            foreach (var resident in residents.Values) resident.SetActive(false);
            var placed = people.Select(entry => entry.Split(' ')).Select(parts => (Id: parts[0], Body: residents[parts[0]], Spot: spots[parts[1]])).ToList();
            AnimationMode.BeginSampling();
            foreach (var (id, body, spot) in placed)
            {
                body.SetActive(true);
                var clip = !string.IsNullOrEmpty(spot.Idle) ? spot.Idle : spot.Seated ? "sitting-idle" : idles[id];
                AnimationMode.SampleAnimationClip(body, AssetDatabase.LoadAllAssetsAtPath(ResidentAnimation.ClipRoot + "/" + clip + ".fbx").OfType<AnimationClip>().First(item => item.name == clip), 1.2f);
            }
            AnimationMode.EndSampling();
            foreach (var (_, body, spot) in placed) body.transform.SetPositionAndRotation(spot.transform.position, spot.transform.rotation);
        }

        /// <summary>The detailed person built from the same recipe, in place of the low-poly one.</summary>
        private static GameObject Detailed(string id, GameObject low)
        {
            var person = (GameObject)PrefabUtility.InstantiatePrefab(CharacterAssets.Prepare("resident-" + id), low.transform.parent);
            low.SetActive(false);
            foreach (var renderer in person.GetComponentsInChildren<SkinnedMeshRenderer>()) renderer.updateWhenOffscreen = true;
            return person;
        }

        /// <summary>Puts the original models back where RetroLook placed decimated ones.</summary>
        private static void DetailedProps(Transform root)
        {
            foreach (var holder in root.GetComponentsInChildren<Transform>(true).Where(item => item.name.StartsWith("Prop: ", StringComparison.Ordinal)).ToList())
            {
                OutpostProps.Place(holder.parent, holder.name.Substring("Prop: ".Length), holder.position, -holder.forward);
                holder.gameObject.SetActive(false);
            }
        }

        private static void Convert(Transform root, Func<Material, Material> change)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterials = renderer.sharedMaterials.Select(material =>
                {
                    if (material == null) return null;
                    if (!Made.TryGetValue(material, out var made)) Made[material] = made = change(material);
                    return made;
                }).ToArray();
        }

        /// <summary>The full-size scanned material that a small retro one was made from, if there is one.</summary>
        private static Material Original(Material material)
        {
            if (material.shader.name == "HDRP/Lit") return material;
            if (!AssetDatabase.GetAssetPath(material).StartsWith(RetroLook.MaterialRoot, StringComparison.Ordinal)) return null;
            return AssetDatabase.LoadAssetAtPath<Material>(OutpostMaterials.MaterialRoot + "/" + material.name + ".mat")
                ?? AssetDatabase.LoadAssetAtPath<Material>(OutpostProps.MaterialRoot + "/" + material.name + ".mat");
        }

        private static string Face(Material material) => Folder + "/Faces/" + material.name + "_512.png";
        private static bool IsPerson(Material material) => AssetDatabase.GetAssetPath(material).Contains("/Characters/") || File.Exists(Face(material));
        private static bool Printed(string name) => name.StartsWith("sign-") || name.StartsWith("Office sign-") || name.Contains("graphic-") || name.Contains("print-") || name.Contains("map-wall") || name.Contains("terminal-screen");

        // ---- Looks that keep the game's own light ----------------------------------------------------

        private static Material Surface(Material source, bool anime)
        {
            var made = new Material(Shader.Find("CommonHouse/Looks/Surface")) { name = source.name };
            var original = Original(source);
            var name = source.name;
            var person = IsPerson(source);
            if (original != null)
            {
                made.SetTexture("_MainTex", original.GetTexture("_BaseColorMap"));
                made.SetTextureScale("_MainTex", original.GetTextureScale("_BaseColorMap"));
                made.SetColor("_Color", original.GetColor("_BaseColor"));
                var clipped = original.GetFloat("_AlphaCutoffEnable") > 0.5f;
                made.SetFloat("_Cutoff", clipped ? original.GetFloat("_AlphaCutoff") : original.GetFloat("_SurfaceType") > 0.5f ? 0.5f : 0f);
                var world = original.GetFloat("_UVBase") > 4.5f;
                made.SetFloat("_WorldUV", world ? 1f : 0f);
                if (world) made.SetFloat("_WorldUVScale", original.GetFloat("_TexWorldScale"));
                made.SetFloat("_Cull", original.GetFloat("_DoubleSidedEnable") > 0.5f ? 0f : 2f);
                if (anime)
                {
                    var lower = name.ToLowerInvariant();
                    var fine = lower.Contains("eye") || lower.Contains("brow") || lower.Contains("lash") || lower.Contains("high-poly");
                    made.SetFloat("_Flatten", name == "Floorboards" || name == "KitchenTiles" ? 4.5f : world ? 12f : fine ? 0f : person ? 4f : 5f);
                }
            }
            else
            {
                var texture = File.Exists(Face(source)) ? AssetDatabase.LoadAssetAtPath<Texture2D>(Face(source)) : source.GetTexture("_MainTex");
                made.SetTexture("_MainTex", texture);
                made.SetColor("_Color", source.GetColor("_Color"));
                made.SetFloat("_WorldUV", source.GetFloat("_WorldUV"));
                made.SetFloat("_WorldUVScale", source.GetFloat("_WorldUVScale"));
                made.SetFloat("_Cull", source.GetFloat("_Cull"));
                // Signs and posters are printed in square letters, so they keep them.
                made.SetFloat("_PixelArt", Printed(name) ? 1f : 0f);
                if (anime && !Printed(name) && texture != null)
                {
                    // These small textures have no mips, so work out their one flat colour here.
                    made.SetColor("_Color", source.GetColor("_Color") * Average((Texture2D)texture));
                    made.SetTexture("_MainTex", null);
                }
            }
            var colour = made.GetColor("_Color");
            if (colour.maxColorComponent > 1.2f && anime)
            {
                // Lamplight behind glass: one warm painted tone.
                made.SetFloat("_Glow", 0.8f);
                made.SetColor("_Color", name.Contains("on-air") ? new Color(1f, 0.22f, 0.16f) : name.Contains("dim") ? new Color(0.72f, 0.56f, 0.44f) : new Color(1f, 0.78f, 0.46f));
            }
            if (name.Contains("terminal-screen") || name.Contains("signal")) made.SetFloat("_Glow", anime ? 1f : 0.6f);
            if (name.EndsWith("fixture") && anime) { made.SetFloat("_Glow", 1f); made.SetColor("_Color", new Color(1f, 0.96f, 0.84f)); }
            if (!anime) return made;
            made.SetFloat("_Cel", 1f);
            made.SetFloat("_Person", person ? 1f : 0f);
            var skin = person && name.Contains("body");
            made.SetFloat("_Saturation", skin ? 1.0f : person ? 1.25f : name == "Floorboards" ? 1.0f : colour.maxColorComponent > 1.2f ? 1f : 1.35f);
            made.SetColor("_ShadowTint", skin ? new Color(0.80f, 0.60f, 0.66f) : person ? new Color(0.55f, 0.50f, 0.74f) : new Color(0.47f, 0.43f, 0.70f));
            return made;
        }

        private static Color Average(Texture2D texture)
        {
            var copy = new Texture2D(2, 2);
            copy.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(texture)));
            var pixels = copy.GetPixels();
            UnityEngine.Object.DestroyImmediate(copy);
            var sum = pixels.Aggregate(Color.clear, (total, pixel) => total + pixel) / pixels.Length;
            return new Color(sum.r, sum.g, sum.b, 1f);
        }

        private static VolumeProfile Painted(bool anime)
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.Add<Exposure>(true).mode.value = ExposureMode.Fixed;
            profile.Add<MotionBlur>(true).intensity.value = 0f;
            profile.Add<Tonemapping>(true).mode.value = TonemappingMode.None;
            profile.Add<ScreenSpaceAmbientOcclusion>(true).intensity.value = 0f;
            profile.Add<ContactShadows>(true).enable.value = false;
            profile.Add<Fog>(true).enabled.value = false;
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 0.9f;
            bloom.intensity.value = anime ? 0.18f : 0f;
            var haze = profile.Add<HazeFilter>(true);
            haze.enabled.value = true;
            haze.haze.value = anime ? 0.25f : 0.2f;
            haze.radius.value = anime ? 5f : 4f;
            haze.lift.value = anime ? 0f : 0.01f;
            haze.saturation.value = anime ? 1.1f : 1f;
            haze.tint.value = anime ? new Color(0.97f, 0.96f, 0.95f) : new Color(1f, 0.97f, 0.92f);
            if (anime) profile.Add<InkLines>(true).width.value = 1.3f;
            return profile;
        }

        // ---- Looks with HDRP's light -----------------------------------------------------------------

        private static Material Lit(Material source, bool real)
        {
            var original = Original(source);
            // The scans and detailed people already are HDRP materials.
            if (real && original != null)
            {
                if (!IsPerson(source) || original.GetFloat("_AlphaCutoffEnable") < 0.5f || source.name.Contains("eye") || source.name.Contains("high-poly")) return original;
                // Hair cards shine like glass when a lamp is close.
                var hair = new Material(original);
                hair.SetFloat("_Smoothness", 0.12f);
                hair.SetFloat("_SpecularOcclusionMode", 0f);
                return hair;
            }
            var made = new Material(Shader.Find("HDRP/Lit")) { name = source.name };
            var name = source.name.Replace("Office ", "");
            var colour = source.GetColor("_Color");
            var glow = colour.maxColorComponent > 1.2f || name.Contains("terminal-screen") || name == "signal" || name == "fixture" ? 1f : 0f;
            var texture = source.GetTexture("_MainTex");
            if (texture != null && !real) texture.filterMode = FilterMode.Point;
            if (texture != null && real) texture.filterMode = Printed(name) ? FilterMode.Point : FilterMode.Trilinear;
            made.SetTexture("_BaseColorMap", texture);
            made.SetTextureScale("_BaseColorMap", source.GetTextureScale("_MainTex"));
            made.SetColor("_BaseColor", glow > 0f ? colour / Mathf.Max(1f, colour.maxColorComponent) : colour);
            if (source.GetFloat("_WorldUV") > 0.5f)
            {
                made.SetFloat("_UVBase", 5f);
                made.SetFloat("_ObjectSpaceUVMapping", 0f);
                made.SetFloat("_TexWorldScale", source.GetFloat("_WorldUVScale"));
            }
            bool Has(params string[] words) => words.Any(word => name.Contains(word));
            var metal = Has("steel", "metal", "aluminium", "rail", "tray", "copper", "latch");
            var glass = Has("glass", "pane", "window", "screen");
            made.SetFloat("_Metallic", metal ? 0.75f : 0f);
            made.SetFloat("_Smoothness", glass ? 0.9f : metal ? 0.52f : Has("cloth", "carpet", "rug", "blanket", "bedding", "linen", "fabric", "washing", "grass", "leaves", "crown", "bark") ? 0.08f : Has("Tiles") ? 0.5f : Has("Floorboards", "locker", "shell") ? 0.42f : 0.25f);
            if (real && Has("masonry", "painted-out", "kerb", "landing", "path"))
            {
                // Bare walls get the relief of the plaster scan.
                var plaster = AssetDatabase.LoadAssetAtPath<Material>(OutpostMaterials.MaterialRoot + "/Plaster.mat");
                foreach (var map in new[] { "_NormalMap", "_MaskMap" }) made.SetTexture(map, plaster.GetTexture(map));
                made.SetTexture("_BaseColorMap", plaster.GetTexture("_BaseColorMap"));
                made.SetColor("_BaseColor", Color.Lerp(colour, Color.white, 0.55f));
                made.SetFloat("_TexWorldScale", plaster.GetFloat("_TexWorldScale"));
                made.SetFloat("_SmoothnessRemapMax", 1f);
                made.SetFloat("_Metallic", 0f);
            }
            if (real && Has("plywood", "tape-box"))
            {
                var boards = AssetDatabase.LoadAssetAtPath<Material>(OutpostMaterials.MaterialRoot + "/Floorboards.mat");
                if (Has("plywood")) foreach (var map in new[] { "_BaseColorMap", "_NormalMap", "_MaskMap" }) made.SetTexture(map, boards.GetTexture(map));
                if (Has("plywood")) made.SetColor("_BaseColor", new Color(1.0f, 0.86f, 0.70f));
            }
            // Low-poly people keep the sharper faces of the "clean" look; the tiny ones break up in close light.
            if (File.Exists(Face(source))) made.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Face(source)));
            var cutoff = source.GetFloat("_Cutoff");
            HDMaterial.SetAlphaClipping(made, cutoff > 0f);
            if (cutoff > 0f) HDMaterial.SetAlphaCutoff(made, cutoff);
            made.SetFloat("_DoubleSidedEnable", source.GetFloat("_Cull") < 0.5f ? 1f : 0f);
            if (glow > 0f)
            {
                made.SetTexture("_EmissiveColorMap", Printed(name) ? texture : null);
                made.SetColor("_EmissiveColor", colour * (name == "signal" ? 14f : name == "fixture" ? 70f : name.Contains("screen") ? 22f : name.Contains("on-air") ? 5f : 6f));
            }
            HDMaterial.ValidateMaterial(made);
            return made;
        }

        private static void RealLights(Transform root)
        {
            foreach (var light in root.GetComponentsInChildren<Light>(true))
            {
                var data = light.GetComponent<HDAdditionalLightData>();
                if (data == null) data = light.gameObject.AddComponent<HDAdditionalLightData>();
                if (light.type == LightType.Directional) { light.intensity = 0.6f; light.color = new Color(0.55f, 0.68f, 1f); }
                // Stood in for light bounced off the table; the ray-marched bounce does that here.
                if (light.name.Contains("Bounce")) { light.enabled = false; continue; }
                // Just under the kitchen lamp's wire cage, which otherwise throws huge arcs across the room.
                if (light.name == "Temporary Room Lamp" && Mathf.Abs(light.transform.position.x) < 1f) light.transform.position = new Vector3(0f, 1.6f, 1.1f);
                data.EnableShadows(true);
                data.SetShadowResolutionOverride(true);
                data.SetShadowResolution(light.type == LightType.Directional ? 2048 : 1024);
                data.shapeRadius = 0.07f;
                data.shadowNearPlane = 0.08f;
                data.affectsVolumetric = true;
                data.volumetricDimmer = 0.5f;
            }
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var name = renderer.name;
                renderer.shadowCastingMode = name.Contains("fluorescent") || (renderer.sharedMaterial != null && (renderer.sharedMaterial.name.Contains("glass") && name.Contains("lamp"))) ? ShadowCastingMode.Off : ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
        }

        private static VolumeProfile RealAir(bool real)
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var exposure = profile.Add<Exposure>(true);
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.value = real ? 3.5f : 3.8f;
            // Light that has bounced more than once, which one ray-marched bounce misses.
            var more = profile.Add<IndirectLightingController>(true);
            more.indirectDiffuseLightingMultiplier.value = real ? 2.2f : 1.7f;
            profile.Add<MotionBlur>(true).intensity.value = 0f;
            var environment = profile.Add<VisualEnvironment>(true);
            environment.skyType.value = (int)SkyType.Gradient;
            environment.skyAmbientMode.value = SkyAmbientMode.Dynamic;
            var sky = profile.Add<GradientSky>(true);
            sky.top.value = new Color(0.30f, 0.36f, 0.55f);
            sky.middle.value = new Color(0.40f, 0.40f, 0.48f);
            sky.bottom.value = new Color(0.34f, 0.28f, 0.24f);
            sky.skyIntensityMode.value = SkyIntensityMode.Exposure;
            sky.exposure.value = 1.3f;
            var bounce = profile.Add<GlobalIllumination>(true);
            bounce.enable.value = true;
            bounce.quality.value = (int)ScalableSettingLevelParameter.Level.High;
            var occlusion = profile.Add<ScreenSpaceAmbientOcclusion>(true);
            occlusion.intensity.value = 1.6f;
            occlusion.radius.value = 1.2f;
            occlusion.directLightingStrength.value = 0.2f;
            profile.Add<ContactShadows>(true).enable.value = false;
            var fog = profile.Add<Fog>(true);
            fog.enabled.value = true;
            fog.meanFreePath.value = real ? 90f : 45f;
            fog.baseHeight.value = 4f;
            fog.enableVolumetricFog.value = true;
            fog.globalLightProbeDimmer.value = 0.4f;
            fog.albedo.value = new Color(0.86f, 0.9f, 1f);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = real ? 0.12f : 0.2f;
            bloom.scatter.value = 0.65f;
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.value = TonemappingMode.ACES;
            // Belongs to the retro looks; the components stay registered, so switch them off here.
            profile.Add<HazeFilter>(true).enabled.value = false;
            profile.Add<ColorDepth>(true).enabled.value = false;
            return profile;
        }

        // ---- Project settings and output -------------------------------------------------------------

        /// <summary>Settings these looks need, in the disposable project.</summary>
        private static void Prepare()
        {
            var asset = (HDRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline;
            var settings = asset.currentPlatformRenderPipelineSettings;
            settings.supportSSGI = true;
            settings.supportSSR = true;
            asset.currentPlatformRenderPipelineSettings = settings;
            var global = new SerializedObject(GraphicsSettings.GetSettingsForRenderPipeline<HDRenderPipeline>());
            var property = global.GetIterator();
            var name = typeof(InkLines).AssemblyQualifiedName;
            while (property.Next(true))
            {
                if (!property.isArray || !property.propertyPath.EndsWith("m_BeforeTAACustomPostProcesses.m_CustomPostProcessTypesAsString", StringComparison.Ordinal)) continue;
                // The list is stored twice, once for older versions of HDRP; fill in both.
                if (Enumerable.Range(0, property.arraySize).Any(i => property.GetArrayElementAtIndex(i).stringValue == name)) continue;
                property.arraySize++;
                property.GetArrayElementAtIndex(property.arraySize - 1).stringValue = name;
            }
            global.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static void Save(Camera camera, string look, string path)
        {
            var now = look == "now";
            // The game's 448 lines, or 1440 for the others; both are saved at 1080 lines.
            int height = now ? 448 : 1440, width = Mathf.RoundToInt(height * 16f / 9f);
            var frame = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Bilinear };
            var target = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
            var pixels = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            var data = camera.GetComponent<HDAdditionalCameraData>();
            data.antialiasing = now ? HDAdditionalCameraData.AntialiasingMode.None : HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            data.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High;
            try
            {
                camera.targetTexture = frame;
                // Anti-aliasing and bounced light settle over several frames.
                for (var i = 0; i < (now ? 2 : 40); i++) camera.Render();
                Graphics.Blit(frame, target);
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                foreach (var item in new[] { frame, target }) { item.Release(); UnityEngine.Object.DestroyImmediate(item); }
                UnityEngine.Object.DestroyImmediate(pixels);
            }
        }
    }
}
