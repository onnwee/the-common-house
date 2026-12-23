using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CommonHouse.Look;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace CommonHouse.Editor
{
    /// <summary>
    /// The game's look (decision D-44): real light on simple rooms, with detailed people in them. It runs
    /// on a scene that RetroLook has already converted, keeps the low-poly models and small sharp-edged
    /// textures, and replaces everything that stood in for light: HDRP materials, lamps with shadows,
    /// bounced light, thin haze, and a full-resolution frame. The lamps and rooms never move, so their
    /// bounced light is worked out here once and stored in light probes; doing it every frame cost more
    /// than everything else together.
    /// </summary>
    public static class RealLook
    {
        public const string Root = "Assets/CommonHouse/Art/RealLight";
        public const string MaterialRoot = Root + "/Materials";
        public const string ProfilePath = Root + "/RealLightVolumeProfile.asset";
        /// <summary>Lines drawn at most; larger screens are filled by HDRP's temporal upscaler.</summary>
        public const int Lines = 1080;
        /// <summary>Unity's "Ignore Raycast" layer, for air that belongs to one part of a place.</summary>
        internal const int AirLayer = 2;

        // Real light shows where decimation broke these, and the player stands right beside them.
        private static readonly string[] DetailedProps =
        {
            "dining_table", "metal_office_desk", "painted_wooden_cabinet", "vintage_radio_transceiver",
            "portable_cassette_player", "pot_enamel_01", "vintage_electric_kettle", "wall_clock", "clipboard", "binder_notebook",
            // The rest of the building, which was never in the retro look.
            "vintage_day_bed", "ArmChair_01", "ClassicNightstand_01",
            "mantel_clock_01", "alarm_clock_01", "tea_set_01", "vintage_suitcase", "worn_metal_rack", "vintage_wooden_drawer_01",
            "SchoolChair_01", "caged_hanging_light", "power_box_01", "utility_box_01", "planter_box_01",
            "potted_plant_01", "potted_plant_02", "watering_can_metal_01", "wooden_bucket_01", "plastic_crate_01", "Television_01", "boombox",
            "desk_lamp_arm_01", "garden_gloves_01", "metal_toolbox", "round_wooden_table_01", "rubber_boots",
        };

        /// <summary>Turns on what this look needs in the HDRP asset.</summary>
        public static void Configure()
        {
            var asset = (HDRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline;
            var settings = asset.currentPlatformRenderPipelineSettings;
            settings.lightProbeSystem = RenderPipelineSettings.LightProbeSystem.AdaptiveProbeVolumes;
            settings.supportLightLayers = true;
            settings.hdShadowInitParams.cachedPunctualLightShadowAtlas = 4096;
            asset.currentPlatformRenderPipelineSettings = settings;
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Puts the original models back for a few props. Run it before anything measures the furniture.</summary>
        public static void RestoreProps(Transform root)
        {
            foreach (var holder in root.GetComponentsInChildren<Transform>(true).Where(item => DetailedProps.Any(prop => item.name == "Prop: " + prop)).ToList())
            {
                var restored = OutpostProps.Place(holder.parent, holder.name.Substring("Prop: ".Length), holder.position, -holder.forward);
                restored.transform.localScale = holder.localScale;
                UnityEngine.Object.DestroyImmediate(holder.gameObject);
            }
        }

        public static void Apply(Transform root, Camera camera)
        {
            Directory.CreateDirectory(MaterialRoot);
            UnityEngine.Object.DestroyImmediate(root.GetComponentInChildren<RetroLighting>().gameObject);
            var made = new Dictionary<Material, Material>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(material => Lit(material, made)).ToArray();
                // A lamp's own glass and tube would only shade the light inside them.
                var bulb = renderer.name.Contains("fluorescent") || renderer.name.Contains("industrial_lamp");
                // Nor do teeth, eyes and lashes need shadows of their own.
                var inner = new[] { ".teeth", ".tongue", ".eye", ".high-poly" }.Any(renderer.name.Contains);
                renderer.shadowCastingMode = bulb || inner ? ShadowCastingMode.Off : ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true).Where(item => Still(item.transform))) renderer.renderingLayerMask |= StillThings;
            Lamps(root);
            FaceLight(root, camera);
            root.GetComponentsInChildren<Volume>(true).Single(item => item.isGlobal).sharedProfile = Profile();

            var data = camera.GetComponent<HDAdditionalCameraData>();
            data.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            data.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            data.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High;
            data.backgroundColorHDR = new Color(0.06f, 0.09f, 0.21f);
            data.volumeLayerMask |= 1 << AirLayer;
            var screen = camera.GetComponent<RetroScreen>();
            screen.lines = Lines;
            screen.temporal = true;
            AssetDatabase.SaveAssets();
        }

        // ---- Materials ------------------------------------------------------------------------------

        /// <summary>Signs, posters and screens, drawn in square letters or in full.</summary>
        private static bool Printed(string name) => new[] { "sign-", "graphic-", "print-", "map-wall", "terminal-screen" }.Any(name.Contains);

        private static Material Lit(Material source, Dictionary<Material, Material> made)
        {
            // People and glass that HDRP already lights stay as they are.
            if (source == null || source.shader.name != "CommonHouse/Retro") return source;
            if (made.TryGetValue(source, out var existing)) return existing;
            var name = source.name.Replace("Office ", "");
            // Several kits have a "steel", so each keeps its own folder: Art/<kit>/Materials/<file>.mat.
            var parts = AssetDatabase.GetAssetPath(source).Split('/');
            if (parts.Length < 3) throw new InvalidOperationException("Not a saved material: " + source.name);
            var folder = MaterialRoot + "/" + parts[parts.Length - 3];
            var file = Path.GetFileNameWithoutExtension(parts[parts.Length - 1]);
            var path = folder + "/" + file + ".mat";
            Directory.CreateDirectory(folder);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("HDRP/Lit")) { name = file };
                AssetDatabase.CreateAsset(material, path);
            }
            bool Has(params string[] words) => words.Any(name.Contains);

            var texture = source.GetTexture("_MainTex");
            if (texture != null) Filter(texture);
            material.SetTexture("_BaseColorMap", texture);
            material.SetTextureScale("_BaseColorMap", source.GetTextureScale("_MainTex"));
            var world = source.GetFloat("_WorldUV") > 0.5f;
            material.SetFloat("_UVBase", world ? 5f : 0f);
            material.SetFloat("_TexWorldScale", world ? source.GetFloat("_WorldUVScale") : 1f);

            var metal = Has("steel", "metal", "aluminium", "rail", "tray", "copper", "latch");
            // Dark window glass is drawn as a plain surface. Polished, it would show lamps as floating white balls.
            var glass = Has("screen");
            var soft = Has("cloth", "carpet", "rug", "blanket", "bedding", "linen", "fabric", "washing", "grass", "leaves", "crown", "bark");
            material.SetFloat("_Metallic", metal ? 0.75f : 0f);
            material.SetFloat("_Smoothness", glass ? 0.8f : metal ? 0.52f : soft ? 0.08f : Has("Tiles") ? 0.5f : Has("Floorboards", "locker", "shell") ? 0.42f : 0.25f);

            // The retro shader drew anything brighter than white as if it shone; here those surfaces do.
            var colour = source.GetColor("_Color");
            var brightest = colour.maxColorComponent;
            // Bright only to look like daylight, on walls that nobody in Case 01 can see.
            var facade = name.StartsWith("exterior-");
            var shines = brightest > 1.2f && !facade || Has("terminal-screen") || name == "signal" || name == "fixture";
            material.SetColor("_BaseColor", shines || facade ? colour / Mathf.Max(1f, brightest) : colour);
            material.SetTexture("_EmissiveColorMap", shines && Printed(name) ? texture : null);
            var strength = name == "signal" ? 14f : name == "fixture" ? 70f : Has("screen") ? 22f : name == "on-air" ? 2f : 5f;
            // Lamplight seen through a window keeps its warmth only if its colour is stronger than white's.
            var glow = Has("window", "pane") ? new Color(colour.r, colour.g * 0.86f, colour.b * 0.62f) : colour;
            material.SetColor("_EmissiveColor", shines ? glow * strength : Color.black);
            material.globalIlluminationFlags = shines ? MaterialGlobalIlluminationFlags.BakedEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;

            var cutoff = source.GetFloat("_Cutoff");
            HDMaterial.SetAlphaClipping(material, cutoff > 0f);
            if (cutoff > 0f) HDMaterial.SetAlphaCutoff(material, cutoff);
            material.SetFloat("_DoubleSidedEnable", source.GetFloat("_Cull") < 0.5f ? 1f : 0f);
            HDMaterial.ValidateMaterial(material);
            EditorUtility.SetDirty(material);
            return made[source] = material;
        }

        /// <summary>The same cloth in another colour.</summary>
        internal static Material Dyed(Material source, string name, Color colour)
        {
            var path = MaterialRoot + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) AssetDatabase.CreateAsset(material = new Material(source), path);
            material.SetColor("_BaseColor", colour);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Glass to look through. It takes no part in the retro conversion, which only knows solid surfaces.</summary>
        internal static Material ClearGlass(Color tint)
        {
            var name = "ClearGlass-" + ColorUtility.ToHtmlStringRGBA(tint);
            var path = MaterialRoot + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("HDRP/Lit")) { name = name };
            HDMaterial.SetSurfaceType(material, true);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.72f);
            material.SetFloat("_EnableBlendModePreserveSpecularLighting", 0f);
            HDMaterial.ValidateMaterial(material);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Dark glass seen from outside by day, which shows the sky.</summary>
        internal static Material Mirror(Color tint)
        {
            var path = MaterialRoot + "/Mirror.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("HDRP/Lit")) { name = "Mirror" };
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Metallic", 1f);
            material.SetFloat("_Smoothness", 0.94f);
            HDMaterial.ValidateMaterial(material);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Small textures keep their square edges; pictures are smoothed. The retro shader ignores this setting.</summary>
        private static void Filter(Texture texture)
        {
            if (!(AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) is TextureImporter importer)) return;
            var wanted = texture.width > 256 ? FilterMode.Trilinear : FilterMode.Point;
            if (importer.filterMode == wanted) return;
            importer.filterMode = wanted;
            importer.SaveAndReimport();
        }

        // ---- Light ----------------------------------------------------------------------------------

        private static void Lamps(Transform root)
        {
            foreach (var light in root.GetComponentsInChildren<Light>(true))
            {
                // Stood in for light bounced off the table, which this look works out.
                if (light.name.Contains("Bounce")) { UnityEngine.Object.DestroyImmediate(light.gameObject); continue; }
                var data = light.GetComponent<HDAdditionalLightData>();
                if (light.type == LightType.Directional)
                {
                    // Moonlight, for the street and the front of the house.
                    light.intensity = 3f;
                    light.color = new Color(0.55f, 0.68f, 1f);
                }
                else
                {
                    // Skin turns orange under lamps as warm as the retro look needed.
                    light.color = Color.Lerp(light.color, Color.white, 0.4f);
                    // Lamps near a wall or table burn it out at the strength the retro look needed.
                    if (light.name != "Temporary Room Lamp" && light.name.EndsWith("lamp", StringComparison.OrdinalIgnoreCase) && light.name != "Street lamp") light.intensity *= 0.55f;
                    if (light.name == "Street lamp") light.intensity *= 2.5f;
                    if (light.name == "Porch light") { light.intensity *= 0.45f; light.transform.position += Vector3.down * 0.5f; }
                    if (light.name == "Temporary Room Lamp" && Mathf.Abs(light.transform.position.x) < 1f)
                    {
                        // Inside the lamp that hangs over the kitchen table.
                        light.transform.position = new Vector3(0f, 1.8f, 1.1f);
                        light.intensity *= 0.33f;
                    }
                }
                var small = light.name.EndsWith("lamp", StringComparison.Ordinal) || light.name == "Porch light";
                Shade(data, true, !small);
                if (light.type == LightType.Directional) data.SetShadowResolution(2048);
                if (light.name == "Porch light") data.lightlayersMask |= (UnityEngine.Rendering.HighDefinition.RenderingLayerMask)People;
            }
        }

        /// <summary>
        /// Sets how a lamp throws shadows. Fifteen lamps drawing the house again each frame is too slow, so most
        /// keep one picture of what stands still around them, and people cast shadows only from those that move.
        /// </summary>
        internal static void Shade(HDAdditionalLightData data, bool shadows, bool moving)
        {
            data.EnableShadows(shadows);
            data.shapeRadius = 0.07f;
            data.affectsVolumetric = true;
            data.volumetricDimmer = 0.35f;
            if (shadows)
            {
                data.SetShadowResolutionOverride(true);
                data.SetShadowResolution(512);
                data.shadowNearPlane = 0.08f;
            }
            // The still lamps' shadows leave people out, so their light would come through a head and out at the mouth.
            if (moving) data.lightlayersMask |= (UnityEngine.Rendering.HighDefinition.RenderingLayerMask)People;
            else if (shadows)
            {
                data.shadowUpdateMode = ShadowUpdateMode.OnEnable;
                data.linkShadowLayers = false;
                data.SetShadowLightLayer((UnityEngine.Rendering.HighDefinition.RenderingLayerMask)StillThings);
            }
        }

        /// <summary>
        /// A weak light beside the player's head that reaches only people. Somebody with a lamp behind them
        /// would otherwise talk to the player with a black face.
        /// </summary>
        private static void FaceLight(Transform root, Camera camera)
        {
            var residents = root.Find("Residents");
            if (residents == null) return;
            foreach (var renderer in residents.GetComponentsInChildren<Renderer>(true)) renderer.renderingLayerMask = People;
            var light = new GameObject("Face light").AddComponent<Light>();
            light.transform.SetParent(camera.transform, false);
            light.transform.localPosition = new Vector3(0.35f, 0.25f, 0f);
            light.type = LightType.Point;
            var data = light.gameObject.AddComponent<HDAdditionalLightData>();
            light.lightUnit = LightUnit.Lumen;
            light.intensity = 130f;
            light.range = 4f;
            light.color = new Color(1f, 0.95f, 0.88f);
            data.lightlayersMask = (UnityEngine.Rendering.HighDefinition.RenderingLayerMask)People;
            data.affectsVolumetric = false;
        }

        /// <summary>Rendering layers: whatever never moves or appears later, and the residents.</summary>
        internal const uint StillThings = 2, People = 4;

        private static bool Still(Transform item)
        {
            for (; item != null; item = item.parent)
                if (item.name == "Residents" || item.name == "Traces" || item.name.StartsWith("Front door ") && item.childCount > 0) return false;
            return true;
        }

        /// <summary>
        /// Works out how the lamps' light bounces around the rooms and stores it in light probes beside the
        /// scene, which must be open and saved. The front of the house and the street use the sky's light.
        /// Each scene keeps its own files, which start with <paramref name="name"/>.
        /// </summary>
        public static void Bake(Transform root, string name)
        {
            var scene = root.gameObject.scene;
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>().Where(item => Still(item.transform)))
            {
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.ContributeGI);
                renderer.receiveGI = ReceiveGI.LightProbes;
            }
            foreach (var light in root.GetComponentsInChildren<Light>().Where(item => item.name != "Face light" && Still(item.transform))) light.lightmapBakeType = LightmapBakeType.Mixed;

            Bounced(root, new Vector3(0f, 1.5f, -6f), new Vector3(28f, 3f, 20f));

            var settings = Kept<LightingSettings>(Root + "/" + name + "Lighting.lighting");
            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            settings.maxBounces = 4;
            // With Unity's usual 4, single probes caught a stray bright ray and left orange spots on the walls.
            settings.lightProbeSampleCountMultiplier = 32f;
            // Unity describes each object's colour in a texture of this many dots a metre, and there are a thousand objects.
            settings.lightmapResolution = 1f;
            settings.indirectResolution = 0.1f;
            EditorUtility.SetDirty(settings);
            Lightmapping.lightingSettings = settings;

            var set = Kept<ProbeVolumeBakingSet>(Root + "/" + name + "Probes.asset");
            // Unity fills in a new set only when its own window makes one.
            if (set.sceneGUIDs.Count == 0) typeof(ProbeVolumeBakingSet).GetMethod("SetDefaults", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(set, null);
            set.TryAddScene(AssetDatabase.AssetPathToGUID(scene.path));
            set.minDistanceBetweenProbes = 0.5f;
            set.simplificationLevels = 2;
            EditorUtility.SetDirty(set);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            // The render pipeline, which holds the probes, starts with the first picture.
            var camera = root.GetComponentInChildren<Camera>();
            camera.targetTexture = RenderTexture.GetTemporary(64, 64, 24);
            camera.Render();
            RenderTexture.ReleaseTemporary(camera.targetTexture);
            camera.targetTexture = null;
            // Only the probes: baking everything needs an OpenCL driver. UNIFIED_BAKER in the player settings
            // makes Unity use the graphics card directly. The Editor's own loop would move this forward.
            if (AdaptiveProbeVolumes.BakeAsync()) while (AdaptiveProbeVolumes.isRunning) EditorApplication.update();
            if (!set.HasBakedData()) throw new InvalidOperationException("The bounced light could not be worked out.");
            // Unity always uses this name, so the next scene would replace this one's file.
            var data = Root + "/" + name + "LightingData.asset";
            AssetDatabase.DeleteAsset(data);
            var error = AssetDatabase.MoveAsset(Root + "/LightingData-0.asset", data);
            if (error.Length > 0) throw new InvalidOperationException(error);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Marks a room whose bounced light is worked out by <see cref="Bake"/>.</summary>
        internal static void Bounced(Transform parent, Vector3 middle, Vector3 size)
        {
            var probes = new GameObject("Bounced light").AddComponent<ProbeVolume>();
            probes.transform.SetParent(parent, false);
            probes.transform.localPosition = middle;
            probes.mode = ProbeVolume.Mode.Local;
            probes.size = size;
            probes.fillEmptySpaces = true;
            // The rooms are small enough for an even grid.
            probes.overridesSubdivLevels = true;
            probes.lowestSubdivLevelOverride = probes.highestSubdivLevelOverride = 0;
        }

        private static T Kept<T>(string path) where T : UnityEngine.Object, new()
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = typeof(ScriptableObject).IsAssignableFrom(typeof(T)) ? (T)(UnityEngine.Object)ScriptableObject.CreateInstance(typeof(T)) : new T();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>Changes only what is named in one part of a profile.</summary>
        internal static void Override<T>(VolumeProfile profile, Action<T> settings) where T : VolumeComponent
            => settings(profile.TryGet<T>(out var part) ? part : profile.Add<T>(false));

        /// <summary>A profile for one place, kept beside the house's own.</summary>
        internal static VolumeProfile Profile(string name, Action<VolumeProfile> settings) => Saved(Root + "/" + name + ".asset", settings);

        private static VolumeProfile Profile() => Saved(ProfilePath, HouseAir);

        private static VolumeProfile Saved(string path, Action<VolumeProfile> settings)
        {
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            settings(profile);
            foreach (var component in profile.components)
            {
                component.name = component.GetType().Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static void HouseAir(VolumeProfile profile)
        {
            var exposure = profile.Add<Exposure>(true);
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.value = 3.8f;
            profile.Add<MotionBlur>(true).intensity.value = 0f;
            var environment = profile.Add<VisualEnvironment>(true);
            environment.skyType.value = (int)SkyType.Gradient;
            environment.skyAmbientMode.value = SkyAmbientMode.Dynamic;
            var sky = profile.Add<GradientSky>(true);
            sky.top.value = new Color(0.24f, 0.31f, 0.58f);
            sky.middle.value = new Color(0.34f, 0.37f, 0.53f);
            sky.bottom.value = new Color(0.34f, 0.30f, 0.29f);
            sky.skyIntensityMode.value = SkyIntensityMode.Exposure;
            sky.exposure.value = 1.3f;
            profile.Add<IndirectLightingController>(true).indirectDiffuseLightingMultiplier.value = 2.5f;
            var occlusion = profile.Add<ScreenSpaceAmbientOcclusion>(true);
            occlusion.intensity.value = 1.6f;
            occlusion.radius.value = 1.2f;
            occlusion.directLightingStrength.value = 0.2f;
            profile.Add<ContactShadows>(true).enable.value = false;
            // Only the moon uses these, and it only reaches the street.
            var moon = profile.Add<HDShadowSettings>(true);
            moon.maxShadowDistance.value = 45f;
            moon.cascadeShadowSplitCount.value = 1;
            var fog = profile.Add<Fog>(true);
            fog.enabled.value = true;
            fog.meanFreePath.value = 70f;
            fog.baseHeight.value = 4f;
            fog.enableVolumetricFog.value = true;
            fog.globalLightProbeDimmer.value = 0.25f;
            fog.albedo.value = new Color(0.86f, 0.9f, 1f);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = 0.2f;
            bloom.scatter.value = 0.65f;
            // The film-like curve turns skin orange under these lamps, so its contrast is added on its own.
            profile.Add<Tonemapping>(true).mode.value = TonemappingMode.Neutral;
            var colours = profile.Add<ColorAdjustments>(true);
            colours.contrast.value = 18f;
        }
    }
}
