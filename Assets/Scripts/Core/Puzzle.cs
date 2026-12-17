using System;
using System.Collections.Generic;
using System.Linq;

namespace BlockEscape.Core
{
    /// <summary>
    /// The live state of one level attempt. Always built from a LevelDefinition, so a
    /// restart is a new Puzzle from the same definition: blocks, timer and status all
    /// start over.
    /// </summary>
    public sealed class Puzzle
    {
        private readonly List<Block> _blocks;
        private readonly Dictionary<Cell, Block> _occupancy = new Dictionary<Cell, Block>();

        public Puzzle(LevelDefinition level)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));

            var errors = level.Validate();
            if (errors.Count > 0)
                throw new InvalidLevelException(errors);

            _blocks = level.Blocks.Select((definition, id) => new Block(id, definition)).ToList();
            foreach (var block in _blocks)
                foreach (var cell in block.CoveredTiles)
                    _occupancy.Add(cell, block);
            Timer = new LevelTimer(level.TimeLimit);
        }

        public LevelDefinition Level { get; }
        public Board Board => Level.Board;
        public IReadOnlyList<Block> Blocks => _blocks;
        public IReadOnlyList<Exit> Exits => Level.Exits;
        public LevelTimer Timer { get; }

        /// <summary>
        /// Lost once the timer runs out, won once every block is removed, playing until then.
        /// The timer stops when no block is left in play, so a level cannot be lost while its
        /// last blocks play their exit animations.
        /// </summary>
        public PuzzleStatus Status =>
            Timer.HasExpired ? PuzzleStatus.Lost
            : _blocks.All(block => block.State == BlockState.Removed) ? PuzzleStatus.Won
            : PuzzleStatus.Playing;

        /// <summary>The block being dragged, or null. Only one block moves at a time.</summary>
        public Block DraggedBlock { get; private set; }

        /// <summary>
        /// The parked block covering a tile, or null. The dragged block is not parked: it
        /// leaves the occupancy when picked up and rejoins it when released.
        /// </summary>
        public Block BlockAt(Cell cell) => _occupancy.TryGetValue(cell, out var block) ? block : null;

        /// <summary>
        /// Whether a block may occupy this tile: playable and not covered by a parked
        /// block. Collision asks here rather than the board, so later obstructions
        /// (closed shutters) are added in one place.
        /// </summary>
        public bool IsFree(Cell cell) => Board.IsPlayable(cell) && BlockAt(cell) == null;

        /// <summary>Whether the player may pick this block up: only while playing. Later rules (locks) add their check here.</summary>
        public bool CanMove(Block block) =>
            Status == PuzzleStatus.Playing && Owns(block) && block.State == BlockState.InPlay;

        /// <summary>Whether a block may leave through an exit: their colors match. Later rules (locked exits) add their check here.</summary>
        public bool CanExitThrough(Block block, Exit exit) => block.Color == exit.Color;

        /// <summary>
        /// Picks a block up; the first pick-up starts the timer. False, with no change, while
        /// another block is dragged or this one cannot move.
        /// </summary>
        public bool BeginDrag(Block block)
        {
            if (DraggedBlock != null || !CanMove(block))
                return false;

            foreach (var cell in block.CoveredTiles)
                _occupancy.Remove(cell);
            DraggedBlock = block;
            Timer.Start();
            return true;
        }

        /// <summary>
        /// Moves the dragged block from where it is towards target, which may be anywhere,
        /// and returns where it ended up. Each axis moves towards target on its own: a block
        /// blocked on one axis slides on the other at full speed, and turns at the first
        /// opening it reaches. Where both axes are free from the start, the axis nearer the
        /// drag direction goes first. It stops only when neither axis can move closer, so
        /// calling again with the same target changes nothing. It never overlaps anything
        /// that is not free, except the opening of an exit it can leave through: poking
        /// into one starts the block Exiting at the tile flush against it and ends the drag.
        /// </summary>
        public Position DragTo(Position target)
        {
            var block = RequireDraggedBlock();
            bool xFirst = Math.Abs((long)target.X - block.Position.X) >= Math.Abs((long)target.Y - block.Position.Y);
            // Each sweep only moves towards target, so this ends.
            Position before;
            do
            {
                before = block.Position;
                if (SweepOrExit(block, target, alongX: xFirst) || SweepOrExit(block, target, alongX: !xFirst))
                    break;
            }
            while (block.Position != before);
            return block.Position;
        }

        /// <summary>
        /// Drops the dragged block, snapping it to the nearest tile. Throws when no block is
        /// dragged, including after DragTo ended the drag because the block entered an exit
        /// or Advance ended it because time ran out: check DraggedBlock first.
        /// </summary>
        public void EndDrag() => Drop(RequireDraggedBlock());

        /// <summary>
        /// Removes a block whose exit animation has finished, freeing its tiles. Until then
        /// an Exiting block still covers them. Removing the last block wins the level. An
        /// animation that was already playing may still finish after the level is lost.
        /// Throws, with no change, for any block that is not Exiting.
        /// </summary>
        public void CompleteExit(Block block)
        {
            if (!Owns(block) || block.State != BlockState.Exiting)
                throw new InvalidOperationException($"{block?.ToString() ?? "null"} is not leaving through an exit.");

            foreach (var cell in block.CoveredTiles)
                _occupancy.Remove(cell);
            block.State = BlockState.Removed;
        }

        /// <summary>
        /// Moves time forward by elapsed, which presentation passes every frame, gameplay
        /// animations included. The timer counts it down once started, unless paused or no
        /// block is left in play. When time runs out the level is lost, and a block being
        /// dragged is dropped where it is, snapped like a release. Throws for negative time.
        /// </summary>
        public void Advance(TimeSpan elapsed)
        {
            if (elapsed < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(elapsed), elapsed, "Time cannot go backwards.");
            if (Status != PuzzleStatus.Playing || _blocks.All(block => block.State != BlockState.InPlay))
                return;

            Timer.Advance(elapsed);
            if (Timer.HasExpired && DraggedBlock != null)
                Drop(DraggedBlock);
        }

        private bool Owns(Block block) =>
            block != null && block.Id >= 0 && block.Id < _blocks.Count && _blocks[block.Id] == block;

        private Block RequireDraggedBlock() =>
            DraggedBlock ?? throw new InvalidOperationException("No block is being dragged.");

        /// <summary>Snaps the dragged block to the nearest tile and parks it there.</summary>
        private void Drop(Block block)
        {
            // Always free: the nearest tile's cells are a subset of the tiles the block
            // overlaps now, and DragTo only ever leaves it where every overlapped tile is
            // free, or pokes at most BodyInset + 1 units into an exit opening.
            block.Position = Position.FromCell(block.Position.NearestCell());
            foreach (var cell in block.CoveredTiles)
                _occupancy.Add(cell, block);
            DraggedBlock = null;
        }

        /// <summary>
        /// Sweeps the dragged block along one axis. If it ends poking into an exit opening it
        /// starts leaving: it is dropped flush against the exit as Exiting, and true is returned.
        /// </summary>
        private bool SweepOrExit(Block block, Position target, bool alongX)
        {
            block.Position = Sweep(block, target, alongX);
            var exit = ExitEntered(block, block.Position);
            if (exit == null)
                return false;

            Drop(block);
            block.State = BlockState.Exiting;
            block.Exit = exit;
            return true;
        }

        /// <summary>
        /// Moves the block along one axis towards target and returns where it stops: blocked,
        /// at target, poking into an exit opening, or at the first point where the other axis
        /// can move towards target (the first chance to turn).
        /// </summary>
        private Position Sweep(Block block, Position target, bool alongX)
        {
            var position = block.Position;
            while (true)
            {
                var step = Advance(block, position, target, alongX, out bool blocked);
                if (step == position)
                    return position;
                position = step;
                if (blocked || !IsOverFreeTiles(block, position) || Advance(block, position, target, !alongX, out _) != position)
                    return position;
            }
        }

        /// <summary>
        /// One move along an axis towards target: to the next point where a body edge crosses
        /// a tile line, or to target if nearer. The tiles under the body only change at such
        /// points, so checking the end of the move is exact. If the end overlaps a tile that
        /// is not free, the block stops one unit short, flush against it, and blocked is true.
        /// Returns position when already level with target.
        /// </summary>
        private Position Advance(Block block, Position position, Position target, bool alongX, out bool blocked)
        {
            blocked = false;
            int current = alongX ? position.X : position.Y;
            int goal = alongX ? target.X : target.Y;
            if (current == goal)
                return position;

            int direction = goal > current ? 1 : -1;
            int next = NextEdgeCrossing(current, direction);
            if (direction > 0 ? next > goal : next < goal)
                next = goal;

            var step = alongX ? new Position(next, position.Y) : new Position(position.X, next);
            if (Fits(block, step))
                return step;

            blocked = true;
            next -= direction;
            return alongX ? new Position(next, position.Y) : new Position(position.X, next);
        }

        /// <summary>
        /// The nearest coordinate past current, in direction, where a body edge enters or
        /// leaves a tile. Moving up, the far edge enters the next tile at BodyInset + 1 past a
        /// line and the near edge leaves its tile at BodyInset before the next line; moving
        /// down mirrors that.
        /// </summary>
        private static int NextEdgeCrossing(int current, int direction)
        {
            const int u = Position.UnitsPerTile;
            const int m = BlockShape.BodyInset;
            return direction > 0
                ? Math.Min(NextWithRemainder(current, 1, m + 1), NextWithRemainder(current, 1, u - m))
                : Math.Max(NextWithRemainder(current, -1, u - m - 1), NextWithRemainder(current, -1, m));
        }

        /// <summary>The nearest coordinate past current, in direction, whose remainder modulo a tile is remainder.</summary>
        private static int NextWithRemainder(int current, int direction, int remainder)
        {
            const int u = Position.UnitsPerTile;
            int offset = current - Position.TileFloor(current) * u;
            int distance = direction > 0 ? remainder - offset : offset - remainder;
            distance = ((distance % u) + u) % u;
            return current + direction * (distance == 0 ? u : distance);
        }

        private bool Fits(Block block, Position position) =>
            IsOverFreeTiles(block, position) || ExitEntered(block, position) != null;

        private bool IsOverFreeTiles(Block block, Position position) => block.Shape.TilesUnder(position).All(IsFree);

        /// <summary>
        /// The exit whose opening the body pokes into at position, if the block can leave
        /// through it: every tile under the body that is not free lies just outside that
        /// opening, and the way out is clear. Null otherwise, including when the body is over
        /// free tiles only.
        /// </summary>
        private Exit ExitEntered(Block block, Position position)
        {
            var outside = block.Shape.TilesUnder(position).Where(tile => !IsFree(tile)).ToList();
            if (outside.Count == 0)
                return null;

            // A fitting body pokes in at most BodyInset + 1 units and is off the opening's
            // width by at most BodyInset, so the nearest tile is the one flush against it.
            var origin = position.NearestCell();
            return Exits.FirstOrDefault(exit =>
                CanExitThrough(block, exit)
                && outside.All(tile => exit.DistancePast(tile) == 1 && exit.Spans(tile))
                && IsWayOutClear(block.Shape, origin, exit));
        }

        /// <summary>
        /// Whether a block at origin can slide straight out through exit: it starts on the
        /// inner side of the opening, every board tile its cells pass over is free, and every
        /// cell crosses the opening within its width. Past the opening the way is open.
        /// Partial obstruction (a block wider than the opening, or a blocked lane in front of
        /// a recessed cell) fails here.
        /// </summary>
        private bool IsWayOutClear(BlockShape shape, Cell origin, Exit exit)
        {
            var cells = shape.CellsAt(origin).ToList();
            if (cells.Any(cell => exit.DistancePast(cell) > 0))
                return false;

            int slide = 1 - cells.Min(exit.DistancePast);
            for (int distance = 1; distance <= slide; distance++)
            {
                foreach (var cell in cells)
                {
                    var moved = cell.Neighbor(exit.Side, distance);
                    if (exit.DistancePast(moved) > 0 ? !exit.Spans(moved) : !IsFree(moved))
                        return false;
                }
            }
            return true;
        }
    }
}
