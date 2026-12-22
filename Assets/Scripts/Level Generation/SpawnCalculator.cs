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

        public static float GetChance(Difficulty difficulty, int floor)
        {
            float chance = difficulty switch
            {
                Difficulty.Easy => 0.55f,
                Difficulty.Medium => 0.65f,
                _ => 0.75f
            };
            return chance + (Mathf.Clamp(floor, 1, MaxScaledFloor) - 1) * ChancePerFloor;
        }

        public static int GetMinimum(int points) => Mathf.CeilToInt(points * MinimumShare);

        /// <summary>
        /// Goes through the points in random order and returns the indices of the used ones.
        /// </summary>
        /// <param name="random01">Random numbers from 0 to 1.</param>
        public static List<int> SelectPoints(int points, Difficulty difficulty, int floor, Func<float> random01)
        {
            float chance = GetChance(difficulty, floor);
            int minimum = GetMinimum(points);
            int[] order = Shuffle(points, random01);
            var selected = new List<int>();

            for (int i = 0; i < points; i++)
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
