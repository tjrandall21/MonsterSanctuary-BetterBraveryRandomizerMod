using System;
using System.Collections.Generic;
using System.Diagnostics.PerformanceData;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using MonoMod;
using UnityEngine;
using eradev.monstersanctuary.ModsMenuNS;
using eradev.monstersanctuary.ModsMenuNS.Extensions;
using System.Reflection;

namespace BetterRandomizerMod
{
    
    public enum RandomizerItemType
    {
        Equipment,
        Food,
        CommonConsumable,
        RareConsumable,
        Material,
        Catalyst,
        Relic
    }

    public enum AddedDifficultyLevels
    {
        None,
        Brutal,
        Deadly,
        Masochist
    }

    public enum StartingItemSetType
    {
        Default,
        None,
        Random,
        RandomRare,
    }

    [BepInDependency("eradev.monstersanctuary.ModsMenu")]
    [BepInPlugin(ModGUID, ModName, ModVersion)]
    public class BetterRandomizerMod : BaseUnityPlugin
    {
        string[] rareConsumables = { "Level Badge", "Skill Potion", "Level Badge 42", "Shift Stone", "Switch Stone", "Clear Stone", "Craft Box" };
        string[] passiveBlackList = {"Defense Focus", "Health Focus", "Mana Focus", "Ring Focus", "Crit Chance Focus", "Crit Damage Focus", "Stick Focus", 
            "Critical Base", "Armory","Goblin Smith","Weaponry","Aegis Chord","Patron Chord", "Power Chord", "Support Chord", "Gold Sense", "Glitter"};

        private string familiarName = "";

        private List<GameObject> possibleItemsList;
        private List<GameObject> relicsList;
        private BaseItem crystalShard;

        private BaseItem fastTravelItem;

        public const string ModGUID = "tub.BetterRandomizer";
        public const string ModName = "BetterRandomizer";
        public const string ModVersion = "1.1.0";

        private bool isFirstSpawn = true;

        private ConfigEntry<bool> randomizeEncounters;
        private ConfigEntry<bool> randomizeChests;
        private ConfigEntry<bool> randomizeBattleRewards;
        private ConfigEntry<bool> randomizeSkills;
        private ConfigEntry<bool> enemySkillsOverhaul;
        private ConfigEntry<bool> randomizeShiftSkills;
        private ConfigEntry<bool> replaceFamiliar;
        private ConfigEntry<int> masterPassiveAmount;
        private ConfigEntry<bool> infiniteCrystalShard;
        private ConfigEntry<bool> fastTravelWithCrystalShard;
        private ConfigEntry<string> monsterBlacklist;
        private ConfigEntry<string> itemBlacklist;
        private ConfigEntry<int> levelsPerItemUpgrade;
        private ConfigEntry<bool> disableRespawns;
        private ConfigEntry<bool> freelyRespec;
        private ConfigEntry<int> skillTierUnlockInterval;
        private ConfigEntry<bool> earlierSkillTierUnlock;
        private ConfigEntry<bool> highestLevelEggs;
        private ConfigEntry<bool> startOnMaster;
        private ConfigEntry<bool> expShare;
        private ConfigEntry<AddedDifficultyLevels> extraDifficulty;
        private ConfigEntry<bool> excludeKeepersFromDifficulty;
        private ConfigEntry<bool> freeWarmUnderwear;
        private ConfigEntry<StartingItemSetType> startingItemSet;
        private ConfigEntry<int> startingItemAmount;
        private ConfigEntry<bool> hideLockedSkills;
        

        private readonly System.Random rand = new System.Random();

        private Dictionary<RandomizerItemType, float> commonItemTypeWeights = new Dictionary<RandomizerItemType, float>();
        private Dictionary<RandomizerItemType, float> rareItemTypeWeights = new Dictionary<RandomizerItemType, float>();

        public static Dictionary<string, List<GameObject>> referenceables = new Dictionary<string, List<GameObject>>();
        public static List<SkillTree> skillTrees = new List<SkillTree>();


