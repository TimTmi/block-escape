using System;
using UnityEngine;

namespace BlockEscape.Game
{
    /// <summary>How a highlighted piece looks over time: it fades in, pulses, and fades back out.</summary>
    [Serializable]
    public struct HighlightStyle
    {
        [Tooltip("How much lighter at the peak of a pulse: 0 is unchanged, 1 is white.")]
        [Range(0f, 1f)] public float Amount;

        [Tooltip("How far each pulse dims from the peak, as a share of Amount: 0 is a steady highlight.")]
        [Range(0f, 1f)] public float PulseDepth;

        [Tooltip("Seconds from one pulse peak to the next.")]
        [Min(0.1f)] public float PulsePeriod;

        [Tooltip("Seconds to light up when picked up, and to fade back when dropped. 0 switches at once.")]
        [Min(0f)] public float Fade;
    }

    /// <summary>
    /// Draws every face under a view lighter while on, such as a picked-up block or the exits
    /// of its color. Turned on, it fades in from the normal colors to the peak and then pulses,
    /// starting from that peak; turned off, it fades back. Each face keeps the color it had
    /// when the highlight was made and returns to exactly that color.
    /// </summary>
    public sealed class Highlight
    {
        private readonly (SpriteRenderer Face, Color Normal)[] _faces;
        private readonly HighlightStyle _style;

        /// <summary>0 normal to 1 fully lit, before the pulse.</summary>
        private float _weight;

        /// <summary>Seconds into the current pulse; restarts each time the highlight fades in from nothing.</summary>
        private float _phase;

        public Highlight(Transform root, HighlightStyle style)
        {
            var faces = root.GetComponentsInChildren<SpriteRenderer>(true);
            _faces = new (SpriteRenderer, Color)[faces.Length];
            for (int i = 0; i < faces.Length; i++)
                _faces[i] = (faces[i], faces[i].color);
            _style = style;
        }

        /// <summary>Moves the highlight elapsed seconds on, towards lit when on, else towards normal.</summary>
        public void Step(bool on, float elapsed)
        {
            if (!on && _weight == 0f)
                return;

            _weight = Mathf.MoveTowards(_weight, on ? 1f : 0f, _style.Fade > 0f ? elapsed / _style.Fade : 1f);
            float period = _style.PulsePeriod;
            bool pulsing = _weight > 0f && period > 0f;
            // Min keeps an infinite elapsed (a first Sync) from turning the phase into NaN.
            _phase = pulsing ? (_phase + Mathf.Min(elapsed, period)) % period : 0f;
            float dip = pulsing ? 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * _phase / period) : 0f;
            float lightness = _style.Amount * _weight * (1f - _style.PulseDepth * dip);

            foreach (var (face, normal) in _faces)
            {
                var color = Color.Lerp(normal, Color.white, lightness);
                color.a = normal.a;
                face.color = color;
            }
        }
    }
}
