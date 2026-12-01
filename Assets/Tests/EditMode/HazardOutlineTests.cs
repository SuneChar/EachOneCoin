using System;
using NUnit.Framework;

public class HazardOutlineTests
{
    [TestCase(0f, 1f)]
    [TestCase(1f, 0.9667f)]
    [TestCase(4f, 0.9238f)]
    [TestCase(9f, 0.8634f)]
    [TestCase(16f, 0.7604f)]
    [TestCase(24.01f, 0.4245f)]
    [TestCase(25f, 0f)]
    [TestCase(36f, 0f)]
    public void OpacityFadesLogarithmicallyWithDistance(float squaredDistance, float expected)
    {
        Assert.That(Opacity(squaredDistance, 5f), Is.EqualTo(expected).Within(0.001f));
    }

    [Test]
    public void OpacityChangesLessWhenCloser()
    {
        float farChange = Opacity(16f, 5f) - Opacity(25f, 5f);
        float nearChange = Opacity(0f, 5f) - Opacity(1f, 5f);
        Assert.That(nearChange, Is.LessThan(farChange));
    }

    private static float Opacity(float squaredDistance, float radius)
    {
        var type = Type.GetType("EachOneCoin.Gameplay.HazardOutlineController, Assembly-CSharp", true);
        return (float)type.GetMethod("OpacityForSquaredDistance").Invoke(null, new object[] { squaredDistance, radius });
    }

    [Test]
    public void NonPositiveRadiusIsInvisible()
    {
        Assert.That(Opacity(0f, 0f), Is.Zero);
    }
}
