using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EachOneCoin.Gameplay
{
    // Marks only instances owned by the map environment builder.
    internal sealed class ArenaMapEnvironmentInstance : MonoBehaviour { }

    // Rebuilds the existing scene's obstacle groups from a validated map.
    public static class ArenaMapBuilder
    {
        public static void BuildEnvironment(ArenaMapDefinition map, Scene scene)
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Map construction requires Play Mode.");
            if (map == null) throw new ArgumentNullException(nameof(map));

            var prefab = map.EnvironmentPrefab;
            if (prefab != null && (prefab.GetComponentInChildren<Collider>(true) != null ||
                prefab.GetComponentInChildren<Collider2D>(true) != null ||
                prefab.GetComponentInChildren<Rigidbody>(true) != null ||
                prefab.GetComponentInChildren<Rigidbody2D>(true) != null ||
                prefab.GetComponentInChildren<MonoBehaviour>(true) != null))
            {
                Debug.LogWarning("地图环境模型只能包含视觉内容，不可包含碰撞体、刚体或脚本；已跳过环境模型。", map);
                prefab = null;
            }

            GameObject replacement = null;
            if (prefab != null)
            {
                replacement = new GameObject("Map Environment (Generated)");
                replacement.SetActive(false);
                SceneManager.MoveGameObjectToScene(replacement, scene);
                try
                {
                    var instance = UnityEngine.Object.Instantiate(prefab, replacement.transform);
                    instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    replacement.AddComponent<ArenaMapEnvironmentInstance>();
                }
                catch
                {
                    UnityEngine.Object.DestroyImmediate(replacement);
                    throw;
                }
            }

            foreach (var root in scene.GetRootGameObjects())
                if (root != replacement && root.GetComponent<ArenaMapEnvironmentInstance>() != null)
                    UnityEngine.Object.DestroyImmediate(root);
            if (replacement != null) replacement.SetActive(true);
        }

        public static void BuildTiles(ArenaMapDefinition map, Scene scene)
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Map construction requires Play Mode.");
            if (!ArenaMapValidator.TryValidate(map, out var error)) throw new ArgumentException(error, nameof(map));
            Transform world = null;
            foreach (var root in scene.GetRootGameObjects()) if (root.name == "---World---") { world = root.transform; break; }
            var tiles = world != null ? world.Find("Arena Models") : null;
            if (tiles == null || map.DefaultTilePrefab == null) throw new InvalidOperationException("Tile root or default tile prefab is missing.");
            foreach (var cell in map.Cells)
            {
                var prefab = cell.tilePrefabOverride != null ? cell.tilePrefabOverride : map.DefaultTilePrefab;
                if (prefab.GetComponentInChildren<Renderer>(true) == null || (cell.meshOverride != null && prefab.GetComponentInChildren<MeshFilter>(true) == null))
                    throw new InvalidOperationException("A tile prefab is missing its renderer or mesh filter.");
            }
            var staging = new GameObject("Map tile staging");
            staging.SetActive(false);
            SceneManager.MoveGameObjectToScene(staging, scene);
            var created = new List<GameObject>(map.Cells.Length);
            var boardTiles = map.BoardPieces.Length > 0 ? new GameObject[map.Width, map.Height] : null;
            try
            {
                for (int x = 0; x < map.Width; x++) for (int y = 0; y < map.Height; y++)
                {
                    var cell = map.Cells[x * map.Height + y];
                    if (cell.terrain == ArenaTerrain.Hole) continue;
                    var tile = UnityEngine.Object.Instantiate(cell.tilePrefabOverride != null ? cell.tilePrefabOverride : map.DefaultTilePrefab, staging.transform);
                    tile.name = "tile";
                    float surface = cell.height * map.HeightUnit;
                    if (cell.terrain == ArenaTerrain.Ramp) surface += map.HeightUnit * 0.5f;
                    tile.transform.position = new Vector3(x - map.Width / 2f + 0.5f, surface - 0.2f, y - map.Height / 2f + 0.5f);
                    if (cell.terrain == ArenaTerrain.Ramp)
                    {
                        float angle = Mathf.Atan(map.HeightUnit) * Mathf.Rad2Deg;
                        tile.transform.rotation = cell.direction == 0 ? Quaternion.Euler(-angle, 0f, 0f) :
                            cell.direction == 1 ? Quaternion.Euler(0f, 0f, angle) :
                            cell.direction == 2 ? Quaternion.Euler(angle, 0f, 0f) : Quaternion.Euler(0f, 0f, -angle);
                    }
                    if (cell.meshOverride != null) tile.GetComponentInChildren<MeshFilter>(true).sharedMesh = cell.meshOverride;
                    if (cell.terrain == ArenaTerrain.Slow)
                    {
                        var renderer = tile.GetComponentInChildren<Renderer>(true);
                        var block = new MaterialPropertyBlock();
                        renderer.GetPropertyBlock(block);
                        block.SetColor("_BaseColor", new Color(0.45f, 0.65f, 1f));
                        block.SetColor("_Color", new Color(0.45f, 0.65f, 1f));
                        renderer.SetPropertyBlock(block);
                    }
                    if (cell.terrain == ArenaTerrain.Wall)
                    {
                        var wall = UnityEngine.Object.Instantiate(map.WallPrefab, tile.transform);
                        wall.name = "Map Wall";
                        wall.transform.position = new Vector3(tile.transform.position.x, surface + 0.5f, tile.transform.position.z);
                        wall.transform.rotation = Quaternion.identity;
                    }
                    created.Add(tile);
                    if (boardTiles != null) boardTiles[x, y] = tile;
                }
                if (boardTiles != null) PlaceBoardPieces(map, boardTiles);
                while (tiles.childCount > 0) UnityEngine.Object.DestroyImmediate(tiles.GetChild(0).gameObject);
                foreach (var tile in created) tile.transform.SetParent(tiles, true);
            }
            finally { UnityEngine.Object.DestroyImmediate(staging); }
        }

        private static void PlaceBoardPieces(ArenaMapDefinition map, GameObject[,] tiles)
        {
            foreach (var entry in map.BoardPieces)
            {
                var area = entry.Footprint;
                var piece = entry.piece;
                if (piece.ReplacesFloor)
                    foreach (var point in area.allPositionsWithin)
                        foreach (var renderer in tiles[point.x, point.y].GetComponentsInChildren<Renderer>(true))
                            renderer.enabled = false;

                var tile = tiles[entry.origin.x, entry.origin.y];
                var instance = UnityEngine.Object.Instantiate(piece.Prefab, tile.transform);
                instance.name = piece.Prefab.name;
                float surface = map.Cells[entry.origin.x * map.Height + entry.origin.y].height * map.HeightUnit;
                var position = new Vector3(area.center.x - map.Width * 0.5f, surface, area.center.y - map.Height * 0.5f);
                instance.transform.SetPositionAndRotation(position, entry.Rotation);
                if (piece.Mount == ArenaBoardPieceMount.Ramp)
                {
                    Vector3 scale = instance.transform.localScale;
                    scale.y *= map.HeightUnit / ArenaMapTopology.DefaultHeightUnit;
                    instance.transform.localScale = scale;
                }
            }
        }

        public static void ResizeBoundary(ArenaMapDefinition map, Scene scene)
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Map construction requires Play Mode.");
            int minLevel = 0, maxLevel = 0;
            foreach (var cell in map.Cells)
            {
                minLevel = Mathf.Min(minLevel, cell.height);
                maxLevel = Mathf.Max(maxLevel, cell.height + (cell.terrain == ArenaTerrain.Ramp ? 1 : 0));
            }
            bool defaultBounds = map.Width == ArenaGridView.Size && map.Height == ArenaGridView.Size && minLevel == 0 && maxLevel == 0;
            Transform world = null;
            foreach (var root in scene.GetRootGameObjects()) if (root.name == "---World---") { world = root.transform; break; }
            var boundary = world != null ? world.Find("Arena Boundary") : null;
            if (boundary == null) throw new InvalidOperationException("Arena boundary was not found.");
            var colliders = new BoxCollider[4];
            for (int i = 0; i < colliders.Length; i++)
            {
                var child = boundary.Find("Boundary Collider " + i);
                colliders[i] = child != null ? child.GetComponent<BoxCollider>() : null;
                if (colliders[i] == null) throw new InvalidOperationException("Arena boundary collider was not found.");
            }
            Transform template = null;
            foreach (Transform child in boundary) if (child.GetComponent<MeshRenderer>() != null) { template = child; break; }
            if (template == null) throw new InvalidOperationException("Arena boundary visual was not found.");
            var templateMesh = template.GetComponent<MeshFilter>();
            if (templateMesh == null || templateMesh.sharedMesh == null) throw new InvalidOperationException("Arena boundary mesh was not found.");
            float fenceHalfHeight = templateMesh.sharedMesh.bounds.extents.y * Mathf.Abs(template.lossyScale.y);
            var staging = new GameObject("Boundary staging");
            staging.SetActive(false);
            SceneManager.MoveGameObjectToScene(staging, scene);
            var created = new List<GameObject>();
            try
            {
                var southHeights = EdgeHeights(map, true, false);
                var northHeights = EdgeHeights(map, true, true);
                var westHeights = EdgeHeights(map, false, false);
                var eastHeights = EdgeHeights(map, false, true);
                for (int i = 0; i < map.Width; i++)
                {
                    float x = i - map.Width / 2f + 0.5f;
                    AddFence(template, staging.transform, created, new Vector3(x, southHeights[i] + fenceHalfHeight, -map.Height / 2f), 0f);
                    AddFence(template, staging.transform, created, new Vector3(x, northHeights[i] + fenceHalfHeight, map.Height / 2f), 180f);
                }
                for (int i = 0; i < map.Height; i++)
                {
                    float z = i - map.Height / 2f + 0.5f;
                    AddFence(template, staging.transform, created, new Vector3(-map.Width / 2f, westHeights[i] + fenceHalfHeight, z), 90f);
                    AddFence(template, staging.transform, created, new Vector3(map.Width / 2f, eastHeights[i] + fenceHalfHeight, z), 270f);
                }
                for (int i = boundary.childCount - 1; i >= 0; i--)
                    if (boundary.GetChild(i).GetComponent<MeshRenderer>() != null) UnityEngine.Object.DestroyImmediate(boundary.GetChild(i).gameObject);
                float bottom = defaultBounds ? 0f : minLevel * map.HeightUnit - 0.5f;
                float top = maxLevel * map.HeightUnit + 1.5f;
                float centerY = (bottom + top) * 0.5f;
                float colliderHeight = top - bottom;
                colliders[0].transform.position = new Vector3(0f, centerY, -map.Height / 2f);
                colliders[1].transform.position = new Vector3(0f, centerY, map.Height / 2f);
                colliders[2].transform.position = new Vector3(-map.Width / 2f, centerY, 0f);
                colliders[3].transform.position = new Vector3(map.Width / 2f, centerY, 0f);
                colliders[0].size = colliders[1].size = new Vector3(map.Width + 0.5f, colliderHeight, 0.3f);
                colliders[2].size = colliders[3].size = new Vector3(0.3f, colliderHeight, map.Height + 0.5f);
                foreach (var fence in created) fence.transform.SetParent(boundary, true);
            }
            finally { UnityEngine.Object.DestroyImmediate(staging); }
        }

        // Holes have no surface to support a fence. Continue the nearest solid edge height
        // across them; an entirely empty edge retains its original height data.
        private static float[] EdgeHeights(ArenaMapDefinition map, bool horizontal, bool positive)
        {
            int count = horizontal ? map.Width : map.Height;
            int fixedIndex = horizontal ? (positive ? map.Height - 1 : 0) : (positive ? map.Width - 1 : 0);
            var heights = new float[count];
            var nearest = new int[count];
            int last = -1;
            for (int i = 0; i < count; i++)
            {
                int x = horizontal ? i : fixedIndex;
                int y = horizontal ? fixedIndex : i;
                float worldX = horizontal ? i - map.Width / 2f + 0.5f : (positive ? map.Width / 2f - 0.001f : -map.Width / 2f + 0.001f);
                float worldZ = horizontal ? (positive ? map.Height / 2f - 0.001f : -map.Height / 2f + 0.001f) : i - map.Height / 2f + 0.5f;
                heights[i] = ArenaMapTopology.SurfaceHeight(map, new Vector3(worldX, 0f, worldZ));
                if (map.Cells[x * map.Height + y].terrain != ArenaTerrain.Hole) last = i;
                nearest[i] = last;
            }
            last = -1;
            for (int i = count - 1; i >= 0; i--)
            {
                int x = horizontal ? i : fixedIndex;
                int y = horizontal ? fixedIndex : i;
                if (map.Cells[x * map.Height + y].terrain != ArenaTerrain.Hole) last = i;
                if (last >= 0 && (nearest[i] < 0 || last - i < i - nearest[i])) nearest[i] = last;
            }
            var result = new float[count];
            for (int i = 0; i < count; i++) result[i] = heights[nearest[i] >= 0 ? nearest[i] : i];
            return result;
        }

        private static void AddFence(Transform template, Transform parent, List<GameObject> output, Vector3 position, float rotation)
        {
            var fence = UnityEngine.Object.Instantiate(template.gameObject, parent);
            fence.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotation, 0f));
            output.Add(fence);
        }

        public static void BuildObstacles(ArenaMapDefinition map, Scene scene)
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Map construction requires Play Mode.");
            if (!ArenaMapValidator.TryValidate(map, out var error)) throw new ArgumentException(error, nameof(map));
            Transform world = null;
            foreach (var root in scene.GetRootGameObjects()) if (root.name == "---World---") { world = root.transform; break; }
            if (world == null) throw new InvalidOperationException("Arena world root was not found.");
            var groups = new[] { world.Find("Static Obstacles"), world.Find("Moving Obstacles"), world.Find("Spike Traps") };
            foreach (var group in groups) if (group == null) throw new InvalidOperationException("An obstacle group was not found.");
            foreach (var entry in map.Objects)
            {
                if ((entry.overridePatrolSpeed || entry.overridePatrolEndOffset || entry.overridePatrolPhase) && entry.prefab.GetComponent<LinearPatrolObstacle>() == null)
                    throw new ArgumentException("A patrol speed override requires a patrol obstacle.");
                if (entry.overrideInitiallyVisible && entry.prefab.GetComponent<TimedSpikeTrap>() == null)
                    throw new ArgumentException("A visibility override requires a spike trap.");
            }
            var staging = new GameObject("Map obstacle staging");
            staging.SetActive(false);
            SceneManager.MoveGameObjectToScene(staging, scene);
            var created = new List<GameObject>();
            try
            {
                foreach (var entry in map.Objects)
                {
                    var instance = UnityEngine.Object.Instantiate(entry.prefab, staging.transform);
                    instance.name = entry.id;
                    Vector3 position = entry.position;
                    position.y += ArenaMapTopology.SurfaceHeight(map, position);
                    instance.transform.SetPositionAndRotation(position, Quaternion.Euler(entry.rotation));
                    if (entry.overridePatrolSpeed) instance.GetComponent<LinearPatrolObstacle>().ConfigureSpeedBeforeActivation(entry.patrolSpeed);
                    if (entry.overridePatrolEndOffset) instance.GetComponent<LinearPatrolObstacle>().ConfigureEndOffsetBeforeActivation(entry.patrolEndOffset);
                    if (entry.overridePatrolPhase) instance.GetComponent<LinearPatrolObstacle>().ConfigurePhaseBeforeActivation(entry.patrolPhase);
                    if (entry.overrideInitiallyVisible) instance.GetComponent<TimedSpikeTrap>().ConfigureInitialVisibilityBeforeStart(entry.initiallyVisible);
                    created.Add(instance);
                }
                // Destroy only runtime scene instances; the scene asset and source prefabs are unchanged.
                foreach (var group in groups)
                    while (group.childCount > 0) UnityEngine.Object.DestroyImmediate(group.GetChild(0).gameObject);
                for (int i = 0; i < created.Count; i++) created[i].transform.SetParent(groups[(int)map.Objects[i].group], true);
            }
            finally { UnityEngine.Object.DestroyImmediate(staging); }
        }
    }
}
