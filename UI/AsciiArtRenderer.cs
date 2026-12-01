using System;
using NewWorldPP2.Entities;
using NewWorldPP2.Services.World;

namespace NewWorldPP2.UI
{
    public static class AsciiArtRenderer
    {
        public static void WriteArea(WorldLocation location)
        {
            var art = location.Id switch
            {
                "silvermere-tavern" => new[] { "  (  )   (   )", "   )(__)(   )", "  |      |  |", " _|______|__|_" },
                "silvermere-guild" => new[] { "  +--------+", "  | GUILD  |", "  |  [##]  |", "  +--------+" },
                "silvermere-market" => new[] { "  _n_   _n_   _n_", " |___| |___| |___|", "   |     |     |", "  /---   /---   /---" },
                "whispering-woods" => new[] { "   &&&      &&&", "  &&&&&    &&&&&", "    ||      ||", " ___||______||___" },
                "old-watchtower" => new[] { "     [___]", "     |   |", "  ___|   |___", " |___________|" },
                "emberfall-tavern" => new[] { "  (  )  ~  (  )", "   )(__)__(   )", "  |  EMBER   |", " _|_________|_" },
                "emberfall-guild" => new[] { "  +---------+", "  | IRON    |", "  | VANGUARD|", "  +---------+" },
                "emberfall-shrine" => new[] { "      *", "     /|", "    / |", "   /__|", "     ||" },
                "cinder-mines" => new[] { "      /|", "  ___/ |___", " |  _  _  _  |", " |_/  /  /_ |" },
                "emberfall-gauntlet" => new[] { "  +-----------+", " /   ARENA    /", "|   [====]    |", " +-----------+" },
                _ => location.Type switch
                {
                    LocationType.Tavern => new[] { "  (  )   (  )", "   )(__)(   )", "  |______|" },
                    LocationType.Guild => new[] { "  +------ +", " | GUILD  |", " +--------+" },
                    LocationType.Market => new[] { " _n_  _n_", "|___||___|", "  |    |" },
                    LocationType.Landmark => new[] { "   /|", "  / |", " /__|" },
                    LocationType.Shrine => new[] { "   *", "  /|", " /_|" },
                    LocationType.Dungeon => new[] { "  _______", " |  ___  |", " | |   | |" },
                    LocationType.Gauntlet => new[] { " .------.", "| ARENA |", " '------'" },
                    _ => new[] { "  .----.", " / AREA", " '------'" }
                }
            };

            WriteArt(art);
        }

        public static void WriteEncounter(EncounterType type)
        {
            var art = type switch
            {
                EncounterType.Combat => new[] { "   O      [X]", "  /|     --|--", "  /|       |", "  CLASH!" },
                EncounterType.Npc => new[] { "   O     O", "  /|    /|", "  /|    /|", "  .---.  .---." },
                EncounterType.Treasure => new[] { "    __________", "   /_________/|", "  |  *  *   | |", "  |_________|/" },
                EncounterType.Trap => new[] { "  .--------.", "  |  !!    |", "  '---^----'", "    |   |" },
                _ => new[] { "  .------.", " | EVENT |", " '------'" }
            };

            WriteArt(art);
        }

        public static void WriteWeapon(WeaponCategory? category)
        {
            if (category == null) return;

            var art = category.Value switch
            {
                WeaponCategory.Sword => new[] { "    /|", "    ||", "    ||", "   _||_", "    ||" },
                WeaponCategory.Bow => new[] { "  /) ", " /  )", "(   )", " \\  )", "  \\) " },
                WeaponCategory.Staff => new[] { "    *", "    |", "    |", "    |", "   _|_" },
                WeaponCategory.Dagger => new[] { "   /|", "   ||", "  _||_", "   ||" },
                WeaponCategory.Axe => new[] { "  +---", " /|", "| |", "| |", " |_|" },
                WeaponCategory.Spear => new[] { "    /|", "   / |", "     ||", "     ||", "     ||" },
                WeaponCategory.Mace => new[] { "   .---.", "  ( o o )", "   '---'", "     ||", "    _||_" },
                WeaponCategory.MagicGun => new[] { "  .=======>", "  |  *  *", "  '=======>" },
                WeaponCategory.Gauntlets => new[] { "  __  __", " |##||##|", " |##||##|", " +------+" },
                _ => new[] { "   /|", "  / |", " /__|" }
            };

            Console.WriteLine($"{category}:");
            WriteArt(art);
        }

        public static void WriteFight(Enemy enemy, WeaponCategory? weaponCategory)
        {
            Console.WriteLine("=== BATTLE ===");
            Console.WriteLine("   O        .---.");
            Console.WriteLine("  /|       | X |   VS");
            Console.WriteLine("  /|       '---'");
            Console.WriteLine($"Opponent: {enemy.Name}");
            WriteWeapon(weaponCategory);
        }

        private static void WriteArt(string[] art)
        {
            foreach (var line in art)
            {
                Console.WriteLine(line);
            }
        }
    }
}
