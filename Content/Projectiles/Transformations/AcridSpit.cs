using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using LiminalHuntersMod.Content.Buffs;

namespace LiminalHuntersMod.Content.Projectiles.Transformations
{
    public class AcridSpit : ModProjectile
    {
        // Uses vanilla cursed flame sprite if you don't have custom sprites yet
        public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.CursedFlameFriendly}";

        public override void SetDefaults()
        {
            Projectile.width = 18;
            Projectile.height = 18;
            Projectile.friendly = true;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 300;
        }

        public override void AI()
        {
            Projectile.velocity.Y += 0.15f; // Gravity arc
            Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.CursedTorch);
        }

        public override void OnKill(int timeLeft)
        {
            for (int i = 0; i < 15; i++)
            {
                int dustIndex = Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.CursedTorch);
                Main.dust[dustIndex].scale = 1.5f;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(ModContent.BuffType<AcridPoisonDebuff>(), 360);
        }
    }
}