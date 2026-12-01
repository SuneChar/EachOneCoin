using System;
using UnityEngine;

namespace EachOneCoin.Gameplay
{
    [CreateAssetMenu(menuName = "EachOneCoin/Arena/Paper Appearance", fileName = "ArenaPaperAppearance")]
    public sealed class ArenaPaperAppearance : ScriptableObject
    {
        [Serializable]
        internal struct MeshStyle
        {
            public Mesh source;
            public Material sourceMaterial;
            public Mesh replacement;
            public Material[] materials;
        }

        [SerializeField] private MeshStyle[] styles = Array.Empty<MeshStyle>();
        [SerializeField] private MeshStyle[] movingStyles = Array.Empty<MeshStyle>();
        [SerializeField] private Material redFence;
        [SerializeField] private Material blueFence;
        [SerializeField] private Material tabletopMaterial;
        [SerializeField] private Material territoryInk;

        internal MeshStyle[] Styles => styles;
        internal MeshStyle[] MovingStyles => movingStyles;
        internal Material RedFence => redFence;
        internal Material BlueFence => blueFence;
        internal Material TabletopMaterial => tabletopMaterial;
        internal Material TerritoryInk => territoryInk;
    }
}

