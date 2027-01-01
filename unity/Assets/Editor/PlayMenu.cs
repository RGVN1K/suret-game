using Suret.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Suret.Editor
{
    /// <summary>The Suret menu: opens the arena and starts it, whatever scene is open now.</summary>
    public static class PlayMenu
    {
        private const string ArenaScene = "Assets/Scenes/Arena.unity";
        private const string BotAsked = "Suret.BotAsked";

        [MenuItem("Suret/Play")]
        private static void Play() => Begin(false);

        [MenuItem("Suret/Watch the bot")]
        private static void Watch() => Begin(true);

        [MenuItem("Suret/Stop")]
        private static void Stop() => EditorApplication.isPlaying = false;

        private static void Begin(bool bot)
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ArenaScene);
            SessionState.SetBool(BotAsked, bot);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        private static void Listen() => EditorApplication.playModeStateChanged += change =>
        {
            // New code arriving in the middle of a game would wipe the running fight, so it waits for the game to end.
            if (change == PlayModeStateChange.EnteredPlayMode) EditorApplication.LockReloadAssemblies();
            if (change == PlayModeStateChange.ExitingPlayMode) EditorApplication.UnlockReloadAssemblies();
            if (change != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(BotAsked, false)) return;
            SessionState.SetBool(BotAsked, false);
            Object.FindAnyObjectByType<FightRunner>().LetTheBotPlay();
        };
    }
}
