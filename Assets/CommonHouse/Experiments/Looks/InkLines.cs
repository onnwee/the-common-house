using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace CommonHouse.Experiments.Looks
{
    /// <summary>Draws ink lines where the depth buffer shows an outline or a crease, and tints corners. For the anime look.</summary>
    [Serializable, VolumeComponentMenu("Post-processing/Custom/Ink Lines")]
    public sealed class InkLines : CustomPostProcessVolumeComponent, IPostProcessComponent
    {
        [Tooltip("Half the line's width in pixels of a 1080-line screen.")]
        public ClampedFloatParameter width = new ClampedFloatParameter(0f, 0f, 6f);
        public ColorParameter ink = new ColorParameter(new Color(0.07f, 0.05f, 0.10f, 0.92f));
        public ClampedFloatParameter occlusion = new ClampedFloatParameter(0.7f, 0f, 1f);
        public ColorParameter occlusionTint = new ColorParameter(new Color(0.45f, 0.40f, 0.62f));

        private Material material;

        public bool IsActive() => material != null && width.value > 0f;

        // Before anti-aliasing, so that the lines are smoothed with everything else.
        public override CustomPostProcessInjectionPoint injectionPoint => CustomPostProcessInjectionPoint.BeforeTAA;

        public override void Setup()
        {
            var shader = Shader.Find("Hidden/CommonHouse/InkLines");
            if (shader != null) material = new Material(shader);
            else Debug.LogError("Missing shader InkLines");
        }

        public override void Render(CommandBuffer cmd, HDCamera camera, RTHandle source, RTHandle destination)
        {
            if (material == null) return;
            material.SetFloat("_Width", width.value);
            material.SetFloat("_Occlusion", occlusion.value);
            material.SetColor("_Ink", ink.value);
            material.SetColor("_OcclusionTint", occlusionTint.value);
            material.SetTexture("_MainTex", source);
            HDUtils.DrawFullScreen(cmd, material, destination, shaderPassId: 0);
        }

        public override void Cleanup() => CoreUtils.Destroy(material);
    }
}
