using TMPro;
using UnityEngine;

namespace EachOneCoin.Gameplay
{
    // The label is authored in the mine prefab; only its text and facing change at runtime.
    public sealed class MineNameplate : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        public void SetName(string value)
        {
            if (label != null) label.text = value ?? string.Empty;
        }

        private void LateUpdate()
        {
            var camera = Camera.main;
            if (camera != null) transform.rotation = camera.transform.rotation;
        }
    }
}