        public BetterRandomizerMod()
        {
            //weights must add to 100
            commonItemTypeWeights.Add(RandomizerItemType.Equipment, 10);
            commonItemTypeWeights.Add(RandomizerItemType.Food, 25);
            commonItemTypeWeights.Add(RandomizerItemType.Material, 30);
            commonItemTypeWeights.Add(RandomizerItemType.CommonConsumable, 30);
            commonItemTypeWeights.Add(RandomizerItemType.Catalyst, 5);

            rareItemTypeWeights.Add(RandomizerItemType.Equipment, 40);
            rareItemTypeWeights.Add(RandomizerItemType.Catalyst, 10);
            rareItemTypeWeights.Add(RandomizerItemType.RareConsumable, 10);
            rareItemTypeWeights.Add(RandomizerItemType.CommonConsumable, 10);
            rareItemTypeWeights.Add(RandomizerItemType.Food, 15);
            rareItemTypeWeights.Add(RandomizerItemType.Material, 15);

            


            randomizeEncounters = Config.Bind("General", "RandomizeEncounters", true, "Fully randomizes all monsters for each encounter. (3 of the same monster can now randomize into 3 different monsters.)");
            randomizeChests = Config.Bind("General", "RandomizeChests", true, "Enables randomization of chest loot");
            randomizeBattleRewards = Config.Bind("General", "RandomizeBattleRewards", true, "Enables randomization of battle rewards");
            randomizeSkills = Config.Bind("General", "RandomizeSkills", true, "Enables randomization of skill trees and ultimates");
            randomizeShiftSkills = Config.Bind("General", "RandomizeShiftSkills", true, "Enables randomization of shift skills");
            replaceFamiliar = Config.Bind("General", "ReplaceFamiliar", true, "Replaces the familiar with a random monster when using bravery and permadeath");
            enemySkillsOverhaul = Config.Bind("General", "EnemySkillsOverhaul", true, "Randomly chooses enemy passive skills from their skill tree for each battle");
            infiniteCrystalShard = Config.Bind("General", "InfiniteTeleportCrystals", true, "Gives you a crystal shard every time you open your inventory with 0 left");
            fastTravelWithCrystalShard = Config.Bind("General", "FastTravelWithCrystalShard", true, "Makes crystal shards let you choose a warp point to travel to");
            monsterBlacklist = Config.Bind("General", "MonsterBlacklist", "228,317,348,361,1879", "A list of monster IDs to exclude from wild encounters");
            itemBlacklist = Config.Bind("General", "ItemBlacklist", "1792,1793,1794,1795,1796,1797", "A list of item IDs to exclude from chests and rewards");
            levelsPerItemUpgrade = Config.Bind("General", "LevelsPerItemUpgrade", 8, "The levels required for upgraded equipment to drop (+1 equipment can drop at or above the given level, +2 at 2x the given level, etc)");
            disableRespawns = Config.Bind("General", "DisableRespawns", false, "Stops encounters from respawning.");
            freelyRespec = Config.Bind("General", "FreelyRespec", true, "Allows the player to freely respec all skills as if they were just learned");
            earlierSkillTierUnlock = Config.Bind("General", "EarlierSkillTierUnlock", true, "Unlocks new skills every 8 levels instead of 10");
            skillTierUnlockInterval = Config.Bind("General", "SkillTierUnlockInterval", 8, "The number of levels required per skill tier unlock when EarlierSkillTierUnlock is true");
            highestLevelEggs = Config.Bind("General", "HatchEggsAtHighestLevel", true, "Makes eggs hatch at the same level as your highest level monster");
            startOnMaster = Config.Bind("General", "StartOnMasterDifficulty", false, "Makes new games automatically start on master difficulty");
            expShare = Config.Bind("General", "ExpShare", true, "Shares exp with inactive and farm monsters.");
            extraDifficulty = Config.Bind("General", "ExtraDifficulty", AddedDifficultyLevels.None, "Gives extra passives to each enemy, can be used on top of master to make the game significantly harder.");
            excludeKeepersFromDifficulty = Config.Bind("General", "ExcludeKeepersFromDifficulty", true, "Can optionally exclude keepers battles from added difficulty buffs.");
            freeWarmUnderwear = Config.Bind("General", "FreeWarmUnderwear", true, "No longer requires Raw Hide to recieve warm underwear from the Clothes Maker.");
            startingItemSet = Config.Bind("General", "StartingItemSet", StartingItemSetType.Default, "Can replace or remove the starting items with random items");
            startingItemAmount = Config.Bind("General", "Starting Item Amount", 5, "The amount of items given when using one of the random options with StartingItemSet");
            hideLockedSkills = Config.Bind("General", "Hide Locked Skills", false, "Hides skill icons when your level is too low to access them.");







            ModsMenu.RegisterOptionsEvt += (_, _) =>
            {
                ModsMenu.TryAddOption(
                    "BRM",
                    "Randomize Skill Trees",
                    () => $"{randomizeSkills.Value}",
                    onValueChangeFunc: (direction) => randomizeSkills.Value = !randomizeSkills.Value,
                    setDefaultValueFunc: () => randomizeSkills.Value = true
                    );
                ModsMenu.TryAddOption(
                    "BRM",
                    "Randomize Shift Skills",
                    () => $"{randomizeShiftSkills.Value}",
                    onValueChangeFunc: (direction) => randomizeShiftSkills.Value = !randomizeShiftSkills.Value,
                    setDefaultValueFunc: () => randomizeShiftSkills.Value = true
                    );
                ModsMenu.TryAddOption(
                    "BRM",
                    "Enemy Skills Overhaul",
                    () => $"{enemySkillsOverhaul.Value}",
                    onValueChangeFunc: (direction) => enemySkillsOverhaul.Value = !enemySkillsOverhaul.Value,
                    setDefaultValueFunc: () => enemySkillsOverhaul.Value = true
                    );
                ModsMenu.TryAddOption(
                    "BRM",
                    "Randomize Encounters",
                    () => $"{randomizeEncounters.Value}",
                    onValueChangeFunc: (direction) => randomizeEncounters.Value = !randomizeEncounters.Value,
                    setDefaultValueFunc: () => randomizeEncounters.Value = true
                    );
                ModsMenu.TryAddOption(
                    "BRM",
                    "Randomize Chests",
                    () => $"{randomizeChests.Value}",
                    onValueChangeFunc: (direction) => randomizeChests.Value = !randomizeChests.Value,
                    setDefaultValueFunc: () => randomizeChests.Value = true
                    );
                ModsMenu.TryAddOption(
                    "BRM",
                    "Randomize Battle Rewards",
                    () => $"{randomizeBattleRewards.Value}",
                    onValueChangeFunc: (direction) => randomizeBattleRewards.Value = !randomizeBattleRewards.Value,
                    setDefaultValueFunc: () => randomizeBattleRewards.Value = true
                    );
                ModsMenu.TryAddOption(
                    "BRM",
                    "Starting Item Set",
                    () => $"{startingItemSet.Value.ToString()}",
                    onValueChangeFunc: (direction) =>
                    {
                        int max = Enum.GetNames(typeof(StartingItemSetType)).Length;
                        int num = (int)startingItemSet.Value + direction + max;
                        startingItemSet.Value = (StartingItemSetType)(num % max);
                    },
                    setDefaultValueFunc: () => startingItemSet.Value = StartingItemSetType.Default
                    );
                ModsMenu.TryAddOption(
                    "BRM",
                    "Starting Item Amount",
                    () => $"{startingItemAmount.Value}",
                    onValueChangeFunc: (direction) => startingItemAmount.Value = Mathf.Clamp(startingItemAmount.Value + direction, 0, 999),
                    determineDisabledFunc: () =>
                    {
                        if (startingItemSet.Value == StartingItemSetType.Random || startingItemSet.Value == StartingItemSetType.RandomRare)
                            return false;
                        return true;
                    },
                    setDefaultValueFunc: () => startingItemAmount.Value = 5
                    );
                ModsMenu.TryAddOption(
                    "BRM",
                    "Replace Familiar",
                    () => $"{replaceFamiliar.Value}",
                    onValueChangeFunc: (direction) => replaceFamiliar.Value = !replaceFamiliar.Value,
                    setDefaultValueFunc: () => replaceFamiliar.Value = true
                    );
                ModsMenu.TryAddOption(
                    "BRM",
                    "Infinite Crystal Shards",
                    () => $"{infiniteCrystalShard.Value}",
                    onValueChangeFunc: (direction) => infiniteCrystalShard.Value = !infiniteCrystalShard.Value,
                    setDefaultValueFunc: () => infiniteCrystalShard.Value = true
                    );
                ModsMenu.TryAddOption(
                    "BRM",
                    "Fast Travel With Crystal Shards",
                    () => $"{fastTravelWithCrystalShard.Value}",
                    onValueChangeFunc: (direction) => fastTravelWithCrystalShard.Value = !fastTravelWithCrystalShard.Value,
                    setDefaultValueFunc: () => fastTravelWithCrystalShard.Value = true
                    );
                ModsMenu.TryAddOption(
                    "BRM",
                    "Disable Respawns",
                    () => $"{disableRespawns.Value}",
                    onValueChangeFunc: (direction) => {
                        disableRespawns.Value = !disableRespawns.Value;
                        if (disableRespawns.Value)
                        {
                            ProgressManager.MaxSolvedEncounter = 5000;
                            ProgressManager.MaxRecentEncounters = 5000;
                        }
                        else
                        {
                            ProgressManager.MaxSolvedEncounter = 3;
                            ProgressManager.MaxRecentEncounters = 25;
                        }
                    },
                    setDefaultValueFunc: () => { 
                        disableRespawns.Value = false;
                        ProgressManager.MaxSolvedEncounter = 3;
                        ProgressManager.MaxRecentEncounters = 25;
                    }
                    );
                ModsMenu.TryAddOption(
                    "BRM",
                    "Freely Respec",
                    () => $"{freelyRespec.Value}",
                    onValueChangeFunc: (direction) => freelyRespec.Value = !freelyRespec.Value,
                    setDefaultValueFunc: () => freelyRespec.Value = true
                    );
                ModsMenu.TryAddOption(
                    "BRM",
                    "Earlier Skill Unlocks",
                    () => $"{earlierSkillTierUnlock.Value}",
                    onValueChangeFunc: (direction) => earlierSkillTierUnlock.Value = !earlierSkillTierUnlock.Value,
                    setDefaultValueFunc: () => earlierSkillTierUnlock.Value = true
                    );
                ModsMenu.TryAddOption(
                     "BRM",
                     "Hatch Eggs at Highest Level",
                     () => $"{highestLevelEggs.Value}",
                     onValueChangeFunc: (direction) => highestLevelEggs.Value = !highestLevelEggs.Value,
                     setDefaultValueFunc: () => highestLevelEggs.Value = true
                     );
                ModsMenu.TryAddOption(
                     "BRM",
                     "Start on Master Difficulty",
                     () => $"{startOnMaster.Value}",
                     onValueChangeFunc: (direction) => startOnMaster.Value = !startOnMaster.Value,
                     setDefaultValueFunc: () => startOnMaster.Value = false
                     );
                ModsMenu.TryAddOption(
                     "BRM",
                     "Extra Difficulty",
                     () => $"{extraDifficulty.Value.ToString()}",
                     onValueChangeFunc: (direction) =>
                     {
                         int max = Enum.GetNames(typeof(AddedDifficultyLevels)).Length;
                         int num = (int)extraDifficulty.Value + direction + max;
                         extraDifficulty.Value = (AddedDifficultyLevels)(num%max);
                     },
                     setDefaultValueFunc: () => extraDifficulty.Value = AddedDifficultyLevels.None
                     );
                ModsMenu.TryAddOption(
                     "BRM",
                     "Exclude Keepers From Difficulty",
                     () => $"{excludeKeepersFromDifficulty.Value}",
                     onValueChangeFunc: (direction) => excludeKeepersFromDifficulty.Value = !excludeKeepersFromDifficulty.Value,
                     determineDisabledFunc: () =>
                     {
                         if (extraDifficulty.Value != AddedDifficultyLevels.None)
                            return false;
                         return true;
                     },
                     setDefaultValueFunc: () => excludeKeepersFromDifficulty.Value = true
                     );
                ModsMenu.TryAddOption(
                     "BRM",
                     "Exp Share",
                     () => $"{expShare.Value}",
                     onValueChangeFunc: (direction) => expShare.Value = !expShare.Value,
                     setDefaultValueFunc: () => expShare.Value = true
                     );
                ModsMenu.TryAddOption(
                     "BRM",
                     "Free Warm Underwear",
                     () => $"{freeWarmUnderwear.Value}",
                     onValueChangeFunc: (direction) => freeWarmUnderwear.Value = !freeWarmUnderwear.Value,
                     setDefaultValueFunc: () => freeWarmUnderwear.Value = true
                     );
                ModsMenu.TryAddOption(
                     "BRM",
                     "Hide Locked Skills",
                     () => $"{hideLockedSkills.Value}",
                     onValueChangeFunc: (direction) => hideLockedSkills.Value = !hideLockedSkills.Value,
                     setDefaultValueFunc: () => hideLockedSkills.Value = false
                     );

            };

            referenceables.Add("skills.ultimate", new List<GameObject>());
            referenceables.Add("skills.champion", new List<GameObject>());
            referenceables.Add("skills.champion_passive", new List<GameObject>());
            referenceables.Add("skills.dark", new List<GameObject>());
            referenceables.Add("skills.light", new List<GameObject>());
            referenceables.Add("skills.weakness", new List<GameObject>());
            referenceables.Add("skills.resistance", new List<GameObject>());
            referenceables.Add("skills.active.tier1", new List<GameObject>());
            referenceables.Add("skills.active.tier2", new List<GameObject>());
            referenceables.Add("skills.active.tier3", new List<GameObject>());
            referenceables.Add("skills.active.tier4", new List<GameObject>());
            referenceables.Add("skills.active.tier5", new List<GameObject>());
            referenceables.Add("skills.passive.tier1", new List<GameObject>());
            referenceables.Add("skills.passive.tier2", new List<GameObject>());
            referenceables.Add("skills.passive.tier3", new List<GameObject>());
            referenceables.Add("skills.passive.tier4", new List<GameObject>());
            referenceables.Add("skills.passive.tier5", new List<GameObject>());
            referenceables.Add("monsters.regular", new List<GameObject>());
            referenceables.Add("loot", new List<GameObject>());

            On.MonsterEncounter.Start += MonsterEncounter_Start;
            On.Chest.OpenChest += Chest_OpenChest;

            On.GameModeManager.DetermineBraveryStartMonsters += GameModeManager_DetermineBraveryStartMonsters;
            On.PlayerController.Start += PlayerController_Start;
            On.PlayerController.Clear += PlayerController_Clear;
            On.CombatController.GrantReward += CombatController_GrantReward;


            On.InventoryMenu.Open += InventoryMenu_Open;
            On.CrystalShard.Use += CrystalShard_Use;
            On.MapMenu.ConfirmTeleporting += MapMenu_ConfirmTeleporting;
            On.SelectionView.SetTarget += SelectionView_SetTarget;
            On.MapMenu.Open += MapMenu_Open;


            On.GameModeManager.LoadGame += GameModeManager_LoadGame;
            On.GameController.InitPlayerStartSetup += GameController_InitPlayerStartSetup;
            On.SkillManager.LearnAISkills += SkillManager_LearnAISkills;


            On.ProgressManager.ResetRecentlySolvedEncounters += ProgressManager_ResetRecentlySolvedEncounters;

            On.MonsterManager.GetHighestHatchableLevel += MonsterManager_GetHighestHatchableLevel;

            On.SkillTreeIcon.GetRequiredLevel += SkillTreeIcon_GetRequiredLevel;
            On.SkillMenu.Open += SkillMenu_Open;
            On.SkillManager.LearnActiveFromSavegame += SkillManager_LearnActiveFromSavegame;
            On.SkillManager.LearnPassiveFromSavegame += SkillManager_LearnPassiveFromSavegame;
            On.SkillMenu.TryToLearnSkill += SkillMenu_TryToLearnSkill;
            On.ExpScreen.StartExpScreen += ExpScreen_StartExpScreen;

            On.ItemCondition.EvaluateCondition += ItemCondition_EvaluateCondition;
            On.RemoveItemAction.StartNode += RemoveItemAction_StartNode;

            On.InventoryManager.InitStartSetup += InventoryManager_InitStartSetup;

            On.SkillTreeIcon.SetSkill += SkillTreeIcon_SetSkill;
            On.SkillMenu.SelectSkill += SkillMenu_SelectSkill;

            On.ButtonView.GetSpriteIDMapForGUID += ButtonView_GetSpriteIDMapForGUID;
        }

        
         
