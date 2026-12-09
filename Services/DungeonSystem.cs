using System;
using System.Collections.Generic;
using NewWorldPP2.Entities;
using NewWorldPP2.Services.World;
using NewWorldPP2.UI;

namespace NewWorldPP2.Services
{
    // Runs staged combat activities and awards a final dungeon reward.
    public static class DungeonSystem
    {
        // Runs the selected dungeon or gauntlet until completion or retreat.
        public static void Run(PlayerCharacter player, WorldLocation location, WorldState state, WeatherCondition? weather = null)
        {
            state.DefeatedDungeonBossIds ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (state.DefeatedDungeonBossIds.Contains(location.Id))
            {
                Console.WriteLine($"The boss of {location.Name} has already been defeated.");
                Pause();
                return;
            }

            var isGauntlet = location.Type == LocationType.Gauntlet;
            var stageCount = isGauntlet ? 5 : location.Id is "giant-cave" or "preston-tower" ? 4 : 3;
            var activityName = location.Name;

            Console.Clear();
            Console.WriteLine($"=== {activityName} ===");
            Console.WriteLine(location.Id switch
            {
                "witchlight-lab" => "Three abandoned chambers hide the alchemist's failed experiment.",
                "giant-cave" => "Four cavern depths stand between you and the sealed passage to the wizard tower.",
                "preston-tower" => "Climb four floors of Mr. Preston's laboratory and stop his dragon transformation.",
                _ when isGauntlet => "Five champions stand between you and the champion's cache.",
                _ => "Three dangerous depths await beneath the dungeon."
            });
            Console.WriteLine("Every victory earns loot. Fleeing ends the run.");
            Console.WriteLine("Press Enter to begin...");
            Console.ReadLine();

            for (var stage = 1; stage <= stageCount; stage++)
            {
                var enemy = CreateEnemy(stage, stageCount, isGauntlet, location, player);
                Console.Clear();
                Console.WriteLine($"=== Stage {stage}/{stageCount} ===");
                Console.WriteLine(stage == stageCount && location.Id == "preston-tower"
                    ? "Mr. Preston reveals his potion-forged dragon form and attacks!"
                    : $"A guardian blocks your path: {enemy.Name}.");
                Console.WriteLine("Press Enter to fight...");
                Console.ReadLine();

                if (!CombatSystem.Fight(player, enemy, weather, timedDodge: stage == stageCount && location.Id == "preston-tower"))
                {
                    if (player.Health > 0)
                    {
                        Console.WriteLine("You leave the run before reaching the final reward.");
                        Pause();
                    }

                    return;
                }

                Console.WriteLine($"Stage {stage} cleared. You collect the guardian's loot.");
                Console.WriteLine("Press Enter to continue...");
                Console.ReadLine();
            }

            state.DefeatedDungeonBossIds.Add(location.Id);
            if (location.Id == "preston-tower")
            {
                player.SecondLifeAvailable = true;
            }

            var finalReward = CreateFinalReward(isGauntlet);
            player.Inventory.Add(finalReward);
            var goldReward = (isGauntlet ? 150 : 75) + StatCalculator.RewardBonus(player.Stats) * 5;
            player.Gold += goldReward;

            Console.Clear();
            AsciiArtRenderer.WriteWeapon(finalReward.WeaponCategory);
            Console.WriteLine(location.Id switch
            {
                "giant-cave" => "You defeat the Cave Warden. The passage to Mr. Preston's tower is open!",
                "preston-tower" => "Mr. Preston is defeated. His dragon form falls, and the daily biology assignments finally end!",
                _ => $"You defeat {GetBossName(location.Id)} and clear {location.Name}!"
            });
            Console.WriteLine($"Champion's cache: {goldReward} gold and {finalReward.Name}.");
            Console.WriteLine("Press Enter to return to the world...");
            Console.ReadLine();
            if (location.Id == "preston-tower")
            {
                ShowFinalBossEpilogue();
            }
        }

        private static void ShowFinalBossEpilogue()
        {
            Console.Clear();
            Console.WriteLine("=== Beyond the Last Horizon ===");
            Console.WriteLine();
            Console.WriteLine("As Preston falls, a silver seam opens in the air. A voice drifts through:");
            Console.WriteLine("\"You have finished one journey. Do not mistake it for the last.\"");
            Console.WriteLine("\"There are countless adventures beyond this world. Some belong to realms not your own.\"");
            Console.WriteLine();
            Console.WriteLine("The light settles around you. A second life is now yours if you should fall.");
            Console.WriteLine("The world remains open to you; there are still paths to walk and mysteries to find.");
            Console.WriteLine();
            Console.WriteLine("Press Enter to return to your adventure...");
            Console.ReadLine();
        }

