using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Content.Buffs
{
	// Texture: Content/Buffs/VectorCharge.png (32x32)
	public class VectorCharge : ModBuff
	{
		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}

		public override void Update(NPC npc, ref int buffIndex)
		{
			if (Main.rand.NextBool(12))
			{
				Dust d = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Electric);
				d.noGravity = true;
				d.velocity *= 0.3f;
			}
		}
	}
}
