using System.Collections.Generic;
using UnityEngine;

namespace WhiskerSlope.Gameplay
{
    [System.Serializable]
    public class ArtSlot
    {
        public string id;
        public GameObject prefab;
    }

    /// Optional art slots. Any null prefab falls back to a placeholder primitive model.
    public class ArtRegistry : ScriptableObject
    {
        public GameObject cat;
        public Material baseMaterial;   // optional: keeps the shader in builds, copied for flat colors
        public List<ArtSlot> trays = new List<ArtSlot>();
        public List<ArtSlot> costumes = new List<ArtSlot>();
        public List<ArtSlot> props = new List<ArtSlot>();

        public GameObject FindTray(string id) { return FindIn(trays, id); }
        public GameObject FindCostume(string id) { return FindIn(costumes, id); }
        public GameObject FindProp(string id) { return FindIn(props, id); }

        static GameObject FindIn(List<ArtSlot> list, string id)
        {
            if (list == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < list.Count; i++)
            {
                ArtSlot s = list[i];
                if (s != null && s.id == id && s.prefab != null) return s.prefab;
            }
            return null;
        }
    }

    public static class ArtKind
    {
        public const string Box = "box", Car = "car", Ramp = "ramp", Lamp = "lamp", Tree = "tree", Bin = "bin",
            Hydrant = "hydrant", Bench = "bench", Finish = "finish", BuildingA = "building_a", BuildingB = "building_b",
            BuildingC = "building_c", Coin = "coin", Bridge = "bridge", Barrier = "barrier", Wall = "wall";

        public static readonly string[] AllProps =
        {
            Box, Car, Ramp, Lamp, Tree, Bin, Hydrant, Bench, Finish, BuildingA, BuildingB, BuildingC, Coin, Bridge, Barrier, Wall
        };
        public static readonly string[] TrayIds = { "tray_silver", "tray_skate", "tray_carpet", "tray_pizza" };
        public static readonly string[] CostumeIds = { "cos_chef", "cos_sunglasses", "cos_scarf_blue" };
    }
}