        // Builds a stage-appropriate guardian with scaling statistics and loot.
        private static Enemy CreateEnemy(int stage, int stageCount, bool isGauntlet, WorldLocation location, PlayerCharacter player)
        {
            var names = isGauntlet
                ? new[] { "Ashen Challenger", "Iron Arena Beast", "Flamebound Knight", "Obsidian Ravager", "Emberfall Flamebeast" }
                : new[] { "Cinder Rat Swarm", "Molten Mine Stalker", "Magma Brute" };
            var index = Math.Min(stage - 1, names.Length - 1);
            var isBoss = stage == stageCount;
            var health = (isGauntlet ? 28 : 24) + stage * (isGauntlet ? 8 : 6) + Math.Max(0, player.Stats.Perception - 5) + (isBoss ? 10 : 0);
            var attack = (isGauntlet ? 6 : 5) + stage + Math.Max(0, player.Stats.Strength / 4) + (isBoss ? 2 : 0);
            var defense = (isGauntlet ? 2 : 1) + stage + Math.Max(0, player.Stats.Wisdom / 4) + (isBoss ? 1 : 0);
            var rarity = stage >= (isGauntlet ? 4 : 3) ? ItemRarity.Rare : ItemRarity.Uncommon;

            var enemy = new Enemy
            {
                Name = isBoss ? GetBossName(location.Id) : names[index],
                MaxHealth = health,
                Health = health,
                Attack = attack,
                Defense = defense,
                GoldReward = (isGauntlet ? 20 : 12) * stage + StatCalculator.RewardBonus(player.Stats),
                ExperienceReward = (isGauntlet ? 35 : 25) + stage * 10,
                ItemReward = CreateStageLoot(stage, rarity)
            };

            if (isBoss && location.Id == "preston-tower")
            {
                enemy.MaxHealth = 65 + Math.Max(0, player.Level - 4) * 5;
                enemy.Health = enemy.MaxHealth;
                enemy.Attack = 9 + Math.Max(0, player.Level - 4) / 2;
                enemy.Defense = 4 + Math.Max(0, player.Level - 4) / 3;
                enemy.PotionUsesRemaining = 2;
                enemy.PotionHealAmount = 12;
            }

            return enemy;
        }

        private static string GetBossName(string dungeonId)
        {
            return dungeonId switch
            {
                "cinder-mines" => "Cinder-Maw, the Magma Brute",
                "emberfall-gauntlet" => "The Emberfall Flamebeast",
                "witchlight-lab" => "The Vialback Horror",
                "giant-cave" => "The Cave Warden",
                "preston-tower" => "Mr. Preston",
                _ => "Dungeon Guardian"
            };
        }

        // Randomly selects equipment or a potion for a cleared stage.
        private static Item CreateStageLoot(int stage, ItemRarity rarity)
        {
            return Dice.Roll(6) switch
            {
                1 => ItemFactory.CreatePotion(PotionType.Health, rarity),
                2 => ItemFactory.CreatePotion(PotionType.Mana, rarity),
                3 => ItemFactory.CreatePotion(PotionType.Strength, rarity),
                4 => ItemFactory.CreatePotion(PotionType.Stamina, rarity),
                5 => ItemFactory.CreateWeapon(
                    stage % 2 == 0 ? WeaponCategory.Spear : WeaponCategory.Dagger,
                    stage >= 4 ? Material.Obsidian : Material.Iron,
                    rarity),
                _ => ItemFactory.CreateArmor(
                    stage % 2 == 0 ? ArmorCategory.Chainmail : ArmorCategory.Leather,
                    stage >= 4 ? Material.Obsidian : Material.Steel,
                    rarity)
            };
        }

        // Creates the guaranteed reward for completing the activity.
        private static Item CreateFinalReward(bool isGauntlet)
        {
            return isGauntlet
                ? ItemFactory.CreateWeapon(WeaponCategory.Axe, Material.Obsidian, ItemRarity.Legendary)
                : ItemFactory.CreateArmor(ArmorCategory.Chestplate, Material.Steel, ItemRarity.Rare);
        }

        // Pauses the console before returning to the world.
        private static void Pause()
        {
            Console.WriteLine("Press Enter to continue...");
            Console.ReadLine();
        }
    }
}
