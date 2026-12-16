using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using LiminalHuntersMod.Content.Items.Mounts;

namespace LiminalHuntersMod.Content.Buffs
{
    public class AcridMountBuff : ModBuff
    {
        public override string Texture => $"Terraria/Images/Buff_{BuffID.Poisoned}";

        public override void SetStaticDefaults()
        {
            Main.buffNoTimeDisplay[Type] = true;
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            player.mount.SetMount(ModContent.MountType<AcridMount>(), player);
            player.buffTime[buffIndex] = 10;
        }
    }
}