        private void InventoryMenu_Open(On.InventoryMenu.orig_Open orig, InventoryMenu self, InventoryMenu.EOpenType openType, bool openedItself)
        {
            if (infiniteCrystalShard.Value)
            {
                if (crystalShard == null)
                {
                    if (possibleItemsList == null)
                    {
                        GenerateItemsList();
                    }
                    foreach (GameObject item in possibleItemsList)
                    {
                        if (item.GetComponent<BaseItem>().GetName() == "Crystal Shard")
                        {
                            crystalShard = item.GetComponent<BaseItem>(); 
                            break;
                        }
                    }
                }
                if (crystalShard != null)
                {
                    if (PlayerController.Instance.Inventory.GetItem(crystalShard) == null)
                    {
                        PlayerController.Instance.Inventory.AddItem(crystalShard); 
                    }
                }
                else
                {
                    Debug.Log("Crystal Shard item not found");
                }
            }
            orig(self, openType, openedItself);
        }

        private void CrystalShard_Use(On.CrystalShard.orig_Use orig, CrystalShard self)
        {
            if (!fastTravelWithCrystalShard.Value)
            {
                orig(self);
                return;
            }
            if (IngameMenuController.Instance.Map.teleports.Count != 0)
            {
                fastTravelItem = self;
                PopupController.Instance.ShowRequest(self.GetName(), Utils.LOCA("Use the Crystal Shard to fast travel?"), ItemFastTravel, self.CancelOpen);
            }
            else
            {
                PopupController.Instance.ShowMessage(self.GetName(), Utils.LOCA("Find a teleporter before attempting to fast travel."), self.CancelOpen); 
            }
        }

        private void ItemFastTravel()
        {
            PopupController.Instance.Close();
            UIController.Instance.IngameMenu.Inventory.Close();
            UIController.Instance.IngameMenu.BaseMenu.Close();
            GameStateManager.Instance.SetState(GameStateManager.GameStates.IngameMenu);
            UIController.Instance.Minimap.Hide();
            UIController.Instance.IngameMenu.Map.Open(MapMenu.EOpenType.Teleporting);
            if (fastTravelItem != null)
            {
                PlayerController.Instance.Inventory.RemoveItem(fastTravelItem);
                fastTravelItem = null;
            }
        }

        private void MapMenu_ConfirmTeleporting(On.MapMenu.orig_ConfirmTeleporting orig, MapMenu self, TeleportSelectable teleport)
        {
            if (!fastTravelWithCrystalShard.Value)
            {
                orig(self, teleport); 
                return;
            }
            self.Close();
            PlayerController.Instance.StartTeleport();
            GameController.Instance.StartSceneChange(teleport.MinimapEntry.MapData.SceneName, PlayerController.Instance.PlayerPosition, GameController.SceneChangeType.Teleport, 1.8f);
        }
    
        private void MapMenu_Open(On.MapMenu.orig_Open orig, MapMenu self, MapMenu.EOpenType openType)
        {
            if (!fastTravelWithCrystalShard.Value || openType != MapMenu.EOpenType.Teleporting)
            {
                orig(self, openType);
                return;
            }

            base.gameObject.SetActive(value: true);
            self.OpeningAnim.Open();
            self.isOpen = true;
            self.openType = openType;
            UIController.Instance.AreaTitle.Hide();
            PlayerController.Instance.OpenMenu(self);
            self.UpdateMapMarkerButton(isDelete: false);
            self.MapMarkerButton.SetActive(openType != MapMenu.EOpenType.Teleporting);
            self.isSelectingTiles = false;
            self.MarkerTooltip.SetActive(value: false);
            ColorTween.StartTween(self.PlayerDot.gameObject, new Color(0.5f, 0.5f, 0.5f, 0.25f), new Color(0.5f, 0.5f, 0.5f, 0.75f), 1f, ColorTween.Type.PulseEndless);
            Vector2 vector = PlayerController.Instance.Minimap.PlayerPosition + PlayerController.Instance.Minimap.CurrentEntry.Position;
            self.PlayerDot.transform.localPosition = new Vector3(vector.x * self.TileSize.x, vector.y * self.TileSize.y, -1f);
            self.InitMapTiles();
            if (openType == MapMenu.EOpenType.Teleporting)
            {
                foreach (TeleportSelectable teleport in self.teleports)
                {
                    if (teleport.MinimapEntry == PlayerController.Instance.Minimap.CurrentEntry && teleport.MinimapEntry.MapData.TeleporterPos.x == PlayerController.Instance.Minimap.PlayerPosition.x && teleport.MinimapEntry.MapData.TeleporterPos.y == PlayerController.Instance.Minimap.PlayerPosition.y)
                    {
                        self.StartTeleport = teleport;
                        break;
                    }
                }
                if (self.StartTeleport == null)
                {
                    self.StartTeleport = self.teleports[0];
                }
                self.SelectNewTeleport(self.StartTeleport, animate: false);
            }
            else
            {
                self.selectionView.SetEnabled(enabled: false);
                self.SetScrollXOffset(self.PlayerDot.transform.localPosition.x);
                self.SetScrollYOffset(self.PlayerDot.transform.localPosition.y);
                if (openType == MapMenu.EOpenType.Standalone)
                {
                    GameStateManager.Instance.SetState(GameStateManager.GameStates.IngameMenu);
                }
            }
            self.actualXOffset = self.scrollXOffset;
            self.actualYOffset = self.scrollYOffset;
            self.UpdateArrows();
            self.UpdateRootPosition();
            self.GetAllAreas();
        }

        private void SelectionView_SetTarget(On.SelectionView.orig_SetTarget orig, SelectionView self, ISelectionViewSelectable target, bool animate)
        {
            if (target == null)
            {
                return;
            }
            orig(self, target, animate);
        }

        private void PlayerController_Start(On.PlayerController.orig_Start orig, PlayerController self)
        {
            orig(self);
            if (startOnMaster.Value)
            {
                self.Difficulty = EDifficulty.Master;
            }
        }

