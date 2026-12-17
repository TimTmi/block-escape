using UnityEngine;

namespace BlockEscape.Game
{
    /// <summary>Axis-aligned rectangles drawn with a one-unit square sprite.</summary>
    public static class SpriteQuad
    {
        /// <summary>A child of parent covering the local rectangle min..max (z ignored).</summary>
        public static SpriteRenderer Create(Transform parent, string name, Sprite sprite, Vector3 min, Vector3 max, Color color, DrawOrder order)
        {
            var quad = new GameObject(name);
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3((min.x + max.x) / 2f, (min.y + max.y) / 2f, 0f);
            quad.transform.localScale = new Vector3(max.x - min.x, max.y - min.y, 1f);

            var renderer = quad.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = (int)order;
            return renderer;
        }
    }
}
