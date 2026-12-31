using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using CustomDifficulty.Challenges;
using DiskCardGame;
using HarmonyLib;
using UnityEngine;
using DiffConfig = CustomDifficulty.Config;

namespace CustomDifficulty
{
    [BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
    [BepInDependency("cyantist.inscryption.api", BepInDependency.DependencyFlags.SoftDependency)]

    public class Plugin : BaseUnityPlugin
    {
        private readonly Harmony harmony = new Harmony(PluginInfo.PLUGIN_NAME);
        internal static ManualLogSource Log { get; set; }
        internal static AscensionChallenge CurrentChallenge { get; set; } = AscensionChallenge.None;

        private void Awake() {
            Log = Logger;
            CustomDifficulty.Config.Initialize(this);
            harmony.PatchAll();
            if (DiffConfig.ShouldAddChallenges) {
                AnnoyingDifficultyChallenge.Add();
                RandomDifficultyChallenge.Add();
                CostInflationChallenge.Add();
            }
            Log.LogInfo("Coded with <3 | by StillRinny");
            Log.LogInfo($"Tip: Config filename is: \"{PluginInfo.PLUGIN_GUID}.cfg\"");
            Log.LogInfo($"Difficulty: \"{DiffConfig.CurrentDifficulty}\"; Min: {DiffConfig.MinDifficulty}; Max: {DiffConfig.MaxDifficulty}");
            //Log.LogInfo("Loading finished!");
        }

        internal static void ShowChallengeActivation() {
            if (CurrentChallenge != AscensionChallenge.None) {
                ChallengeActivationUI.Instance.ShowActivation(CurrentChallenge);
            }
        }
        
        internal static int TryChangeChallengeIcon(int challenge) {
            if (CurrentChallenge == Challenge.AnnoyingDifficulty) {
                challenge = (int)Challenge.AnnoyingDifficulty;
            }
            return challenge;
        }

        internal static string TryChangeGrizzly(string card) {
            if (card == "Grizzly") {
                card = "Urayuli";
            }
            return card;
        }
        
        internal static bool TryMakeRandomReplacement(bool result, int seed, EncounterBlueprintData.CardBlueprint cardBlueprint) {
            Log.LogError($"[{nameof(TryMakeRandomReplacement)}] Taken: {result}, seed: {seed}");
            if (result) return true;
            if (CurrentChallenge == Challenge.AnnoyingDifficulty) {
                int replaceChance = cardBlueprint.randomReplaceChance != 0 ? cardBlueprint.randomReplaceChance : 20;
                result = SeededRandom.Range(0, 100, seed) < replaceChance;
                Log.LogError($"[{nameof(TryMakeRandomReplacement)}] Range: {SeededRandom.Range(0, 100, seed)}, Blueprint: {cardBlueprint.card.name} ({cardBlueprint.randomReplaceChance}), Result: {result}");
            }
            return result;
        }

        internal void ShowActivationIfRandomReplacement(int turnsTaken, CardInfo queuedCard, EncounterBlueprintData blueprint) { // объединить с ShowDifficultyChallengeUIIfTurnIsHarder, чтобы не делать 2 проверки?
            if (CurrentChallenge != Challenge.AnnoyingDifficulty || blueprint == null || turnsTaken >= blueprint.turns.Count) return;
            //Log.LogError($"[{nameof(ShowActivationIfRandomReplacement)}] turnsTaken: {turnsTaken}, queuedCard: {queuedCard.name}, blueprint: {blueprint.name}");
            var turnPlan = blueprint.turns[turnsTaken];
            if (!turnPlan.Exists(x => x.card == queuedCard || x.replacement == queuedCard)) 
                ChallengeActivationUI.Instance.ShowActivation(Challenge.AnnoyingDifficulty);
            /*else // log
                Log.LogError($"[{nameof(ShowActivationIfRandomReplacement)}] Replacements not found");*/
        }
        
        // Nevernammed's Tools:
        // https://github.com/Nevernamed22/NevernamedsSigils/blob/master/NevernamedsSigils/Tools.cs
        internal static Texture2D LoadTex(string path) {
            byte[] imgBytes = ExtractEmbeddedResource(path);
            Texture2D tex = new Texture2D(2, 2);
            tex.LoadImage(imgBytes);
            tex.filterMode = FilterMode.Point;
            return tex;
        }
        private static byte[] ExtractEmbeddedResource(string filePath) {
            filePath = filePath.Replace("/", ".");
            filePath = filePath.Replace("\\", ".");
            var baseAssembly = Assembly.GetCallingAssembly();
            using (Stream resFilestream = baseAssembly.GetManifestResourceStream(filePath)) {
                if (resFilestream == null) return null;
                byte[] ba = new byte[resFilestream.Length];
                resFilestream.Read(ba, 0, ba.Length);
                return ba;
            }
        }
    }
    
    public abstract class Challenge {
        public static readonly AscensionChallenge AnnoyingDifficulty = AnnoyingDifficultyChallenge.ID;
        public static readonly AscensionChallenge RandomDifficulty = RandomDifficultyChallenge.ID;
        public static readonly AscensionChallenge CostInflation = CostInflationChallenge.ID;
    }
    
    internal static class PluginInfo {
        internal const string PLUGIN_GUID = "N0.1DEA.CustomDifficulty";

        internal const string PLUGIN_NAME =  "Custom Difficulty";

        internal const string PLUGIN_VERSION = "1.2.1";
    }
}