        public void ExpScreen_StartExpScreen(On.ExpScreen.orig_StartExpScreen orig,  ExpScreen self)
        {
            orig(self);

            int exp = 0;
            foreach (Monster monster in GameController.Instance.Combat.Enemies)
            {
                exp += monster.GetExpReward(-1);
            }
            foreach (Monster monster2 in GameController.Instance.Combat.DeadEnemies)
            {
                exp += monster2.GetExpReward(-1);
            }
            if (expShare.Value)
            {
                foreach (Monster monster in PlayerController.Instance.Monsters.Inactive)
                {
                    if (monster.Level < GameController.LevelCap && monster.OriginalLevel == 0)
                    {
                        monster.AddExp(exp);
                    }
                }
                foreach (Monster monster in PlayerController.Instance.Monsters.FarmMonsters)
                {
                    if (monster.Level < GameController.LevelCap && monster.OriginalLevel == 0)
                    {
                        monster.AddExp(exp);
                    }

                }
            }
        }

        private void PlayerController_Clear(On.PlayerController.orig_Clear orig, PlayerController self)
        {
            orig(self);
            if (startOnMaster.Value)
            {
                self.Difficulty = EDifficulty.Master;
            }
        }

        private void CombatController_GrantReward(On.CombatController.orig_GrantReward orig, CombatController self)
        {
            if (!randomizeBattleRewards.Value || !GameModeManager.Instance.RandomizerMode)
            {
                orig(self);
                return;
            }
            if (self.CurrentEncounter.EncounterType == EEncounterType.InfinityArena)
            {
                self.combatUi.ResultScreen.Close();
                return;
            }
            int gold = 0;
            if (self.CurrentEncounter.IsChampionChallenge)
            {
                Monster champion = self.GetChampion();
                int bestChampionScore = ProgressManager.Instance.GetBestChampionScore(champion);
                ProgressManager.Instance.ChampionKilled(champion, self.CombatResult.StarsGained, self.CombatResult.TotalPoints, champion.GetDifficulty());
                int num = Mathf.Min(self.CombatResult.StarsGained, champion.RewardsCommon.Count);
                int num2 = Mathf.Max(0, Mathf.Min(self.CombatResult.StarsGained - 2, champion.RewardsRare.Count));
                for (int i = 0; i < num; i++)
                {
                    if (i >= bestChampionScore)
                    {
                        if (self.CheckEggReplacement(champion.RewardsCommon[i], ref gold))
                        {
                            self.AddRewardItem(self.commonRewards, GetRandomItem());
                        }
                        //ProgressManager.Instance.ReceiveItemFromMonster(champion, champion.RewardsCommon[i].GetComponent<BaseItem>());
                    }
                }
                for (int j = 0; j < num2; j++)
                {
                    if (j >= bestChampionScore - 2)
                    {
                        if (self.CheckEggReplacement(champion.RewardsRare[j], ref gold))
                        {
                            BaseItem item = champion.RewardsRare[j].GetComponent<BaseItem>();
                            ReplaceItemIfNotEgg(ref item);
                            self.AddRewardItem(self.rareRewards, item);
                        }
                        //ProgressManager.Instance.ReceiveItemFromMonster(champion, champion.RewardsRare[j].GetComponent<BaseItem>());
                    }
                }
                if (self.CombatResult.StarsGained == 6 && bestChampionScore < 6)
                {
                    PassiveChampion championPassive = champion.SkillManager.GetChampionPassive();
                    self.AddRewardItem(self.rareRewards, championPassive.Reward6thStar.GetComponent<BaseItem>(), championPassive.RewardQuantity);
                }
                if (self.commonRewards.Count > 0 || self.rareRewards.Count > 0)
                {
                    PopupController.Instance.ShowMessage(Utils.LOCA("New Record"), Utils.LOCA("New Record score!"), self.ShowNewRecordReward);
                }
                else
                {
                    self.combatUi.ResultScreen.Close();
                }
                return;
            }
            if (self.CurrentEncounter.IsChampion)
            {
                Monster champion2 = self.GetChampion();
                ProgressManager.Instance.ChampionKilled(champion2, self.CombatResult.StarsGained, self.CombatResult.TotalPoints, champion2.GetDifficulty());
                int num3 = Mathf.Min(self.CombatResult.StarsGained, champion2.RewardsCommon.Count);
                int num4 = Mathf.Max(0, Mathf.Min(self.CombatResult.StarsGained - 2, champion2.RewardsRare.Count));
                for (int k = 0; k < num3; k++)
                {
                    if (self.CheckEggReplacement(champion2.RewardsCommon[k], ref gold))
                    {
                        self.AddRewardItem(self.commonRewards, GetRandomItem(), (self.CombatResult.StarsGained != 6) ? 1 : 2);
                    }
                    //ProgressManager.Instance.ReceiveItemFromMonster(champion2, champion2.RewardsCommon[k].GetComponent<BaseItem>());
                }
                for (int l = 0; l < num4; l++)
                {
                    if (self.CheckEggReplacement(champion2.RewardsRare[l], ref gold))
                    {
                        BaseItem item = champion2.RewardsRare[l].GetComponent<BaseItem>();
                        ReplaceItemIfNotEgg(ref item);
                        self.AddRewardItem(self.rareRewards, item);
                    }
                    //ProgressManager.Instance.ReceiveItemFromMonster(champion2, champion2.RewardsRare[l].GetComponent<BaseItem>());
                }
                if (self.CombatResult.StarsGained == 6)
                {
                    PassiveChampion championPassive2 = champion2.SkillManager.GetChampionPassive();
                    self.AddRewardItem(self.rareRewards, championPassive2.Reward6thStar.GetComponent<BaseItem>(), championPassive2.RewardQuantity); 
                }
            }
            else
            {
                if (UnityEngine.Random.value <= self.CombatResult.RareLootChance || self.CurrentEncounter.EncounterType == EEncounterType.GuaranteedEggDrop)
                {
                    bool flag = false;
                    if (!GameModeManager.Instance.BraveryMode)
                    {
                        foreach (Monster enemy in self.Enemies)
                        {
                            if (enemy.Shift != EShift.Normal)
                            {
                                BaseItem component = enemy.RewardsRare[2].GetComponent<BaseItem>();
                                if (component is Egg)
                                {
                                    self.AddRewardItem(self.rareRewards, component, 1, (int)((component is Egg) ? enemy.Shift : EShift.Normal));
                                }
                                else
                                {
                                    self.AddRewardItem(self.rareRewards, GetRandomItem(true));
                                }
                                flag = true;
                                break;
                            }
                        }
                    }
                    if (!flag)
                    {
                        BaseItem item = null;
                        if (self.CurrentEncounter.EncounterType == EEncounterType.GuaranteedEggDrop)
                        {
                            item = self.Enemies[rand.Next(0, self.Enemies.Count)].GetEggReward();
                        }
                        else
                        {
                            item = self.GetRandomReward(true);
                        }
                        ReplaceItemIfNotEgg(ref item);
                        self.AddRewardItem(self.rareRewards, item);
                    }
                    if (UnityEngine.Random.Range(0f, 1f) < self.CombatResult.DoubleRareLootChance && PlayerController.Instance.Monsters.Active.Count > 2)
                    {
                        BaseItem item = null;
                        item = self.GetRandomReward(true, self.rareRewards[0].Item);
                        ReplaceItemIfNotEgg(ref item);
                        self.AddRewardItem(self.rareRewards, item);
                    }
                }
                int num5 = ((!(UnityEngine.Random.Range(0f, 1f) < self.CombatResult.DoubleCommonLootChance)) ? 1 : 2);
                for (int m = 0; m < num5; m++)
                {
                    self.AddRewardItem(self.commonRewards, GetRandomItem());
                }
            }
            foreach (Monster enemy2 in self.Enemies)
            {
                gold += enemy2.GetGoldReward();
            }
            foreach (Monster playerMonster in self.PlayerMonsters)
            {
                if (!playerMonster.IsDead())
                {
                    gold = Mathf.RoundToInt((float)gold * playerMonster.SkillManager.GetGoldMultiplicator());
                }
            }
            gold = Mathf.RoundToInt((float)gold * self.CombatResult.GoldBonus);
            PlayerController.Instance.Gold += gold;
            PopupController.Instance.ShowRewards(self.commonRewards, self.rareRewards, gold, self.combatUi.ResultScreen.Close);
            self.rareRewards.Clear();
            self.commonRewards.Clear();
        }

        private void ReplaceItemIfNotEgg(ref BaseItem item)
        {
            if (item is Egg && !GameModeManager.Instance.BraveryMode)
            {
                return; 
            }
            else
            {
                item = GetRandomItem(true);
            }
        }

        private void GameModeManager_DetermineBraveryStartMonsters(On.GameModeManager.orig_DetermineBraveryStartMonsters orig, GameModeManager self)
        {
            if (self.PermadeathMode || !replaceFamiliar.Value)
            {
                PlayerController.Instance.Monsters.Clear();
                self.FamiliarIndex = UnityEngine.Random.Range(0, 4);
                PlayerController.Instance.Monsters.AddMonsterByPrefab(GameController.Instance.MonsterJournalList[self.FamiliarIndex], EShift.Normal);
                PlayerController.Instance.Follower.Monster = PlayerController.Instance.Monsters.Familiar;
                for (int i = 0; i < 3; i++)
                {
                    PlayerController.Instance.Monsters.AddMonsterByPrefab(self.DetermineRandomMonster(canHaveImprovedFlying: false, canHaveSwimming: false, canBeFamiliar: true).gameObject, EShift.Normal);
                }
                
                //name familiar
                PlayerController.Instance.Monsters.Familiar.NameMonster(PlayerController.Instance.Monsters.Familiar.GetComponent<MonsterFamiliar>().PredefinedName);
                PlayerController.Instance.Follower.GetComponent<NPC>().NameOverride = PlayerController.Instance.Monsters.Familiar.GetComponent<MonsterFamiliar>().PredefinedName;
                //kill familiar
                PlayerController.Instance.Monsters.MonsterPermanentlyDies(PlayerController.Instance.Monsters.Familiar);
            }
            else
            {
                orig(self);
            }
        }

