using NUnit.Framework;
using Wirenook.World.Core;

namespace Wirenook.World.Tests
{
    public class FireProgressTests
    {
        [Test]
        public void NothingYetIsZero()
        {
            Assert.AreEqual(0f, FireProgress.Fraction(0, 3));
            Assert.AreEqual(0f, FireProgress.Fraction(-1, 3));
        }

        [Test]
        public void PartWayIsTheShare()
        {
            Assert.AreEqual(0.5f, FireProgress.Fraction(2, 4));
        }

        [Test]
        public void PastTheGoalStaysFull()
        {
            Assert.AreEqual(1f, FireProgress.Fraction(3, 3));
            Assert.AreEqual(1f, FireProgress.Fraction(9, 3));
        }

        [Test]
        public void AGoalOfNothingIsAlreadyMet()
        {
            Assert.AreEqual(1f, FireProgress.Fraction(0, 0));
        }
    }
}
