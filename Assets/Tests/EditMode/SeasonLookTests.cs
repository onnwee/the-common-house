using System.Linq;
using CommonHouse.Look;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace CommonHouse.Tests
{
    /// <summary>The season's scenes and Case 01 use the look of decision D-44, with nothing of the retro one left in them.</summary>
    public sealed class SeasonLookTests
    {
        private const string House = "Assets/CommonHouse/Scenes/House.unity";
        private const string Title = "Assets/CommonHouse/Scenes/Title.unity";
        private const string CaseFile = "Assets/CommonHouse/Scenes/OutpostBlockout.unity";

        [TestCase(House)]
        [TestCase(Title)]
        [TestCase(CaseFile)]
        public void SceneIsDrawnWithRealLight(string path)
        {
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var retro = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(item => item.sharedMaterials.Any(material => material == null || material.shader.name == "CommonHouse/Retro"));
            Assert.That(retro.Select(item => item.name), Is.Empty, "These have no material, or a retro one.");
            Assert.That(Object.FindObjectsByType<RetroLighting>(FindObjectsInactive.Include, FindObjectsSortMode.None), Is.Empty);
            var screen = Object.FindObjectsByType<RetroScreen>(FindObjectsSortMode.None).Single();
            Assert.That(screen.lines, Is.EqualTo(1080));
            Assert.That(screen.temporal, Is.True);
            Assert.That(Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(item => item.shadows == LightShadows.None && item.name != "Face light").Select(item => item.name), Is.Empty, "Light from these goes through walls.");
        }

        /// <summary>The light that keeps faces readable must not brighten the wall behind them.</summary>
        [TestCase(House)]
        [TestCase(CaseFile)]
        public void FaceLightReachesOnlyPeople(string path)
        {
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var layers = (uint)GameObject.Find("Face light").GetComponent<HDAdditionalLightData>().lightlayersMask;
            var people = GameObject.Find("Residents").GetComponentsInChildren<Renderer>(true);
            var lit = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(item => (item.renderingLayerMask & layers) != 0);
            Assert.That(people, Is.Not.Empty);
            Assert.That(lit, Is.EquivalentTo(people));
        }

        [TestCase(House)]
        [TestCase(CaseFile)]
        public void SceneHasItsBouncedLight(string path)
        {
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var baked = Object.FindObjectsByType<ProbeVolumePerSceneData>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single().bakingSet;
            Assert.That(baked.HasBakedData(), Is.True);
            Assert.That(baked.sceneGUIDs, Does.Contain(AssetDatabase.AssetPathToGUID(path)));
        }
    }
}
