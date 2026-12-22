using UnityEngine;
using WhiskerSlope.Core;

namespace WhiskerSlope.Economy
{
    /// Upgrade effects (fractions: 0.10 = +10%). Max +20% turbo duration, +16% steering at upgrade level 4.
    public static class TrayStats
    {
        public const int MaxUpgrade = 4;
        private static int Level(string trayId)
        {
            IInventory inv = ServicesExt.Inventory;
            if (inv == null || string.IsNullOrEmpty(trayId)) return 0;
            return Mathf.Clamp(inv.UpgradeLevel(trayId), 0, MaxUpgrade);
        }
        public static float TurboDurationBonus(string trayId) { return Level(trayId) * 0.05f; }
        public static float SteeringBonus(string trayId) { return Level(trayId) * 0.04f; }
        /// "Slipperiness": less friction, so speed lasts longer between ramps (max -20%).
        public static float FrictionReduction(string trayId) { return Level(trayId) * 0.05f; }
        /// "Power": stronger ramp launches (max +24%).
        public static float RampPower(string trayId) { return Level(trayId) * 0.06f; }
    }
}
