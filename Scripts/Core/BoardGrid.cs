using System;
using System.Collections.Generic;

namespace ImmuneVector.Core
{
    public sealed class BoardGrid
    {
        public int Width { get; }
        public int Height { get; }
        public int InitialInfectedCells { get; }

        private readonly CellState[] _cells;
        private readonly bool[] _perimeter;
        private readonly bool[] _regrowthWarning;
        private readonly int[] _bfsQueue;
        private readonly bool[] _bfsVisited;

        public int ClaimedCells { get; private set; }
        public int CauterizedCells { get; private set; }
        public int RemainingInfectedCells { get; private set; }
        public bool IsDirty { get; set; } = true;

        public float ClearedPercent =>
            InitialInfectedCells > 0 ? (float)ClaimedCells / InitialInfectedCells * 100f : 0f;

        public float CauterizedPercent =>
            InitialInfectedCells > 0 ? (float)CauterizedCells / InitialInfectedCells * 100f : 0f;

        public BoardGrid(int width = 120, int height = 100)
        {
            if (width < 12 || height < 12)
                throw new ArgumentOutOfRangeException(nameof(width), "Board must be at least 12x12.");

            Width = width;
            Height = height;
            InitialInfectedCells = (width - 2) * (height - 2);
            int total = width * height;
            _cells = new CellState[total];
            _perimeter = new bool[total];
            _regrowthWarning = new bool[total];
            _bfsQueue = new int[total];
            _bfsVisited = new bool[total];

            Reset();
        }

        public void Reset()
        {
            Array.Clear(_regrowthWarning, 0, _regrowthWarning.Length);
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    bool border = x == 0 || y == 0 || x == Width - 1 || y == Height - 1;
                    _cells[Index(x, y)] = border ? CellState.OuterMembrane : CellState.Infected;
                }
            }

