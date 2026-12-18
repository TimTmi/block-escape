using System;
using NUnit.Framework;

namespace BlockEscape.Game.Tests
{
    public class TimerViewTests
    {
        [TestCase(90_000, "1:30")]
        [TestCase(60_000, "1:00")]
        [TestCase(59_001, "1:00")]
        [TestCase(9_000, "0:09")]
        [TestCase(180_000, "3:00")]
        public void Format_ShowsMinutesAndPaddedSeconds(int milliseconds, string expected)
        {
            Assert.That(TimerView.Format(TimeSpan.FromMilliseconds(milliseconds)), Is.EqualTo(expected));
        }

        [Test]
        public void Format_RoundsUp_SoZeroShowsOnlyWhenTimeIsUp()
        {
            Assert.That(TimerView.Format(TimeSpan.FromTicks(1)), Is.EqualTo("0:01"));
            Assert.That(TimerView.Format(TimeSpan.Zero), Is.EqualTo("0:00"));
        }
    }
}
