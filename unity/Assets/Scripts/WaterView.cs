using System.Collections.Generic;
using Suret.Core;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>
    /// Whoever stands in water is drawn standing in it: the painted water is laid over the feet once more,
    /// with a line of foam where the body comes out. Without this the slowing is there but nobody sees why.
    /// </summary>
    public sealed class WaterView : MonoBehaviour
    {
        private const int Most = 60, Teeth = 8, Round = 8, Foam = 4;

        /// <summary>One patch of water over one pair of feet.</summary>
        private sealed class Patch
        {
            public Mesh Mesh;
            public MeshRenderer Renderer;
            public readonly Vector3[] Points = new Vector3[Teeth + 1 + Round + 1];
            public readonly Vector2[] Places = new Vector2[Teeth + 1 + Round + 1];
            public readonly SpriteRenderer[] Foam = new SpriteRenderer[WaterView.Foam];
        }

        private readonly List<Patch> _patches = new List<Patch>();
        private Material _water;
        private Sprite _box;

        public void Show(Fight fight)
        {
            _box = Shapes.Box();
            var probe = Stage.NewSprite("Probe", transform, Stage.Ground, _box);
            _water = new Material(probe.sharedMaterial) { mainTexture = Resources.Load<Texture2D>("Art/" + fight.Climb.Road.Place + fight.Climb.Road.Variant + "_ground") };
            probe.enabled = false;
        }

        private void OnDestroy()
        {
            Destroy(_water);
            foreach (var patch in _patches) Destroy(patch.Mesh);
        }

        public void Draw(Fight fight, float time)
        {
            var used = 0;
            var hero = fight.Hero;
            if (!hero.Dead && fight.Arena.IsWet(hero.X, hero.Y)) Cover(used++, hero.X, hero.Y, 14, 17, 9, time);
            foreach (var foe in fight.Foes)
                if (used < Most && !foe.IsTotem && foe.RushFor <= 0 && fight.Arena.Wades(foe))
                    Cover(used++, foe.X, foe.Y, foe.Radius * .9, Mathf.Max(8, (float)foe.Radius * 1.15f), Mathf.Max(5, (float)foe.Radius * .55f), time);
            for (var i = used; i < _patches.Count; i++) Hide(_patches[i]);
        }

        private static void Hide(Patch patch)
        {
            patch.Renderer.enabled = false;
            foreach (var foam in patch.Foam) foam.enabled = false;
        }

        /// <param name="feet">How far the feet are below the middle of the body.</param>
        /// <param name="wide">Half the width of the patch.</param>
        /// <param name="deep">How much of the legs is under water.</param>
        private void Cover(int number, double x, double y, double feet, float wide, float deep, float time)
        {
            if (number == _patches.Count) _patches.Add(NewPatch());
            var patch = _patches[number];
            float middle = Mathf.Round((float)x), low = Mathf.Round((float)(y + feet)) + 3, top = low - 3 - deep;
            var wave = (int)(time * 5);
            for (var i = 0; i <= Teeth; i++) Put(patch, i, middle - wide + i * wide * 2 / Teeth, top + ((i + wave) % 2 == 0 ? 0 : 1.5f));
            for (var i = 0; i <= Round; i++)
            {
                var turn = Mathf.PI * i / Round;
                Put(patch, Teeth + 1 + i, middle + Mathf.Cos(turn) * wide, low + Mathf.Sin(turn) * 4);
            }
            patch.Mesh.vertices = patch.Points;
            patch.Mesh.uv = patch.Places;
            patch.Mesh.RecalculateBounds();
            patch.Renderer.enabled = true;
            patch.Renderer.sortingOrder = Stage.Depth(y) + 1;
            for (var i = 0; i < Foam; i++)
            {
                var foam = patch.Foam[i];
                foam.enabled = true;
                foam.sortingOrder = Stage.Depth(y) + 2;
                foam.transform.localScale = new Vector3(Mathf.Max(2, wide / 3), 1, 1);
                foam.transform.localPosition = Stage.At(middle - wide + 4 + i * (wide * 2 - 8) / (Foam - 1), top + (i + wave) % 2);
            }
        }

        private static void Put(Patch patch, int at, float x, float y)
        {
            patch.Points[at] = Stage.At(x, y);
            patch.Places[at] = new Vector2(x / Stage.Width, 1 - y / Stage.Height);
        }

        private Patch NewPatch()
        {
            var holder = new GameObject("Water over feet", typeof(MeshFilter), typeof(MeshRenderer));
            holder.transform.SetParent(transform, false);
            var patch = new Patch { Mesh = new Mesh(), Renderer = holder.GetComponent<MeshRenderer>() };
            patch.Mesh.MarkDynamic();
            holder.GetComponent<MeshFilter>().sharedMesh = patch.Mesh;
            patch.Renderer.sharedMaterial = _water;

            // A fan around the first corner. The shape is nearly round, so that is enough.
            var colors = new Color[patch.Points.Length];
            for (var i = 0; i < colors.Length; i++) colors[i] = new Color(1, 1, 1, .86f);
            var corners = new int[(patch.Points.Length - 2) * 3];
            for (var i = 0; i < patch.Points.Length - 2; i++)
            {
                corners[i * 3 + 1] = i + 1;
                corners[i * 3 + 2] = i + 2;
            }
            patch.Mesh.vertices = patch.Points;
            patch.Mesh.colors = colors;
            patch.Mesh.triangles = corners;
            for (var i = 0; i < Foam; i++)
            {
                patch.Foam[i] = Stage.NewSprite("Foam", transform, 0, _box);
                patch.Foam[i].color = new Color(.75f, .93f, 1, .8f);
            }
            return patch;
        }
    }
}
