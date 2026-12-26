using LiminalHuntersMod.Common;
using LiminalHuntersMod.Common.GlobalNPCs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Content.Projectiles
{
	// Texture: Content/Projectiles/VectorWave.png (single frame, drawn pointing RIGHT)
	public class VectorWave : ModProjectile
	{
		/// <summary>
		/// The wave has a big hitbox for hitting enemies, but only a tiny point at its center
		/// checks for blocks. That way it can skim along the floor instead of dying on it.
		/// </summary>
		public const int TileProbeSize = 8;

		public override void SetDefaults()
		{
			Projectile.width = 48;
			Projectile.height = 48;
			Projectile.friendly = true;
			Projectile.DamageType = ModContent.GetInstance<VectorDamageClass>();
			Projectile.penetrate = -1;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
			Projectile.tileCollide = false; // we do our own (point-sized) tile check in AI()
			Projectile.ignoreWater = true;
			Projectile.timeLeft = 45;
			Projectile.knockBack = 0f;
		}

		public override void AI()
		{
			// Dies only when its CENTER touches a solid block
			if (Collision.SolidCollision(Projectile.Center - new Vector2(TileProbeSize / 2f), TileProbeSize, TileProbeSize))
			{
				VectorHelper.BurstDust(Projectile.Center, 8, DustID.Electric, 4f);
				Projectile.Kill();
				return;
			}

			Projectile.rotation = Projectile.velocity.ToRotation();
			if (Main.rand.NextBool(2))
			{
				Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Electric);
				d.noGravity = true;
				d.velocity *= 0.2f;
			}
			Lighting.AddLight(Projectile.Center, 0.1f, 0.5f, 0.6f);
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			int impact = (int)(Projectile.damage * VectorNPC.ImpactDamageMultiplier);
			target.GetGlobalNPC<VectorNPC>().StartLaunch(target, Projectile.velocity, impact);
		}
	}
}