        private void Chest_OpenChest(On.Chest.orig_OpenChest orig, Chest self)
        {
            if(!randomizeChests.Value || !GameModeManager.Instance.RandomizerMode || self.BraveryChest)
            {
                orig(self);
                return;
            }
            if (self.Item != null)
            {
                if (self.Item.GetComponent<KeyItem>() != null || self.Item.GetComponent<UniqueItem>() != null || self.Item.GetComponent<BaseItem>().GetName().ToLower().Contains("key"))
                {
                    orig(self);
                    return;
                }
            }

            if (self.relicModeRelic != null)
            {
                self.relicModeRelic = GetRandomRelic();
            }

            self.Gold = 0;
            self.Item = GetRandomItem(true).gameObject;
            self.Quantity = ((self.Item.GetComponent<Equipment>() != null || self.Item.GetComponent<Consumable>() != null || self.Item.GetComponent<Egg>() != null || self.Item.GetComponent<Catalyst>() != null) ? 1 : rand.Next(1, 4));

            orig(self);
        }

        private void GameModeManager_LoadGame(On.GameModeManager.orig_LoadGame orig, GameModeManager self, SaveGameData saveGameData)
        {
            if (saveGameData.RandomizerMode)
            {
                HandleReferenceModification(saveGameData.Seed);
            }
            orig(self, saveGameData);
        }

        private void GameController_InitPlayerStartSetup(On.GameController.orig_InitPlayerStartSetup orig, GameController self)
        {
            if (GameController.Instance.GameModes.RandomizerMode)
            {
                HandleReferenceModification(GameController.Instance.GameModes.Seed);
            }
            orig(self);
        }

        public void HandleReferenceModification(int seed)
        {
            UnityEngine.Random.InitState(seed);
            Debug.Log("Running randomizer with seed: " + seed);
            Debug.Log("Random number: " + UnityEngine.Random.Range(0, 100000));
            if (isFirstSpawn)
            {
                GameController.Instance.WorldData.Referenceables.ForEach(delegate (Referenceable referenceable_class)
                {
                    if (referenceable_class != null && referenceable_class.gameObject != null)
                    {
                        GameObject gameObject = referenceable_class.gameObject;
                        if ((bool)gameObject.GetComponent<BaseItem>())
                        {
                            referenceables["loot"].Add(gameObject);
                        }
                        if ((bool)gameObject.GetComponent<Monster>())
                        {
                            if (gameObject.GetComponent<SkillTree>() != null)
                            {
                                gameObject.GetComponents<SkillTree>().ToList().ForEach(delegate (SkillTree skilltree)
                                {
                                    skillTrees.Add(duplicateType(skilltree));
                                });
                            }
                            if (gameObject.GetComponent<SkillTree>() != null)
                            {
                                gameObject.GetComponents<SkillTree>().ToList().ForEach(delegate (SkillTree skilltree)
                                {
                                    skilltree.Tier1Skills.ForEach(delegate (GameObject skill)
                                    {
                                        if (skill.GetComponent<ActionDamage>() != null)
                                        {
                                            referenceables["skills.active.tier1"].Add(skill);
                                        }
                                        else if (skill.GetComponent<ActionSFX>() == null)
                                        {
                                            referenceables["skills.passive.tier1"].Add(skill);
                                        }
                                    });
                                    skilltree.Tier2Skills.ForEach(delegate (GameObject skill)
                                    {
                                        if (skill.GetComponent<ActionDamage>() != null)
                                        {
                                            referenceables["skills.active.tier2"].Add(skill);
                                        }
                                        else if (skill.GetComponent<ActionSFX>() == null)
                                        {
                                            referenceables["skills.passive.tier2"].Add(skill);
                                        }
                                    });
                                    skilltree.Tier3Skills.ForEach(delegate (GameObject skill)
                                    {
                                        if (skill.GetComponent<ActionDamage>() != null)
                                        {
                                            referenceables["skills.active.tier3"].Add(skill);
                                        }
                                        else if (skill.GetComponent<ActionSFX>() == null)
                                        {
                                            referenceables["skills.passive.tier3"].Add(skill);
                                        }
                                    });
                                    skilltree.Tier4Skills.ForEach(delegate (GameObject skill)
                                    {
                                        if (skill.GetComponent<ActionDamage>() != null)
                                        {
                                            referenceables["skills.active.tier4"].Add(skill);
                                        }
                                        else if (skill.GetComponent<ActionSFX>() == null)
                                        {
                                            referenceables["skills.passive.tier4"].Add(skill);
                                        }
                                    });
                                    skilltree.Tier5Skills.ForEach(delegate (GameObject skill)
                                    {
                                        if (skill.GetComponent<ActionDamage>() != null)
                                        {
                                            referenceables["skills.active.tier5"].Add(skill);
                                        }
                                        else if (skill.GetComponent<ActionSFX>() == null)
                                        {
                                            referenceables["skills.passive.tier5"].Add(skill);
                                        }
                                    });
                                });
                            }
                            if (gameObject.GetComponent<SkillManager>() != null)
                            {
                                gameObject.GetComponent<SkillManager>().Ultimates.ForEach(delegate (GameObject skill)
                                {
                                    referenceables["skills.ultimate"].Add(skill);
                                });
                                gameObject.GetComponent<SkillManager>().ChampionSkills.ForEach(delegate (GameObject skill)
                                {
                                    if (skill.GetComponent<PassiveChampion>() != null)
                                    {
                                        referenceables["skills.champion_passive"].Add(skill);
                                    }
                                    else
                                    {
                                        referenceables["skills.champion"].Add(skill);
                                    }
                                });
                                referenceables["skills.dark"].Add(gameObject.GetComponent<SkillManager>().DarkSkill);
                                referenceables["skills.light"].Add(gameObject.GetComponent<SkillManager>().LightSkill);
                                gameObject.GetComponent<SkillManager>().BaseSkills.ForEach(delegate (GameObject skill)
                                {
                                    if (skill.GetComponent<PassiveElementModifier>() != null)
                                    {
                                        if (skill.GetComponent<PassiveElementModifier>().Modifier > 0f)
                                        {
                                            referenceables["skills.weakness"].Add(skill);
                                        }
                                        else if (skill.GetComponent<PassiveElementModifier>().Modifier < 0f)
                                        {
                                            referenceables["skills.resistance"].Add(skill);
                                        }
                                    }
                                });
                                referenceables["monsters.regular"].Add(gameObject);
                            }
                        }
                    }
                });
                isFirstSpawn = false;
            }
            referenceables["monsters.regular"].ForEach(delegate (GameObject monster)
            {
                randomizeMonsterUltimates(monster);
                randomizeMonsterSkillTrees(monster);
                randomizeMonsterShiftSkills(monster);
            });
            
            Debug.Log("Random number: " + UnityEngine.Random.Range(0, 100000));

        }

        public int GetAIPassiveAmount(int level)
        {
            if (PlayerController.Instance.Difficulty == EDifficulty.Master)
            {
                return (int)(level*(2f/3f))+2;
            }
            return (int)(level/2f);
        }

        public void SkillManager_LearnAISkills(On.SkillManager.orig_LearnAISkills orig, SkillManager self)
        {
            if (!enemySkillsOverhaul.Value)
            {
                orig(self);
            }
            else
            {
                randomizeAIPassives(self);
            }
            if (self.monster.IsKeeperMonster && excludeKeepersFromDifficulty.Value)
            {
                return;
            }
            switch (extraDifficulty.Value)
            {
                case AddedDifficultyLevels.Masochist:
                    learnSkillsUpToTier(self, 4);
                    break;
                case AddedDifficultyLevels.Deadly:
                    learnSkillsUpToTier(self, 3);
                    break;
                case AddedDifficultyLevels.Brutal:
                    learnSkillsUpToTier(self, 2);
                    break;
                default:
                    break;
            }
        }



        public void learnSkillsUpToTier(SkillManager skillManager, int tier)
        {
            if (skillManager.SkillTrees != null)
            {
                SkillTree[] skillTrees = skillManager.SkillTrees;
                foreach (SkillTree skillTree in skillTrees)
                {
                    if (skillTree == null)
                    {
                        continue;
                    }
                    for (int i = 0; i <= tier; i++)
                    {
                        List<SkillTreeEntry> skillsByTier = skillTree.GetSkillsByTier(i);
                        foreach (SkillTreeEntry skill in skillsByTier)
                        {
                            if (skill.Skill is PassiveSkill && !passiveBlackList.Contains(skill.Skill.Name))
                            {
                                skillManager.LearnSkill(skill.Skill.gameObject);
                            }
                        }
                    }
                }
            }
        }

