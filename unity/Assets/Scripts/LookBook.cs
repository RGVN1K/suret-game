using System;
using System.Collections.Generic;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>How the sheets of the bosses are laid out. Written by tools/export_art.py together with the sheets, so the two always fit.</summary>
    [Serializable]
    public sealed class LookBook
    {
        // The names are those of the file: Unity's reader wants them letter by letter.
        [Serializable]
        public sealed class Page
        {
            public string kind;
            public int width, height, feetX, feetY;
            public ClipPage[] clips;
        }

        [Serializable]
        public sealed class ClipPage
        {
            public string name;
            public int first, count;
            public float speed;
        }

        /// <summary>What flies off somebody who is hit.</summary>
        [Serializable]
        public sealed class BloodPage
        {
            public string kind, color;
        }

        private const int UsualBlood = 0xa33a2e;

        public Page[] looks;
        public BloodPage[] bloods;

        private Dictionary<string, Page> _byKind;
        private Dictionary<string, int> _blood;

        public static LookBook Read()
        {
            var book = JsonUtility.FromJson<LookBook>(Resources.Load<TextAsset>("Art/looks").text);
            book._byKind = new Dictionary<string, Page>();
            foreach (var page in book.looks) book._byKind.Add(page.kind, page);
            book._blood = new Dictionary<string, int>();
            foreach (var page in book.bloods) book._blood.Add(page.kind, Convert.ToInt32(page.color, 16));
            return book;
        }

        public Page Of(string kind) => _byKind[kind];
        public int BloodOf(string kind) => _blood.TryGetValue(kind, out var color) ? color : UsualBlood;
    }
}
