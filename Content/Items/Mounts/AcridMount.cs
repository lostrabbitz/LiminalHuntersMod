using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using LiminalHuntersMod.Content.Buffs;

namespace LiminalHuntersMod.Content.Items.Mounts
{
    public class AcridMount : ModMount
    {
        public override string Texture => $"Terraria/Images/Extra_1";

        public override void SetStaticDefaults()
        {
            // Links the mount to the buff so it stays active
            MountData.buff = ModContent.BuffType<AcridMountBuff>();

            MountData.spawnDust = DustID.GreenTorch;
            MountData.heightBoost = 10;
            MountData.flightTimeMax = 0;
            MountData.fatigueMax = 0;
            MountData.fallDamage = 0.2f;
            MountData.runSpeed = 8.5f;
            MountData.dashSpeed = 9.5f;
            MountData.acceleration = 0.25f;
            MountData.jumpHeight = 16;
            MountData.jumpSpeed = 7.5f;
            MountData.blockExtraJumps = false;
            MountData.totalFrames = 1;

            int[] array = new int[MountData.totalFrames];
            for (int i = 0; i < array.Length; i++)
            {
                array[i] = 0;
            }
            MountData.playerYOffsets = array;
            MountData.xOffset = 0;
            MountData.yOffset = 0;
            MountData.playerHeadOffset = 0;
        }
    }
}