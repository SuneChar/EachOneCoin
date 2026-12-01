using UnityEngine;
using UnityEngine.SceneManagement;

namespace EachOneCoin.Gameplay.Tutorial
{
    public static class TutorialSession
    {
        private const string CompletedKey = "Tutorial.Completed.v1";
        public static bool Pending;
        private static bool attempted;
        public static bool ShouldAutoStart => !attempted && PlayerPrefs.GetInt(CompletedKey, 0) == 0;
        public static void Launch()
        {
            attempted = true;
            Pending = true;
            ArenaMapSelection.Selected = null;
            SceneTransitionOverlay.Load("ArenaScene");
        }
        public static void MarkCompleted()
        {
            PlayerPrefs.SetInt(CompletedKey, 1);
            PlayerPrefs.Save();
        }
    }
}
