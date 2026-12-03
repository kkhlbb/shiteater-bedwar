using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace BedwarsGame;

public sealed class PieceGrid
{
    private const int CellSize = 128;

    private readonly int _cols;
    private readonly int _rows;
    private readonly Dictionary<int, List<MapPiece>> _cells = new();
    private readonly Dictionary<MapPiece, int> _order = new();
    private readonly PieceOrderComparer _orderComparer;
    private readonly List<MapPiece> _scratch = new();
    private readonly HashSet<MapPiece> _seen = new();
    private int _nextOrder;

    public PieceGrid(int worldWidth, int worldHeight)
    {
        _cols = (worldWidth + CellSize - 1) / CellSize;
        _rows = (worldHeight + CellSize - 1) / CellSize;
        _orderComparer = new PieceOrderComparer(_order);
    }

    public void Clear()
    {
        _cells.Clear();
        _order.Clear();
        _scratch.Clear();
        _seen.Clear();
        _nextOrder = 0;
    }

    public void Insert(MapPiece piece)
    {
        _order[piece] = _nextOrder++;
        (int x1, int y1, int x2, int y2) = CellRange(piece.Bounds);
        for (int y = y1; y <= y2; y++)
        {
            for (int x = x1; x <= x2; x++)
            {
                GetOrCreateCell(y * _cols + x).Add(piece);
            }
        }
    }

    public void Remove(MapPiece piece)
    {
        (int x1, int y1, int x2, int y2) = CellRange(piece.Bounds);
        for (int y = y1; y <= y2; y++)
        {
            for (int x = x1; x <= x2; x++)
            {
                if (_cells.TryGetValue(y * _cols + x, out List<MapPiece>? list))
                {
                    list.Remove(piece);
                }
            }
        }

        _order.Remove(piece);
    }

    public IReadOnlyList<MapPiece> Query(Rectangle bounds)
    {
        Query(bounds, _scratch);
        return _scratch;
    }

    public void Query(Rectangle bounds, List<MapPiece> results)
    {
        results.Clear();
        _seen.Clear();

        (int x1, int y1, int x2, int y2) = CellRange(bounds);
        for (int y = y1; y <= y2; y++)
        {
            for (int x = x1; x <= x2; x++)
            {
                if (!_cells.TryGetValue(y * _cols + x, out List<MapPiece>? list))
                {
                    continue;
                }

                for (int i = 0; i < list.Count; i++)
                {
                    MapPiece piece = list[i];
                    if (_seen.Add(piece) && piece.Bounds.Intersects(bounds))
                    {
                        results.Add(piece);
                    }
                }
            }
        }

        results.Sort(_orderComparer);
    }

    private sealed class PieceOrderComparer : IComparer<MapPiece>
    {
        private readonly Dictionary<MapPiece, int> _order;

        public PieceOrderComparer(Dictionary<MapPiece, int> order)
        {
            _order = order;
        }

        public int Compare(MapPiece? a, MapPiece? b)
        {
            if (ReferenceEquals(a, b))
            {
                return 0;
            }

            if (a is null)
            {
                return -1;
            }

            if (b is null)
            {
                return 1;
            }

            return _order[a].CompareTo(_order[b]);
        }
    }

    private (int X1, int Y1, int X2, int Y2) CellRange(Rectangle bounds) =>
        (CellX(bounds.Left), CellY(bounds.Top), CellX(bounds.Right - 1), CellY(bounds.Bottom - 1));

    private int CellX(int pixel) => Math.Clamp(pixel / CellSize, 0, _cols - 1);

    private int CellY(int pixel) => Math.Clamp(pixel / CellSize, 0, _rows - 1);

    private List<MapPiece> GetOrCreateCell(int index)
    {
        if (!_cells.TryGetValue(index, out List<MapPiece>? list))
        {
            list = new List<MapPiece>();
            _cells[index] = list;
        }

        return list;
    }
}
