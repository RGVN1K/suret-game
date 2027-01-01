using System;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>Two buttons that turn the sounds and the music on, softer and off. Each press goes one step down and then back to full.</summary>
    public static class LoudnessButtons
    {
        private static readonly double[] Steps = { 1, .7, .4, 0 };

        public static void Draw(Ui ui, Transform parent, float x, float y, Saves saves, Action changed)
        {
            ui.Button(parent, x, y, 144, 36, "Sound: " + Name(saves.Sound), () => { saves.Sound = Next(saves.Sound); changed(); }, false, 15);
            ui.Button(parent, x + 156, y, 144, 36, "Music: " + Name(saves.Music), () => { saves.Music = Next(saves.Music); changed(); }, false, 15);
        }

        private static double Next(double now) => Steps[(Mathf.Max(0, Array.IndexOf(Steps, now)) + 1) % Steps.Length];
        private static string Name(double now) => now <= 0 ? "off" : Mathf.RoundToInt((float)now * 100) + "%";
    }
}
