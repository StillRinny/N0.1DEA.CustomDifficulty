using BepInEx.Configuration;
using DiskCardGame;
using UnityEngine;

namespace CustomDifficulty {
    internal static class Config
    {
        private static ConfigEntry<bool> _shouldAddChallenges;
        internal static bool ShouldAddChallenges => _shouldAddChallenges.Value;
        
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

        private static ConfigEntry<sbyte> _difficultyModifier;
        internal static int DifficultyModifier { get; private set; }

        private static ConfigEntry<Vector3> _randomState;

        internal static void Initialize(Plugin plugin) {
            _shouldAddChallenges = plugin.Config.Bind(
                "Сhallenges", "Add Challenges", true,
                "Should add custom KCM challenges?"
            );
            _currentDifficulty = plugin.Config.Bind(
                "Base Presets", "Difficulty", Difficulty.Normal,
                ""
            );
            _minDifficulty = plugin.Config.Bind(
                "Manual Setting", "Min difficulty value", (byte)0,
                "Difficulty will be not less than this value. \nTip: Parameter \"Difficulty\" must be \"Custom\"\nTip: Value greater than 20 will make opponent don't place cards."
            );
            _maxDifficulty = plugin.Config.Bind(
                "Manual Setting", "Max difficulty value", (byte)20,
                "Difficulty will be not less than this value. \nTip: Parameter \"Difficulty\" must be \"Custom\"!\nTip: Value greater than 20 will make opponent don't place cards."
            );
            _difficultyModifier = plugin.Config.Bind(
                "Manual Setting", "Difficulty Modifier", (sbyte)0,
                "Adder to the current difficulty value. \nTip: Parameter \"Difficulty\" must be \"Custom\"!"
            );
            _randomState = plugin.Config.Bind(
                "Тechnical", "Random State", new Vector3(0, 0 ,0),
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
            DifficultyModifier = _difficultyModifier.Value;
        }

        private static void SetupBlueprint() { // On Config init and on CurrentDifficulty changes (to set up challenges)
            byte min = 0;
            byte max = 20;
            sbyte mod = 0;
            switch (CurrentDifficulty) {
                case Difficulty.Normal:
                    break;
                case Difficulty.Easy:
                    min = 0;
                    max = 10;
                    mod = -2;
                    break;
                case Difficulty.Hard:
                    min = 10;
                    max = 20;
                    mod = 1;
                    break;
                case Difficulty.Annoying:
                    min = 20;
                    max = 20;
                    mod = 0;
                    break;
                case Difficulty.Random:
                    LoadRandomState();
                    return;
            }
            MinDifficulty = min;
            MaxDifficulty = max;
            DifficultyModifier = mod;
        }
        
        internal static int ChangeDifficulty(int difficulty) { // On BuildOpponentTurnPlan, BuildOpponentTotem and SpawnOpponent
            if (!SaveFile.IsAscension) return difficulty;
            if (CurrentDifficulty == Difficulty.Annoying) {
                //Plugin.Log.LogMessage($"Difficulty has been changed: {MaxDifficulty}");
                return MaxDifficulty;
            }
            difficulty += DifficultyModifier;
            difficulty = difficulty >= 0 ? difficulty : 0;
            difficulty = Mathf.Max(difficulty, MinDifficulty + difficulty);
            //Plugin.Log.LogMessage($"Difficulty has been changed: {Mathf.Min(difficulty, MaxDifficulty)}");
            return Mathf.Min(difficulty, MaxDifficulty);
        }
        
        internal static void RandomizeDifficulty() { // On TurnManager CleanUpPhase
            if (!SaveFile.IsAscension) return;
            if (CurrentDifficulty != Difficulty.Random) return;
            int seed = SaveManager.SaveFile.GetCurrentRandomSeed();
            MinDifficulty = SeededRandom.Range(0, 20, seed);
            MaxDifficulty = SeededRandom.Range(MinDifficulty, 20, seed * 10 + 10);
            DifficultyModifier = SeededRandom.Range(-3, 3, seed);
            _randomState.Value = new Vector3(MinDifficulty, MaxDifficulty, DifficultyModifier);
            //Plugin.Log.LogMessage($"Random Difficulty State: Min: {MinDifficulty}; Max: {MaxDifficulty}; Mod: {DifficultyModifier}");
        }

        internal static void LoadRandomState() {
            var state = _randomState.Value;
            MinDifficulty = (int)state.x;
            MaxDifficulty = (int)state.y;
            DifficultyModifier = (int)state.z;
        }
    }
}