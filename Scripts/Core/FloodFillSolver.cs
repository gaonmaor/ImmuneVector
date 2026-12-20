using System;
using System.Collections.Generic;

namespace ImmuneVector.Core
{
    public sealed class FloodFillSolver
    {
        private readonly int[] _queue;
        private readonly bool[] _bossReachable;
        private readonly int _width;
        private readonly int _height;

        public FloodFillSolver(int width, int height)
        {
            _width = width;
            _height = height;
            int total = width * height;
            _queue = new int[total];
            _bossReachable = new bool[total];
        }

        public GridPoint SelectLargestBossPocketSeed(BoardGrid board, IReadOnlyList<GridPoint> candidateSeeds)
        {
            if (candidateSeeds.Count == 0)
                return new GridPoint(_width / 2, _height / 2);
            if (candidateSeeds.Count == 1)
                return candidateSeeds[0];

            GridPoint bestSeed = candidateSeeds[0];
            int bestSize = -1;

            for (int s = 0; s < candidateSeeds.Count; s++)
            {
                GridPoint seed = board.FindNearestInfectedCell(candidateSeeds[s]);
                if (!board.IsInfected(seed)) continue;

                Array.Clear(_bossReachable, 0, _bossReachable.Length);
                int head = 0;
                int tail = 0;
                int startIdx = board.Index(seed.X, seed.Y);
                _bossReachable[startIdx] = true;
                _queue[tail++] = startIdx;

                while (head < tail)
                {
                    int curr = _queue[head++];
                    int cx = curr % _width;
                    int cy = curr / _width;
                    VisitNeighbor(board, cx + 1, cy, ref tail);
                    VisitNeighbor(board, cx - 1, cy, ref tail);
                    VisitNeighbor(board, cx, cy + 1, ref tail);
                    VisitNeighbor(board, cx, cy - 1, ref tail);
                }

                // Strictly > preserves candidateSeeds[0] on exact 50/50 splits.
                if (tail > bestSize)
                {
                    bestSize = tail;
                    bestSeed = seed;
                }
            }

            return bestSeed;
        }

        public CutResult ResolveCut(
            BoardGrid board,
            IReadOnlyList<GridPoint> trailCells,
            IReadOnlyList<GridPoint> bossSeeds,
            float cauterizeThresholdPercent,
            bool forceCauterize)
        {
            Array.Clear(_bossReachable, 0, _bossReachable.Length);
            int head = 0;
            int tail = 0;

            for (int i = 0; i < bossSeeds.Count; i++)
            {
                GridPoint seed = board.FindNearestInfectedCell(bossSeeds[i]);
                if (!board.IsInfected(seed)) continue;

                int idx = board.Index(seed.X, seed.Y);
                if (!_bossReachable[idx])
                {
                    _bossReachable[idx] = true;
                    _queue[tail++] = idx;
                }
            }

            while (head < tail)
            {
                int curr = _queue[head++];
                int cx = curr % _width;
                int cy = curr / _width;

                VisitNeighbor(board, cx + 1, cy, ref tail);
                VisitNeighbor(board, cx - 1, cy, ref tail);
                VisitNeighbor(board, cx, cy + 1, ref tail);
                VisitNeighbor(board, cx, cy - 1, ref tail);
            }

            var result = new CutResult();
            double sumX = 0;
            double sumY = 0;

            // Count trail cells + unreachable infected cells first so we know whether it cauterizes.
            for (int i = 0; i < trailCells.Count; i++)
            {
                GridPoint p = trailCells[i];
                if (board.InBounds(p) && board.Get(p) == CellState.Trail)
                {
                    result.ClaimedCells.Add(p);
                    sumX += p.X;
                    sumY += p.Y;
                }
            }

            for (int y = 1; y < _height - 1; y++)
            {
                int row = y * _width;
                for (int x = 1; x < _width - 1; x++)
                {
                    int idx = row + x;
                    if (board.Get(x, y) == CellState.Infected && !_bossReachable[idx])
                    {
                        result.ClaimedCells.Add(new GridPoint(x, y));
                        sumX += x;
                        sumY += y;
                    }
                }
            }

            result.CellsClaimed = result.ClaimedCells.Count;
            result.PercentClaimed = board.InitialInfectedCells > 0
                ? (float)result.CellsClaimed / board.InitialInfectedCells * 100f
                : 0f;
            result.IsCauterized = forceCauterize || result.PercentClaimed >= cauterizeThresholdPercent;
            result.CenterOfMass = result.CellsClaimed > 0
                ? new Vec2((float)(sumX / result.CellsClaimed), (float)(sumY / result.CellsClaimed))
                : new Vec2(_width * 0.5f, _height * 0.5f);

            CellState newState = result.IsCauterized ? CellState.Cauterized : CellState.Healing;
            for (int i = 0; i < result.ClaimedCells.Count; i++)
            {
                GridPoint p = result.ClaimedCells[i];
                board.SetRaw(p, newState);
                board.SetRegrowthWarning(p.X, p.Y, false);
            }

            board.RecountAndRebuildPerimeter();
            return result;
        }

        private void VisitNeighbor(BoardGrid board, int x, int y, ref int tail)
        {
            if (!board.InBounds(x, y)) return;
            int idx = board.Index(x, y);
            if (_bossReachable[idx]) return;
            if (board.Get(x, y) != CellState.Infected) return;

            _bossReachable[idx] = true;
            _queue[tail++] = idx;
        }
    }
}
