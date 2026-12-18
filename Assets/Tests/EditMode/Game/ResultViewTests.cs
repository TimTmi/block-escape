using BlockEscape.Core;
using NUnit.Framework;

namespace BlockEscape.Game.Tests
{
    public class ResultViewTests
    {
        [Test]
        public void Title_SaysWhetherTheLevelWasWonOrLost()
        {
            Assert.That(ResultView.Title(PuzzleStatus.Won), Is.EqualTo("Level Complete!"));
            Assert.That(ResultView.Title(PuzzleStatus.Lost), Is.EqualTo("Time's Up!"));
        }

        [TestCase(0f, 0f)]
        [TestCase(0.4f, 0f)]
        [TestCase(0.5f, 0.5f)]
        [TestCase(0.6f, 1f)]
        [TestCase(5f, 1f)]
        public void Alpha_StaysHiddenForTheDelay_ThenFadesIn(float sinceEnd, float expected)
        {
            Assert.That(ResultView.Alpha(sinceEnd, 0.4f, 0.2f), Is.EqualTo(expected).Within(1e-5f));
        }

        [Test]
        public void Alpha_WithNoFade_ShowsAtOnceAfterTheDelay()
        {
            Assert.That(ResultView.Alpha(0.3f, 0.4f, 0f), Is.EqualTo(0f));
            Assert.That(ResultView.Alpha(0.4f, 0.4f, 0f), Is.EqualTo(1f));
        }
    }
}
