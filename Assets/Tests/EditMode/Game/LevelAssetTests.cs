using System;
using System.Collections.Generic;
using BlockEscape.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BlockEscape.Game.Tests
{
    public class LevelAssetTests
    {
        private readonly List<ScriptableObject> _created = new List<ScriptableObject>();
        private BlockColor _red;
        private BlockColor _blue;

        [SetUp]
        public void SetUp()
        {
            _red = NewColor("Red");
            _blue = NewColor("Blue");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in _created)
                UnityEngine.Object.DestroyImmediate(asset);
            _created.Clear();
        }

        [Test]
        public void ValidAsset_ConvertsToAPlayableDefinition()
        {
            var level = NewLevel("...\n...", timeLimitSeconds: 75);
            AddBlock(level, _red, "##", new Vector2Int(0, 0));
            AddBlock(level, _blue, "#\n#", new Vector2Int(2, 0));
            AddExit(level, _red, new Vector2Int(0, 1), Direction.Up, 2);
            AddExit(level, _blue, new Vector2Int(2, 0), Direction.Right, 2);

            var definition = level.ToDefinition();

            Assert.That(definition.Board.Tiles, Has.Count.EqualTo(6));
            Assert.That(definition.TimeLimit, Is.EqualTo(TimeSpan.FromSeconds(75)));

            Assert.That(definition.Blocks, Has.Count.EqualTo(2));
            Assert.That(definition.Blocks[0].Color, Is.EqualTo(new ColorId("Red")));
            Assert.That(definition.Blocks[0].Shape.Cells, Is.EquivalentTo(new[] { new Cell(0, 0), new Cell(1, 0) }));
            Assert.That(definition.Blocks[1].Origin, Is.EqualTo(new Cell(2, 0)));
            Assert.That(definition.Blocks[1].Shape.Cells, Is.EquivalentTo(new[] { new Cell(0, 0), new Cell(0, 1) }));

            Assert.That(definition.Exits, Has.Count.EqualTo(2));
            var exit = definition.Exits[1];
            Assert.That((exit.Start, exit.Side, exit.Length, exit.Color),
                Is.EqualTo((new Cell(2, 0), Direction.Right, 2, new ColorId("Blue"))));

            Assert.That(definition.Validate(), Is.Empty);
            Assert.DoesNotThrow(() => new Puzzle(definition));
        }

        [Test]
        public void InnerColor_MakesALayeredBlock_AndLeftEmptyASingleLayerOne()
        {
            var level = NewLevel("..");
            AddBlock(level, _red, "#", new Vector2Int(0, 0), _blue);
            AddBlock(level, _blue, "#", new Vector2Int(1, 0));
            AddExit(level, _red, new Vector2Int(0, 0), Direction.Up, 1);
            AddExit(level, _blue, new Vector2Int(1, 0), Direction.Up, 1);

            var blocks = level.ToDefinition().Blocks;

            Assert.That(blocks[0].Color, Is.EqualTo(new ColorId("Red")));
            Assert.That(blocks[0].InnerColor, Is.EqualTo(new ColorId("Blue")));
            Assert.That(blocks[1].InnerColor, Is.Null);
        }

        [Test]
        public void RequiredUnits_LockTheBlockOrExit_AndLeftAtZeroNothing()
        {
            var level = NewLevel("..");
            AddBlock(level, _red, "#", new Vector2Int(0, 0), requiredUnits: 1);
            AddBlock(level, _blue, "#", new Vector2Int(1, 0));
            AddExit(level, _red, new Vector2Int(0, 0), Direction.Up, 1);
            AddExit(level, _blue, new Vector2Int(1, 0), Direction.Up, 1, requiredUnits: 1);

            var definition = level.ToDefinition();

            Assert.That(definition.Blocks[0].RequiredUnits, Is.EqualTo(1));
            Assert.That(definition.Blocks[1].RequiredUnits, Is.Zero);
            Assert.That(definition.Exits[0].RequiredUnits, Is.Zero);
            Assert.That(definition.Exits[1].RequiredUnits, Is.EqualTo(1));
            Assert.That(definition.Validate(), Is.Empty);
        }

        [Test]
        public void Shutter_CoversItsGridsCellsFromItsOrigin_OpeningAtItsUnits()
        {
            var level = NewLevel("...\n...");
            AddBlock(level, _red, "#", new Vector2Int(0, 0));
            AddBlock(level, _blue, "#", new Vector2Int(2, 1));
            AddExit(level, _red, new Vector2Int(0, 0), Direction.Left, 1);
            AddExit(level, _blue, new Vector2Int(2, 1), Direction.Up, 1);
            AddShutter(level, "##\n.#", new Vector2Int(1, 0), requiredUnits: 1);

            var definition = level.ToDefinition();

            Assert.That(definition.Shutters, Has.Count.EqualTo(1));
            Assert.That(definition.Shutters[0].Cells, Is.EquivalentTo(new[] { new Cell(1, 1), new Cell(2, 1), new Cell(2, 0) }));
            Assert.That(definition.Shutters[0].RequiredUnits, Is.EqualTo(1));
            Assert.That(definition.Validate(), Is.Empty);
        }

        [Test]
        public void BoardText_FirstRowIsTop_WindowsLineEndsAndTrailingBlankLinesIgnored()
        {
            var level = NewLevel("..\r\n.#\r\n\r\n  \n");

            var tiles = level.ToDefinition().Board.Tiles;

            Assert.That(tiles, Is.EquivalentTo(new[] { new Cell(0, 1), new Cell(1, 1), new Cell(0, 0) }));
        }

        [Test]
        public void MissingColor_IsReportedByValidation()
        {
            var level = NewLevel("..");
            AddBlock(level, null, "#", Vector2Int.zero);
            AddExit(level, null, Vector2Int.zero, Direction.Left, 1);

            var errors = level.ToDefinition().Validate();

            Assert.That(errors, Has.Exactly(1).Contains("Block 0 has no color"));
            Assert.That(errors, Has.Exactly(1).Contains("Exit 0 has no color"));
        }

        [Test]
        public void UnreadableEntries_ThrowNamingEachOne()
        {
            var level = NewLevel(".x.");
            AddBlock(level, _red, "", Vector2Int.zero);
            AddExit(level, _red, Vector2Int.zero, Direction.Left, 0);
            AddShutter(level, ".", Vector2Int.zero, requiredUnits: 1);

            var exception = Assert.Throws<InvalidLevelException>(() => level.ToDefinition());

            Assert.That(exception.Errors, Has.Count.EqualTo(4));
            Assert.That(exception.Errors[0], Does.StartWith("Board:").And.Contains("'x'"));
            Assert.That(exception.Errors[1], Does.StartWith("Block 0 shape:"));
            Assert.That(exception.Errors[2], Does.StartWith("Exit 0:"));
            Assert.That(exception.Errors[3], Does.StartWith("Shutter 0:"));
        }

        [Test]
        public void DisplayColors_MapsEachUsedColorIdToItsDisplayColor_InnerColorsIncluded_SkippingMissingOnes()
        {
            using (var so = new SerializedObject(_red))
            {
                so.FindProperty("_display").colorValue = Color.red;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var level = NewLevel("..");
            var green = NewColor("Green");
            AddBlock(level, _red, "#", new Vector2Int(0, 0), green);
            AddBlock(level, null, "#", new Vector2Int(1, 0));
            AddExit(level, _red, new Vector2Int(0, 0), Direction.Up, 1);
            AddExit(level, _blue, new Vector2Int(1, 0), Direction.Up, 1);

            var colors = level.DisplayColors();

            Assert.That(colors, Is.EquivalentTo(new Dictionary<ColorId, Color>
            {
                { new ColorId("Red"), Color.red },
                { new ColorId("Blue"), Color.white },
                { new ColorId("Green"), Color.white },
            }));
        }

        private BlockColor NewColor(string name)
        {
            var color = ScriptableObject.CreateInstance<BlockColor>();
            color.name = name;
            _created.Add(color);
            return color;
        }

        private LevelAsset NewLevel(string board, int timeLimitSeconds = 60)
        {
            var level = ScriptableObject.CreateInstance<LevelAsset>();
            _created.Add(level);
            Edit(level, so =>
            {
                so.FindProperty("_board").stringValue = board;
                so.FindProperty("_timeLimitSeconds").intValue = timeLimitSeconds;
            });
            return level;
        }

        private static void AddBlock(LevelAsset level, BlockColor color, string shape, Vector2Int origin, BlockColor innerColor = null, int requiredUnits = 0)
        {
            Edit(level, so =>
            {
                var entry = Append(so.FindProperty("_blocks"));
                entry.FindPropertyRelative("_color").objectReferenceValue = color;
                entry.FindPropertyRelative("_innerColor").objectReferenceValue = innerColor;
                entry.FindPropertyRelative("_shape").stringValue = shape;
                entry.FindPropertyRelative("_origin").vector2IntValue = origin;
                entry.FindPropertyRelative("_requiredUnits").intValue = requiredUnits;
            });
        }

        private static void AddExit(LevelAsset level, BlockColor color, Vector2Int start, Direction side, int length, int requiredUnits = 0)
        {
            Edit(level, so =>
            {
                var entry = Append(so.FindProperty("_exits"));
                entry.FindPropertyRelative("_color").objectReferenceValue = color;
                entry.FindPropertyRelative("_start").vector2IntValue = start;
                entry.FindPropertyRelative("_side").enumValueIndex = (int)side;
                entry.FindPropertyRelative("_length").intValue = length;
                entry.FindPropertyRelative("_requiredUnits").intValue = requiredUnits;
            });
        }

        private static void AddShutter(LevelAsset level, string cells, Vector2Int origin, int requiredUnits)
        {
            Edit(level, so =>
            {
                var entry = Append(so.FindProperty("_shutters"));
                entry.FindPropertyRelative("_cells").stringValue = cells;
                entry.FindPropertyRelative("_origin").vector2IntValue = origin;
                entry.FindPropertyRelative("_requiredUnits").intValue = requiredUnits;
            });
        }

        private static SerializedProperty Append(SerializedProperty array)
        {
            array.arraySize++;
            return array.GetArrayElementAtIndex(array.arraySize - 1);
        }

        private static void Edit(LevelAsset level, Action<SerializedObject> edit)
        {
            using (var so = new SerializedObject(level))
            {
                edit(so);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
