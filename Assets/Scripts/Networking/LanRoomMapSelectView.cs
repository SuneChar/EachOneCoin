using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class LanRoomMapSelectView : MonoBehaviour
{
    [SerializeField] private Button mapSelectButton;
    [SerializeField] private TMP_Text mapSelectLabel;

    public Button Button => mapSelectButton;
    public TMP_Text Label => mapSelectLabel;
}
