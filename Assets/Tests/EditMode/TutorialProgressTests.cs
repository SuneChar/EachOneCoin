using EachOneCoin.Gameplay.Tutorial;
using NUnit.Framework;

public sealed class TutorialProgressTests
{
    [Test]
    public void Complete_AdvancesOnlyTheCurrentStep()
    {
        var progress = new TutorialProgress();
        Assert.That(progress.Complete(TutorialStep.Attack), Is.False);
        Assert.That(progress.Step, Is.EqualTo(TutorialStep.Introduction));
        foreach (var step in new[] { TutorialStep.Introduction, TutorialStep.Movement, TutorialStep.Paint, TutorialStep.Pickup, TutorialStep.Attack })
            Assert.That(progress.Complete(step), Is.True);
        Assert.That(progress.Step, Is.EqualTo(TutorialStep.Complete));
        Assert.That(progress.Complete(TutorialStep.Complete), Is.False);
    }
}
