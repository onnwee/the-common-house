using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CommonHouse.Editor
{
    /// <summary>
    /// The pictures the season shows: tools/season/draw_images.py draws them, and this class renders the
    /// frames of Jo's three camera clips for it from the Motion Detected source set.
    /// </summary>
    public static class SeasonImages
    {
        public const string Root = "Assets/CommonHouse/House/Resources/Images";
        private const int Frames = 48;
        private const float Rate = 6f;
        private static Transform man, hinge, lid, lever;
        private static Animator animator;

        /// <summary>Pictures are shown at their own size, so they are not resampled to powers of two.</summary>
        public static void Import()
        {
            foreach (var path in Directory.GetFiles(Root, "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = path.EndsWith("map.png");
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }

        /// <summary>Writes numbered frames below COMMON_HOUSE_TEST_DATA_PATH/clip-frames.</summary>
        public static void RenderClips()
        {
            var output = System.Environment.GetEnvironmentVariable("COMMON_HOUSE_TEST_DATA_PATH");
            if (string.IsNullOrEmpty(output)) throw new InvalidOperationException("Use the disposable verification environment.");
            output = Path.Combine(output, "clip-frames");
            Directory.CreateDirectory(output);
            EditorSceneManager.OpenScene(MotionDetectedSourceSet.ScenePath);
            var camera = GameObject.Find("NetworkCamera").GetComponent<Camera>();
            var all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            hinge = all.Single(item => item.name == "Door hinge" && item.root.gameObject.activeInHierarchy && item.gameObject.activeInHierarchy);
            lever = hinge.Find("Lever handle");
            lid = all.Single(item => item.name == "Lid pivot");
            var model = RetroLook.RetroCharacter("figure-son", Shader.Find("CommonHouse/Retro")) ?? throw new InvalidOperationException("Missing figure-son.");
            man = ((GameObject)PrefabUtility.InstantiatePrefab(model)).transform;
            animator = man.GetComponent<Animator>();
            // The burned hole in his left sleeve.
            var forearm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            var hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var hole = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            hole.SetParent(forearm, true);
            hole.position = Vector3.Lerp(forearm.position, hand.position, 0.45f) + Vector3.up * 0.035f;
            hole.localScale = Vector3.one * (0.075f / forearm.lossyScale.x);
            hole.GetComponent<Renderer>().sharedMaterial = OfficeAssetKit.Surface("steel", OfficeAssetKit.Ink);
            // Something pale, for one second, too near the lens to be anybody.
            var pale = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            pale.localScale = new Vector3(0.34f, 0.16f, 0.12f);
            pale.GetComponent<Renderer>().sharedMaterial = OfficeAssetKit.Surface("terminal-label", OfficeAssetKit.Bone);

            // The camera sees no riser faces from up there, so the stair needs a lamp and lighter nosings to read as one.
            foreach (var nosing in all.Where(item => item.name.StartsWith("Worn nosing", StringComparison.Ordinal))) nosing.GetComponent<Renderer>().sharedMaterial = pale.GetComponent<Renderer>().sharedMaterial;
            var lamp = new GameObject("Door lamp").AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.transform.position = new Vector3(0.7f, 0.95f, 2.3f);
            lamp.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            lamp.lightUnit = UnityEngine.Rendering.LightUnit.Lumen;
            lamp.intensity = 1300f;
            lamp.range = 5f;
            lamp.color = new Color(1f, 0.88f, 0.70f);
            var lighting = UnityEngine.Object.FindFirstObjectByType<CommonHouse.Look.RetroLighting>();
            lighting.ambient = new Color(0.24f, 0.27f, 0.30f);
            lighting.Apply();

            AnimationMode.StartAnimationMode();
            var view = camera.transform;
            for (var frame = 0; frame < Frames; frame++)
            {
                var time = frame / Rate;
                // V01: rain on an empty stair, a bin lid that scrapes, and an edge of something at the end.
                man.gameObject.SetActive(false);
                Door(0f, 0f);
                lid.localRotation = Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(time * 5.2f)) * (time > 2.2f && time < 4.2f ? 9f : 0f), 0f, 0f);
                pale.gameObject.SetActive(time >= 6.8f);
                pale.position = view.position + view.forward * 0.9f + view.up * 0.62f + view.right * Mathf.Lerp(-0.35f, 0.5f, (time - 6.8f) / 1.2f);
                Shoot(camera, output, "md-v01", frame);
                pale.gameObject.SetActive(false);
                lid.localRotation = Quaternion.identity;

                // V02: he comes down with a hand on the rail, stops, and looks up. V03 begins where V02's last second does.
                man.gameObject.SetActive(true);
                Man(time);
                Shoot(camera, output, "md-v02", frame);
                Man(time + 7f);
                Shoot(camera, output, "md-v03", frame);
            }
            AnimationMode.StopAnimationMode();
            Debug.Log("[house] rendered clip frames to " + output);
        }

        /// <summary>One continuous event, fifteen seconds long.</summary>
        private static void Man(float time)
        {
            const float down = 3.6f, turned = 4.6f, back = 8.4f, reached = 9.6f, pressed = 10.4f, opened = 11.8f, gone = 14.2f;
            var descent = Mathf.Clamp01(time / down);
            var leaving = Mathf.Clamp01((time - opened) / (gone - opened));
            var z = Mathf.Lerp(-0.55f, 2.28f, descent);
            z = Mathf.Lerp(z, 2.42f, Mathf.InverseLerp(back, reached, time));
            z = Mathf.Lerp(z, 3.9f, leaving);
            var x = Mathf.Lerp(Mathf.Lerp(-0.22f, -0.05f, descent), 0.02f, leaving);
            var y = Mathf.Max(-1.2f, Mathf.Min(0f, -0.2f * Mathf.Floor(Mathf.Max(0f, z + 0.3f) / 0.3f) - 0.0f));
            // Ease between treads, which are a fifth of a metre apart.
            var ramp = -Mathf.Clamp(z / 0.3f, 0f, 6f) * 0.2f;
            y = time < down ? Mathf.Clamp(Mathf.Lerp(y, ramp, 0.75f), -1.2f, 0f) : -1.2f;
            var heading = Mathf.LerpAngle(0f, 205f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(down, turned, time)));
            heading = Mathf.LerpAngle(heading, 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(back, reached, time)));
            var walking = time < down || time > opened;
            Pose(walking ? "walking" : "neutral-idle", time);
            man.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, heading, 0f));
            var press = Mathf.InverseLerp(pressed - 0.4f, pressed, time) * (1f - Mathf.InverseLerp(opened, opened + 0.5f, time));
            Door(Mathf.SmoothStep(0f, 78f, Mathf.InverseLerp(pressed, opened, time)), press * 32f);
            if (time < down + 0.3f)
            {
                var rail = Mathf.Clamp(z + 0.32f, -0.1f, 1.7f);
                Reach(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, new Vector3(-0.69f, 0.84f - (rail + 0.1f) * 1.18f / 1.8f, rail));
            }
            if (time > turned && time < back) Look(new Vector3(-1.15f, 1.8f, -0.85f), 1f);
            if (time > reached - 0.3f && time < opened + 0.5f) Reach(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, lever.position + Vector3.back * 0.03f);
        }

        private static void Door(float open, float press)
        {
            hinge.localRotation = Quaternion.Euler(0f, -open, 0f);
            lever.localRotation = Quaternion.Euler(0f, 0f, press);
        }

        private static void Pose(string name, float time)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(ResidentAnimation.ClipRoot + "/" + name + ".fbx").OfType<AnimationClip>().First(item => item.name == name);
            AnimationMode.BeginSampling();
            AnimationMode.SampleAnimationClip(man.gameObject, clip, time % clip.length);
            AnimationMode.EndSampling();
        }

        private static void Look(Vector3 point, float weight)
        {
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var turn = Quaternion.FromToRotation(man.forward, (point - head.position).normalized);
            head.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight * 0.8f) * head.rotation;
        }

        /// <summary>Bends an arm so that the hand meets a point, or gets as near as the arm allows.</summary>
        private static void Reach(HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones end, Vector3 point)
        {
            Transform a = animator.GetBoneTransform(upper), b = animator.GetBoneTransform(lower), c = animator.GetBoneTransform(end);
            float first = Vector3.Distance(a.position, b.position), second = Vector3.Distance(b.position, c.position);
            var reach = Mathf.Clamp(Vector3.Distance(a.position, point), 0.05f, first + second - 0.01f);
            var direction = (point - a.position).normalized;
            var along = (first * first - second * second + reach * reach) / (2f * reach);
            var bend = Vector3.ProjectOnPlane(Vector3.down - man.forward * 0.6f, direction).normalized;
            var elbow = a.position + direction * along + bend * Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
            a.rotation = Quaternion.FromToRotation(b.position - a.position, elbow - a.position) * a.rotation;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, a.position + direction * reach - b.position) * b.rotation;
        }

        private static void Shoot(Camera camera, string output, string clip, int frame)
        {
            var target = RenderTexture.GetTemporary(512, 384, 24, RenderTextureFormat.ARGB32);
            var pixels = new Texture2D(512, 384, TextureFormat.RGB24, false);
            camera.targetTexture = target;
            // HDRP applies exposure from the previous frame; the first render only primes it.
            if (frame == 0) camera.Render();
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, 512, 384), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(output, clip + "-" + frame.ToString("00") + ".png"), pixels.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.DestroyImmediate(pixels);
        }
    }
}
