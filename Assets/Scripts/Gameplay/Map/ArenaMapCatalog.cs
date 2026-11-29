using UnityEngine;

namespace EachOneCoin.Gameplay
{
    [CreateAssetMenu(menuName = "EachOneCoin/Map/Map Catalog", fileName = "ArenaMapCatalog")]
    public sealed class ArenaMapCatalog : ScriptableObject
    {
        [SerializeField] private ArenaMapDefinition[] maps = System.Array.Empty<ArenaMapDefinition>();
        public ArenaMapDefinition[] Maps => maps;

        public bool TryResolveNetworkMap(string mapId, string fingerprint, out ArenaMapDefinition result)
        {
            result = null;
            if (string.IsNullOrEmpty(mapId) || string.IsNullOrEmpty(fingerprint) || maps == null) return false;
            foreach (var candidate in maps)
            {
                if (candidate == null || candidate.MapId != mapId) continue;
                if (result != null) { result = null; return false; }
                result = candidate;
            }
            if (result == null || !ArenaMapFingerprint.IsFixedProtocolCompatible(result) ||
                !string.Equals(ArenaMapFingerprint.Compute(result), fingerprint, System.StringComparison.Ordinal))
            { result = null; return false; }
            return true;
        }
    }
}
