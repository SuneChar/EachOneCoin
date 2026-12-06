using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    public sealed class ArenaPausePaperViewRefs : MonoBehaviour
    {
        [SerializeField] private LetterpressModalViewRefs modalRefs;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private TMP_Text mainMenuButtonLabel;
        [SerializeField] private TMP_Text noSaveWarningText;

        public LetterpressModalViewRefs ModalRefs => modalRefs;
        public TMP_Text TitleText => titleText;
        public Button ResumeButton => resumeButton;
        public Button RestartButton => restartButton;
        public Button SettingsButton => settingsButton;
        public Button MainMenuButton => mainMenuButton;
        public TMP_Text MainMenuButtonLabel => mainMenuButtonLabel;
        public TMP_Text NoSaveWarningText => noSaveWarningText;
    }
}
