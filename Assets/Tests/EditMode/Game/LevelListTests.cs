using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace BlockEscape.Game.Tests
{
    public class LevelListTests
    {
        private const string Path = "Assets/Data/Levels/Levels.asset";

        [Test]
        public void GameLevelList_HoldsTheFiveLevelsInOrder_EachValid()
        {
            var list = AssetDatabase.LoadAssetAtPath<LevelList>(Path);
            Assert.That(list, Is.Not.Null, Path);

            var names = list.Levels.Select(level => level == null ? null : level.name);
            Assert.That(names, Is.EqualTo(new[] { "Level01", "Level02", "Level03", "Level04", "Level05" }));
            foreach (var level in list.Levels)
                Assert.That(level.ToDefinition().Validate(), Is.Empty, level.name);
        }
    }
}
