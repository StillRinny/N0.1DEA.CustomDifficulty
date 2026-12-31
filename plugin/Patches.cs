using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using CustomDifficulty.Challenges;
using DiskCardGame;
using HarmonyLib;

using DiffConfig = CustomDifficulty.Config;

namespace CustomDifficulty
{
    [HarmonyPatch]
    public class Patches
    {
        [HarmonyPatch(typeof(GameFlowManager), "Start")]
        [HarmonyPrefix]
        private static void StartPrefix() {
            if (!SaveFile.IsAscension) return;
            if (AscensionSaveData.Data.ChallengeIsActive(Challenge.AnnoyingDifficulty)) {
                DiffConfig.CurrentDifficulty = DiffConfig.Difficulty.Annoying;
                Plugin.CurrentChallenge = Challenge.AnnoyingDifficulty;
            }
            else if (AscensionSaveData.Data.ChallengeIsActive(Challenge.RandomDifficulty)) {
                DiffConfig.CurrentDifficulty = DiffConfig.Difficulty.Random;
                Plugin.CurrentChallenge = Challenge.RandomDifficulty;
            }
            else {
                Plugin.CurrentChallenge = AscensionChallenge.None;
                DiffConfig.RefreshDifficulty();
            }
        }
        
        [HarmonyPatch(typeof(EncounterBuilder), "BuildOpponentTurnPlan")]
        [HarmonyPrefix]
        public static void BuildOpponentTurnPlanPrefix(ref int difficulty) {
            difficulty = DiffConfig.ChangeDifficulty(difficulty);
        }
        
