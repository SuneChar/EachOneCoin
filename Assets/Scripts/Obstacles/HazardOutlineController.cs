using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EachOneCoin.Gameplay
{
    // One updater for the arena; only nearby hazard meshes submit an extra draw.
    public sealed class HazardOutlineController : MonoBehaviour
    {
        private const float Radius = 5f; // ArenaGridView uses one world unit per cell.
        private const float RefreshInterval = 0.05f;
        private static readonly int HazardOpacity = Shader.PropertyToID("_HazardOpacity");
        public static HazardOutlineController Active { get; private set; }
        public bool HasVisibleHazards { get; private set; }
        private readonly List<Hazard> hazards = new List<Hazard>();
        private MatchCoordinator match;
        private Material material;
        private float nextRefresh;

        private sealed class Hazard
        {
            public Transform owner;
            public MeshFilter[] meshes;
            public MeshRenderer[] renderers;
            public float opacity;
        }

        public void Initialize(MatchCoordinator coordinator)
        {
            match = coordinator;
            Active = this;
            material = Resources.Load<Material>("HazardOutline");
            if (material == null) { Debug.LogWarning("Hazard outline material is missing.", this); enabled = false; return; }
            var owners = new HashSet<Transform>();
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var obstacle in root.GetComponentsInChildren<LethalObstacle>(true)) owners.Add(obstacle.transform);
                foreach (var trap in root.GetComponentsInChildren<TimedSpikeTrap>(true)) owners.Add(trap.transform);
                foreach (var contact in root.GetComponentsInChildren<LethalContact>(true))
                {
                    var trap = contact.GetComponentInParent<TimedSpikeTrap>();
                    var obstacle = contact.GetComponentInParent<LethalObstacle>();
                    owners.Add(trap != null ? trap.transform : obstacle != null ? obstacle.transform : contact.transform);
                }
            }
            foreach (var owner in owners)
            {
                var filters = owner.GetComponentsInChildren<MeshFilter>(true);
                var selected = new List<MeshFilter>();
                var renderers = new List<MeshRenderer>();
                foreach (var filter in filters)
                {
                    var renderer = filter.GetComponent<MeshRenderer>();
                    if (renderer == null || filter.sharedMesh == null) continue;
                    selected.Add(filter);
                    renderers.Add(renderer);
                }
                if (selected.Count != 0) hazards.Add(new Hazard { owner = owner, meshes = selected.ToArray(), renderers = renderers.ToArray() });
            }
        }

        public static float OpacityForSquaredDistance(float squaredDistance, float radius)
        {
            if (radius <= 0f || squaredDistance >= radius * radius) return 0f;
            float proximity = 1f - Mathf.Sqrt(Mathf.Max(0f, squaredDistance)) / radius;
            // At 4 of 5 cells this matches the old curve's opacity at 2 cells.
            return Mathf.Log(1f + 808.07264f * proximity) / 6.6958887f; // ln(809.07264)
        }

        private void LateUpdate()
        {
            if (match == null || material == null || match.Characters == null) return;
            int slot = match.CurrentViewSlot;
            if (slot < 0 || slot >= match.Characters.Length || match.Characters[slot] == null) return;
            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + RefreshInterval;
                Vector3 position = match.Characters[slot].transform.position;
                HasVisibleHazards = false;
                foreach (var hazard in hazards)
                {
                    if (hazard.owner == null || !hazard.owner.gameObject.activeInHierarchy) { hazard.opacity = 0f; continue; }
                    hazard.opacity = OpacityForSquaredDistance((hazard.owner.position - position).sqrMagnitude, Radius);
                    HasVisibleHazards |= hazard.opacity > 0f;
                }
            }
        }

        public void DrawMask(CommandBuffer commands, Material maskMaterial)
        {
            foreach (var hazard in hazards)
            {
                if (hazard.opacity <= 0f || hazard.owner == null || !hazard.owner.gameObject.activeInHierarchy) continue;
                commands.SetGlobalFloat(HazardOpacity, hazard.opacity);
                for (int i = 0; i < hazard.meshes.Length; i++)
                {
                    var filter = hazard.meshes[i];
                    var renderer = hazard.renderers[i];
                    if (filter == null || renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                    var mesh = filter.sharedMesh;
                    if (mesh == null) continue;
                    for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                        commands.DrawRenderer(renderer, maskMaterial, submesh, 0);
                }
            }
        }

        private void OnDestroy()
        {
            if (Active == this) Active = null;
        }
    }
}
