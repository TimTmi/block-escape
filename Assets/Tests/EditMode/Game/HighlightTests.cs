using NUnit.Framework;
using UnityEngine;

namespace BlockEscape.Game.Tests
{
    public class HighlightTests
    {
        private const float Tolerance = 1e-4f;
        private static readonly HighlightStyle Style = new HighlightStyle { Amount = 0.5f, PulseDepth = 0.5f, PulsePeriod = 1f, Fade = 0.2f };

        private GameObject _root;
        private SpriteRenderer _face;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Piece");
            var child = new GameObject("Face");
            child.transform.SetParent(_root.transform, false);
            _face = child.AddComponent<SpriteRenderer>();
            // Black: the red channel reads as how far towards white the face is lit.
            _face.color = new Color(0f, 0f, 0f, 0.5f);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void Step_FadesInToThePeak_PulsesDown_AndFadesBackToNormal()
        {
            var highlight = new Highlight(_root.transform, Style);

            highlight.Step(true, 0f);
            Assert.That(_face.color.r, Is.EqualTo(0f), "starts from normal");

            highlight.Step(true, 0.1f);
            Assert.That(_face.color.r, Is.GreaterThan(0f).And.LessThan(0.25f), "halfway through the fade in");

            highlight.Step(true, 0.4f);
            Assert.That(_face.color.r, Is.EqualTo(0.25f).Within(Tolerance), "half a pulse in: dimmed by the depth");

            highlight.Step(true, 0.5f);
            Assert.That(_face.color.r, Is.EqualTo(0.5f).Within(Tolerance), "a whole pulse in: back at the peak");
            Assert.That(_face.color.a, Is.EqualTo(0.5f), "keeps the alpha");

            highlight.Step(false, 0.1f);
            Assert.That(_face.color.r, Is.GreaterThan(0f).And.LessThan(0.5f), "fading out");

            highlight.Step(false, 0.1f);
            Assert.That(_face.color, Is.EqualTo(new Color(0f, 0f, 0f, 0.5f)), "exactly normal again");
        }

        [Test]
        public void Step_AnInfiniteFirstStep_LightsFullyWithoutBreaking()
        {
            var highlight = new Highlight(_root.transform, Style);

            highlight.Step(true, float.PositiveInfinity);

            Assert.That(_face.color.r, Is.EqualTo(0.5f).Within(Tolerance));
        }
    }
}