        public void randomizeAIPassives(SkillManager skillManager)
        {
            Debug.Log($"Randomizing AI passives for {skillManager.monster.Name}");
            skillManager.MasterAISkills.Clear();
            int level = skillManager.monster.Level;
            int passiveCount = GetAIPassiveAmount(level);

            int maxAllowedTier = Math.Min(4,GetMaxAllowedTierByLevel(level));
            if (skillManager.SkillTrees != null)
            {
                skillManager.AISkills.Clear();
                SkillTree[] skillTrees = skillManager.SkillTrees;
                List<SkillTreeEntry> learnableSkills = new List<SkillTreeEntry>();
                foreach (SkillTree skillTree in skillTrees)
                {
                    if (skillTree == null) 
                    {
                        continue;
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        if (i > maxAllowedTier)
                        {
                            continue;
                        }
                        List<SkillTreeEntry> skillsByTier = skillTree.GetSkillsByTier(i);
                        foreach (SkillTreeEntry skill in  skillsByTier)
                        {
                            if (skill.Skill is PassiveSkill && !passiveBlackList.Contains(skill.Skill.Name) && !skill.Learned)
                            {
                                learnableSkills.Add(skill);
                            }
                        }
                    }
                }

                for (int i = 0; i < passiveCount; i++)
                {
                    if (learnableSkills.Count == 0)
                    {
                        break;
                    }
                    SkillTreeEntry skill = learnableSkills[rand.Next(0, learnableSkills.Count)];
                    Debug.Log($"Giving passive skill '{skill.Skill.Name}' to {skillManager.monster.Name}");
                    skillManager.LearnSkill(skill.Skill.gameObject);
                    learnableSkills.Remove(skill);
                }
            }
        }

        public void randomizeMonsterShiftSkills(GameObject monster)
        {
            if (randomizeShiftSkills.Value)
            {
                SkillManager component = monster.GetComponent<SkillManager>();
                component.DarkSkill = referenceables["skills.dark"][UnityEngine.Random.Range(0, referenceables["skills.dark"].Count)];
                component.LightSkill = referenceables["skills.light"][UnityEngine.Random.Range(0, referenceables["skills.light"].Count)];
            }
        }

        public void randomizeMonsterChampionSkills(GameObject monster)
        {
            if (!randomizeSkills.Value)
            {
                return;
            }
            SkillManager component = monster.GetComponent<SkillManager>();
            int count = component.ChampionSkills.Count;
            if (count == 0)
            {
                return;
            }
            List<GameObject> nonChampionPassives = new List<GameObject>();
            foreach (GameObject skill in component.ChampionSkills)
            {
                if (skill.GetComponent<PassiveChampion>() == null)
                {
                    nonChampionPassives.Add(skill);
                    count--;
                }
            }
            foreach (GameObject skill in nonChampionPassives)
            {
                component.ChampionSkills.Remove(skill);
            }
            component.ChampionSkills = new List<GameObject>();
            for (int i = 0; i < count; i++)
            {
                component.ChampionSkills.Add(referenceables["skills.champion"][UnityEngine.Random.Range(0, referenceables["skills.champion"].Count)]);
            }
        }

        public void randomizeMonsterUltimates(GameObject monster)
        {
            if (randomizeSkills.Value)
            {
                SkillManager component = monster.GetComponent<SkillManager>();
                component.Ultimates = new List<GameObject>();
                for (int i = 0; i < 3; i++)
                {
                    component.Ultimates.Add(pickNewObject(referenceables["skills.ultimate"], component.Ultimates));
                }
            }
        }
        
        public void randomizeMonsterSkillTrees(GameObject monster)
        {
            if (!randomizeSkills.Value || !(monster.GetComponent<SkillTree>() != null))
            {
                return;
            }
            monster.GetComponents<SkillTree>().ToList().ForEach(delegate (SkillTree skilltree)
            {
                UnityEngine.Object.DestroyImmediate(skilltree);
            });
            int num = 3;
            if (UnityEngine.Random.Range(1, 101) <= 75)
            {
                num = 4;
            }
            Debug.Log("Monster \"" + monster.name + "\" got " + num + " skill trees.");
            SkillManager skill_manager = monster.GetComponent<SkillManager>();
            //skill_manager.BaseSkills = new List<GameObject>(); //this line was removing base weaknesses and resistances
            List<GameObject> nonElementBaseSkills = new List<GameObject>();
            
            foreach (GameObject skill in skill_manager.BaseSkills)
            {
                if (skill.GetComponent<PassiveElementModifier>() == null && skill.GetComponent<PassiveElementalShift>() == null)
                {
                    nonElementBaseSkills.Add(skill);
                }
            }
            foreach (GameObject skill in nonElementBaseSkills)
            {
                skill_manager.BaseSkills.Remove(skill);
            }
            int addedBaseSkills = 0;
            for (int num2 = 0; num2 < num; num2++)
            {
                List<SkillTree> list = skillTrees.FindAll((SkillTree tree) => !tree.Tier1Skills.Any((GameObject skill) => skill_manager.BaseSkills.Contains(skill)) && (tree.Tier1Skills.Any() || !tree.Tier2Skills.Any((GameObject skill) => skill_manager.BaseSkills.Contains(skill))));
                SkillTree original = list[UnityEngine.Random.Range(0, list.Count)];
                SkillTree skillTree = duplicateType(original);
                int num3 = 1;
                if (monster.GetComponent<Monster>().IsSpectralFamiliar)
                {
                    num3 = 2;
                }
                if (skillTree.Tier1Skills.Any())
                {
                    GameObject item = skillTree.Tier1Skills[UnityEngine.Random.Range(0, skillTree.Tier1Skills.Count)];
                    if (addedBaseSkills <= num3)
                    {
                        skill_manager.BaseSkills.Add(item);
                        addedBaseSkills++;
                    }
                }
                else if (skillTree.Tier2Skills.Any())
                {
                    GameObject item2 = skillTree.Tier2Skills[UnityEngine.Random.Range(0, skillTree.Tier2Skills.Count)];
                    if (addedBaseSkills <= num3)
                    {
                        skill_manager.BaseSkills.Add(item2);
                        addedBaseSkills++;
                    }
                }
                CopyComponent(skillTree, monster);
            }
                Debug.Log("Random number: " + UnityEngine.Random.Range(0, 100000));
        }

        public static T CopyComponent<T>(T original, GameObject destination) where T : Component
        {
            Type type = original.GetType();
            Component component = destination.AddComponent(type);
            FieldInfo[] fields = type.GetFields();
            FieldInfo[] array = fields;
            foreach (FieldInfo fieldInfo in array)
            {
                fieldInfo.SetValue(component, fieldInfo.GetValue(original));
            }
            return component as T;
        }

        public static T duplicateType<T>(T original) where T : Component
        {
            Type type = original.GetType();
            Component component = (T)Activator.CreateInstance(type);
            FieldInfo[] fields = type.GetFields();
            FieldInfo[] array = fields;
            foreach (FieldInfo fieldInfo in array)
            {
                fieldInfo.SetValue(component, fieldInfo.GetValue(original));
            }
            return component as T;
        }
        
        public static T pickNewObject<T>(List<T> possible_picks, List<T> existing_picks) where T : UnityEngine.Object
        {
            if (!possible_picks.Any())
            {
                return null;
            }
            T val = possible_picks[UnityEngine.Random.Range(0, possible_picks.Count)];
            if (existing_picks.Contains(val))
            {
                return pickNewObject(possible_picks, existing_picks);
            }
            return val;
        }

        private void MonsterEncounter_Start(On.MonsterEncounter.orig_Start orig, MonsterEncounter self)
        {
            if (!GameModeManager.Instance.RandomizerMode || !self.IsNormalEncounter)
            {
                orig(self);
                return;
            }
            List<int> blacklistedMonsters = monsterBlacklist.Value.Split(',').Select(int.Parse).ToList();
            List<GameObject> monsters = GameController.Instance.MonsterJournalList.Where((GameObject x) => !blacklistedMonsters.Contains(x.GetComponent<Monster>().ID)).ToList();
            for (int i = 0; i < 3; i++)
            {
                self.PredefinedMonsters.Monster[i] = monsters[UnityEngine.Random.Range(0, monsters.Count)];
            }
            orig(self);
        }
        
        private void GenerateItemsList()
        {
            List<int> blacklistedItems = itemBlacklist.Value.Split(',').Select(int.Parse).ToList();
            possibleItemsList = (from x in GameController.Instance.WorldData.Referenceables
                                 where x?.gameObject?.GetComponent<BaseItem>() != null
                                 select x.gameObject into x
                                 where !blacklistedItems.Contains(x.GetComponent<BaseItem>().ID) && x.GetComponent<KeyItem>() == null
                                 && x.GetComponent<UniqueItem>() == null && x.GetComponent<Egg>() == null
                                 select x).ToList();
        }
        
