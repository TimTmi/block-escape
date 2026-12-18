using TMPro;
using UnityEngine;

namespace BlockEscape.Game
{
    /// <summary>
    /// The cover over a locked block or exit, drawn over the piece's own faces in the lock color,
    /// with a label: how many units the lock still needs. Once it needs none, the cover fades out
    /// over the unlock fade, so the piece turns from the lock color to its own, and then hides.
    /// </summary>
    public sealed class LockCover
    {
        private readonly GameObject _root;
        private readonly (SpriteRenderer Face, Color Normal)[] _faces;
        private readonly TMP_Text _label;
        private readonly float _fade;

        /// <summary>1 while locked, down to 0 as the cover fades out.</summary>
        private float _opacity = 1f;

        /// <summary>The number on the label; -1 before the first Step.</summary>
        private int _shown = -1;

        public LockCover(GameObject root, TMP_Text label, float fade)
        {
            _root = root;
            var faces = root.GetComponentsInChildren<SpriteRenderer>(true);
            _faces = new (SpriteRenderer, Color)[faces.Length];
            for (int i = 0; i < faces.Length; i++)
                _faces[i] = (faces[i], faces[i].color);
            _label = label;
            _fade = fade;
        }

        /// <summary>
        /// Shows the lock as needing unitsLeft more units, elapsed seconds after the last call:
        /// fully covered with the number while above 0, fading out once 0.
        /// </summary>
        public void Step(int unitsLeft, float elapsed)
        {
            if (unitsLeft > 0)
            {
                _opacity = 1f;
                if (unitsLeft != _shown)
                {
                    _shown = unitsLeft;
                    _label.text = unitsLeft.ToString();
                }
            }
            else if (_opacity > 0f)
                _opacity = Mathf.MoveTowards(_opacity, 0f, _fade > 0f ? elapsed / _fade : 1f);
            else
                return;

            _root.SetActive(_opacity > 0f);
            foreach (var (face, normal) in _faces)
                face.color = new Color(normal.r, normal.g, normal.b, normal.a * _opacity);
            _label.alpha = _opacity;
        }
    }
}
