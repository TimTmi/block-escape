using UnityEngine;

namespace BlockEscape.Game
{
    /// <summary>Axis-aligned rectangles drawn (or masked) with a one-unit square sprite.</summary>
    public static class SpriteQuad
    {
        /// <summary>A child of parent covering the local rectangle min..max (z ignored).</summary>
        public static SpriteRenderer Create(Transform parent, string name, Sprite sprite, Vector3 min, Vector3 max, Color color, DrawOrder order)
        {
            var renderer = Place(parent, name, min, max).AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = (int)order;
            return renderer;
        }

        /// <summary>A sprite mask, child of parent, covering the local rectangle min..max (z ignored).</summary>
        public static SpriteMask CreateMask(Transform parent, string name, Sprite sprite, Vector3 min, Vector3 max)
        {
            var mask = Place(parent, name, min, max).AddComponent<SpriteMask>();
            mask.sprite = sprite;
            return mask;
        }

        private static GameObject Place(Transform parent, string name, Vector3 min, Vector3 max)
        {
            var quad = new GameObject(name);
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3((min.x + max.x) / 2f, (min.y + max.y) / 2f, 0f);
            quad.transform.localScale = new Vector3(max.x - min.x, max.y - min.y, 1f);
            return quad;
        }
    }
}
