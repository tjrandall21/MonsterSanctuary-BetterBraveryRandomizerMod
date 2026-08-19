# BetterRandomizerMod

A better randomizer mod for monster sanctuary. 
This mod combines the functionality of other randomizer mods while fixing issues they had and adding new features on top.

In addition to randomizer features, I've included some QoL and other features aimed at improving the experience for randomized challenge runs. 

All features can be toggled from the in game settings menu, so you can easily disable any you don't want.

If you don't get an option to enable randomizer mode when creating a new save, enable "Advanced Game Modes" in the gameplay settings and try again.

## Installation
 
 - Download [BepInEx 5](https://modworkshop.net/mod/30598) and place the contents of the .zip file directly into the same folder as your Monster Sanctuary.exe

 - Open the BepInEx folder you just placed in your Monster Sanctuary folder, then open the plugins folder, this is where mod files will be placed.

 - Download the [Mods Menu](https://modworkshop.net/mod/38411?tab=downloads). Unzip it and place the .dll file in your Monster Sanctuary/BepInEx/plugins folder.

 - Place this mod's .dll file in the Monster Sanctuary/BepInEx/plugins folder. 

## Randomizer Features

#### Skill Tree Randomizer

Based on the Randomizer Extended mod by Evaisa, this option randomizes the skill trees of every monster in the game, and fixes the original mod's issue of skills re-randomizing when you reload your save, as well as some other issues it had.

#### Enemy Skills Overhaul

This feature overhauls the way enemy passive skills are chosen. Enemy monsters will randomly be given passives from their skill tree for each encounter, the number of passives they receive depends on their level and your difficulty setting.
This should make for a better difficulty curve compared to vanilla, where enemies only received passives in two big chunks at level 1 and 20.
Can be used with the skill tree randomizer or vanilla skill trees.

#### Randomize Chests & Battle Rewards

Chests and Encounters now give random loot. To avoid certain item types appearing too often, the randomizer first picks a category (equipment, food, material, etc) and then an item within that category. Upgraded levels of equipment are excluded from the randomizer until certain level thresholds to avoid trivializing the early game.

#### Randomize Encounters

Replaces every encounter with a team of 3 fully random monsters, this means instead of every blob in the base game getting replaced by the same monster, they are now all replaced by different monsters. 
I recommend disabling this setting if you are not playing on bravery mode, as you will get an overwhelming amount of eggs early on and it will break progression.

#### Randomize Starting Items

Can randomize or remove the default set of starting items. Has 4 different options.

 - Default (Same as vanilla): 5 Small Potions and 2 Phoenix Tears.
 - None: No starting items
 - Random: Randomly selected items, you choose the amount (default 5).
 - RandomRare: Same as Random, but with a higher chance of being equipment or rare consumables like shift stones or skill potions.

#### Replace Familiar

Replaces your starting familiar with a completely random monster. Because this works by putting your familiar into a "dead" state, it doesn't do anything unless both permadeath and bravery mode are selected.

## Other Features

#### Start on Master Difficulty

Makes new saves default to master difficulty. This is good for master permadeath challenge runs where you may be resetting often and can easily forget to set the difficulty.
Disabled by default.

#### Extra Difficulty Modes

Adds three optional levels of increased difficulty (Brutal, Deadly, Masochist).
**Using any of these modes will make the game extremely difficult, only use them if you are prepared to retry fights many times or reset repeatedly on permadeath.**

Grants enemies extra passives from their skill tree, stacking with whatever passives they would learn normally.
 - Brutal: Enemy monsters learn all passives from the first two tiers of their skill tree.
 - Deadly: Enemy monsters learn all passives from the first three tiers of their skill tree.
 - Masochist: Enemy monsters learn all passives from their entire skill tree.

Has an option to exclude keeper battles from the added difficulty effects as they are already brutal enough on permadeath runs.

#### Disable Respawns

Prevents encounters from respawning. This is intended to prevent grinding in challenge runs. Re-enabling respawns on a save that previously had them disabled using this setting may cause problems.
Disabled by default.

#### Freely Respec

Allows you to freely respec all skills as if they were just learned. This is especially useful when paired with the skill tree randomizer as many monsters may spawn with their starting points in skills that aren't useful for them.

#### Fast Travel with Crystal Shards

Changes the behaviour of crystal shards to open the fast travel menu instead of teleporting you to the keeper sanctuary.

#### Infinite Crystal Shards

Gives you a crystal shard every time you open your inventory and don't have any. 

#### Exp Share

Monsters not in your party will still gain experience. This reduces the need for grinding and makes it easier to fill in your team after losing monsters in permadeath mode.

#### Earlier Skill Unlocks 

Speeds up the skill progression slightly by unlocking new skill tiers every 8 levels instead of 10.

#### Hatch Eggs at Highest Level

Eggs now hatch at the same level as your highest monster, instead of slightly behind.

#### Free Warm Underwear

No longer requires raw hide to get the warm underwear from the clothes maker. Useful to prevent situations where you can't progress due to getting unlucky with raw hide drops from the randomizer.


### Credits

##### Huge thanks to these mod creators, learning from their work is what allowed me to create this mod.

Evaisa - Randomizer Extended Mod https://github.com/EvaisaGiac/MonsterSanctuaryRandomizer

Eradev - Random Randomizer Mod https://github.com/Eradev/MonsterSanctuaryMods

Wulfbanes - Hatch Max Level Eggs Mod https://github.com/Wulfbanes/MonsterSanctuaryMods

Karyoplasma - Exp Share Mod https://github.com/Karyoplasma/MonsterSanctuaryExpShare/


