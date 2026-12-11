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
            if (SceneTransitionOverlay.BlocksGameplay) return;
            attempted = true;
            Pending = true;
            ArenaMapSelection.Selected = null;
            if (!SceneTransitionOverlay.Load("ArenaScene"))
            {
                Pending = false;
            }
        }
        public static void MarkCompleted()
        {
            PlayerPrefs.SetInt(CompletedKey, 1);
            PlayerPrefs.Save();
        }
    }
}
