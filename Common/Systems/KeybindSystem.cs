using Terraria.ModLoader;

namespace LiminalHuntersMod.Common.Systems
{
	public class KeybindSystem : ModSystem
	{
		public static ModKeybind VectorProjectileKey { get; private set; }
		public static ModKeybind VectorUltimateKey { get; private set; }

		public override void Load()
		{
			// Players can rebind both in Settings > Controls > Mod Controls
			VectorProjectileKey = KeybindLoader.RegisterKeybind(Mod, "VectorProjectile", "Q");
			VectorUltimateKey = KeybindLoader.RegisterKeybind(Mod, "VectorUltimate", "E");
		}

		public override void Unload()
		{
			VectorProjectileKey = null;
			VectorUltimateKey = null;
		}
	}
}
