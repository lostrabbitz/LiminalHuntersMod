using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Content.Buffs
{
	// These three buffs are the "state" of the armor abilities:
	//   VectorUltimate      -> the ult is running (5 s)
	//   VectorUltCooldown   -> ult recharging
	//   VectorShoveCooldown -> passive recharging (4 s)
	// They all reuse the VectorCharge icon as a placeholder. To give one its own icon:
	// add a 32x32 PNG with the class name next to this file and delete that class's Texture override.

	public class VectorUltimate : ModBuff
	{
		public override string Texture => "LiminalHuntersMod/Content/Buffs/VectorCharge";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true; // makes it impossible to right-click cancel
			Main.buffNoSave[Type] = true;
			BuffID.Sets.NurseCannotRemoveDebuff[Type] = true;
		}
	}

	public class VectorUltCooldown : ModBuff
	{
		public override string Texture => "LiminalHuntersMod/Content/Buffs/VectorCharge";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
			BuffID.Sets.NurseCannotRemoveDebuff[Type] = true;
		}
	}

	public class VectorShoveCooldown : ModBuff
	{
		public override string Texture => "LiminalHuntersMod/Content/Buffs/VectorCharge";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
			BuffID.Sets.NurseCannotRemoveDebuff[Type] = true;
		}
	}
}
