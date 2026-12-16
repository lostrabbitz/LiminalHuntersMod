using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using LiminalHuntersMod.Content.DamageClasses;

namespace LiminalHuntersMod.Content.Projectiles.Transformations
{
    public class AcridAcidAura : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_0";

        public override void SetDefaults()
        {
            Projectile.width = 180;
            Projectile.height = 100;
            Projectile.friendly = true;
            Projectile.DamageType = ModContent.GetInstance<MorpherDamageClass>();
            Projectile.penetrate = -1;
            Projectile.timeLeft = 300; // Lasts 5 seconds
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.hide = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 20; // Damages nearby enemies 3x per second
        }

        public override void AI()
        {
            Projectile.velocity = Vector2.Zero;

            // Bubbling acid particles inside the aura
            for (int i = 0; i < 3; i++)
            {
                Vector2 pos = Projectile.position + new Vector2(Main.rand.Next(Projectile.width), Main.rand.Next(Projectile.height));
                int dust = Dust.NewDust(pos, 0, 0, DustID.CursedTorch, 0f, -1.2f, 120, default, 1.3f);
                Main.dust[dust].noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(BuffID.Poisoned, 180);
        }
    }
}