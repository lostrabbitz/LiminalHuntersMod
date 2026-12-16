using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Content.Buffs
{
    public class AcridPoisonDebuff : ModBuff
    {
        // Fallback: uses the vanilla Poisoned buff icon
        public override string Texture => $"Terraria/Images/Buff_{BuffID.Poisoned}";

        public override void SetStaticDefaults()
        {
            Main.debuff[Type] = true;
            Main.pvpBuff[Type] = true;
            Main.buffNoSave[Type] = true;
        }

        public override void Update(NPC npc, ref int buffIndex)
        {
            npc.lifeRegenExpectedLossPerSecond = 20;
            if (npc.lifeRegen > 0)
                npc.lifeRegen = 0;

            npc.lifeRegen -= 40;
        }
    }
}