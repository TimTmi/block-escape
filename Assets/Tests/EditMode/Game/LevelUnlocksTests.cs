using NUnit.Framework;

namespace BlockEscape.Game.Tests
{
    public class LevelUnlocksTests
    {
        [Test]
        public void AtLaunch_OnlyTheFirstLevelIsUnlocked()
        {
            var unlocks = new LevelUnlocks(5);

            Assert.That(unlocks.IsUnlocked(0), Is.True);
            for (int i = 1; i < 5; i++)
                Assert.That(unlocks.IsUnlocked(i), Is.False, $"level {i}");
        }

        [Test]
        public void Win_UnlocksTheNextLevelOnly()
        {
            var unlocks = new LevelUnlocks(5);

            unlocks.Win(0);

            Assert.That(unlocks.IsUnlocked(1), Is.True);
            Assert.That(unlocks.IsUnlocked(2), Is.False);
        }

        [Test]
        public void WinningAnEarlierLevelAgain_KeepsLaterUnlocks()
        {
            var unlocks = new LevelUnlocks(5);
            unlocks.Win(0);
            unlocks.Win(1);

            unlocks.Win(0);

            Assert.That(unlocks.IsUnlocked(2), Is.True);
        }

        [Test]
        public void WinningALockedLevel_UnlocksNothing()
        {
            var unlocks = new LevelUnlocks(5);

            unlocks.Win(2);

            Assert.That(unlocks.IsUnlocked(1), Is.False);
            Assert.That(unlocks.IsUnlocked(3), Is.False);
        }

        [Test]
        public void WinningTheLastLevel_UnlocksNothingPastTheList()
        {
            var unlocks = new LevelUnlocks(2);
            unlocks.Win(0);

            unlocks.Win(1);

            Assert.That(unlocks.IsUnlocked(1), Is.True);
            Assert.That(unlocks.IsUnlocked(2), Is.False);
        }

        [TestCase(-1)]
        [TestCase(5)]
        public void IndexOutsideTheList_IsNeverUnlocked(int index)
        {
            Assert.That(new LevelUnlocks(5).IsUnlocked(index), Is.False);
        }

        [Test]
        public void NoLevels_NothingIsUnlocked()
        {
            Assert.That(new LevelUnlocks(0).IsUnlocked(0), Is.False);
        }

        [Test]
        public void LevelButtonLabel_ShowsTheLevelNumber_AndLockedWhileLocked()
        {
            Assert.That(GameFlow.LevelButtonLabel(0, true), Is.EqualTo("1"));
            Assert.That(GameFlow.LevelButtonLabel(2, false), Does.StartWith("3\n").And.Contains("Locked"));
        }
    }
}
