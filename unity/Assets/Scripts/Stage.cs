using UnityEngine;

namespace Suret.Game
{
    /// <summary>
    /// The rules think in pixels with y going down, like a screen. Unity's y goes up.
    /// Every conversion between the two goes through here. One game pixel is one Unity unit.
    /// </summary>
    public static class Stage
    {
        public const float Width = 640, Height = 360;

        // What is drawn over what. Bodies and houses sit in between and are sorted by where they touch the ground.
        public const int Ground = -1000, OnGround = -500, Overlay = 1000, Effects = 2000, Numbers = 3000, Border = 5000;

        public static Vector3 At(double x, double y) => new Vector3((float)x - Width / 2, Height / 2 - (float)y, 0);

        /// <summary>First part of the names of the pictures this fight stands on. Every keeper of the gate has a place of its own.</summary>
        public static string PlaceOf(Suret.Core.Climb climb) =>
            "Art/" + (climb.Round == Suret.Core.Climb.GateStop ? "lair" + climb.GateBoss + "0" : climb.Road.Place + climb.Road.Variant) + "_";

        /// <summary>An angle of the rules, turned for Unity.</summary>
        public static Quaternion Turn(double angle) => Quaternion.Euler(0, 0, -(float)angle * Mathf.Rad2Deg);

        public static double ToRulesX(float worldX) => worldX + Width / 2;
        public static double ToRulesY(float worldY) => Height / 2 - worldY;

        public static int Depth(double groundY) => Mathf.RoundToInt((float)groundY);

        public static SpriteRenderer NewSprite(string name, Transform parent, int order, Sprite sprite = null)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            var renderer = holder.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
