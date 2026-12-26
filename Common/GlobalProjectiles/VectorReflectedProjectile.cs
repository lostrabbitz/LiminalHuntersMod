using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Common.GlobalProjectiles
{
	/// <summary>Marks projectiles converted by the Vector Uniform ultimate so they steer toward the nearest enemy.</summary>
	public class VectorReflectedProjectile : GlobalProjectile
	{
		public override bool InstancePerEntity => true;

		public const float SeekRange = 900f;
		public const float Steering = 0.18f;   // 0..1, how sharply it turns toward the target each tick
		public const float MinSpeed = 12f;

		public bool Homing;

		public override void PostAI(Projectile projectile)
		{
			if (!Homing || !projectile.friendly || !projectile.active)
				return;

			NPC target = null;
			float best = SeekRange * SeekRange;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (!npc.CanBeChasedBy(projectile))
					continue;
				float d = Vector2.DistanceSquared(projectile.Center, npc.Center);
				if (d < best) { best = d; target = npc; }
			}
			if (target == null)
				return;

			float speed = Math.Max(projectile.velocity.Length(), MinSpeed);
			Vector2 desired = (target.Center - projectile.Center).SafeNormalize(projectile.velocity) * speed;
			projectile.velocity = Vector2.Lerp(projectile.velocity, desired, Steering).SafeNormalize(projectile.velocity) * speed;
		}
	}
}
