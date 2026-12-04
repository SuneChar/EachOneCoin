using UnityEngine;

namespace EachOneCoin.Gameplay
{
    // Both line renderers are authored on the character prefab; no runtime UI is created.
    public sealed class PaintProgressView : MonoBehaviour
    {
        [SerializeField] private LineRenderer outline;
        [SerializeField] private LineRenderer progress;
        [SerializeField, Range(0.005f, 0.2f)] private float surfaceOffset = 0.055f;
        private ArenaCharacter character;
        private MatchCoordinator match;
        private MaterialPropertyBlock block;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private readonly Vector3[] corners = new Vector3[5];

        public void Initialize(ArenaCharacter owner, MatchCoordinator coordinator)
        {
            character = owner;
            match = coordinator;
            block = new MaterialPropertyBlock();
            if (outline != null)
            {
                outline.useWorldSpace = true;
                outline.enabled = false;
                block.SetColor(BaseColor, new Color(0.12f, 0.12f, 0.12f, 1f));
                block.SetColor(ColorId, new Color(0.12f, 0.12f, 0.12f, 1f));
                outline.SetPropertyBlock(block);
            }
            if (progress != null)
            {
                progress.useWorldSpace = true;
                progress.enabled = false;
                var color = coordinator.Grid.PlayerColor(owner.Id);
                block.SetColor(BaseColor, color);
                block.SetColor(ColorId, color);
                progress.SetPropertyBlock(block);
            }
        }

        private void LateUpdate()
        {
            if (character == null || match == null || match.Model == null || match.IsReplay ||
                (match.IsNetworkMovementTest && !Mirror.NetworkServer.active)) { Hide(); return; }
            var state = character.PaintProgress;
            if (!state.IsActive || match.Model.Status != MatchStatus.Playing) { Hide(); return; }
            float duration = match.Model.PaintRule == PaintDifficulty.Relaxed ? 0.5f : 1f;
            Draw(state.Cell, Mathf.Clamp01(state.Elapsed / duration));
        }

        private void Hide()
        {
            if (outline != null) outline.enabled = false;
            if (progress != null) progress.enabled = false;
        }

        private void Draw(GridPosition cell, float fraction)
        {
            if (outline == null || progress == null) return;
            var center = match.Grid.CellToWorld(cell);
            float radius = 0.46f - character.Id * 0.07f;
            corners[0] = new Vector3(center.x - radius, 0f, center.z - radius);
            corners[1] = new Vector3(center.x - radius, 0f, center.z + radius);
            corners[2] = new Vector3(center.x + radius, 0f, center.z + radius);
            corners[3] = new Vector3(center.x + radius, 0f, center.z - radius);
            corners[4] = corners[0];
            for (int i = 0; i < corners.Length; i++)
                corners[i].y = match.Grid.SurfaceHeightAt(corners[i]) + surfaceOffset + character.Id * 0.002f;
            outline.positionCount = 5;
            for (int i = 0; i < 5; i++) outline.SetPosition(i, corners[i]);
            outline.enabled = true;
            float scaled = Mathf.Clamp01(fraction) * 4f;
            int complete = Mathf.Min(3, Mathf.FloorToInt(scaled));
            progress.positionCount = complete + 2;
            for (int i = 0; i <= complete; i++) progress.SetPosition(i, corners[i]);
            progress.SetPosition(complete + 1, Vector3.Lerp(corners[complete], corners[complete + 1], scaled - complete));
            progress.enabled = true;
        }
    }
}
