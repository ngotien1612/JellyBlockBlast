using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace JellyBlockBlast.Core
{
    public enum SpecialBlockType
    {
        None = 0,
        Bomb = 1,
        Lightning = 2
    }

    public enum ShapeDifficultyTier
    {
        Easy = 0,
        Medium = 1,
        Heavy = 2
    }

    [Serializable]
    public sealed class BlockShapeData
    {
        public string Id { get; }
        public Vector2Int[] Cells { get; }
        public int Width { get; }
        public int Height { get; }
        public int Weight { get; }
        public ShapeDifficultyTier Tier { get; }

        /// <summary>
        /// Precomputed 64-bit occupancy bitmasks for every valid (originCol, originRow) placement on an 8x8 board.
        /// Bit index = row * 8 + col. Enables zero-GC O(1) placement & solvability simulation.
        /// </summary>
        public ulong[] PlacementMasks { get; }

        public BlockShapeData(string id, ShapeDifficultyTier tier, int weight, params Vector2Int[] rawCells)
        {
            Id = id;
            Tier = tier;
            Weight = Mathf.Max(1, weight);

            int minX = int.MaxValue;
            int minY = int.MaxValue;
            int maxX = int.MinValue;
            int maxY = int.MinValue;

            for (int i = 0; i < rawCells.Length; i++)
            {
                Vector2Int c = rawCells[i];
                if (c.x < minX) minX = c.x;
                if (c.y < minY) minY = c.y;
                if (c.x > maxX) maxX = c.x;
                if (c.y > maxY) maxY = c.y;
            }

            Cells = new Vector2Int[rawCells.Length];
            for (int i = 0; i < rawCells.Length; i++)
            {
                Cells[i] = new Vector2Int(rawCells[i].x - minX, rawCells[i].y - minY);
            }

            Width = maxX - minX + 1;
            Height = maxY - minY + 1;

            // Precompute all valid 8x8 bitmasks for this shape
            int colsCount = Mathf.Max(0, GridManager.GridSize - Width + 1);
            int rowsCount = Mathf.Max(0, GridManager.GridSize - Height + 1);
            PlacementMasks = new ulong[colsCount * rowsCount];

            int idx = 0;
            for (int r = 0; r < rowsCount; r++)
            {
                for (int c = 0; c < colsCount; c++)
                {
                    ulong mask = 0UL;
                    for (int k = 0; k < Cells.Length; k++)
                    {
                        int bit = (r + Cells[k].y) * GridManager.GridSize + (c + Cells[k].x);
                        mask |= 1UL << bit;
                    }
                    PlacementMasks[idx++] = mask;
                }
            }
        }

        /// <summary>
        /// Returns a new BlockShapeData rotated 90 degrees clockwise (Y-up grid space).
        /// </summary>
        public BlockShapeData CreateRotated90CW()
        {
            var rotated = new Vector2Int[Cells.Length];
            for (int i = 0; i < Cells.Length; i++)
            {
                // 90 deg CW in Y-up: (x, y) -> (y, Width - 1 - x)
                rotated[i] = new Vector2Int(Cells[i].y, Width - 1 - Cells[i].x);
            }
            return new BlockShapeData($"{Id}_R", Tier, Weight, rotated);
        }

        /// <summary>
        /// Zero-GC check returning true if this shape is identical after a 90-degree CW rotation
        /// (e.g. 1x1, 2x2, 3x3 squares).
        /// </summary>
        public bool IsRotationallySymmetric()
        {
            if (Width != Height)
            {
                return false;
            }

            if (Cells.Length <= 1)
            {
                return true;
            }

            uint origMask = 0u;
            uint rotMask = 0u;
            for (int i = 0; i < Cells.Length; i++)
            {
                int x = Cells[i].x;
                int y = Cells[i].y;
                origMask |= 1u << (y * 5 + x);

                int rx = y;
                int ry = Width - 1 - x;
                rotMask |= 1u << (ry * 5 + rx);
            }

            return origMask == rotMask;
        }
    }

    [Serializable]
    public sealed class BlockPieceInstance
    {
        public BlockShapeData Shape { get; }
        public int ColorIndex { get; }

        public BlockPieceInstance(BlockShapeData shape, int colorIndex)
        {
            Shape = shape;
            ColorIndex = colorIndex;
        }
    }

    [NoAutoStaticsCleanup]
    public static class BlockShapeLibrary
    {
        private static BlockShapeData[] _allShapes;
        private static BlockShapeData[] _easyShapes;
        private static BlockShapeData[] _mediumShapes;
        private static BlockShapeData[] _heavyShapes;
        private static BlockShapeData _singleDotShape;

        public static readonly ulong[] RowMasks = new ulong[]
        {
            0x00000000000000FFUL,
            0x000000000000FF00UL,
            0x0000000000FF0000UL,
            0x00000000FF000000UL,
            0x000000FF00000000UL,
            0x0000FF0000000000UL,
            0x00FF000000000000UL,
            0xFF00000000000000UL
        };

        public static readonly ulong[] ColMasks = new ulong[]
        {
            0x0101010101010101UL,
            0x0202020202020202UL,
            0x0404040404040404UL,
            0x0808080808080808UL,
            0x1010101010101010UL,
            0x2020202020202020UL,
            0x4040404040404040UL,
            0x8080808080808080UL
        };

        public static readonly int[,] WavePermutations = new int[,]
        {
            { 0, 1, 2 },
            { 0, 2, 1 },
            { 1, 0, 2 },
            { 1, 2, 0 },
            { 2, 0, 1 },
            { 2, 1, 0 }
        };

        public static BlockShapeData[] AllShapes
        {
            get { EnsureBuilt(); return _allShapes; }
        }

        public static BlockShapeData[] EasyShapes
        {
            get { EnsureBuilt(); return _easyShapes; }
        }

        public static BlockShapeData[] MediumShapes
        {
            get { EnsureBuilt(); return _mediumShapes; }
        }

        public static BlockShapeData[] HeavyShapes
        {
            get { EnsureBuilt(); return _heavyShapes; }
        }

        public static BlockShapeData SingleDotShape
        {
            get { EnsureBuilt(); return _singleDotShape; }
        }

        /// <summary>
        /// Places pieceMask onto boardMask and simultaneously clears any completed rows and columns.
        /// Zero allocations, bitwise O(1).
        /// </summary>
        public static ulong SimulatePlaceAndClear(ulong boardMask, ulong pieceMask, out int linesCleared)
        {
            ulong next = boardMask | pieceMask;
            ulong clearMask = 0UL;
            linesCleared = 0;

            for (int r = 0; r < 8; r++)
            {
                ulong rm = RowMasks[r];
                if ((next & rm) == rm)
                {
                    clearMask |= rm;
                    linesCleared++;
                }
            }

            for (int c = 0; c < 8; c++)
            {
                ulong cm = ColMasks[c];
                if ((next & cm) == cm)
                {
                    clearMask |= cm;
                    linesCleared++;
                }
            }

            return next & ~clearMask;
        }

        public static int PopCount(ulong mask)
        {
            int count = 0;
            while (mask != 0UL)
            {
                mask &= mask - 1UL;
                count++;
            }
            return count;
        }

        private static void EnsureBuilt()
        {
            if (_allShapes != null)
            {
                return;
            }

            _singleDotShape = new BlockShapeData("1x1", ShapeDifficultyTier.Easy, 6, V(0, 0));

            _allShapes = new BlockShapeData[]
            {
                // --- Easy / Helpful ---
                _singleDotShape,
                new BlockShapeData("1x2", ShapeDifficultyTier.Easy, 10, V(0, 0), V(1, 0)),
                new BlockShapeData("2x1", ShapeDifficultyTier.Easy, 10, V(0, 0), V(0, 1)),
                new BlockShapeData("1x3", ShapeDifficultyTier.Easy, 11, V(0, 0), V(1, 0), V(2, 0)),
                new BlockShapeData("3x1", ShapeDifficultyTier.Easy, 11, V(0, 0), V(0, 1), V(0, 2)),
                new BlockShapeData("2x2", ShapeDifficultyTier.Easy, 12, V(0, 0), V(1, 0), V(0, 1), V(1, 1)),
                new BlockShapeData("SmallL_BL", ShapeDifficultyTier.Easy, 9, V(0, 0), V(1, 0), V(0, 1)),
                new BlockShapeData("SmallL_BR", ShapeDifficultyTier.Easy, 9, V(0, 0), V(1, 0), V(1, 1)),
                new BlockShapeData("SmallL_TL", ShapeDifficultyTier.Easy, 9, V(0, 0), V(0, 1), V(1, 1)),
                new BlockShapeData("SmallL_TR", ShapeDifficultyTier.Easy, 9, V(1, 0), V(0, 1), V(1, 1)),

                // --- Medium ---
                new BlockShapeData("1x4", ShapeDifficultyTier.Medium, 10, V(0, 0), V(1, 0), V(2, 0), V(3, 0)),
                new BlockShapeData("4x1", ShapeDifficultyTier.Medium, 10, V(0, 0), V(0, 1), V(0, 2), V(0, 3)),
                new BlockShapeData("2x3", ShapeDifficultyTier.Medium, 8,
                    V(0, 0), V(1, 0),
                    V(0, 1), V(1, 1),
                    V(0, 2), V(1, 2)),
                new BlockShapeData("3x2", ShapeDifficultyTier.Medium, 8,
                    V(0, 0), V(1, 0), V(2, 0),
                    V(0, 1), V(1, 1), V(2, 1)),
                new BlockShapeData("L_0", ShapeDifficultyTier.Medium, 8, V(0, 0), V(1, 0), V(0, 1), V(0, 2)),
                new BlockShapeData("L_90", ShapeDifficultyTier.Medium, 8, V(0, 0), V(1, 0), V(2, 0), V(2, 1)),
                new BlockShapeData("L_180", ShapeDifficultyTier.Medium, 8, V(1, 0), V(1, 1), V(1, 2), V(0, 2)),
                new BlockShapeData("L_270", ShapeDifficultyTier.Medium, 8, V(0, 0), V(0, 1), V(1, 1), V(2, 1)),
                new BlockShapeData("J_0", ShapeDifficultyTier.Medium, 8, V(0, 0), V(1, 0), V(1, 1), V(1, 2)),
                new BlockShapeData("J_90", ShapeDifficultyTier.Medium, 8, V(0, 1), V(0, 0), V(1, 0), V(2, 0)),
                new BlockShapeData("J_180", ShapeDifficultyTier.Medium, 8, V(0, 0), V(0, 1), V(0, 2), V(1, 2)),
                new BlockShapeData("J_270", ShapeDifficultyTier.Medium, 8, V(0, 1), V(1, 1), V(2, 1), V(2, 0)),

                // --- Heavy / Hard ---
                new BlockShapeData("3x3", ShapeDifficultyTier.Heavy, 6,
                    V(0, 0), V(1, 0), V(2, 0),
                    V(0, 1), V(1, 1), V(2, 1),
                    V(0, 2), V(1, 2), V(2, 2)),
                new BlockShapeData("1x5", ShapeDifficultyTier.Heavy, 6, V(0, 0), V(1, 0), V(2, 0), V(3, 0), V(4, 0)),
                new BlockShapeData("5x1", ShapeDifficultyTier.Heavy, 6, V(0, 0), V(0, 1), V(0, 2), V(0, 3), V(0, 4)),
                new BlockShapeData("BigL_BL", ShapeDifficultyTier.Heavy, 5, V(0, 0), V(1, 0), V(2, 0), V(0, 1), V(0, 2)),
                new BlockShapeData("BigL_BR", ShapeDifficultyTier.Heavy, 5, V(0, 0), V(1, 0), V(2, 0), V(2, 1), V(2, 2)),
                new BlockShapeData("BigL_TL", ShapeDifficultyTier.Heavy, 5, V(0, 0), V(0, 1), V(0, 2), V(1, 2), V(2, 2)),
                new BlockShapeData("BigL_TR", ShapeDifficultyTier.Heavy, 5, V(2, 0), V(2, 1), V(0, 2), V(1, 2), V(2, 2)),
                new BlockShapeData("T_Up", ShapeDifficultyTier.Heavy, 7, V(0, 0), V(1, 0), V(2, 0), V(1, 1)),
                new BlockShapeData("T_Down", ShapeDifficultyTier.Heavy, 7, V(0, 1), V(1, 1), V(2, 1), V(1, 0)),
                new BlockShapeData("T_Right", ShapeDifficultyTier.Heavy, 7, V(0, 0), V(0, 1), V(0, 2), V(1, 1)),
                new BlockShapeData("T_Left", ShapeDifficultyTier.Heavy, 7, V(1, 0), V(1, 1), V(1, 2), V(0, 1)),
                new BlockShapeData("S_H", ShapeDifficultyTier.Heavy, 5, V(0, 0), V(1, 0), V(1, 1), V(2, 1)),
                new BlockShapeData("Z_H", ShapeDifficultyTier.Heavy, 5, V(1, 0), V(2, 0), V(0, 1), V(1, 1)),
                new BlockShapeData("S_V", ShapeDifficultyTier.Heavy, 5, V(1, 0), V(0, 1), V(1, 1), V(0, 2)),
                new BlockShapeData("Z_V", ShapeDifficultyTier.Heavy, 5, V(0, 0), V(0, 1), V(1, 1), V(1, 2))
            };

            var easy = new List<BlockShapeData>(12);
            var medium = new List<BlockShapeData>(14);
            var heavy = new List<BlockShapeData>(16);

            for (int i = 0; i < _allShapes.Length; i++)
            {
                switch (_allShapes[i].Tier)
                {
                    case ShapeDifficultyTier.Easy: easy.Add(_allShapes[i]); break;
                    case ShapeDifficultyTier.Medium: medium.Add(_allShapes[i]); break;
                    default: heavy.Add(_allShapes[i]); break;
                }
            }

            _easyShapes = easy.ToArray();
            _mediumShapes = medium.ToArray();
            _heavyShapes = heavy.ToArray();
        }

        private static Vector2Int V(int x, int y) => new Vector2Int(x, y);
    }
}