        [HarmonyPatch(typeof(EncounterBuilder), "BuildOpponentTotem")]
        [HarmonyPrefix]
        public static void BuildOpponentTotemPrefix(ref int difficulty) {
            difficulty = DiffConfig.ChangeDifficulty(difficulty);
        }
        
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(Opponent), "SpawnOpponent")]
        public static IEnumerable<CodeInstruction> Opponent_SpawnOpponent(IEnumerable<CodeInstruction> instructions) {
            List<CodeInstruction> codeInstructions = new List<CodeInstruction>(instructions);
            //for(int i = 0; i < 170; i++) Plugin.Log.LogError($"[{i}] " + codeInstructions[i]); // Extractor
            /*/
                [164] ldloc.2 NULL
                [165] ldarg.0 NULL
                [166] callvirt int DiskCardGame.EncounterData::get_Difficulty()
                [<+] call int CustomDifficulty.Plugin::ChangeDifficulty(int value)
                [167] callvirt void DiskCardGame.Opponent::set_Difficulty(int value)
            /*/
            int index = 166;
            _lb:
            if (codeInstructions[index].opcode == OpCodes.Callvirt &&
                    codeInstructions[index + 1].opcode == OpCodes.Callvirt &&
                        codeInstructions[index + 1].operand.ToString() == "Void set_Difficulty(Int32)") {
                MethodInfo method = AccessTools.Method(typeof(DiffConfig), nameof(DiffConfig.ChangeDifficulty), new [] {
                    typeof (int)
                });
                codeInstructions.Insert(index + 1, new CodeInstruction(OpCodes.Call, method));
            }
            else {
                index++;
                goto _lb;
            }
            return codeInstructions;
        }

        /*/
         *  Show Challenges Activation on Battle start
        /*/
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(TurnManager), "SetupPhase", MethodType.Enumerator)]
        public static IEnumerable<CodeInstruction> TurnManager_SetupPhase(IEnumerable<CodeInstruction> instructions) {
            if (!DiffConfig.ShouldAddChallenges) return instructions;
            List<CodeInstruction> codeInstructions = new List<CodeInstruction>(instructions);
            //for(int i = 0; i < 220; i++) Plugin.Log.LogError($"[{i}] " + codeInstructions[i]); // Extractor
            /*/ After: turnManager.StartCoroutine(Singleton<ResourcesManager>.Instance.Setup());
                [101] ldc.i4.m1 NULL
                [102] stfld
                [<+] call void CustomDifficulty.AnnoyingDifficultyChallenge::ShowActivationIcon()
                [103] ldarg.0 NULL
                [104] ldc.i4.4 NULL
            /*/
            int index = 102;
            _lb:
            if (codeInstructions[index].opcode == OpCodes.Stfld &&
                    codeInstructions[index].operand.ToString() == "System.Int32 <>1__state" &&
                        codeInstructions[index + 1].opcode == OpCodes.Ldarg_0) {
                MethodInfo method = AccessTools.Method(typeof(Plugin), nameof(Plugin.ShowChallengeActivation));
                codeInstructions.Insert(index + 1, new CodeInstruction(OpCodes.Call, method));
            }
            else {
                index++;
                goto _lb;
            }

            /*/ Before: if (turnManager.opponent.QueueFirstCardBeforePlayer)
                [202] ldarg.0 NULL [Label11]
                [203] ldc.i4.m1 NULL
                [204] stfld int DiskCardGame.TurnManager+<SetupPhase>d__79::<>1__state
                [<+] call void CustomDifficulty.AnnoyingDifficultyChallenge::ShowActivationIcon()
                [205] ldloc.1 NULL
            /*/
            /*index = 204;
            _lb1:
            if (codeInstructions[index].opcode == OpCodes.Stfld &&
                    codeInstructions[index].operand.ToString() == "System.Int32 <>1__state" &&
                        codeInstructions[index + 1].opcode == OpCodes.Ldloc_1) {
                MethodInfo method = AccessTools.Method(typeof(Plugin), nameof(Plugin.ShowChallengeActivation));
                codeInstructions.Insert(index + 1, new CodeInstruction(OpCodes.Call, method));
            }
            else {
                index++;
                goto _lb1;
            }*/
            return codeInstructions;
        }
        
        [HarmonyPatch(typeof(TurnManager), "StartGame", typeof(CardBattleNodeData))]
        [HarmonyPrefix]
        public static void StartGamePrefix() {
            DiffConfig.RandomizeDifficulty();
        }
        
        /*/
         * Make player's deck cards more expensive after boss fight battle
        /*/
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(TurnManager), "CleanupPhase", MethodType.Enumerator)]
        public static IEnumerable<CodeInstruction> TurnManager_CleanupPhase(IEnumerable<CodeInstruction> instructions) {
            List<CodeInstruction> codeInstructions = new List<CodeInstruction>(instructions);
            //for(int i = 215; i < 230; i++) Plugin.Log.LogError($"[{i}] " + codeInstructions[i]); // Extractor
            /*/
                [219] ldloc.1 NULL [Label23, Label24]
                [<++] call static void CustomDifficulty.CostInflationChallenge::RaiseCardsCost()
                [<++] ldloc.1
                [220] ldfld DiskCardGame.Opponent DiskCardGame.TurnManager::opponent
                [221] callvirt UnityEngine.GameObject UnityEngine.Component::get_gameObject()
                [222] call static void UnityEngine.Object::Destroy(UnityEngine.Object obj)
                [223] call static DiskCardGame.GameFlowManager Singleton<DiskCardGame.GameFlowManager>::get_Instance()
            /*/
            int index = 217;
            _lb:
            if (codeInstructions[index].opcode == OpCodes.Ldloc_1 &&
                    codeInstructions[index + 2].opcode == OpCodes.Callvirt && 
                    codeInstructions[index + 2].operand.ToString() == "UnityEngine.GameObject get_gameObject()" &&
                    codeInstructions[index + 2].operand.ToString() == "UnityEngine.GameObject get_gameObject()" &&
                        codeInstructions[index + 3].opcode == OpCodes.Call &&
                        codeInstructions[index + 3].operand.ToString() == "Void Destroy(UnityEngine.Object)") {
                MethodInfo method = AccessTools.Method(typeof(CostInflationChallenge), nameof(CostInflationChallenge.RaiseCardsCost), new [] {
                    typeof (TurnManager)
                });
                codeInstructions.Insert(index + 1, new CodeInstruction(OpCodes.Ldloc_1));
                codeInstructions.Insert(index + 1, new CodeInstruction(OpCodes.Call, method));
            }
            else {
                index++;
                goto _lb;
            }
            return codeInstructions;
        }
        
        /*/
         *  Show Activation on Preview after bossfight 
        /*/
        [HarmonyPatch(typeof(DeckReviewSequencer), "OnEnterDeckView")]
        [HarmonyPostfix]
        public static void OnEnterDeckViewPatch() {
            CostInflationChallenge.TryShowActivation();
        }
            
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(CardDrawPiles3D), "DrawOpeningHand", MethodType.Enumerator)]
        public static IEnumerable<CodeInstruction> CardDrawPiles3D_DrawOpeningHand(IEnumerable<CodeInstruction> instructions) {
            List<CodeInstruction> codeInstructions = new List<CodeInstruction>(instructions);
            //for(int i = 77; i < 88; i++) Plugin.Log.LogError($"[{i}] " + codeInstructions[i]); // Extractor
            /*/
                [79] ldloc.s 5 (DiskCardGame.CardInfo)
                [80] callvirt bool DiskCardGame.Deck::HasCard(DiskCardGame.CardInfo card)
                [81] brfalse Label9
                [<+] ldloc.s 5 (DiskCardGame.CardInfo)
                [<+] call static void CustomDifficulty.CostInflationChallenge::TryShowActivation(DiskCardGame.CardInfo card)
                [82] ldloc.2 NULL
                [83] ldfld DiskCardGame.CardPile DiskCardGame.CardDrawPiles3D::pile
                [84] callvirt void DiskCardGame.CardPile::Draw()
            /*/
            object operand;
            int index = 77;
            _lb:
            if (codeInstructions[index].opcode == OpCodes.Ldloc_S &&
                    codeInstructions[index + 2].opcode == OpCodes.Brfalse &&
                        codeInstructions[index + 3].opcode == OpCodes.Ldloc_2) {
                operand = codeInstructions[index].operand;
                MethodInfo method = AccessTools.Method(typeof(CostInflationChallenge), nameof(CostInflationChallenge.TryShowActivation), new [] {
                    typeof (CardInfo)
                });
                codeInstructions.Insert(index + 3, new CodeInstruction(OpCodes.Call, method));
                codeInstructions.Insert(index + 3, new CodeInstruction(OpCodes.Ldloc_S, operand));
            }
            else {
                index++;
                goto _lb;
            }
            return codeInstructions;
        }
        
        /*/
         *  Merging "Grizzly Bosses" Show Activation with Annoying Challenge Icon
        /*/
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(Part1BossOpponent), "GrizzlyGlitchSequence", MethodType.Enumerator)]
        public static IEnumerable<CodeInstruction> Part1BossOpponent_GrizzlyGlitchSequence(IEnumerable<CodeInstruction> instructions) {
            List<CodeInstruction> codeInstructions = new List<CodeInstruction>(instructions);
            //for(int i = 8; i < 30; i++) Plugin.Log.LogError($"[{i}] " + codeInstructions[i]); // Extractor
            /*/
                [13] ldc.i4.s 13
                [<+] call static int CustomDifficulty.Plugin.TryChangeChallengeIcon(int)
                [14] call static void DiskCardGame.ChallengeActivationUI::TryShowActivation(DiskCardGame.AscensionChallenge challenge)
            /*/
            int index = 13;
            _lb: 
            if (codeInstructions[index].opcode == OpCodes.Ldc_I4_S &&
                      codeInstructions[index + 1].opcode == OpCodes.Call &&
                            codeInstructions[index + 1].operand.ToString() == "Void TryShowActivation(DiskCardGame.AscensionChallenge)") {
                MethodInfo method = AccessTools.Method(typeof(Plugin), nameof(Plugin.TryChangeChallengeIcon), new [] {
                    typeof (int)
                });
                codeInstructions.Insert(index + 1, new CodeInstruction(OpCodes.Call, method));
            }
            else {
                index++;
                goto _lb;
            }
            return codeInstructions;
        }
        
        /*/
         *  Replacing "Grizzly Bosses" Grizzlies with Urayuli
        /*/
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(Tutorial4BattleSequencer), "BearGlitchSequence", MethodType.Enumerator)]
        public static IEnumerable<CodeInstruction> Tutorial4BattleSequencer_BearGlitchSequence(IEnumerable<CodeInstruction> instructions) {
            List<CodeInstruction> codeInstructions = new List<CodeInstruction>(instructions);
            //for(int i = 8; i < codeInstructions.Count(); i++) Plugin.Log.LogError($"[{i}] " + codeInstructions[i]); // Extractor
            /*/
                [137] callvirt string UnityEngine.Object::get_name()
                [138] ldstr "Grizzly"
                [<+] call static string CustomDifficulty.Plugin.TryChangeGrizzly(string)
                [139] call static bool string::op_Equality(string a, string b)
            /*/
            int index = 134;
            _lb1: 
            if (codeInstructions[index].opcode == OpCodes.Call &&
                    codeInstructions[index].operand.ToString() == "Boolean op_Equality(System.String, System.String)") {
                MethodInfo method = AccessTools.Method(typeof(Plugin), nameof(Plugin.TryChangeGrizzly), new [] {
                    typeof (string)
                });
                codeInstructions.Insert(index, new CodeInstruction(OpCodes.Call, method));
            }
            else {
                index++;
                goto _lb1;
            }
            
            /*/
                [11] ldarg.0
                [12] ldstr "Grizzly"
                [<+] call static string CustomDifficulty.Plugin.TryChangeGrizzly(string)
                [13] call static DiskCardGame.CardInfo DiskCardGame.CardLoader::GetCardByName(string name)
            /*/
            index = 10;
            _lb2: 
            if (codeInstructions[index].opcode == OpCodes.Call &&
                    codeInstructions[index].operand.ToString() == "DiskCardGame.CardInfo GetCardByName(System.String)") {
                MethodInfo method = AccessTools.Method(typeof(Plugin), nameof(Plugin.TryChangeGrizzly), new [] {
                    typeof (string)
                });
                codeInstructions.Insert(index, new CodeInstruction(OpCodes.Call, method));
            }
            else {
                index++;
                goto _lb2;
            }
            return codeInstructions;
        }
        
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(EncounterBuilder), "BuildOpponentTurnPlan")]
        public static IEnumerable<CodeInstruction> EncounterBuilder_BuildOpponentTurnPlan(IEnumerable<CodeInstruction> instructions) {
            List<CodeInstruction> codeInstructions = new List<CodeInstruction>(instructions);
            //for(int i = 30; i < codeInstructions.Count; i++) Plugin.Log.LogError($"[{i}] " + codeInstructions[i]); // Extractor
            /*/
                [52] ldloc.1
                [53] dup
                [54] ldc.i4.1
                [55] add
                [56] stloc.1
                [57] call static float DiskCardGame.SeededRandom::Value(int seed)
                [58] ldloc.s 5 (DiskCardGame.EncounterBlueprintData+CardBlueprint)
                [59] ldfld int DiskCardGame.EncounterBlueprintData+CardBlueprint::randomReplaceChance
                [60] conv.r4
                [61] ldc.r4 0,01
                [62] mul
                    [x>] [63] bge.un Label9
                    [<+] clt
                    [<+] ldloc.1
                    [<+] ldloc.s 5
                    [<+] call static string CustomDifficulty.Plugin.TryMakeRandomReplacement(int seed, DiskCardGame.EncounterBlueprintData.CardBlueprint cardBlueprint)
                    [<+] brfalse_s
            /*/
            int index = 55;
            _lb: 
            if (codeInstructions[index].opcode == OpCodes.Conv_R4 &&
                    codeInstructions[index + 1].opcode == OpCodes.Ldc_R4 &&
                            codeInstructions[index + 2].opcode == OpCodes.Mul) {
                var brLabel = codeInstructions[index + 3].operand;
                var ldlocOperand = codeInstructions[index - 2].operand;
                MethodInfo method = AccessTools.Method(typeof(Plugin), nameof(Plugin.TryMakeRandomReplacement));
                
                codeInstructions.RemoveAt(index + 3);
                codeInstructions.Insert(index + 3, new CodeInstruction(OpCodes.Clt)); // cgt
                codeInstructions.Insert(index + 4, new CodeInstruction(OpCodes.Ldloc_1)); // seed
                codeInstructions.Insert(index + 5, new CodeInstruction(OpCodes.Ldloc_S, ldlocOperand)); // cardBlueprint
                codeInstructions.Insert(index + 6, new CodeInstruction(OpCodes.Call, method));
                codeInstructions.Insert(index + 7, new CodeInstruction(OpCodes.Brfalse_S, brLabel));
            }
            else {
                index++;
                goto _lb;
            }
            return codeInstructions;
        }
        // Test version of RandomReplacement patch 
        /*[HarmonyTranspiler]
        [HarmonyPatch(typeof(EncounterBuilder), "BuildOpponentTurnPlan")]
        public static IEnumerable<CodeInstruction> EncounterBuilder_BuildOpponentTurnPlan(IEnumerable<CodeInstruction> instructions)
        {
            if (!DiffConfig.ShouldPatchChallenges) return instructions;
            List<CodeInstruction> codeInstructions = new List<CodeInstruction>(instructions);
            //for(int i = 30; i < codeInstructions.Count; i++) Plugin.Log.LogError($"[{i}] " + codeInstructions[i]); // Extractor
            //
                Before: if (cardInfo != null && SeededRandom.Value(currentRandomSeed++) < cardBlueprint.randomReplaceChance * 0.009999999776482582)
                After:  if (cardInfo != null && SeededRandom.Range(0, 100, currentRandomSeed++) < cardBlueprint.randomReplaceChance)
            //
            //
                [52] ldloc.1
                [53] dup
                [54] ldc.i4.1
                [55] add
                [56] stloc.1
                    [x>] [57] call static float DiskCardGame.SeededRandom::Value(int seed)
                    [<+] ldc.i4.0
                    [<+] ldc.i4.S 100
                    [<+] ldloc.1
                    [<+] call static int DiskCardGame.SeededRandom::Range(int num1, int num2, int seed)
                [58] ldloc.s 5 (DiskCardGame.EncounterBlueprintData+CardBlueprint)
                [59] ldfld int DiskCardGame.EncounterBlueprintData+CardBlueprint::randomReplaceChance
                    [x>] [60] conv.r4
                    [x>] [61] ldc.r4 0,01
                    [x>] [62] mul
                    [x>] [63] bge.un Label9
                    [<+] clt
                    [<+] brfalse_s
            //
            int index = 50;
            _lb: 
            if (codeInstructions[index].opcode == OpCodes.Ldloc_1 &&
                    codeInstructions[index + 1].opcode == OpCodes.Dup &&
                        codeInstructions[index + 2].opcode == OpCodes.Ldc_I4_1 &&
                            codeInstructions[index + 3].opcode == OpCodes.Add) {
                var brLabel = codeInstructions[index + 11].operand;
                MethodInfo method = AccessTools.Method(typeof(SeededRandom), nameof(SeededRandom.Range), new [] {
                    typeof (int), typeof (int), typeof (int)
                });
                codeInstructions.RemoveAt(index + 5);
                codeInstructions.RemoveRange(index + 8, 4);
                codeInstructions.Insert(index + 5, new CodeInstruction(OpCodes.Ldc_I4_0));
                codeInstructions.Insert(index + 6, new CodeInstruction(OpCodes.Ldc_I4_S, 100));
                codeInstructions.Insert(index + 7, new CodeInstruction(OpCodes.Ldloc_1));
                codeInstructions.Insert(index + 8, new CodeInstruction(OpCodes.Call, method));
                codeInstructions.Insert(index + 11, new CodeInstruction(OpCodes.Clt)); // cgt
                codeInstructions.Insert(index + 12, new CodeInstruction(OpCodes.Brfalse_S, brLabel));
            }
            else {
                index++;
                goto _lb;
            }
            for(int i = 30; i < codeInstructions.Count; i++) Plugin.Log.LogError($"[{i}] " + codeInstructions[i]); // Extractor
            return codeInstructions;
        }*/

        /*/
         * Random card replacement. todo: WHAT IS IT, AND HOW IT WORKS? I'VE FORGOT "/
        /*/
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(Opponent), "QueueNewCards", MethodType.Enumerator)]
        public static IEnumerable<CodeInstruction> Opponent_QueueNewCards(IEnumerable<CodeInstruction> instructions) {
            if (!DiffConfig.ShouldPatchChallenges) return instructions;
            List<CodeInstruction> codeInstructions = new List<CodeInstruction>(instructions);
            //for(int i = 30; i < codeInstructions.Count; i++) Plugin.Log.LogError($"[{i}] " + codeInstructions[i]); // Extractor
            int copyIndex;
            int index = 67;
            _lb1: 
            if (codeInstructions[index].opcode == OpCodes.Ldfld &&
                codeInstructions[index].operand.ToString() == "System.Collections.Generic.List`1[DiskCardGame.CardInfo] <turnCards>5__2" &&
                    codeInstructions[index + 2].opcode == OpCodes.Ldfld &&
                    codeInstructions[index + 2].operand.ToString() == "System.Int32 <i>5__4" &&
                        codeInstructions[index + 3].opcode == OpCodes.Callvirt &&
                        codeInstructions[index + 3].operand.ToString() == "DiskCardGame.CardInfo get_Item(Int32)") {
                copyIndex = index;
            }
            else {
                index++;
                goto _lb1;
            }
            
            /*/
                [70] ldarg.0
                [71] ldloc.1
                [72] ldarg.0
                [73] ldfld System.Collections.Generic.List<DiskCardGame.CardInfo> DiskCardGame.Opponent+<QueueNewCards>d__74::<turnCards>5__2
                [74] ldarg.0
                [75] ldfld int DiskCardGame.Opponent+<QueueNewCards>d__74::<i>5__4
                [76] callvirt virtual DiskCardGame.CardInfo System.Collections.Generic.List<DiskCardGame.CardInfo>::get_Item(int index)
                ...
                [96] stfld int DiskCardGame.Opponent+<QueueNewCards>d__74::<>1__state
                    [<+] ldarg.0
                    [<+] ldloc.1
                    [<+] call instance int32 DiskCardGame.Opponent::get_NumTurnsTaken()
                        [<?] ldarg.0
                        [<?] ldloc.1
                    [<+] ldarg.0
                    [<+] [73] ldfld System.Collections.Generic.List<DiskCardGame.CardInfo> DiskCardGame.Opponent+<QueueNewCards>d__74::<turnCards>5__2
                    [<+] ldarg.0
                    [<+] [75] ldfld int DiskCardGame.Opponent+<QueueNewCards>d__74::<i>5__4
                    [<+] [76] callvirt virtual DiskCardGame.CardInfo System.Collections.Generic.List<DiskCardGame.CardInfo>::get_Item(int index)
                        [<?] ldarg.0
                    [<+] ldloc.1
                    [<+] call instance DiskCardGame.EncounterBlueprintData DiskCardGame.Opponent::get_Blueprint()
                    [<+] call static void CustomDifficulty.Plugin::ShowActivationIfRandomReplacement(int turnsTaken, DiskCardGame.CardInfo queuedCard, DiskCardGame.EncounterBlueprintData blueprint)
                [97] ldc.i4.1
                [98] stloc.3
            /*/
            index = 93;
            _lb2: 
            if (codeInstructions[index - 1].opcode == OpCodes.Stfld &&
                    codeInstructions[index].opcode == OpCodes.Ldc_I4_1 &&
                            codeInstructions[index + 1].opcode == OpCodes.Stloc_3) {
                MethodInfo getNumTurnsTaken = AccessTools.PropertyGetter(typeof(Opponent), "NumTurnsTaken");
                MethodInfo getBlueprint = AccessTools.PropertyGetter(typeof(Opponent), "Blueprint");
                MethodInfo method = AccessTools.Method(typeof(Plugin), nameof(Plugin.ShowActivationIfRandomReplacement));
                
                codeInstructions.Insert(index, new CodeInstruction(OpCodes.Ldarg_0)); // this
                codeInstructions.Insert(index + 1, new CodeInstruction(OpCodes.Ldloc_1)); // opponent
                codeInstructions.Insert(index + 2, new CodeInstruction(OpCodes.Call, getNumTurnsTaken));
                //codeInstructions.Insert(index + 3, new CodeInstruction(OpCodes.Ldarg_0)); // this
                //codeInstructions.Insert(index + 4, new CodeInstruction(OpCodes.Ldloc_1)); // opponent
                codeInstructions.Insert(index + 3, new CodeInstruction(OpCodes.Ldarg_0)); // this
                codeInstructions.Insert(index + 4, new CodeInstruction(OpCodes.Ldfld, codeInstructions[copyIndex].operand));
                codeInstructions.Insert(index + 5, new CodeInstruction(OpCodes.Ldarg_0)); // this
                codeInstructions.Insert(index + 6, new CodeInstruction(OpCodes.Ldfld, codeInstructions[copyIndex + 2].operand));
                codeInstructions.Insert(index + 7, new CodeInstruction(OpCodes.Callvirt, codeInstructions[copyIndex + 3].operand));
                //codeInstructions.Insert(index + 10, new CodeInstruction(OpCodes.Ldarg_0)); // this
                codeInstructions.Insert(index + 8, new CodeInstruction(OpCodes.Ldloc_1)); // opponent
                codeInstructions.Insert(index + 9, new CodeInstruction(OpCodes.Call, getBlueprint));
                codeInstructions.Insert(index + 10, new CodeInstruction(OpCodes.Call, method));
            }
            else {
                index++;
                goto _lb2;
            }
            //for(int i = 30; i < codeInstructions.Count; i++) Plugin.Log.LogError($"[{i}] " + codeInstructions[i]); // Extractor
            return codeInstructions;
        }

        /*[HarmonyTranspiler]
        [HarmonyPatch(typeof(EncounterBuilder), "Build")]
        public static IEnumerable<CodeInstruction> EncounterBuilder_Build(IEnumerable<CodeInstruction> instructions) {
            List<CodeInstruction> codeInstructions = new List<CodeInstruction>(instructions);
            //for(int i = 0; i < 100; i++) Plugin.Log.LogError($"[{i}] " + codeInstructions[i]); // Extractor
            /*/
                //Old: int difficulty = nodeData.difficulty + RunState.Run.DifficultyModifier;
                //New: int difficulty = Plugin.ChangeDifficulty(nodeData.difficulty + RunState.Run.DifficultyModifier);
            /*/
            /*/ //Opcodes
                //[33] ldfld int DiskCardGame.CardBattleNodeData::difficulty
                //[34] call static DiskCardGame.RunState DiskCardGame.RunState::get_Run()
                //[35] callvirt int DiskCardGame.RunState::get_DifficultyModifier()
                //[36] add NULL
                //[<+] call int CustomDifficulty.Plugin::ChangeDifficulty(int value)
            /*/
            int index = 36;
            _lb:
            if (codeInstructions[index].opcode == OpCodes.Add && 
                    codeInstructions[index - 1].opcode == OpCodes.Callvirt &&
                        codeInstructions[index - 1].operand.ToString() == "Int32 get_DifficultyModifier()") {
                MethodInfo method = AccessTools.Method(typeof(DiffConfig), nameof(DiffConfig.ChangeDifficulty), new [] {
                    typeof (int)
                });
                codeInstructions.Insert(index + 1, new CodeInstruction(OpCodes.Call, method));
            }
            else {
                index++;
                goto _lb;
            }
            return codeInstructions;
        }*/

        /*[HarmonyTranspiler]
        [HarmonyPatch(typeof(TurnManager), "StartGame", typeof(CardBattleNodeData))]
        public static IEnumerable<CodeInstruction> TurnManager_StartGame(IEnumerable<CodeInstruction> instructions) {
            List<CodeInstruction> codeInstructions = new List<CodeInstruction>(instructions);
            //for(int i = 0; i < 49; i++) Plugin.Log.LogError($"[{i}] " + codeInstructions[i]); // Extractor
            /*/
                //Old: encounterData.Difficulty = nodeData.difficulty;
                //New: encounterData.Difficulty = Plugin.ChangeDifficulty(nodeData.difficulty);
            /*/
            /*/ //Opcodes
                //[46] ldloc.0 NULL [Label4, Label5] // encounterData
                //[47] ldarg.1 NULL // nodeData
                //48] ldfld int DiskCardGame.CardBattleNodeData::difficulty
                //[<+] call int CustomDifficulty.Plugin::ChangeDifficulty(int value)
                //[49] callvirt void DiskCardGame.EncounterData::set_Difficulty(int value)
            /*/
            int index = 48;
            _lb:
            if (codeInstructions[index].opcode == OpCodes.Ldfld && 
                    codeInstructions[index].operand.ToString() == "System.Int32 difficulty") {
                MethodInfo method = AccessTools.Method(typeof(DiffConfig), nameof(DiffConfig.ChangeDifficulty), new [] {
                    typeof (int)
                });
                codeInstructions.Insert(index + 1, new CodeInstruction(OpCodes.Call, method));
            }
            else {
                index++;
                goto _lb;
            }
            return codeInstructions;
        }*/
            
        /*[HarmonyTranspiler] // todo: absolutely useless 
        [HarmonyPatch(typeof(LeshyBattleSequencer), "BuildCustomEncounter")]
        public static IEnumerable<CodeInstruction> LeshyBattleSequencer_BuildCustomEncounter(IEnumerable<CodeInstruction> instructions) {
            List<CodeInstruction> codeInstructions = new List<CodeInstruction>(instructions);
            for(int i = 0; i <= 37; i++) Plugin.Log.LogError($"[{i}] " + codeInstructions[i]); // Extractor
            int index = 22;
            _lb:
            if (codeInstructions[index].opcode == OpCodes.Ldc_I4_1 && 
                    codeInstructions[index + 1].opcode == OpCodes.Call &&
                        codeInstructions[index-1].operand.ToString() == Int32 get_DifficultyModifier()) {
                Plugin.Log.LogError(codeInstructions[index + 1].operand.ToString());
                MethodInfo method = AccessTools.Method(typeof(Plugin), nameof(Plugin.ChangeDifficulty), new [] {
                    typeof (int)
                });
                //[33] ldfld int DiskCardGame.CardBattleNodeData::difficulty
                //[34] call static DiskCardGame.RunState DiskCardGame.RunState::get_Run()
                //[35] callvirt int DiskCardGame.RunState::get_DifficultyModifier()
                //[36] add NULL
                    
                //codeInstructions.Insert(index - 2, new CodeInstruction(OpCodes.Ldarg_1)); // index 47
                //codeInstructions.Insert(index - 2, new CodeInstruction(OpCodes.Ldarg_1));
                codeInstructions.Insert(index + 1, new CodeInstruction(OpCodes.Call, method)); 
                //codeInstructions.Insert(index + 2, codeInstructions[index].Clone());
                //codeInstructions.Insert(index + 2, new CodeInstruction(OpCodes.Ldarg_1));
                //codeInstructions.Insert(index + 3, new CodeInstruction(OpCodes.Stfld, operand));
            }
            else {
                index++;
                goto _lb;
            }
            
            return codeInstructions;
        }*/
    }
}