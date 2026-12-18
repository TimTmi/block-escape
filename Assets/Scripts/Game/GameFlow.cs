using BlockEscape.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlockEscape.Game
{
    /// <summary>
    /// Moves between the screens (SPECS §3.15): the game opens on the main menu, which leads
    /// to level selection, which starts a level. In a level, the corner buttons restart it
    /// or go back to level selection; the result panel restarts it, goes to level selection or
    /// starts the next level. Keeps the session's unlocks: a win unlocks the next level.
    /// </summary>
    public sealed class GameFlow : MonoBehaviour
    {
        [SerializeField] private LevelList _levels;
        [SerializeField] private LevelController _level;

        [Header("Main menu")]
        [SerializeField] private GameObject _mainMenu;
        [SerializeField] private Button _playButton;

        [Header("Level selection")]
        [SerializeField] private GameObject _levelSelect;

        [Tooltip("Inactive button cloned once per level, into the same parent.")]
        [SerializeField] private Button _levelButtonTemplate;

        [SerializeField] private Button _levelSelectBackButton;

        [Header("In a level")]
        [SerializeField] private Button _cornerRestartButton;
        [SerializeField] private Button _cornerLevelsButton;

        [Header("Result panel")]
        [SerializeField] private Button _resultRestartButton;
        [SerializeField] private Button _resultLevelSelectButton;
        [SerializeField] private Button _resultNextButton;

        private LevelUnlocks _unlocks;
        private Button[] _levelButtons;

        /// <summary>Index of the level being played, or -1 in the menus.</summary>
        private int _current = -1;

        private void Awake()
        {
            _unlocks = new LevelUnlocks(_levels.Levels.Count);
            _levelButtons = new Button[_levels.Levels.Count];
            for (int i = 0; i < _levelButtons.Length; i++)
            {
                int index = i;
                var button = Instantiate(_levelButtonTemplate, _levelButtonTemplate.transform.parent);
                button.name = $"Level {i + 1}";
                button.gameObject.SetActive(true);
                button.onClick.AddListener(() => Play(index));
                _levelButtons[i] = button;
            }

            _playButton.onClick.AddListener(ShowLevelSelect);
            _levelSelectBackButton.onClick.AddListener(ShowMainMenu);
            _cornerRestartButton.onClick.AddListener(_level.Restart);
            _cornerLevelsButton.onClick.AddListener(ShowLevelSelect);
            _resultRestartButton.onClick.AddListener(_level.Restart);
            _resultLevelSelectButton.onClick.AddListener(ShowLevelSelect);
            _resultNextButton.onClick.AddListener(() => Play(_current + 1));
        }

        private void Start() => ShowMainMenu();

        /// <summary>
        /// Once the level has ended: a win unlocks the next level, and the result panel offers
        /// Next level whenever that one is unlocked, by this win or an earlier one. Runs before
        /// ResultView shows the panel (LateUpdate), so it never shows a stale button.
        /// </summary>
        private void Update()
        {
            var puzzle = _level.Puzzle;
            if (_current < 0 || puzzle == null || puzzle.Status == PuzzleStatus.Playing)
                return;
            if (puzzle.Status == PuzzleStatus.Won)
                _unlocks.Win(_current);
            _resultNextButton.gameObject.SetActive(_unlocks.IsUnlocked(_current + 1));
        }

        private void ShowMainMenu()
        {
            StopLevel();
            _levelSelect.SetActive(false);
            _mainMenu.SetActive(true);
        }

        private void ShowLevelSelect()
        {
            StopLevel();
            for (int i = 0; i < _levelButtons.Length; i++)
            {
                bool unlocked = _unlocks.IsUnlocked(i);
                _levelButtons[i].interactable = unlocked;
                _levelButtons[i].GetComponentInChildren<TMP_Text>().text = LevelButtonLabel(i, unlocked);
            }
            _mainMenu.SetActive(false);
            _levelSelect.SetActive(true);
        }

        /// <summary>Starts a level by index, if it is unlocked. Also how a level is replayed.</summary>
        private void Play(int index)
        {
            if (!_unlocks.IsUnlocked(index))
                return;
            _current = index;
            _mainMenu.SetActive(false);
            _levelSelect.SetActive(false);
            _level.Play(_levels.Levels[index]);
        }

        private void StopLevel()
        {
            _current = -1;
            _level.Stop();
        }

        /// <summary>A level selection entry: the level's number, and "Locked" under it while it cannot be started.</summary>
        public static string LevelButtonLabel(int index, bool unlocked) =>
            unlocked ? $"{index + 1}" : $"{index + 1}\n<size=40%>Locked</size>";
    }
}
