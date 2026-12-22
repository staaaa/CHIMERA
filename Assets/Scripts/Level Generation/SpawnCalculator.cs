using System;
using System.Collections.Generic;
using UnityEngine;

namespace Level_Generation
{
    public enum Difficulty
    {
        Easy,
        Medium,
        Hard
    }

    /// <summary>Decides which spawn points of a room are used.</summary>
    public static class SpawnCalculator
    {
        public const int MaxScaledFloor = 10;

        private const float ChancePerFloor = 0.025f;
        // How much one missing enemy raises the chance at the next point
        private const float ChancePerMissingEnemy = 0.15f;
        private const float MinimumShare = 0.5f;

        // Smaller rooms use fewer of their points, and the number of enemies stays close to the average
        private const float SmallRoomScale = 0.62f;
        private const float MediumRoomScale = 0.72f;
        private const int SmallRoomSpread = 1;
        private const int MediumRoomSpread = 2;
        private const int SmallRoomLimit = 6;

        public static float GetChance(RoomCategory category, Difficulty difficulty, int floor)
        {
            float scale = category switch
            {
                RoomCategory.Small => SmallRoomScale,
                RoomCategory.Medium => MediumRoomScale,
                _ => 1f
            };
            float chance = difficulty switch
            {
                Difficulty.Easy => 0.55f,
                Difficulty.Medium => 0.65f,
                _ => 0.75f
            };
            return scale * (chance + (Mathf.Clamp(floor, 1, MaxScaledFloor) - 1) * ChancePerFloor);
        }

        /// <summary>The smallest and the largest number of enemies in a room.</summary>
        public static (int min, int max) GetLimits(RoomCategory category, int points, Difficulty difficulty, int floor)
        {
            int average = Mathf.RoundToInt(points * GetChance(category, difficulty, floor));
            (int min, int max) = category switch
            {
                RoomCategory.Small => (average - SmallRoomSpread, Mathf.Min(average + SmallRoomSpread, SmallRoomLimit)),
                RoomCategory.Medium => (average - MediumRoomSpread, average + MediumRoomSpread),
                _ => (Mathf.CeilToInt(points * MinimumShare), points)
            };
            return (Mathf.Clamp(min, Mathf.Min(1, points), points), Mathf.Clamp(max, 0, points));
        }

        /// <summary>
        /// Goes through the points in random order and returns the indices of the used ones.
        /// </summary>
        /// <param name="random01">Random numbers from 0 to 1.</param>
        public static List<int> SelectPoints(RoomCategory category, int points, Difficulty difficulty, int floor, Func<float> random01)
        {
            float chance = GetChance(category, difficulty, floor);
            (int minimum, int maximum) = GetLimits(category, points, difficulty, floor);
            int[] order = Shuffle(points, random01);
            var selected = new List<int>();

            for (int i = 0; i < points && selected.Count < maximum; i++)
            {
                float missing = Mathf.Max(0f, i * chance - selected.Count);
                bool neededForMinimum = minimum - selected.Count >= points - i;

                if (neededForMinimum || random01() < chance + missing * ChancePerMissingEnemy)
                {
                    selected.Add(order[i]);
                }
            }
            return selected;
        }

        private static int[] Shuffle(int count, Func<float> random01)
        {
            var order = new int[count];
            for (int i = 0; i < count; i++) order[i] = i;
            for (int i = count - 1; i > 0; i--)
            {
                int other = Mathf.Min(i, (int)(random01() * (i + 1)));
                (order[i], order[other]) = (order[other], order[i]);
            }
            return order;
        }
    }
}