        private void RemoveHigherLevelEquipment(ref List<GameObject> items)
        {
            int highestLevel = PlayerController.Instance.Monsters.GetHighestLevel();
            for (int i = 1; i <= 5; i++)
            {
                if (highestLevel < levelsPerItemUpgrade.Value*i)
                {
                    items = items.Where((GameObject x) => !x.GetComponent<BaseItem>().GetName().EndsWith($"+{i}")).ToList();
                }
            }
        }

        private BaseItem GetRandomItem(bool isRare = false)
        {
            float num = UnityEngine.Random.value * 100f;
            float accumulatedWeight = 0f;
            if (!isRare)
            {
                foreach (KeyValuePair<RandomizerItemType, float> pair in commonItemTypeWeights)
                {
                    accumulatedWeight += pair.Value;
                    if (accumulatedWeight >= num)
                    {
                        Debug.Log($"Getting common item of type: {pair.Key.ToString()}");
                        return GetRandomItemOfType(pair.Key);
                    }
                }
                Debug.Log($"Common Item loop failed. num:{num} accumulatedWeight: {accumulatedWeight}");
            }
            else
            {
                foreach (KeyValuePair<RandomizerItemType, float> pair in rareItemTypeWeights)
                {
                    accumulatedWeight += pair.Value;
                    if (accumulatedWeight >= num)
                    {
                        Debug.Log($"Getting rare item of type: {pair.Key.ToString()}");
                        return GetRandomItemOfType(pair.Key);
                    }
                }
                Debug.Log($"Rare Item loop failed. num:{num} accumulatedWeight: {accumulatedWeight}");
            }
            Debug.Log("No item found");
            return GetRandomRelic();
        }

        private BaseItem GetRandomItemOfType(RandomizerItemType type)
        {
            if (possibleItemsList == null)
            {
                GenerateItemsList();
            }
            List<GameObject> items = possibleItemsList;
            switch (type)
            {
                case RandomizerItemType.Equipment:
                    RemoveHigherLevelEquipment(ref items);
                    items = items.Where((GameObject x) => x.GetComponent<Equipment>() != null).ToList();
                    items = items.Where((GameObject x) => !x.GetComponent<Equipment>().IsRelic).ToList();
                    break;
                case RandomizerItemType.Relic:
                    Debug.Log("Randomized to relic");
                    return GetRandomRelic();
                case RandomizerItemType.Catalyst:
                    items = items.Where((GameObject x) => x.GetComponent<Catalyst>() != null).ToList();
                    break;
                case RandomizerItemType.CommonConsumable:
                    items = items.Where((GameObject x) => x.GetComponent<CombatConsumable>() != null).ToList();
                    break;
                case RandomizerItemType.RareConsumable:
                    items = items.Where((GameObject x) => rareConsumables.Contains(x.GetComponent<BaseItem>().GetName())).ToList();
                    break;
                case RandomizerItemType.Material:
                    items = items.Where((GameObject x) => x.GetComponent<CraftMaterial>() != null).ToList();
                    break;
                case RandomizerItemType.Food:
                    items = items.Where((GameObject x) => x.GetComponent<Food>() != null).ToList();
                    break;
            }

            BaseItem item = items[rand.Next(0, items.Count)].GetComponent<BaseItem>();
            Debug.Log(item.GetName());
            return item;
        }

        private Equipment GetRandomRelic()
        {
            if (relicsList == null)
            {
                List<int> blacklistedItems = itemBlacklist.Value.Split(',').Select(int.Parse).ToList();
                relicsList = (from x in GameController.Instance.WorldData.Referenceables
                              where x?.gameObject?.GetComponent<Equipment>() != null
                              select x.gameObject into x
                              where !blacklistedItems.Contains(x.GetComponent<Equipment>().ID) && x.GetComponent<Equipment>().IsRelic
                              select x).ToList();
            }
            int highestLevel = PlayerController.Instance.Monsters.GetHighestLevel();
            List<GameObject> relics = relicsList;
            for (int i = 1; i <= 5; i++)
            {
                if (highestLevel < levelsPerItemUpgrade.Value)
                {
                    relics = relics.Where((GameObject x) => !x.GetComponent<BaseItem>().GetName().EndsWith($"+{i}")).ToList();
                }
            }
            return relics[rand.Next(0,relics.Count)].GetComponent<Equipment>();
        }

        private void ProgressManager_ResetRecentlySolvedEncounters(On.ProgressManager.orig_ResetRecentlySolvedEncounters orig, ProgressManager self)
        {
            if (!disableRespawns.Value)
            {
                orig(self);
            }
        }

        void Awake()
        {
            if (disableRespawns.Value)
            {
                ProgressManager.MaxSolvedEncounter = 5000;
                ProgressManager.MaxRecentEncounters = 5000;
            }
        }

        private void SkillMenu_TryToLearnSkill(On.SkillMenu.orig_TryToLearnSkill orig, SkillMenu self)
        {
            if (self.CurrentSelected is SkillTreeIcon)
            {
                SkillTreeIcon skillTreeIcon = (SkillTreeIcon)self.CurrentSelected;
                if (skillTreeIcon.Skill.Skill == null)
                {
                    GameController.Instance.SFX.PlaySFX(GameController.Instance.SFX.SFXMenuCancel);
                    PopupController.Instance.ShowMessage(Utils.LOCA("Can't Learn"), Utils.LOCA("Skill not yet implemented"));
                    return;
                }
                if (skillTreeIcon.Skill.Learned && (skillTreeIcon.Skill.LearnedRecently || freelyRespec.Value))
                {
                    GameController.Instance.SFX.PlaySFX(GameController.Instance.SFX.SFXMenuCancel);
                    if (self.WouldUnlearnLowerTierSkills())
                    {
                        PopupController.Instance.ShowRequest(Utils.LOCA("Unlearn Skill"), string.Format(Utils.LOCA("Unlearn {0}? This will also make your Monster unlearn any subsequent skills."), GameDefines.FormatTextAsInfo(skillTreeIcon.Skill.Skill.GetFullName())), self.UnlearnSkill);
                    }
                    else
                    {
                        self.UnlearnSkill();
                    }
                    return;
                }
                if (skillTreeIcon.Skill.Learned)
                {
                    GameController.Instance.SFX.PlaySFX(GameController.Instance.SFX.SFXMenuCancel);
                    PopupController.Instance.ShowMessage(Utils.LOCA("Can't Unlearn"), Utils.LOCA("Can't unlearn. You can only unlearn recently learned skills."));
                    return;
                }
                if (skillTreeIcon.GetRequiredLevel() > self.monster.Level)
                {
                    GameController.Instance.SFX.PlaySFX(GameController.Instance.SFX.SFXMenuCancel);
                    PopupController.Instance.ShowMessage(Utils.LOCA("Can't Learn"), string.Format(Utils.LOCA("Requires Level {0}"), skillTreeIcon.GetRequiredLevel()));
                    return;
                }
                if (self.monster.SkillManager.SkillPoints == 0)
                {
                    GameController.Instance.SFX.PlaySFX(GameController.Instance.SFX.SFXMenuCancel);
                    PopupController.Instance.ShowMessage(Utils.LOCA("Can't Learn"), Utils.LOCA("No skillpoints left"));
                    return;
                }
                if (!skillTreeIcon.IsLearnable)
                {
                    GameController.Instance.SFX.PlaySFX(GameController.Instance.SFX.SFXMenuCancel);
                    PopupController.Instance.ShowMessage(Utils.LOCA("Can't Learn"), Utils.LOCA("Didn't learn prerequisite skill"));
                    return;
                }
                GameController.Instance.SFX.PlaySFX(GameController.Instance.SFX.SFXMenuConfirm);
                if (ProgressManager.Instance.GetBool("SkillLearnPopup"))
                {
                    self.LearnSkill();
                    return;
                }
                ProgressManager.Instance.SetBool("SkillLearnPopup");
                PopupController.Instance.ShowMessage(Utils.LOCA("Learn Skill"), string.Format(Utils.LOCA("Learned {0}! Note that you can unlearn recently learned skills freely, as long as you didn't complete a Monster encounter or exited the game."), GameDefines.FormatTextAsInfo(skillTreeIcon.Skill.Skill.GetFullName())), self.LearnSkill);
            }
            else if (self.CurrentSelected is UltimateIcon)
            {
                if (self.monster.Level >= GetCustomRequiredLevel(5))
                {
                    GameController.Instance.SFX.PlaySFX(GameController.Instance.SFX.SFXMenuConfirm);
                    self.monster.SkillManager.SetUltimate(((UltimateIcon)self.CurrentSelected).Skill.gameObject);
                    foreach (UltimateIcon ultimate in self.Ultimates)
                    {
                        ultimate.SetSelected(isSelected: false);
                    }
                    ((UltimateIcon)self.CurrentSelected).SetSelected(isSelected: true);
                }
                else
                {
                    GameController.Instance.SFX.PlaySFX(GameController.Instance.SFX.SFXMenuCancel);
                    PopupController.Instance.ShowMessage(Utils.LOCA("Can't Learn"), string.Format(Utils.LOCA("Requires Level {0}"), GetCustomRequiredLevel(5)));
                }
            }
            else
            {
                GameController.Instance.SFX.PlaySFX(GameController.Instance.SFX.SFXMenuCancel);
            }
        }

