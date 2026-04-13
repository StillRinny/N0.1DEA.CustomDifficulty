using DiskCardGame;
using InscryptionAPI.Ascension;

namespace CustomDifficulty.Challenges 
{
    public static class RandomDifficultyChallenge {
        internal static AscensionChallenge ID;
        internal static void Add() {
            ID = ChallengeManager.Add(pluginGuid: "N0:1DEA",
                title: "Random Difficulty",
                description: "Changes the in-game difficulty randomly for every single Card Battles",
                pointValue: 10,
                iconTexture: Plugin.LoadTex($"{nameof(CustomDifficulty)}.Resources.RandomChallenge_Icon.png"),
                activatedTexture: Plugin.LoadTex($"{nameof(CustomDifficulty)}.Resources.RandomChallenge_SelectedIcon.png")
            ).Challenge.challengeType;
        }
    }
}