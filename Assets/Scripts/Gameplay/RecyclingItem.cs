using System;

namespace SortItRight
{
    /// <summary>
    /// One recyclable/waste item, exactly as described by StreamingAssets/recycling_items.json.
    /// The field names must match the JSON keys because Unity's JsonUtility maps them by name.
    /// </summary>
    [Serializable]
    public class RecyclingItem
    {
        public int id;
        public string itemName;
        public string category;      // "Paper" | "Plastic" | "Metal" | "Glass" | "General"
        public string description;
        public string explanation;
        public string imageName;     // sprite name inside Assets/Art/Items
        public bool dirty;           // Shift 2 (Rainy): the item must be rinsed before sorting
    }

    /// <summary>Root object of the JSON file: { "items": [ ... ] }</summary>
    [Serializable]
    public class RecyclingItemList
    {
        public RecyclingItem[] items;
    }

    /// <summary>The five bins the player can choose from.</summary>
    public enum WasteCategory
    {
        Paper = 0,      // Paper &amp; Cardboard
        Plastic = 1,
        Metal = 2,
        Glass = 3,
        General = 4     // General Waste
    }

    public static class WasteCategoryExtensions
    {
        /// <summary>Parses the JSON category text into the enum. Unknown values fall back to General Waste.</summary>
        public static WasteCategory ToCategory(this string raw)
        {
            if (string.IsNullOrEmpty(raw)) return WasteCategory.General;
            switch (raw.Trim().ToLowerInvariant())
            {
                case "paper":
                case "paper & cardboard":
                case "paper and cardboard":
                    return WasteCategory.Paper;
                case "plastic":
                    return WasteCategory.Plastic;
                case "metal":
                    return WasteCategory.Metal;
                case "glass":
                    return WasteCategory.Glass;
                default:
                    return WasteCategory.General;
            }
        }

        /// <summary>Label shown on the bin buttons and in feedback text.</summary>
        public static string DisplayName(this WasteCategory c)
        {
            switch (c)
            {
                case WasteCategory.Paper: return "Paper & Cardboard";
                case WasteCategory.Plastic: return "Plastic";
                case WasteCategory.Metal: return "Metal";
                case WasteCategory.Glass: return "Glass";
                default: return "General Waste";
            }
        }

        /// <summary>Short key used for sprite names (bin_paper.png, icon_paper...).</summary>
        public static string Key(this WasteCategory c)
        {
            switch (c)
            {
                case WasteCategory.Paper: return "paper";
                case WasteCategory.Plastic: return "plastic";
                case WasteCategory.Metal: return "metal";
                case WasteCategory.Glass: return "glass";
                default: return "general";
            }
        }
    }
}