        private int GetCustomRequiredLevel(int tier)
        {
            if (!earlierSkillTierUnlock.Value)
            {
                return 10;
            }
            if (tier <= 1)
            {
                return 0;
            }
            return skillTierUnlockInterval.Value * (tier - 1);
        }

        private int GetMaxAllowedTierByLevel(int level)
        {
            int interval = earlierSkillTierUnlock.Value ? skillTierUnlockInterval.Value : 10;
            return Math.Min((int)Mathf.Floor(level / interval)+1 , 5);
        }

        private int SkillTreeIcon_GetRequiredLevel(On.SkillTreeIcon.orig_GetRequiredLevel orig, SkillTreeIcon self)
        {
            return GetCustomRequiredLevel(self.SkillTreeView.Tier);
        }

        private void SkillMenu_Open(On.SkillMenu.orig_Open orig, SkillMenu self, Monster monster)
        {
            orig(self, monster);

            for (int i = 0; i < 5; i++)
            {
                if (i == 0)
                {
                    self.LevelCaptions[i].text = Utils.LOCA("Lvl") + "1+";
                }
                else
                {
                    self.LevelCaptions[i].text = Utils.LOCA("Lvl") + (skillTierUnlockInterval.Value * i).ToString() + "+";
                }
            }
        }

        private void SkillManager_LearnActiveFromSavegame(On.SkillManager.orig_LearnActiveFromSavegame orig, SkillManager self, List<BaseAction> list, BaseAction action)
        {
            if (action == null)
            {
                self.SkillPoints++;
                return;
            }
            foreach (GameObject ultimate in self.Ultimates)
            {
                if (ultimate == action.gameObject)
                {
                    list.Add(action);
                    return;
                }
            }
            SkillTree[] skillTrees = self.SkillTrees;
            foreach (SkillTree skillTree in skillTrees)
            {
                for (int j = 0; j < SkillTree.TierCount; j++)
                {
                    foreach (SkillTreeEntry item in skillTree.GetSkillsByTier(j))
                    {
                        if (item.Skill == action && self.monster.Level >= GetCustomRequiredLevel(j))
                        {
                            item.Learned = true;
                            list.Add(action);
                            return;
                        }
                    }
                }
            }
            if (!action.Ultimate)
            {
                self.SkillPoints++;
            }
        }

        private void SkillManager_LearnPassiveFromSavegame(On.SkillManager.orig_LearnPassiveFromSavegame orig, SkillManager self, PassiveSkillEntry passive)
        {
            int num = 0;
            if (passive.OccurenceNr >= 0)
            {
                SkillTree[] skillTrees = self.SkillTrees;
                foreach (SkillTree skillTree in skillTrees)
                {
                    for (int j = 0; j < 3; j++)
                    {
                        foreach (SkillTreeEntry item in skillTree.GetSkillsByTier(j))
                        {
                            if (item.Skill != null && item.Skill.ID == passive.SkillId)
                            {
                                if (num == passive.OccurenceNr)
                                {
                                    item.Learned = true;
                                    self.Passives.Add(GameController.Instance.WorldData.GetReferenceable<PassiveSkill>(passive.SkillId));
                                    return;
                                }
                                num++;
                            }
                        }
                    }
                }
            }
            else if (passive.SkillTreeNr < self.SkillTrees.Length)
            {
                SkillTree skillTree2 = self.SkillTrees[passive.SkillTreeNr];
                for (int k = 0; k < SkillTree.TierCount; k++)
                {
                    foreach (SkillTreeEntry item2 in skillTree2.GetSkillsByTier(k))
                    {
                        if (item2.Skill != null && item2.Skill.ID == passive.SkillId && self.monster.Level >= GetCustomRequiredLevel(k))
                        {
                            if (num == passive.SkillTreeOccurence)
                            {
                                item2.Learned = true;
                                self.Passives.Add(GameController.Instance.WorldData.GetReferenceable<PassiveSkill>(passive.SkillId));
                                return;
                            }
                            num++;
                        }
                    }
                }
            }
            self.SkillPoints++;
        }
    
        private int MonsterManager_GetHighestHatchableLevel(On.MonsterManager.orig_GetHighestHatchableLevel orig, MonsterManager self)
        {
            if (highestLevelEggs.Value)
            {
                return self.GetHighestLevel();
            }
            return orig(self);
        }

        public bool ItemCondition_EvaluateCondition(On.ItemCondition.orig_EvaluateCondition orig, ItemCondition self)
        {
            BaseItem item = self.Item.GetComponent<BaseItem>();

            if (item != null && item.Name == "Raw Hide" && freeWarmUnderwear.Value)
            {
                return true;
            }
            return orig(self);
        }

        public void RemoveItemAction_StartNode(On.RemoveItemAction.orig_StartNode orig, RemoveItemAction self, ScriptImpulse impulse)
        {
            BaseItem item = self.Item.GetComponent<BaseItem>();
            if (item != null && item.Name == "Raw Hide" && freeWarmUnderwear.Value)
            {
                self.Finish();
            }
            else
            {
                orig(self, impulse);
            }
        }

        public void InventoryManager_InitStartSetup(On.InventoryManager.orig_InitStartSetup orig, InventoryManager self)
        {
            switch (startingItemSet.Value)
            {
                case StartingItemSetType.None:
                    GameObject costume = self.StartingItems.Last();
                    self.StartingItems.Clear();
                    self.StartingItems.Add(costume);
                    break;
                case StartingItemSetType.Random:
                    GameObject costume2 = self.StartingItems.Last();
                    self.StartingItems.Clear();
                    for (int i = 0; i < startingItemAmount.Value; i++)
                    {
                        self.AddItem(GetRandomItem());
                    }
                    self.StartingItems.Add(costume2);
                    break;
                case StartingItemSetType.RandomRare:
                    GameObject costume3 = self.StartingItems.Last();
                    self.StartingItems.Clear();
                    for (int i = 0; i < startingItemAmount.Value; i++)
                    {
                        self.AddItem(GetRandomItem(true));
                    }
                    self.StartingItems.Add(costume3);
                    break;
                default:
                    break;
            }
            orig(self);
        }

        public void SkillTreeIcon_SetSkill(On.SkillTreeIcon.orig_SetSkill orig, SkillTreeIcon self, SkillTreeView skillTreeView, SkillTreeEntry skill, int tier, bool hasLowerConnector, bool isLearnable)
        {
            orig(self, skillTreeView, skill, tier, hasLowerConnector, isLearnable);
            if (GetMaxAllowedTierByLevel(skillTreeView.Monster.Level) < tier && hideLockedSkills.Value)
            {
                self.Icon.SetSprite("icon_Question");
            }
        }

        public void SkillMenu_SelectSkill(On.SkillMenu.orig_SelectSkill orig, SkillMenu self, ISelectionViewSelectable skill, bool animate)
        {
            ISelectionViewSelectable currentSelected = self.CurrentSelected;
            self.CurrentSelected = skill;
            self.selectionView.SetTarget(self.CurrentSelected, animate);
            self.selectionView.ResetAnim();
            if (currentSelected != null && currentSelected is SkillTreeIcon)
            {
                ((SkillTreeIcon)currentSelected).UpdateColor();
            }
            if (skill is SkillTreeIcon)
            {
                if (((SkillTreeIcon)skill).GetRequiredLevel() <= ((SkillTreeIcon)skill).SkillTreeView.Monster.Level || !hideLockedSkills.Value)
                {
                    self.Tooltip.Open(((SkillTreeIcon)skill).Skill.Skill, self.monster);
                }
                else
                {
                    self.Tooltip.Close();
                }
            }
            else if (skill is UltimateIcon)
            {
                self.Tooltip.Open(((UltimateIcon)skill).Skill, self.monster);
            }
            else
            {
                self.Tooltip.Open(((BaseSkillIcon)skill).Skill, self.monster);
            }
        }

        //overwriting this function to remove annoying unity log messages
        private Dictionary<string, string> ButtonView_GetSpriteIDMapForGUID(On.ButtonView.orig_GetSpriteIDMapForGUID orig, ButtonView self, Guid controllerGUID)
        {
            if (controllerGUID == ButtonView.s_DualShock4ControllerGUID || controllerGUID == ButtonView.s_DualShock3ControllerGUID || controllerGUID == ButtonView.s_DualShock2ControllerGUID || controllerGUID == ButtonView.s_DualSenseControllerGUID)
            {
                return ButtonView.templateNameToSpriteMap_PlayStation;
            }
            if (controllerGUID == ButtonView.s_SwitchProControllerGUID)
            {
                return ButtonView.templateNameToSpriteMap_Switch;
            }
            return ButtonView.templateNameToSpriteMap_Xbox;
        }
    
    
    }
}

