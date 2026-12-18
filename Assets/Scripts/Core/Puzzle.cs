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
        private readonly Dictionary<Cell, Shutter> _shutterAt = new Dictionary<Cell, Shutter>();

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
            foreach (var shutter in level.Shutters)
                foreach (var cell in shutter.Cells)
                    _shutterAt.Add(cell, shutter);
            Timer = new LevelTimer(level.TimeLimit);
        }

        public LevelDefinition Level { get; }
        public Board Board => Level.Board;
        public IReadOnlyList<Block> Blocks => _blocks;
        public IReadOnlyList<Exit> Exits => Level.Exits;
        public IReadOnlyList<Shutter> Shutters => Level.Shutters;
        public LevelTimer Timer { get; }

        /// <summary>
        /// Lost once the timer runs out, won once every block is removed, playing until then.
        /// The timer stops once every block has left for good or is on its way out, so a level
        /// cannot be lost while its last blocks play their exit animations. A layered block
        /// losing its outer layer is not on its way out: it stays on the board.
        /// </summary>
        public PuzzleStatus Status =>
            Timer.HasExpired ? PuzzleStatus.Lost
            : _blocks.All(block => block.State == BlockState.Removed) ? PuzzleStatus.Won
            : PuzzleStatus.Playing;

        /// <summary>
        /// Freed units so far: one per block removed and one per outer layer removed, counted
        /// when its exit animation completes. Locks (UnitsToUnlock) and shutters (UnitsToOpen) open on this count.
        /// </summary>
        public int FreedUnits { get; private set; }

        /// <summary>The block being dragged, or null. Only one block moves at a time.</summary>
        public Block DraggedBlock { get; private set; }

        /// <summary>
        /// The parked block covering a tile, or null. The dragged block is not parked: it
        /// leaves the occupancy when picked up and rejoins it when released.
        /// </summary>
        public Block BlockAt(Cell cell) => _occupancy.TryGetValue(cell, out var block) ? block : null;

        /// <summary>Whether a block may occupy this tile: open and not covered by a parked block.</summary>
        public bool IsFree(Cell cell) => IsOpen(cell) && BlockAt(cell) == null;

        /// <summary>
        /// Whether the player may pick this block up: only while playing, and not while it is
        /// locked or hidden under a closed shutter.
        /// </summary>
        public bool CanMove(Block block) =>
            Status == PuzzleStatus.Playing && Owns(block) && block.State == BlockState.InPlay
            && UnitsToUnlock(block) == 0 && !IsHidden(block);

        /// <summary>
        /// Whether a block may leave through an exit: their colors match and the exit is not
        /// locked. Any other exit is wall to the block.
        /// </summary>
        public bool CanExitThrough(Block block, Exit exit) => block.Color == exit.Color && UnitsToUnlock(exit) == 0;

        /// <summary>
        /// How many more units must be freed before a locked block can move; 0 once unlocked, and
        /// for a block that never was locked. Freed units only grow, so unlocking is for good.
        /// </summary>
        public int UnitsToUnlock(Block block) => Math.Max(0, block.RequiredUnits - FreedUnits);

        /// <summary>
        /// How many more units must be freed before blocks can leave through a locked exit; 0 once
        /// unlocked, and for an exit that never was locked.
        /// </summary>
        public int UnitsToUnlock(Exit exit) => Math.Max(0, exit.RequiredUnits - FreedUnits);

        /// <summary>
        /// How many more units must be freed before a shutter opens; 0 once open. Freed units only
        /// grow, so an opened shutter stays open.
        /// </summary>
        public int UnitsToOpen(Shutter shutter) => Math.Max(0, shutter.RequiredUnits - FreedUnits);

        /// <summary>Whether a closed shutter covers this tile: no block may enter it.</summary>
        public bool IsCovered(Cell cell) => _shutterAt.TryGetValue(cell, out var shutter) && UnitsToOpen(shutter) > 0;

        /// <summary>
        /// Whether a block lies under a closed shutter: it cannot be picked up, and the player
        /// does not see it. Level validation puts a block wholly under one shutter or under none.
        /// </summary>
        public bool IsHidden(Block block) => block.CoveredTiles.Any(IsCovered);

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
        /// opening it reaches. Where both axes are free it heads along the straight line to
        /// target, in steps of at most StepLength, and where both are free from the start
        /// the axis nearer the drag direction goes first. Its body never overlaps a tile
        /// that is not open, nor another block's body, except the opening of an exit it can
        /// leave through: poking into one starts the block Exiting at the tile flush against
        /// it and ends the drag. So does a block left pushed against the board edge towards an
        /// exit it is less than half a tile beside (see SnapIntoExit), so the player need not
        /// line it up exactly. maxTravel caps how far it goes along its path in this call,
        /// in units, so presentation can limit its speed; without it, the block goes until
        /// neither axis can move closer, so calling again with the same target changes nothing.
        /// </summary>
        public Position DragTo(Position target, int maxTravel = int.MaxValue)
        {
            if (maxTravel < 0)
                throw new ArgumentOutOfRangeException(nameof(maxTravel), maxTravel, "Travel cannot be negative.");
            var block = RequireDraggedBlock();
            bool xFirst = Math.Abs((long)target.X - block.Position.X) >= Math.Abs((long)target.Y - block.Position.Y);
            double travel = maxTravel;
            // Each step moves at least one unit towards target, so this ends.
            while (travel > 0)
            {
                var start = block.Position;
                double dx = Math.Abs((double)target.X - start.X);
                double dy = Math.Abs((double)target.Y - start.Y);
                double distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance == 0)
                    break;

                // Split the step between the axes along the line to target. Whatever the first
                // axis cannot use goes to the second, so a blocked axis does not slow the other.
                double length = Math.Min(travel, StepLength);
                int first = (int)Math.Ceiling(length * (xFirst ? dx : dy) / distance);
                int second = (int)Math.Ceiling(length * (xFirst ? dy : dx) / distance);
                if (SweepOrExit(block, target, xFirst, first, out int moved)
                    || SweepOrExit(block, target, !xFirst, Math.Min(second + first - moved, (int)Math.Ceiling(length)), out _))
                    break;
                if (block.Position == start)
                    break;

                double mx = block.Position.X - start.X;
                double my = block.Position.Y - start.Y;
                travel -= Math.Sqrt(mx * mx + my * my);
            }
            if (DraggedBlock == block)
                SnapIntoExit(block, target);
            return block.Position;
        }

        /// <summary>
        /// The longest step DragTo takes before it splits the way between the axes again,
        /// in units: a drag through open space stays this close to the straight line.
        /// </summary>
        public const int StepLength = BlockShape.BodyInset;

        /// <summary>
        /// Drops the dragged block, snapping it to the nearest tile. Throws when no block is
        /// dragged, including after DragTo ended the drag because the block entered an exit
        /// or Advance ended it because time ran out: check DraggedBlock first.
        /// </summary>
        public void EndDrag() => Drop(RequireDraggedBlock());

        /// <summary>
        /// Finishes an exit animation. A single-layer block is removed, freeing its tiles;
        /// removing the last block wins the level. A layered block only loses its outer layer:
        /// it stays where it is, covering its tiles, as a single-layer block of its inner color,
        /// back in play for the player to pick up again. Until then an Exiting block still
        /// covers its tiles. An animation that was already playing may still finish after the
        /// level is lost. Either way it frees one unit. Throws, with no change, for any block
        /// that is not Exiting.
        /// </summary>
        public void CompleteExit(Block block)
        {
            if (!Owns(block) || block.State != BlockState.Exiting)
                throw new InvalidOperationException($"{block?.ToString() ?? "null"} is not leaving through an exit.");

            FreedUnits++;
            if (block.IsLayered)
            {
                block.RemoveOuterLayer();
                block.Exit = null;
                block.State = BlockState.InPlay;
                return;
            }
            foreach (var cell in block.CoveredTiles)
                _occupancy.Remove(cell);
            block.State = BlockState.Removed;
        }

        /// <summary>
        /// Moves time forward by elapsed, which presentation passes every frame, gameplay
        /// animations included. The timer counts it down once started, unless paused or every
        /// block has left for good or is on its way out. When time runs out the level is lost, and a block being
        /// dragged is dropped where it is, snapped like a release. Throws for negative time.
        /// </summary>
        public void Advance(TimeSpan elapsed)
        {
            if (elapsed < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(elapsed), elapsed, "Time cannot go backwards.");
            if (Status != PuzzleStatus.Playing || _blocks.All(IsLeavingForGood))
                return;

            Timer.Advance(elapsed);
            if (Timer.HasExpired && DraggedBlock != null)
                Drop(DraggedBlock);
        }

        /// <summary>Whether a block is removed or leaving with no layer left to stay behind.</summary>
        private static bool IsLeavingForGood(Block block) =>
            block.State == BlockState.Removed || (block.State == BlockState.Exiting && !block.IsLayered);

        private bool Owns(Block block) =>
            block != null && block.Id >= 0 && block.Id < _blocks.Count && _blocks[block.Id] == block;

        private Block RequireDraggedBlock() =>
            DraggedBlock ?? throw new InvalidOperationException("No block is being dragged.");

        /// <summary>Whether a tile is open ground for a block: playable and not under a closed shutter.</summary>
        private bool IsOpen(Cell cell) => Board.IsPlayable(cell) && !IsCovered(cell);

        /// <summary>
        /// Whether the dragged block's body at position touches nothing: it overlaps open
        /// tiles only, and no parked block's body (both bodies are inset, so twice the inset
        /// against the parked block's tiles). Blocks pushed together touch.
        /// </summary>
        private bool IsClear(Block block, Position position) =>
            block.Shape.TilesUnder(position).All(IsOpen)
            && block.Shape.TilesUnder(position, 2 * BlockShape.BodyInset).All(cell => BlockAt(cell) == null);

        /// <summary>Snaps the dragged block to the nearest tile and parks it there.</summary>
        private void Drop(Block block)
        {
            // Always free: the nearest tile's cells lie under the body with either inset,
            // and DragTo only ever leaves it where IsClear holds, or poking at most
            // BodyInset + 1 units into an exit opening.
            block.Position = Position.FromCell(block.Position.NearestCell());
            foreach (var cell in block.CoveredTiles)
                _occupancy.Add(cell, block);
            DraggedBlock = null;
        }

        /// <summary>
        /// Sweeps the dragged block at most limit units along one axis; moved is how far it
        /// went. If it ends poking into an exit opening it starts leaving: it is dropped flush
        /// against the exit as Exiting, and true is returned.
        /// </summary>
        private bool SweepOrExit(Block block, Position target, bool alongX, int limit, out int moved)
        {
            var before = block.Position;
            block.Position = Sweep(block, target, alongX, limit);
            moved = alongX ? Math.Abs(block.Position.X - before.X) : Math.Abs(block.Position.Y - before.Y);
            var exit = ExitEntered(block, block.Position);
            if (exit == null)
                return false;

            StartExit(block, exit);
            return true;
        }

        /// <summary>Drops the dragged block flush against an exit it entered and starts it leaving.</summary>
        private void StartExit(Block block, Exit exit)
        {
            Drop(block);
            block.State = BlockState.Exiting;
            block.Exit = exit;
        }

        /// <summary>
        /// Starts the dragged block leaving when it is pushed against the board edge towards an
        /// exit and its nearest tile is a spot it can leave from: it lies along the exit's
        /// tiles and its way out is clear. So a block less than half a tile beside the opening
        /// snaps onto it and leaves, instead of waiting against the wall. Pushed means target
        /// lies further that way and the block cannot move one unit closer on that axis.
        /// </summary>
        private void SnapIntoExit(Block block, Position target)
        {
            var origin = block.Position.NearestCell();
            var cells = block.Shape.CellsAt(origin).ToList();
            foreach (bool alongX in new[] { true, false })
            {
                Advance(block, block.Position, target, alongX, 1, out bool blocked);
                if (!blocked)
                    continue;
                // Compared, not subtracted: target may be anywhere, and the difference could overflow.
                bool forwards = alongX ? target.X > block.Position.X : target.Y > block.Position.Y;
                var side = alongX
                    ? (forwards ? Direction.Right : Direction.Left)
                    : (forwards ? Direction.Up : Direction.Down);
                var exit = Exits.FirstOrDefault(candidate =>
                    candidate.Side == side
                    && CanExitThrough(block, candidate)
                    && cells.Max(candidate.DistancePast) == 0
                    && IsWayOutClear(block.Shape, origin, candidate));
                if (exit == null)
                    continue;
                StartExit(block, exit);
                return;
            }
        }

        /// <summary>
        /// Moves the block at most limit units along one axis towards target and returns
        /// where it stops: blocked, at target, at the limit, poking into an exit opening, or at
        /// the first point where the other axis can move towards target (the first chance to turn).
        /// </summary>
        private Position Sweep(Block block, Position target, bool alongX, int limit)
        {
            var start = block.Position;
            var position = start;
            while (true)
            {
                int left = limit - (alongX ? Math.Abs(position.X - start.X) : Math.Abs(position.Y - start.Y));
                var step = Advance(block, position, target, alongX, left, out bool blocked);
                if (step == position)
                    return position;
                position = step;
                // One unit is enough to tell: the tiles under the body only change at edge crossings.
                if (blocked || !IsClear(block, position) || Advance(block, position, target, !alongX, 1, out _) != position)
                    return position;
            }
        }

        /// <summary>
        /// One move along an axis towards target: to the next point where a body edge crosses
        /// a tile line, or to target or maxStep units away if nearer. The tiles under the body
        /// only change at such points, so checking the end of the move is exact. If the end
        /// is not clear, the block stops one unit short, flush against what it hit, and
        /// blocked is true. Returns position when already level with target or maxStep is 0.
        /// </summary>
        private Position Advance(Block block, Position position, Position target, bool alongX, int maxStep, out bool blocked)
        {
            blocked = false;
            int current = alongX ? position.X : position.Y;
            int goal = alongX ? target.X : target.Y;
            if (current == goal || maxStep <= 0)
                return position;

            int direction = goal > current ? 1 : -1;
            int next = NextEdgeCrossing(current, direction);
            if (direction > 0 ? next > goal : next < goal)
                next = goal;
            int reach = current + direction * maxStep;
            if (direction > 0 ? next > reach : next < reach)
                next = reach;

            var step = alongX ? new Position(next, position.Y) : new Position(position.X, next);
            if (Fits(block, step))
                return step;

            blocked = true;
            next -= direction;
            return alongX ? new Position(next, position.Y) : new Position(position.X, next);
        }

        /// <summary>
        /// The nearest coordinate past current, in direction, where a body edge enters or
        /// leaves a tile, for either inset IsClear checks (m and 2m). Moving up, the far edge
        /// enters the next tile at m + 1 past a line and the near edge leaves its tile at m
        /// before the next line; moving down mirrors that.
        /// </summary>
        private static int NextEdgeCrossing(int current, int direction)
        {
            return direction > 0
                ? Math.Min(Crossing(BlockShape.BodyInset), Crossing(2 * BlockShape.BodyInset))
                : Math.Max(Crossing(BlockShape.BodyInset), Crossing(2 * BlockShape.BodyInset));

            int Crossing(int m)
            {
                const int u = Position.UnitsPerTile;
                return direction > 0
                    ? Math.Min(NextWithRemainder(current, 1, m + 1), NextWithRemainder(current, 1, u - m))
                    : Math.Max(NextWithRemainder(current, -1, u - m - 1), NextWithRemainder(current, -1, m));
            }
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
            IsClear(block, position) || ExitEntered(block, position) != null;

        /// <summary>
        /// The exit whose opening the body pokes into at position, if the block can leave
        /// through it: it touches no parked block, every tile under the body that is not open
        /// lies just outside that opening, and the way out is clear. Null otherwise,
        /// including when the body is over open tiles only.
        /// </summary>
        private Exit ExitEntered(Block block, Position position)
        {
            if (block.Shape.TilesUnder(position, 2 * BlockShape.BodyInset).Any(cell => BlockAt(cell) != null))
                return null;
            var outside = block.Shape.TilesUnder(position).Where(tile => !IsOpen(tile)).ToList();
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
