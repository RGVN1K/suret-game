using System.IO;
using Suret.Game;
using UnityEditor;
using UnityEngine;

namespace Suret.Editor
{
    /// <summary>Saves what the game shows right now as Logs/picture-N.png, in full HD whatever the window size is.</summary>
    public static class PictureMenu
    {
        private const int Width = 1920, Height = 1080, AboveTheWorld = 10000;

        [MenuItem("Suret/Take a picture")]
        private static void Take()
        {
            var camera = Camera.main;
            var target = new RenderTexture(Width, Height, 24);

            camera.targetTexture = target;
            // A minimised editor draws no frames, so with the bot at the keys the game is moved on here, two seconds for each picture.
            var runner = Object.FindAnyObjectByType<FightRunner>();
            for (var i = runner.BotPlays ? 120 : 1; i > 0; i--) runner.Advance(runner.BotPlays ? 1 / 60f : 0);

            // A canvas that lies over the screen is not seen by any camera, so it is hung in front of the camera for a moment.
            var canvases = Object.FindObjectsByType<Canvas>();
            foreach (var canvas in canvases)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                canvas.sortingOrder += AboveTheWorld;
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();

            RenderTexture.active = target;
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
            camera.targetTexture = null;
            foreach (var canvas in canvases)
            {
                canvas.sortingOrder -= AboveTheWorld;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            var number = 1;
            while (File.Exists("Logs/picture-" + number + ".png")) number++;
            File.WriteAllBytes("Logs/picture-" + number + ".png", picture.EncodeToPNG());
            Debug.Log("Saved Logs/picture-" + number + ".png");
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(target);
        }

        [MenuItem("Suret/Take a picture", true)]
        private static bool CanTake() => EditorApplication.isPlaying;
    }
}
