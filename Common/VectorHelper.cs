using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Common
{
	public static class VectorHelper
	{
		/// <summary>
		/// Deals an exact amount of Vector damage (the number passed is the final number; defense is NOT applied,
		/// which is intentional for "impact" style hits). Synced in multiplayer.
		/// </summary>
		public static int StrikeNPC(NPC npc, int damage, bool crit, float knockback, int direction)
		{
			var hit = new NPC.HitInfo
			{
				Damage = damage,
				SourceDamage = damage,
				DamageType = ModContent.GetInstance<VectorDamageClass>(),
				Crit = crit,
				HitDirection = direction,
				Knockback = knockback
			};
			int dealt = npc.StrikeNPC(hit);
			if (Main.netMode != NetmodeID.SinglePlayer)
				NetMessage.SendStrikeNPC(npc, hit);
			return dealt;
		}

		public static void BurstDust(Vector2 center, int count, int dustType, float speed)
		{
			for (int i = 0; i < count; i++)
			{
				Vector2 v = Main.rand.NextVector2CircularEdge(speed, speed) * Main.rand.NextFloat(0.5f, 1f);
				Dust d = Dust.NewDustPerfect(center, dustType, v, 0, default, Main.rand.NextFloat(1f, 1.6f));
				d.noGravity = true;
			}
		}

		/// <summary>Distance from a point to the closest point of a rectangle (0 if inside).</summary>
		public static bool WithinRadius(Vector2 center, Rectangle rect, float radius)
		{
			Vector2 closest = Vector2.Clamp(center, rect.TopLeft(), rect.BottomRight());
			return Vector2.DistanceSquared(center, closest) <= radius * radius;
		}
	}
}
