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

        public Page[] looks;

        private Dictionary<string, Page> _byKind;

        public static LookBook Read()
        {
            var book = JsonUtility.FromJson<LookBook>(Resources.Load<TextAsset>("Art/looks").text);
            book._byKind = new Dictionary<string, Page>();
            foreach (var page in book.looks) book._byKind.Add(page.kind, page);
            return book;
        }

        public Page Of(string kind) => _byKind[kind];
    }
}
