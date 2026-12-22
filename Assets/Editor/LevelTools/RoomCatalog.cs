using System;
using System.Collections.Generic;
using UnityEngine;

namespace LevelTools
{
    /// <summary>Blueprints of the generated rooms. Dimensions are inner, in meters: width (X), height, depth (Z).</summary>
    public static class RoomCatalog
    {
        private static readonly Vector3 North = Vector3.forward;
        private static readonly Vector3 South = Vector3.back;
        private static readonly Vector3 East = Vector3.right;
        private static readonly Vector3 West = Vector3.left;

        public static IEnumerable<Func<RoomBuilder>> All()
        {
            // SMALL
            yield return () => Small("Room02 Square", 16, 8, 16)
                .Door(Side.ZMinus, 0)
                .Door(Side.ZPlus, 0)
                .Door(Side.XMinus, 0)
                .Door(Side.XPlus, 4, 3, StairsTo.AlongMinus)
                .Platform(-4, -2, 2, 4, 1.5f)
                .Platform(0, 2, -5, -3, 1.5f);

            yield return () => Small("Room03 L", 24, 8, 24)
                .Column(2, 12, 2, 12)
                .Door(Side.ZMinus, 0)
                .Door(Side.XMinus, 0)
                .Door(Side.ZPlus, -6, 2, StairsTo.Inward)
                .Door(Side.XPlus, -6)
                .Platform(-3, -1, -4, -2, 1.2f);

            yield return () => Small("Room04 Narrow", 10, 8, 30)
                .Door(Side.ZMinus, 0)
                .Door(Side.ZPlus, 0, 4, StairsTo.Inward)
                .Door(Side.XMinus, 0)
                .Door(Side.XPlus, -8)
                .Platform(1, 3, -3, -1, 1.5f)
                .Platform(-3, -1, -10, -8, 1.5f);

            yield return () => Small("Room05 Two Levels", 22, 10, 18)
                .Platform(-11, 11, 1, 9, 3)
                .Stairs(-9, 1, North, 0, 3, 4)
                .Door(Side.ZMinus, 0)
                .Door(Side.ZPlus, 0, 3)
                .Door(Side.XMinus, -6)
                .Door(Side.XPlus, 5, 3);

            yield return () => Small("Room06 Pillars", 22, 10, 22)
                .Column(4, 6, 4, 6)
                .Column(-6, -4, 4, 6)
                .Column(4, 6, -6, -4)
                .Column(-6, -4, -6, -4)
                .Door(Side.ZMinus, 0)
                .Door(Side.ZPlus, 0)
                .Door(Side.XMinus, 0, 2, StairsTo.AlongPlus)
                .Door(Side.XPlus, 0, 5, StairsTo.AlongMinus);

            // MEDIUM
            yield return () => Medium("Room07 Cross", 42, 12, 42)
                .Column(8, 21, 8, 21)
                .Column(-21, -8, 8, 21)
                .Column(8, 21, -21, -8)
                .Column(-21, -8, -21, -8)
                .Platform(-2, 2, -2, 2, 1.5f)
                .Door(Side.ZMinus, 0)
                .Door(Side.ZPlus, 0, 5, StairsTo.Inward)
                .Door(Side.XMinus, 0, 3, StairsTo.Inward)
                .Door(Side.XPlus, 0);

            yield return () => Medium("Room08 T", 44, 12, 34)
                .Column(8, 22, -17, -1)
                .Column(-22, -8, -17, -1)
                .Door(Side.ZMinus, 0)
                .Door(Side.ZPlus, -10)
                .Door(Side.ZPlus, 8, 2, StairsTo.Inward)
                .Door(Side.XMinus, 8)
                .Door(Side.XPlus, 4, 4, StairsTo.AlongPlus)
                .Platform(-2, 2, 6, 8, 1.5f);

            yield return () => Medium("Room09 Mezzanine", 38, 14, 32)
                .Platform(-19, 19, 8, 16, 5)
                .Stairs(-16, 8, North, 0, 5, 5)
                .Stairs(16, 8, North, 0, 5, 5)
                .Door(Side.ZMinus, 0)
                .Door(Side.ZPlus, 0, 5)
                .Door(Side.XMinus, -10)
                .Door(Side.XPlus, -10)
                .Door(Side.XPlus, 12, 5)
                .Column(-6, -4, -4, -2)
                .Column(4, 6, -4, -2);

            yield return () => Medium("Room10 Pit", 42, 14, 42)
                .Platform(-21, 21, 11, 21, 3)
                .Platform(-21, 21, -21, -11, 3)
                .Platform(-21, -11, -11, 11, 3)
                .Platform(11, 21, -11, 11, 3)
                .Stairs(-11, 0, West, 0, 3, 5)
                .Stairs(11, 0, East, 0, 3, 5)
                .Door(Side.ZMinus, 0, 3)
                .Door(Side.ZPlus, -10, 3)
                .Door(Side.ZPlus, 10, 6, StairsTo.AlongMinus, 3)
                .Door(Side.XMinus, -8, 3)
                .Door(Side.XPlus, 8, 3);

            yield return () => Medium("Room11 Terraces", 28, 16, 48)
                .Platform(-14, 14, -8, 8, 2.5f)
                .Platform(-14, 14, 8, 24, 5)
                .Stairs(-8, -8, North, 0, 2.5f, 6)
                .Stairs(8, 8, North, 2.5f, 5, 6)
                .Door(Side.ZMinus, 0)
                .Door(Side.ZPlus, 0, 5)
                .Door(Side.XMinus, -16)
                .Door(Side.XMinus, 16, 5)
                .Door(Side.XPlus, 0, 2.5f);

            yield return () => Medium("Room12 Cover", 38, 10, 38)
                .Door(Side.ZMinus, -10)
                .Door(Side.ZPlus, 10)
                .Door(Side.XMinus, 0)
                .Door(Side.XPlus, 0, 4, StairsTo.AlongPlus)
                .Platform(-13, -9, -8, -6.5f, 2)
                .Platform(-3, 1, -11, -9.5f, 2)
                .Platform(7, 11, -8, -6.5f, 2)
                .Platform(-9, -7.5f, 0, 4, 2)
                .Platform(-2, 2, -2, -0.5f, 2)
                .Platform(7, 8.5f, 0, 4, 2)
                .Platform(-13, -9, 10, 11.5f, 2)
                .Platform(-3, 1, 9, 10.5f, 2)
                .Platform(4, 8, 13, 14.5f, 2);

            // ARENAS
            yield return () => Arena("Room13 Open Arena", 72, 18, 72)
                .Column(14, 17, 14, 17)
                .Column(-17, -14, 14, 17)
                .Column(14, 17, -17, -14)
                .Column(-17, -14, -17, -14)
                .Platform(-4, 4, -1, 1, 2)
                .Platform(-1, 1, 22, 28, 2)
                .Platform(-1, 1, -28, -22, 2)
                .Door(Side.ZMinus, 0)
                .Door(Side.ZPlus, -20)
                .Door(Side.ZPlus, 20, 6, StairsTo.AlongMinus)
                .Door(Side.XMinus, 15, 8, StairsTo.AlongMinus)
                .Door(Side.XPlus, 0);

            yield return () => Arena("Room14 Balconies", 64, 20, 64)
                .Platform(-32, 32, 24, 32, 6)
                .Platform(-32, -24, -10, 24, 6)
                .Platform(24, 32, -10, 24, 6)
                .Stairs(-28, -10, North, 0, 6, 7)
                .Stairs(28, -10, North, 0, 6, 7)
                .Column(-10, -7, -4, -1)
                .Column(7, 10, -4, -1)
                .Platform(-3, 3, 8, 10, 2)
                .Door(Side.ZMinus, 0)
                .Door(Side.ZPlus, 0, 6)
                .Door(Side.XMinus, -26)
                .Door(Side.XMinus, 10, 6)
                .Door(Side.XPlus, 10, 6);

            yield return () => Arena("Room15 Tower", 72, 22, 72)
                .Platform(-8, 8, -8, 8, 9)
                .Platform(8, 16, -16, -8, 4.5f)
                .Platform(8, 16, -8, -0.35f, 4.5f)
                .Platform(8, 16, -0.35f, 8, 9)
                .Stairs(8, -12, East, 0, 4.5f, 6)
                .Stairs(12, -0.35f, North, 4.5f, 9, 6)
                .Column(-24, -21, -24, -21)
                .Column(-24, -21, 21, 24)
                .Column(21, 24, 21, 24)
                .Door(Side.ZMinus, 0)
                .Door(Side.ZPlus, 0)
                .Door(Side.XPlus, -20, 5, StairsTo.AlongPlus)
                .Door(Side.XMinus, 20, 9, StairsTo.AlongMinus)
                .Door(Side.XMinus, -20);

            yield return () => Arena("Room16 Platforms", 84, 20, 60)
                .Platform(-42, -16, -8, 8, 3)
                .Platform(16, 42, -8, 8, 3)
                .Platform(-8, 8, 12, 30, 6)
                .Stairs(-16, 0, West, 0, 3, 8)
                .Stairs(16, 0, East, 0, 3, 8)
                .Stairs(0, 12, North, 0, 6, 8)
                .Platform(-26, -22, 16, 18, 2)
                .Platform(22, 26, 16, 18, 2)
                .Platform(-2, 2, -16, -14, 2)
                .Door(Side.ZMinus, -20)
                .Door(Side.ZMinus, 20)
                .Door(Side.ZPlus, 0, 6)
                .Door(Side.XMinus, 0, 3)
                .Door(Side.XPlus, 0, 3);
        }

        private static RoomBuilder Small(string name, float width, float height, float depth)
        {
            return new RoomBuilder(name, RoomCategory.Small, width, height, depth, 7, 3);
        }

        private static RoomBuilder Medium(string name, float width, float height, float depth)
        {
            return new RoomBuilder(name, RoomCategory.Medium, width, height, depth, 21, 9);
        }

        private static RoomBuilder Arena(string name, float width, float height, float depth)
        {
            return new RoomBuilder(name, RoomCategory.Arena, width, height, depth, 56, 24);
        }
    }
}
