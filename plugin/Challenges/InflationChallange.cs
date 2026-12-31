using System.Collections.Generic;
using BepInEx;
using DiskCardGame;
using InscryptionAPI.Ascension;
using InscryptionAPI.Saves;

namespace CustomDifficulty.Challenges {
    public static class CostInflationChallenge {
        internal static AscensionChallenge ID;
        internal static void Add() {
            ID = ChallengeManager.Add(pluginGuid: "N0:1DEA",
                title: "Cost Inflation",
                description: "Makes every card in deck more expensive after winning boss fights",
                pointValue: 20,
                iconTexture: Plugin.LoadTex($"{nameof(CustomDifficulty)}.Resources.CostInflation_Icon.png"),
                activatedTexture: Plugin.LoadTex(
                    $"{nameof(CustomDifficulty)}.Resources.CostInflation_SelectedIcon.png")
            ).Challenge.challengeType;
        }
        
        public const string ModID = "+ic.ch";

        internal static void RaiseCardsCost(TurnManager turnManager) {
            if (!AscensionSaveData.Data.ChallengeIsActive(Challenge.CostInflation) || !(turnManager.opponent is Part1BossOpponent) || !turnManager.PlayerWon) 
                return;
            Plugin.Log.LogWarning($"[{nameof(RaiseCardsCost)}] Updating cards...");
            
            int seed = SaveManager.SaveFile.GetCurrentRandomSeed();
            List<CardInfo> deck = SaveManager.SaveFile.CurrentDeck.Cards;
            foreach (CardInfo card in deck) {
                Plugin.Log.LogWarning($"[PROCESS] Card: \"{card.name}\"; Seed: {seed}");
                CardModificationInfo costMod = card.Mods.Find(m => m.singletonId != null && m.singletonId == ModID);
                if (costMod == null) {
                    costMod = new CardModificationInfo { singletonId = ModID };
                    card.Mods.Add(costMod);
                }
                int costRevision = 0; // Value that reflects the sum of the cost types

                if (card.BloodCost != 0) costRevision += 1;
                if (card.BonesCost != 0) costRevision += 3;
                if (card.EnergyCost != 0) costRevision += 5;
                Plugin.Log.LogWarning($"[PROCESS] CostRevision: \"{costRevision}\"");

                if (costRevision == 0 || costRevision == 9) { // Card is free or have all 3 cost types 
                    switch (SeededRandom.Range(0, 2, seed++)) {
                        case 0:
                            goto _lb1;
                        case 1:
                            goto _lb2;
                        case 2:
                            goto _lb3;
                    }
                }
                if (costRevision % 2 != 0) { // Card have only 1 cost type
                    if (costRevision == 1) goto _lb1;
                    if (costRevision == 3) goto _lb2;
                    if (costRevision == 5) goto _lb3;
                }
                else { // Card have 2 cost types 4 6 8
                    bool flag = SeededRandom.Bool(seed++);
                    switch (costRevision) {
                        case 4:
                            if (flag) goto _lb1;
                            else goto _lb2;
                        case 6:
                            if (flag) goto _lb1;
                            else goto _lb3;
                        case 8:
                            if (flag) goto _lb2;
                            else goto _lb3;
                    }
                }
                Plugin.Log.LogError($"[{nameof(RaiseCardsCost)}] UNEXPECTED VALUE: {costRevision}");
            _lb1:
                costMod.bloodCostAdjustment++;
                Plugin.Log.LogWarning($"[PROCESS] Blood Increased");
                continue;
            _lb2:
                costMod.bonesCostAdjustment++;
                Plugin.Log.LogWarning($"[PROCESS] Bones Increased");
                continue;
            _lb3:
                costMod.energyCostAdjustment++;
                Plugin.Log.LogWarning($"[PROCESS] Energy Increased");
            }
            Plugin.Log.LogWarning($"[{nameof(RaiseCardsCost)}] Update completed!");
            ModdedSaveManager.RunState.SetValue(PluginInfo.PLUGIN_GUID, $"{nameof(Challenge.CostInflation)}.NeedShowActivation", true);
        }

        internal static void TryShowActivation(CardInfo info = null) {
            if (!AscensionSaveData.Data.ChallengeIsActive(ID) || 
                !ModdedSaveManager.RunState.GetValueAsBoolean(PluginInfo.PLUGIN_GUID, $"{nameof(Challenge.CostInflation)}.NeedShowActivation"))
                return;
            if (info != null && !info.Mods.Exists(m => m.singletonId != null && m.singletonId == ModID)) 
                return;
            
            ChallengeActivationUI.Instance.ShowActivation(ID);
            ModdedSaveManager.RunState.SetValue(PluginInfo.PLUGIN_GUID, $"{nameof(Challenge.CostInflation)}.NeedShowActivation", false);
        }
    }
}