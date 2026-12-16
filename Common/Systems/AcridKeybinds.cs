using Terraria.ModLoader;

namespace LiminalHuntersMod.Common.Systems
{
    public class AcridKeybinds : ModSystem
    {
        public static ModKeybind SpecialKey { get; private set; }
        public static ModKeybind UtilityKey { get; private set; }

        public override void Load()
        {
            // Utility defaults to LeftShift, Special defaults to Q
            UtilityKey = KeybindLoader.RegisterKeybind(Mod, "Acrid: Utility (Caustic Sludge)", "LeftShift");
            SpecialKey = KeybindLoader.RegisterKeybind(Mod, "Acrid: Special (Epidemic)", "Q");
        }

        public override void Unload()
        {
            UtilityKey = null;
            SpecialKey = null;
        }
    }
}