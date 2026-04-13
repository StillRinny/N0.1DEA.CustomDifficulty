using DiskCardGame;
using InscryptionAPI.Ascension;

namespace CustomDifficulty.Challenges
{
    public static class AnnoyingDifficultyChallenge {
        internal static AscensionChallenge ID;
        internal static void Add() {
            ID = ChallengeManager.Add(pluginGuid: "N0:1DEA",
                title: "Annoying Difficulty",
                description: "Sets the maximum in-game difficulty for all Card Battles",
                pointValue: 20,
                iconTexture: Plugin.LoadTex($"{nameof(CustomDifficulty)}.Resources.AnnoyingChallenge_Icon.png"),
                activatedTexture: Plugin.LoadTex($"{nameof(CustomDifficulty)}.Resources.AnnoyingChallenge_SelectedIcon.png")
            ).Challenge.challengeType;
        }
    }
}