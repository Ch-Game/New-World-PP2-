using System;

namespace NewWorldPP2.Services
{
    public readonly record struct DiceCheckResult(int Roll, int Modifier)
    {
        public int Total => Roll + Modifier;
        public bool IsCriticalSuccess => Roll == 20;
        public bool IsCriticalFailure => Roll == 1;
    }

    public static class Dice
    {
        private static readonly Random _rng = new();

        // Roll an n-sided dice (default d20)
        public static int Roll(int sides = 20)
        {
            if (sides < 2) return 1;
            return _rng.Next(1, sides + 1);
        }

        /// <summary>Rolls an n-sided die and adds a modifier to the result.</summary>
        /// <param name="sides">The number of sides on the die.</param>
        /// <param name="modifier">The value added to the roll.</param>
        /// <returns>The roll result plus the modifier.</returns>
        public static int Roll(int sides, int modifier) => Roll(sides) + modifier;

        public static DiceCheckResult RollD20(int modifier = 0)
        {
            return new DiceCheckResult(Roll(20), modifier);
        }
    }

}

