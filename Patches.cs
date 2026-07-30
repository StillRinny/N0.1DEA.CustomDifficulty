using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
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
                DiffConfig.LoadRandomState();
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
        
        [HarmonyPatch(typeof(TurnManager), "CleanupPhase")]
        [HarmonyPostfix]
        public static void CleanupPhasePostfix() {
            DiffConfig.RandomizeDifficulty();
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