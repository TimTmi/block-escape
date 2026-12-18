using System.Collections.Generic;
using UnityEngine;

namespace BlockEscape.Game
{
    /// <summary>
    /// The levels in play order. Level selection shows one entry per level, and winning one
    /// unlocks the next, so adding a level is adding its asset here: no code.
    /// </summary>
    [CreateAssetMenu(menuName = "Block Escape/Level List", fileName = "Levels")]
    public sealed class LevelList : ScriptableObject
    {
        [SerializeField] private LevelAsset[] _levels = new LevelAsset[0];

        public IReadOnlyList<LevelAsset> Levels => _levels;
    }
}
