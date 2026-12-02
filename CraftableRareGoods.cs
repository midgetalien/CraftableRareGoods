using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;

namespace JotunnModStub
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    internal class JotunnModStub : BaseUnityPlugin
    {
        public const string PluginGUID = "com.midge.craftablebogwitchmaterials";
        public const string PluginName = "Craftable Bog Witch & Rare Materials";
        public const string PluginVersion = "1.1.0";

        private class RegisteredRecipe
        {
            public string Name;
            public Recipe Recipe;
            public ConfigEntry<bool> Enabled;
            public ConfigEntry<int> Amount;
        }

        private readonly List<RegisteredRecipe> registeredRecipes = new List<RegisteredRecipe>();

        private void Awake()
        {
            // Server values replace local ones when joining a server; re-apply them to the live recipes.
            SynchronizationManager.OnConfigurationSynchronized += (s, e) => ApplyConfigs();
            PrefabManager.OnVanillaPrefabsAvailable += RegisterAllRecipes;
        }

        private void RegisterAllRecipes()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= RegisterAllRecipes;

            // Each call is isolated: a problem with one recipe never stops the others from registering.

            // --- 1. Biome Herbs & Spices (Food Preparation Table) ---
            // Early biomes make 3 per craft, later biomes make 2.
            AddConfigurableRecipe("Woodland Herb Blend", "SpiceForests", "piece_preptable", 1, 3,
                new RequirementConfig("Dandelion", 3),
                new RequirementConfig("Thistle", 2),
                new RequirementConfig("Raspberry", 2));

            AddConfigurableRecipe("Seafarers Herbs", "SpiceOceans", "piece_preptable", 1, 3,
                new RequirementConfig("Turnip", 3),
                new RequirementConfig("Thistle", 2),
                new RequirementConfig("FreshSeaweed", 2));

            AddConfigurableRecipe("Mountain Peak Pepper Powder", "SpiceMountains", "piece_preptable", 1, 3,
                new RequirementConfig("Onion", 3),
                new RequirementConfig("FreezeGland", 2),
                new RequirementConfig("Thistle", 2));

            AddConfigurableRecipe("Grasslands Herbalist Harvest", "SpicePlains", "piece_preptable", 1, 2,
                new RequirementConfig("Cloudberry", 3),
                new RequirementConfig("Barley", 2),
                new RequirementConfig("Dandelion", 2));

            AddConfigurableRecipe("Herbs of the Hidden Hills", "SpiceMistlands", "piece_preptable", 1, 2,
                new RequirementConfig("MushroomJotunPuffs", 3),
                new RequirementConfig("MushroomMagecap", 2),
                new RequirementConfig("Blueberries", 2));

            AddConfigurableRecipe("Fiery Spice Powder", "SpiceAshlands", "piece_preptable", 1, 2,
                new RequirementConfig("MushroomSmokePuff", 3),
                new RequirementConfig("Fiddleheadfern", 2),
                new RequirementConfig("Vineberry", 2));

            // --- 2. Bog Witch Utility & Serving Items ---
            AddConfigurableRecipe("Candle Wick", "CandleWick", "piece_workbench", 2, 3,
                new RequirementConfig("Resin", 2),
                new RequirementConfig("LeatherScraps", 1));

            // Dragon Eggs are rare (and needed to summon Moder), so the yield stays low.
            AddConfigurableRecipe("Powdered Dragon Eggshells", "PowderedDragonEgg", "piece_artisanstation", 1, 2,
                new RequirementConfig("DragonEgg", 1),
                new RequirementConfig("Stone", 2));

            AddConfigurableRecipe("Pungent Pebbles", "PungentPebbles", "piece_cauldron", 1, 2,
                new RequirementConfig("GreydwarfEye", 1),
                new RequirementConfig("Ooze", 1),
                new RequirementConfig("Stone", 1));

            AddConfigurableRecipe("Serving Tray", "Feaster", "piece_workbench", 3, 1,
                new RequirementConfig("FineWood", 5),
                new RequirementConfig("Bronze", 2));

            // --- 3. Metal & Decor Materials ---
            AddConfigurableRecipe("Chains", "Chain", "forge", 2, 1,
                new RequirementConfig("Iron", 3));

            AddConfigurableRecipe("Red Jute", "JuteRed", "piece_artisanstation", 1, 2,
                new RequirementConfig("LinenThread", 2),
                new RequirementConfig("Raspberry", 3));

            AddConfigurableRecipe("Blue Jute", "JuteBlue", "piece_artisanstation", 1, 2,
                new RequirementConfig("LinenThread", 2),
                new RequirementConfig("Blueberries", 3));

            ApplyConfigs();
            Jotunn.Logger.LogInfo($"{PluginName}: registered {registeredRecipes.Count} recipes.");
        }

        private void AddConfigurableRecipe(string displayName, string itemPrefab, string stationPrefab,
            int minStationLevel, int defaultAmount, params RequirementConfig[] requirements)
        {
            try
            {
                if (!AllPrefabsExist(displayName, itemPrefab, stationPrefab, requirements))
                {
                    return;
                }

                // Config section: letters and digits only, so odd characters can never break the .cfg file.
                string section = new string(displayName.Where(char.IsLetterOrDigit).ToArray());

                ConfigEntry<bool> enabled = Config.Bind(section, "Enabled", true,
                    new ConfigDescription($"Allow crafting {displayName}.", null,
                        new ConfigurationManagerAttributes { IsAdminOnly = true }));

                ConfigEntry<int> amount = Config.Bind(section, "CraftAmount", defaultAmount,
                    new ConfigDescription($"How many {displayName} are produced per craft.",
                        new AcceptableValueRange<int>(1, 100),
                        new ConfigurationManagerAttributes { IsAdminOnly = true }));

                RecipeConfig config = new RecipeConfig
                {
                    Name = $"Recipe_midge_{itemPrefab}",
                    Item = itemPrefab,
                    Amount = amount.Value,
                    CraftingStation = stationPrefab,
                    MinStationLevel = minStationLevel,
                    Enabled = enabled.Value,
                    Requirements = requirements
                };

                CustomRecipe customRecipe = new CustomRecipe(config);
                ItemManager.Instance.AddRecipe(customRecipe);

                RegisteredRecipe entry = new RegisteredRecipe
                {
                    Name = displayName,
                    Recipe = customRecipe.Recipe,
                    Enabled = enabled,
                    Amount = amount
                };
                registeredRecipes.Add(entry);

                enabled.SettingChanged += (s, e) => Apply(entry);
                amount.SettingChanged += (s, e) => Apply(entry);
            }
            catch (Exception ex)
            {
                Jotunn.Logger.LogError($"{PluginName}: failed to register '{displayName}': {ex}");
            }
        }

        private static bool AllPrefabsExist(string recipeName, string itemPrefab, string stationPrefab,
            RequirementConfig[] requirements)
        {
            bool ok = true;

            if (PrefabManager.Instance.GetPrefab(itemPrefab) == null)
            {
                Jotunn.Logger.LogWarning($"{PluginName}: '{recipeName}' skipped, unknown item prefab '{itemPrefab}'.");
                ok = false;
            }

            if (PrefabManager.Instance.GetPrefab(stationPrefab) == null)
            {
                Jotunn.Logger.LogWarning($"{PluginName}: '{recipeName}' skipped, unknown station prefab '{stationPrefab}'.");
                ok = false;
            }

            foreach (RequirementConfig req in requirements)
            {
                if (PrefabManager.Instance.GetPrefab(req.Item) == null)
                {
                    Jotunn.Logger.LogWarning($"{PluginName}: '{recipeName}' skipped, unknown ingredient prefab '{req.Item}'.");
                    ok = false;
                }
            }

            return ok;
        }

        private static void Apply(RegisteredRecipe entry)
        {
            if (entry.Recipe == null) return;

            entry.Recipe.m_enabled = entry.Enabled.Value;
            entry.Recipe.m_amount = entry.Amount.Value;
        }

        private void ApplyConfigs()
        {
            foreach (RegisteredRecipe entry in registeredRecipes)
            {
                Apply(entry);
            }
        }
    }
}