            RecountAndRebuildPerimeter();
        }

        public int Index(int x, int y) => y * Width + x;

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public bool InBounds(GridPoint p) => InBounds(p.X, p.Y);

        public CellState Get(int x, int y) => _cells[Index(x, y)];

        public CellState Get(GridPoint p) => _cells[Index(p.X, p.Y)];

        public ReadOnlySpan<CellState> RawCells => _cells;
        public ReadOnlySpan<bool> RawPerimeter => _perimeter;
        public ReadOnlySpan<bool> RawRegrowthWarning => _regrowthWarning;

        public void SetRaw(int x, int y, CellState state)
        {
            _cells[Index(x, y)] = state;
            IsDirty = true;
        }

        public void SetRaw(GridPoint p, CellState state) => SetRaw(p.X, p.Y, state);

        public void SetRegrowthWarning(int x, int y, bool active)
        {
            int idx = Index(x, y);
            if (_regrowthWarning[idx] != active)
            {
                _regrowthWarning[idx] = active;
                IsDirty = true;
            }
        }

        public void ClearRegrowthWarnings()
        {
            bool changed = false;
            for (int i = 0; i < _regrowthWarning.Length; i++)
            {
                if (_regrowthWarning[i])
                {
                    _regrowthWarning[i] = false;
                    changed = true;
                }
            }
            if (changed) IsDirty = true;
        }

        public static bool IsSafeState(CellState state) =>
            state == CellState.OuterMembrane || state == CellState.Healing || state == CellState.Cauterized;

        public bool IsSafe(int x, int y) => InBounds(x, y) && IsSafeState(_cells[Index(x, y)]);
        public bool IsSafe(GridPoint p) => IsSafe(p.X, p.Y);

        public bool IsPerimeter(int x, int y) => InBounds(x, y) && _perimeter[Index(x, y)];
        public bool IsPerimeter(GridPoint p) => IsPerimeter(p.X, p.Y);

        public bool IsInfected(int x, int y) => InBounds(x, y) && _cells[Index(x, y)] == CellState.Infected;
        public bool IsInfected(GridPoint p) => IsInfected(p.X, p.Y);

        public bool IsTrail(int x, int y) => InBounds(x, y) && _cells[Index(x, y)] == CellState.Trail;
        public bool IsTrail(GridPoint p) => IsTrail(p.X, p.Y);

        public void ClearTrailToInfected(List<GridPoint> trailCells)
        {
            for (int i = 0; i < trailCells.Count; i++)
            {
                GridPoint p = trailCells[i];
                if (InBounds(p) && _cells[Index(p.X, p.Y)] == CellState.Trail)
                {
                    _cells[Index(p.X, p.Y)] = CellState.Infected;
                }
            }
            trailCells.Clear();
            RecountAndRebuildPerimeter();
        }

        public void RecountAndRebuildPerimeter()
        {
            int claimed = 0;
            int cauterized = 0;
            int infected = 0;

            for (int y = 0; y < Height; y++)
            {
                int row = y * Width;
                for (int x = 0; x < Width; x++)
                {
                    CellState state = _cells[row + x];
                    if (state == CellState.Healing)
                    {
                        claimed++;
                    }
                    else if (state == CellState.Cauterized)
                    {
                        claimed++;
                        cauterized++;
                    }
                    else if (state == CellState.Infected)
                    {
                        infected++;
                    }

                    if (!IsSafeState(state))
                    {
                        _perimeter[row + x] = false;
                        continue;
                    }

                    bool touchesInfected = false;
                    int minY = y > 0 ? y - 1 : 0;
                    int maxY = y < Height - 1 ? y + 1 : Height - 1;
                    int minX = x > 0 ? x - 1 : 0;
                    int maxX = x < Width - 1 ? x + 1 : Width - 1;

                    for (int ny = minY; ny <= maxY && !touchesInfected; ny++)
                    {
                        int nRow = ny * Width;
                        for (int nx = minX; nx <= maxX; nx++)
                        {
                            if (_cells[nRow + nx] == CellState.Infected)
                            {
                                touchesInfected = true;
                                break;
                            }
                        }
                    }

                    _perimeter[row + x] = touchesInfected;
                }
            }

            ClaimedCells = claimed;
            CauterizedCells = cauterized;
            RemainingInfectedCells = infected;
            IsDirty = true;
        }

        public GridPoint FindNearestPerimeterCell(GridPoint start)
        {
            int sx = Math.Clamp(start.X, 0, Width - 1);
            int sy = Math.Clamp(start.Y, 0, Height - 1);
            int startIdx = Index(sx, sy);
            if (_perimeter[startIdx])
                return new GridPoint(sx, sy);

            Array.Clear(_bfsVisited, 0, _bfsVisited.Length);
            int head = 0;
            int tail = 0;
            _bfsVisited[startIdx] = true;
            _bfsQueue[tail++] = startIdx;

            while (head < tail)
            {
                int curr = _bfsQueue[head++];
                int cx = curr % Width;
                int cy = curr / Width;

                if (_perimeter[curr])
                    return new GridPoint(cx, cy);

                TryEnqueue(cx + 1, cy, ref tail);
                TryEnqueue(cx - 1, cy, ref tail);
                TryEnqueue(cx, cy + 1, ref tail);
                TryEnqueue(cx, cy - 1, ref tail);
            }

            return new GridPoint(Width / 2, 0);
        }

        public GridPoint FindNearestInfectedCell(GridPoint start)
        {
            int sx = Math.Clamp(start.X, 1, Width - 2);
            int sy = Math.Clamp(start.Y, 1, Height - 2);
            int startIdx = Index(sx, sy);
            if (_cells[startIdx] == CellState.Infected)
                return new GridPoint(sx, sy);

            Array.Clear(_bfsVisited, 0, _bfsVisited.Length);
            int head = 0;
            int tail = 0;
            _bfsVisited[startIdx] = true;
            _bfsQueue[tail++] = startIdx;

            while (head < tail)
            {
                int curr = _bfsQueue[head++];
                int cx = curr % Width;
                int cy = curr / Width;

                if (_cells[curr] == CellState.Infected)
                    return new GridPoint(cx, cy);

                TryEnqueue(cx + 1, cy, ref tail);
                TryEnqueue(cx - 1, cy, ref tail);
                TryEnqueue(cx, cy + 1, ref tail);
                TryEnqueue(cx, cy - 1, ref tail);
            }

            return new GridPoint(Width / 2, Height / 2);
        }

        private void TryEnqueue(int x, int y, ref int tail)
        {
            if (!InBounds(x, y)) return;
            int idx = Index(x, y);
            if (_bfsVisited[idx]) return;
            _bfsVisited[idx] = true;
            _bfsQueue[tail++] = idx;
        }

        private void TryEnqueueInfected(int x, int y, ref int tail)
        {
            if (!InBounds(x, y)) return;
            int idx = Index(x, y);
            if (_bfsVisited[idx] || _cells[idx] != CellState.Infected) return;
            _bfsVisited[idx] = true;
            _bfsQueue[tail++] = idx;
        }

        /// <summary>
        /// Checks whether stepping from currentPos onto nextPos while cutting still leaves
        /// a walkable Infected path back to any Safe cell (preventing self-trapped pockets).
        /// </summary>
        public bool CanReachSafeAfterStepping(GridPoint currentPos, GridPoint nextPos)
        {
            if (!InBounds(nextPos)) return false;
            if (IsSafe(nextPos)) return true;

            if (IsSafe(nextPos.X + 1, nextPos.Y) || IsSafe(nextPos.X - 1, nextPos.Y) ||
                IsSafe(nextPos.X, nextPos.Y + 1) || IsSafe(nextPos.X, nextPos.Y - 1))
                return true;

            bool nearOtherTrail = false;
            for (int dy = -1; dy <= 1 && !nearOtherTrail; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = nextPos.X + dx;
                    int ny = nextPos.Y + dy;
                    if (nx == currentPos.X && ny == currentPos.Y) continue;
                    if (IsTrail(nx, ny))
                    {
                        nearOtherTrail = true;
                        break;
                    }
                }
            }
            if (!nearOtherTrail) return true;

            Array.Clear(_bfsVisited, 0, _bfsVisited.Length);
            _bfsVisited[Index(nextPos.X, nextPos.Y)] = true;
            int head = 0;
            int tail = 0;

            TryEnqueueInfected(nextPos.X + 1, nextPos.Y, ref tail);
            TryEnqueueInfected(nextPos.X - 1, nextPos.Y, ref tail);
            TryEnqueueInfected(nextPos.X, nextPos.Y + 1, ref tail);
            TryEnqueueInfected(nextPos.X, nextPos.Y - 1, ref tail);

            while (head < tail)
            {
                int curr = _bfsQueue[head++];
                int cx = curr % Width;
                int cy = curr / Width;

                if (IsSafe(cx + 1, cy) || IsSafe(cx - 1, cy) ||
                    IsSafe(cx, cy + 1) || IsSafe(cx, cy - 1))
                    return true;

                TryEnqueueInfected(cx + 1, cy, ref tail);
                TryEnqueueInfected(cx - 1, cy, ref tail);
                TryEnqueueInfected(cx, cy + 1, ref tail);
                TryEnqueueInfected(cx, cy - 1, ref tail);
            }

            return false;
        }

        /// <summary>
        /// Computes the exact shortest-path cardinal step along walkable perimeter cells from start toward target.
        /// Runs a fast zero-alloc reverse BFS from target to start strictly over perimeter cells.
        /// </summary>
        public CardinalDir GetNextPerimeterStepToward(GridPoint start, GridPoint target)
        {
            if (start == target || !InBounds(start) || !InBounds(target))
                return CardinalDir.None;
            if (!IsPerimeter(target))
                target = FindNearestPerimeterCell(target);
            if (start == target)
                return CardinalDir.None;

            Array.Clear(_bfsVisited, 0, _bfsVisited.Length);
            int head = 0;
            int tail = 0;
            int targetIdx = Index(target.X, target.Y);
            int startIdx = Index(start.X, start.Y);
            _bfsVisited[targetIdx] = true;
            _bfsQueue[tail++] = targetIdx;

            while (head < tail)
            {
                int curr = _bfsQueue[head++];
                int cx = curr % Width;
                int cy = curr / Width;

                // If any orthogonal neighbor of curr is start, stepping from start -> curr is an optimal first step!
                if (cx + 1 == start.X && cy == start.Y) return CardinalDir.Left;
                if (cx - 1 == start.X && cy == start.Y) return CardinalDir.Right;
                if (cx == start.X && cy + 1 == start.Y) return CardinalDir.Up;
                if (cx == start.X && cy - 1 == start.Y) return CardinalDir.Down;

                TryEnqueuePerimeter(cx + 1, cy, startIdx, ref tail);
                TryEnqueuePerimeter(cx - 1, cy, startIdx, ref tail);
                TryEnqueuePerimeter(cx, cy + 1, startIdx, ref tail);
                TryEnqueuePerimeter(cx, cy - 1, startIdx, ref tail);
            }

            return CardinalDir.None;
        }

        private void TryEnqueuePerimeter(int x, int y, int startIdx, ref int tail)
        {
            if (!InBounds(x, y)) return;
            int idx = Index(x, y);
            if (_bfsVisited[idx]) return;
            if (!_perimeter[idx] && idx != startIdx) return;
            _bfsVisited[idx] = true;
            _bfsQueue[tail++] = idx;
        }
    }
}
