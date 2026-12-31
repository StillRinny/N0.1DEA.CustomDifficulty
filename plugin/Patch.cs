/*using System;
using DiskCardGame;
using HarmonyLib;
using MonoMod.Cil;
using MonoCil = Mono.Cecil.Cil;

namespace CustomDifficulty
{
    [HarmonyPatch]
    public class Patch
    {
        [HarmonyPatch(typeof(Part1BossOpponent), "GrizzlyGlitchSequence", MethodType.Enumerator)]
        [HarmonyILManipulator]
        private static void GrizzlyGlitchSequence_ILManipulator(ILContext ctx)
        {
            var cursor = new ILCursor(ctx);
            var lb1 = cursor.DefineLabel();
            var lb2 = cursor.DefineLabel();
            

            if (!cursor.TryGotoNext(MoveType.Before, x => x.MatchCall<ChallengeActivationUI>(nameof(ChallengeActivationUI.TryShowActivation)))) {
                Plugin.Log.LogError($"[{nameof(HarmonyLib.Patches)}.{nameof(GrizzlyGlitchSequence_ILManipulator)}] Patch failed! Can't find match instruction.");
                return;
            }
            
            cursor.MarkLabel(lb1);
            cursor.GotoPrev();
            Plugin.Log.LogError($"{crs.Index} + {crs.Instrs[crs.Index]} + {crs.Prev}");
            cursor.GotoPrev();
            cursor.Emit(MonoCil.OpCodes.Call, AccessTools.PropertyGetter(typeof(AscensionSaveData), nameof(AscensionSaveData.Data)));
            cursor.Emit(MonoCil.OpCodes.Ldsfld, AccessTools.Field(typeof(Challenge), nameof(Challenge.AnnoyingDifficulty)));
            cursor.Emit(MonoCil.OpCodes.Callvirt, AccessTools.Method(typeof(AscensionSaveData), nameof(AscensionSaveData.ChallengeIsActive)));
            
            cursor.Emit(MonoCil.OpCodes.Brtrue_S, lb2);
            cursor.Emit(MonoCil.OpCodes.Call, AccessTools.Method(typeof(Plugin), nameof(Plugin.ShowChallengeActivation)));
            cursor.Emit(MonoCil.OpCodes.Br, lb1);

            cursor.MarkLabel(lb2);
            cursor.GotoNext();
            cursor.GotoNext();
            cursor.MarkLabel(lb1);
            
            
           for (int i = 9; i < cursor.Instrs.Count; i++) {
                if (cursor.Instrs[i] == null) continue;
                try
                {
                    Plugin.Log.LogError($"[{i}] {Convert.ToString(cursor.Instrs[i])}");
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"[{i}] IL_NONE: {Convert.ToString(cursor.Instrs[i].OpCode)} {Convert.ToString(cursor.Instrs[i].Operand)}");
                }
            }
        }
    }
}*/