using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using LiminalHuntersMod.Content.DamageClasses;

namespace LiminalHuntersMod.Content.Projectiles.Transformations
{
    public class AcridSlash : ModProjectile
    {
        public override void SetDefaults()
        {
            // Sword-swing hitbox size in front of Acrid
            Projectile.width = 90;
            Projectile.height = 90;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<MorpherDamageClass>();
            Projectile.penetrate = -1; // Hits all enemies in the swing
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;

            // Lasts exactly through frames 3, 4, and 5 (3 frames * 4 ticks = 12 ticks)
            Projectile.timeLeft = 12;

            // Ensures each enemy is hit once per swing
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override void AI()
        {
            Player player = Main.player[Projectile.owner];
            if (player.active && !player.dead)
            {
                // Keeps the hitbox attached directly in front of Acrid as he moves
                Projectile.Center = player.Center + new Vector2(player.direction * 36f, 0f);
            }
        }

        // Return false so NO sword or sprite renders at all!
        public override bool PreDraw(ref Color lightColor)
        {
            return false;
        }
    }
}