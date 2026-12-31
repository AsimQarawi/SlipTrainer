using NUnit.Framework;

namespace SlipTrainer.Tests
{
    public class HeadDodgeTests
    {
        [TestCase(0f, 0f, 0f, Dodge.None)]
        [TestCase(0.05f, -0.06f, -0.04f, Dodge.None)]     // normal swaying in guard
        [TestCase(0f, 0.3f, 0.3f, Dodge.None)]            // standing up or stepping in is no escape
        [TestCase(0f, -0.13f, 0.12f, Dodge.RollUnder)]    // ducking while sitting down
        [TestCase(0.13f, -0.12f, 0f, Dodge.None)]         // halfway through a slip that dips
        [TestCase(-0.17f, -0.15f, 0f, Dodge.SlipLeft)]
        [TestCase(0f, -0.12f, -0.14f, Dodge.LeanBack)]    // a lean back from a chair
        [TestCase(0.16f, 0f, 0f, Dodge.SlipRight)]
        [TestCase(-0.16f, 0f, 0f, Dodge.SlipLeft)]
        [TestCase(0f, -0.21f, 0f, Dodge.RollUnder)]
        [TestCase(0f, 0f, -0.14f, Dodge.LeanBack)]
        [TestCase(0.2f, -0.12f, 0.05f, Dodge.SlipRight)]  // a slip that dips a little
        [TestCase(0.1f, -0.3f, 0.08f, Dodge.RollUnder)]   // a roll that drifts sideways
        [TestCase(0.03f, -0.08f, -0.2f, Dodge.LeanBack)]  // a lean that lowers the head
        public void ReadsTheClearestMovement(float right, float up, float forward, Dodge expected) =>
            Assert.AreEqual(expected, HeadDodge.Read(right, up, forward));
    }
}
