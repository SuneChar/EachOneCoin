namespace EachOneCoin.Gameplay.Tutorial
{
    // Presentation and gameplay adapters advance this state only after the corresponding action succeeds.
    public enum TutorialStep { Introduction, Movement, Paint, Pickup, Attack, Complete }

    public sealed class TutorialProgress
    {
        public TutorialStep Step { get; private set; } = TutorialStep.Introduction;

        public bool Complete(TutorialStep completedStep)
        {
            if (Step != completedStep || Step == TutorialStep.Complete) return false;
            Step = (TutorialStep)((int)Step + 1);
            return true;
        }
    }
}
