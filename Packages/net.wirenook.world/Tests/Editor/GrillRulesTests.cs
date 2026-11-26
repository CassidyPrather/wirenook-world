using NUnit.Framework;
using Wirenook.World.Core;

namespace Wirenook.World.Tests
{
    public class GrillRulesTests
    {
        [Test]
        public void ANewPattyIsRaw()
        {
            Assert.AreEqual(GrillRules.Raw, GrillRules.Doneness(0f));
            Assert.AreEqual(GrillRules.Raw, GrillRules.Doneness(GrillRules.DoneFrom - 0.001f));
        }

        [Test]
        public void BothEndsOfTheWindowAreDone()
        {
            Assert.AreEqual(GrillRules.Done, GrillRules.Doneness(GrillRules.DoneFrom));
            Assert.AreEqual(GrillRules.Done, GrillRules.Doneness(GrillRules.DoneUntil));
        }

        [Test]
        public void PastTheWindowItIsBurntAndStaysBurnt()
        {
            Assert.AreEqual(GrillRules.Burnt, GrillRules.Doneness(GrillRules.DoneUntil + 0.001f));
            Assert.AreEqual(GrillRules.Burnt, GrillRules.Doneness(1f));
        }

        [Test]
        public void TheWindowIsShortEnoughToMissAndLongEnoughToCatch()
        {
            Assert.Greater(GrillRules.SecondsDone(), 4f);
            Assert.Less(GrillRules.SecondsDone(), 12f);
            Assert.AreEqual(GrillRules.SecondsToCharcoal, GrillRules.SecondsUntilDone() / GrillRules.DoneFrom, 0.001f);
        }
    }
}
