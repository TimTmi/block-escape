using BlockEscape.Core;
using UnityEngine;

namespace BlockEscape.Game
{
    /// <summary>
    /// One block and exit color. Levels reference the asset itself, so a color cannot be
    /// mistyped; the asset name becomes the core color id.
    /// </summary>
    [CreateAssetMenu(menuName = "Block Escape/Block Color", fileName = "Color")]
    public sealed class BlockColor : ScriptableObject
    {
        [SerializeField] private Color _display = Color.white;

        public Color Display => _display;

        public ColorId Id => new ColorId(name);
    }
}
