using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EachOneCoin.Gameplay
{
    public sealed class HazardOutlineRendererFeature : ScriptableRendererFeature
    {
        private OutlinePass pass;
        private Material material;

        public override void Create()
        {
            material = Resources.Load<Material>("HazardOutline");
            pass = new OutlinePass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
            pass.ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var controller = HazardOutlineController.Active;
            if (material == null || controller == null || !controller.HasVisibleHazards ||
                renderingData.cameraData.cameraType != CameraType.Game || renderingData.cameraData.renderType != CameraRenderType.Base) return;
            pass.Setup(controller, material);
            renderer.EnqueuePass(pass);
        }

        private sealed class OutlinePass : ScriptableRenderPass
        {
            private static readonly int MaskId = Shader.PropertyToID("_HazardOutlineMask");
            private static readonly int HorizontalId = Shader.PropertyToID("_HazardOutlineHorizontal");
            private HazardOutlineController controller;
            private Material material;

            public void Setup(HazardOutlineController source, Material outlineMaterial)
            {
                controller = source;
                material = outlineMaterial;
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                if (controller == null || material == null) return;
                var descriptor = renderingData.cameraData.cameraTargetDescriptor;
                descriptor.depthBufferBits = 0;
                descriptor.msaaSamples = 1;
                descriptor.colorFormat = RenderTextureFormat.R8;
                var cmd = CommandBufferPool.Get("Hazard screen-space outline");
                cmd.GetTemporaryRT(MaskId, descriptor, FilterMode.Point);
                cmd.GetTemporaryRT(HorizontalId, descriptor, FilterMode.Point);
                cmd.SetRenderTarget(MaskId);
                cmd.ClearRenderTarget(false, true, Color.clear);
                controller.DrawMask(cmd, material);
                cmd.SetGlobalTexture(MaskId, new RenderTargetIdentifier(MaskId));
                cmd.SetGlobalVector("_HazardOutlineTexelSize", new Vector4(1f / descriptor.width, 1f / descriptor.height, descriptor.width, descriptor.height));
                cmd.Blit(MaskId, HorizontalId, material, 1);
                cmd.SetGlobalTexture(HorizontalId, new RenderTargetIdentifier(HorizontalId));
#pragma warning disable CS0618
                cmd.Blit(HorizontalId, renderingData.cameraData.renderer.cameraColorTarget, material, 2);
#pragma warning restore CS0618
                cmd.ReleaseTemporaryRT(HorizontalId);
                cmd.ReleaseTemporaryRT(MaskId);
                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }
        }
    }
}
