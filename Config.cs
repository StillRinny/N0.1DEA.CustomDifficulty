using BepInEx.Configuration;
using DiskCardGame;
using UnityEngine;

namespace CustomDifficulty {
    internal static class Config
    {
        private static ConfigEntry<bool> _shouldAddChallenges;
        internal static bool ShouldAddChallenges => _shouldAddChallenges.Value;
        
        private static ConfigEntry<bool> _shouldPatchChallenges;
        internal static bool ShouldPatchChallenges => _shouldPatchChallenges.Value;
        
        internal enum Difficulty {
            Custom,
            Random,
            Easy,
            Normal,
            Hard,
            Annoying
        }
        
        private static ConfigEntry<Difficulty> _currentDifficulty;
        private static Difficulty _currentDifficultyValue;
        internal static Difficulty CurrentDifficulty { 
            get => _currentDifficultyValue;
            set {
                _currentDifficultyValue = value;
                SetupBlueprint();
            }
        }
        
        private static ConfigEntry<byte> _minDifficulty;
        internal static int MinDifficulty { get; private set; }

        private static ConfigEntry<byte> _maxDifficulty;
        internal static int MaxDifficulty { get; private set; }

        private static ConfigEntry<Vector2> _randomState;

        internal static void Initialize(Plugin plugin) {
            _currentDifficulty = plugin.Config.Bind(
                "Base Presets", "Difficulty", Difficulty.Normal,
                ""
            );
            _minDifficulty = plugin.Config.Bind(
                "Manual Setting", "Min difficulty value", (byte)0,
                "Difficulty will be not less than this value. \nTip: Parameter \"Difficulty\" must be \"Custom\"!\nTip: Value greater than 20 will make opponent don't place cards."
            );
            _maxDifficulty = plugin.Config.Bind(
                "Manual Setting", "Max difficulty value", (byte)20,
                "Difficulty will be not less than this value. \nTip: Parameter \"Difficulty\" must be \"Custom\"!\nTip: Value greater than 20 will make opponent don't place cards."
            );
            _shouldAddChallenges = plugin.Config.Bind(
                "Сhallenges", "Add Challenges", true,
                "Should add custom KCM challenges?"
            );
            _shouldPatchChallenges = plugin.Config.Bind(
                "Сhallenges", "TEST * Improve Annoying Affects", true,
                "Should an Annoying Difficulty Challenge make other active challenges harder? (Grizzly Bosses only)"
            );
            _randomState = plugin.Config.Bind(
                "Тechnical", "Random State", new Vector2(0, 0),
                "Technical Stuff. Do not change!"
            );
            RefreshDifficulty();
            if (CurrentDifficulty != Difficulty.Custom) SetupBlueprint();
            if (MinDifficulty > MaxDifficulty) MaxDifficulty = MinDifficulty;
        }

        internal static void RefreshDifficulty() { // On GameFlowManager Start to refresh if new run without challenges (load Config values) 
            _currentDifficultyValue = _currentDifficulty.Value;
            MinDifficulty = _minDifficulty.Value;
            MaxDifficulty = _maxDifficulty.Value;
        }

        private static void SetupBlueprint() { // On Config init and on CurrentDifficulty changes (to set up challenges)
            byte min = 0;
            byte max = 20;
            switch (CurrentDifficulty) {
                case Difficulty.Normal:
                    break;
                case Difficulty.Easy:
                    min = 0;
                    max = 10;
                    break;
                case Difficulty.Hard:
                    min = 10;
                    max = 20;
                    break;
                case Difficulty.Annoying:
                    min = 20;
                    max = 20;
                    break;
                case Difficulty.Random:
                    LoadRandomState();
                    return;
            }
            MinDifficulty = min;
            MaxDifficulty = max;
        }
        
        internal static int ChangeDifficulty(int difficulty) { // On BuildOpponentTurnPlan, BuildOpponentTotem and SpawnOpponent
            if (!SaveFile.IsAscension) return difficulty;
            if (CurrentDifficulty == Difficulty.Annoying) {
                //Plugin.Log.LogMessage($"Difficulty has been changed: {MaxDifficulty}"); // Log
                return MaxDifficulty;
            }
            difficulty += MinDifficulty;
            //Plugin.Log.LogMessage($"Difficulty has been changed: {Mathf.Min(difficulty, MaxDifficulty)}"); // Log
            return Mathf.Min(difficulty, MaxDifficulty);
        }
        
        internal static void RandomizeDifficulty() { // On TurnManager CleanUpPhase
            if (!SaveFile.IsAscension) return;
            if (CurrentDifficulty != Difficulty.Random) return;
            int seed = SaveManager.SaveFile.GetCurrentRandomSeed();
            MinDifficulty = SeededRandom.Range(0, 20, seed);
            MaxDifficulty = SeededRandom.Range(MinDifficulty, 20, seed * 10 + 10);
            _randomState.Value = new Vector2(MinDifficulty, MaxDifficulty);
            //Plugin.Log.LogMessage($"Random Difficulty State: Min: {MinDifficulty}; Max: {MaxDifficulty}"); // Log
        }

        internal static void LoadRandomState() {
            var state = _randomState.Value;
            MinDifficulty = (int)state.x;
            MaxDifficulty = (int)state.y;
        }
    }
}