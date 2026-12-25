using System.Collections.Generic;
using UnityEngine;

namespace SortItRight
{
    /// <summary>
    /// Maps the "imageName" field of the JSON to a sprite. The JSON only stores a name, so the
    /// scene needs a lookup table; the editor tool fills this asset automatically from
    /// Assets/Art/Items.
    /// </summary>
    [CreateAssetMenu(fileName = "ItemSpriteLibrary", menuName = "Sort It Right/Item Sprite Library")]
    public class SpriteLibrary : ScriptableObject
    {
        [System.Serializable]
        public class Entry
        {
            public string key;
            public Sprite sprite;
        }

        public List<Entry> entries = new List<Entry>();

        private Dictionary<string, Sprite> _lookup;

        public Sprite Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_lookup == null)
            {
                _lookup = new Dictionary<string, Sprite>();
                foreach (Entry e in entries)
                {
                    if (e != null && !string.IsNullOrEmpty(e.key) && e.sprite != null && !_lookup.ContainsKey(e.key))
                        _lookup.Add(e.key, e.sprite);
                }
            }
            return _lookup.TryGetValue(key, out Sprite sprite) ? sprite : null;
        }
    }
}
