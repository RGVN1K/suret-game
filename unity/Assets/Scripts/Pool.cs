using System.Collections.Generic;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>As many pictures as a list needs in this frame. Those left over are hidden and kept for later.</summary>
    internal sealed class Pool
    {
        private readonly List<SpriteRenderer> _all = new List<SpriteRenderer>();
        private readonly Transform _parent;
        private readonly Sprite _sprite;
        private readonly int _order;
        private int _used;

        public Pool(Transform parent, Sprite sprite, int order)
        {
            _parent = parent;
            _sprite = sprite;
            _order = order;
        }

        public void Begin() => _used = 0;

        public SpriteRenderer Next()
        {
            if (_used == _all.Count) _all.Add(Stage.NewSprite("Thing", _parent, _order, _sprite));
            var next = _all[_used++];
            next.enabled = true;
            return next;
        }

        public void End()
        {
            for (var i = _used; i < _all.Count; i++) _all[i].enabled = false;
        }
    }
}
