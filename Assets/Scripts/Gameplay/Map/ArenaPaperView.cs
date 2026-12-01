using System.Collections.Generic;
using UnityEngine;
using MeshStyle = EachOneCoin.Gameplay.ArenaPaperAppearance.MeshStyle;

namespace EachOneCoin.Gameplay
{
    public sealed class ArenaPaperView : MonoBehaviour
    {
        [SerializeField] private ArenaPaperAppearance appearance;
        [SerializeField] private Transform tiles;
        [SerializeField] private Transform boundary;
        [SerializeField] private Transform staticObstacles;
        [SerializeField] private Transform movingObstacles;
        [SerializeField] private Transform spikeTraps;
        [SerializeField] private Transform tabletop;

        internal Material Apply(ArenaMapDefinition map)
        {
            if (appearance == null) return null;
            var filters = new List<MeshFilter>();
            ApplyGroup(tiles, filters);
            ApplyGroup(staticObstacles, filters);
            ApplyGroup(movingObstacles, filters, appearance.MovingStyles);
            ApplyGroup(spikeTraps, filters);
            ApplyGroup(boundary, filters, colorBoundary: true, map: map);
            ApplyTabletop(map);

            if (spikeTraps != null)
                foreach (var trap in spikeTraps.GetComponentsInChildren<TimedSpikeTrap>(true))
                    trap.RefreshSpikeTint();

            return appearance.TerritoryInk;
        }

        private void ApplyTabletop(ArenaMapDefinition map)
        {
            if (tabletop == null || !tabletop.TryGetComponent<MeshRenderer>(out var renderer)) return;
            renderer.sharedMaterial = appearance.TabletopMaterial;
            renderer.enabled = appearance.TabletopMaterial != null;
            if (map == null) return;
            int lowestLevel = 0;
            foreach (var cell in map.Cells) lowestLevel = Mathf.Min(lowestLevel, cell.height);
            var position = tabletop.localPosition;
            position.y = lowestLevel * map.HeightUnit - 8f;
            tabletop.localPosition = position;
            // The authored plane is ten units wide and gives the camera room beyond the board.
            tabletop.localScale = new Vector3((map.Width + 100f) / 10f, 1f, (map.Height + 100f) / 10f);
        }

        private void ApplyGroup(Transform root, List<MeshFilter> filters, MeshStyle[] overrides = null,
            bool colorBoundary = false, ArenaMapDefinition map = null)
        {
            if (root == null) return;
            filters.Clear();
            root.GetComponentsInChildren(true, filters);
            foreach (var filter in filters)
            {
                if (!filter.TryGetComponent<MeshRenderer>(out var renderer)) continue;
                var mesh = filter.sharedMesh;
                var material = renderer.sharedMaterial;
                if (!TryFindStyle(overrides, mesh, material, out var style) &&
                    !TryFindStyle(appearance.Styles, mesh, material, out style)) continue;

                if (style.replacement != null) filter.sharedMesh = style.replacement;
                var materials = style.materials;
                if (materials == null || materials.Length == 0) continue;
                var accent = colorBoundary ? FenceAccent(filter.transform.position, map) : null;
                if (accent != null)
                {
                    materials = (Material[])materials.Clone();
                    materials[0] = accent;
                }
                renderer.sharedMaterials = materials;
            }
        }

        private static bool TryFindStyle(MeshStyle[] candidates, Mesh mesh, Material material, out MeshStyle style)
        {
            if (mesh != null && candidates != null)
            {
                foreach (var candidate in candidates)
                {
                    if (candidate.source != mesh || (candidate.sourceMaterial != null && candidate.sourceMaterial != material)) continue;
                    style = candidate;
                    return true;
                }
            }
            style = default;
            return false;
        }

        private Material FenceAccent(Vector3 position, ArenaMapDefinition map)
        {
            float halfWidth = (map != null ? map.Width : ArenaGridView.Size) * 0.5f;
            float halfHeight = (map != null ? map.Height : ArenaGridView.Size) * 0.5f;
            var offset = boundary.InverseTransformPoint(position);
            float corner = Mathf.Max(0.5f, halfWidth - 3f);
            if (offset.z < halfHeight - Mathf.Min(3f, halfHeight * 0.5f) || Mathf.Abs(offset.x) < corner) return null;
            return offset.x < 0 ? appearance.RedFence : appearance.BlueFence;
        }
    }
}
