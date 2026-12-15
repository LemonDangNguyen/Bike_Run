using UnityEngine;

namespace BMXGame.Data
{
    public enum ModularSlotType
    {
        Frame = 0,
        Wheel = 1,
        PaintVFX = 2
    }

    /// <summary>
    /// Extensible ScriptableObject Item definition (Modular Bike System).
    /// Add new frames, tires, or paints by creating a new asset without touching gameplay code.
    /// </summary>
    [CreateAssetMenu(fileName = "BMX_ItemData", menuName = "BMX Game/Modular Item Data")]
    public class BMXItemDataSO : ScriptableObject
    {
        public string itemId = "item_default";
        public string displayName = "Alloy Street Frame";
        public ModularSlotType slotType = ModularSlotType.Frame;
        public BikeRarityTier rarity = BikeRarityTier.Common;

        [Header("Bonus Modifiers")]
        public float bonusSpeedKmh = 0f;
        public float bonusTrickDeg = 0f;
        public float bonusGripPts = 0f;

        [Header("Visual Style")]
        public Color primaryColor = new Color(0.92f, 0.24f, 0.16f);
        public Color secondaryColor = new Color(0.15f, 0.48f, 0.92f);
        public Color trailVfxColor = new Color(0.15f, 0.90f, 1.0f);
        [Range(0f, 1f)] public float metallic = 0.65f;
        [Range(0f, 1f)] public float smoothness = 0.72f;
        public float tireThicknessScale = 1.0f;
        public float frameTubeScale = 1.0f;

        [Header("Optional Prefab Override (Addressables Ready)")]
        public GameObject customSocketPrefab;
    }
}
