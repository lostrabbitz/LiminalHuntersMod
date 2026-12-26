using System;
using LiminalHuntersMod.Common;
using LiminalHuntersMod.Content.Buffs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Common.GlobalNPCs
{
	/// <summary>Per-enemy state: Vector Charge stacks, launch + stun, and the ultimate's "Reversed" effect.</summary>
	public class VectorNPC : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		// ---- tuning: charge / launch ----
		public const int MaxCharge = 10;
		public const int ChargeDurationTicks = 60 * 8;
		public const int ChargeBurstMultiplier = 5;
		public const int StunTicks = 60 * 2;
		public const int LaunchMaxTicks = 90;
		public const float LaunchSpeed = 14f;
		public const float ImpactDamageMultiplier = 2f;

		// ---- tuning: reversed (ultimate) ----
		public const int ReverseHitIntervalTicks = 18;   // 0.3 s
		public const float ReverseKnockback = 4f;
		public const float ExplosionRadius = 180f;

		// ---- state ----
		public int Charge;
		public int Stun;
		public int Launch;
		public int LaunchImpactDamage;
		private int airTicks;
		private Vector2 lastVelocity;

		public int Reversed;          // ticks left
		private int reverseHitTimer;
		private int reverseDamage;
		private int reverseOwner;

		public override void SetDefaults(NPC npc)
		{
			npc.buffImmune[ModContent.BuffType<VectorCharge>()] = false;
		}

		public static bool CanBeDisplaced(NPC npc)
			=> !npc.boss && !npc.dontTakeDamage && npc.realLife < 0 && npc.aiStyle != NPCAIStyleID.Worm && npc.type != NPCID.TargetDummy;

		// =============== VECTOR CHARGE ===============
		public void AddCharge(NPC npc, Player player, Item item)
		{
			npc.AddBuff(ModContent.BuffType<VectorCharge>(), ChargeDurationTicks);
			Charge++;

			if (Charge < MaxCharge)
				return;

			Charge = 0;
			int type = ModContent.BuffType<VectorCharge>();
			for (int i = 0; i < NPC.maxBuffs; i++)
				if (npc.buffType[i] == type) { npc.DelBuff(i); break; }

			int damage = player.GetWeaponDamage(item) * ChargeBurstMultiplier;
			int dir = Math.Sign(npc.Center.X - player.Center.X);
			if (dir == 0) dir = 1;

			VectorHelper.StrikeNPC(npc, damage, crit: true, knockback: 8f, direction: dir);

			SoundEngine.PlaySound(SoundID.Item74, npc.Center);
			VectorHelper.BurstDust(npc.Center, 30, DustID.Electric, 8f);
		}

		// =============== LAUNCH ===============
		public void StartLaunch(NPC npc, Vector2 direction, int impactDamage)
		{
			if (!CanBeDisplaced(npc))
				return;

			Vector2 v = direction.SafeNormalize(Vector2.UnitX) * LaunchSpeed;
			v.Y -= 3f;
			npc.velocity = v;
			Launch = LaunchMaxTicks;
			airTicks = 0;
			Stun = 0;
			LaunchImpactDamage = impactDamage;
			npc.netUpdate = true;
		}

		private void Impact(NPC npc)
		{
			int dir = Math.Sign(lastVelocity.X);
			if (dir == 0) dir = 1;

			if (Main.netMode != NetmodeID.MultiplayerClient)
				VectorHelper.StrikeNPC(npc, LaunchImpactDamage, crit: false, knockback: 0f, direction: dir);

			Launch = 0;
			Stun = StunTicks;
			npc.velocity = Vector2.Zero;
			npc.netUpdate = true;

			SoundEngine.PlaySound(SoundID.Item14, npc.Center);
			VectorHelper.BurstDust(npc.Center, 25, DustID.Smoke, 6f);
		}

		// =============== REVERSED (ultimate) ===============
		public void StartReversed(NPC npc, int ticks, int ownerIndex)
		{
			if (ticks <= 0) return;
			if (Reversed <= 0)
				reverseHitTimer = 0; // first self-hit lands right away
			Reversed = Math.Max(Reversed, ticks);
			reverseDamage = Math.Max(1, npc.damage);
			reverseOwner = ownerIndex;
			npc.netUpdate = true;
		}

		private void ReverseSelfHit(NPC npc)
		{
			Player owner = Main.player[reverseOwner];
			int dir = owner.active ? Math.Sign(npc.Center.X - owner.Center.X) : Math.Sign(npc.velocity.X);
			if (dir == 0) dir = 1;

			VectorHelper.StrikeNPC(npc, reverseDamage, crit: false, knockback: ReverseKnockback, direction: dir);
			VectorHelper.BurstDust(npc.Center, 6, DustID.GreenFairy, 3f);
		}

		public override void OnKill(NPC npc)
		{
			if (Reversed <= 0)
				return;

			// Dies while reversed => explodes, hurting the enemies around it
			int damage = Math.Clamp(npc.lifeMax / 2, 40, 500);
			SoundEngine.PlaySound(SoundID.Item14, npc.Center);
			VectorHelper.BurstDust(npc.Center, 45, DustID.GreenFairy, 10f);
			VectorHelper.BurstDust(npc.Center, 20, DustID.Smoke, 6f);

			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;

			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC other = Main.npc[i];
				if (other.whoAmI == npc.whoAmI || !other.active || other.friendly || other.dontTakeDamage)
					continue;
				if (Vector2.Distance(other.Center, npc.Center) > ExplosionRadius + Math.Max(other.width, other.height) / 2f)
					continue;

				int dir = Math.Sign(other.Center.X - npc.Center.X);
				if (dir == 0) dir = 1;
				VectorHelper.StrikeNPC(other, damage, crit: false, knockback: 8f, direction: dir);
			}
		}

		public override void DrawEffects(NPC npc, ref Color drawColor)
		{
			if (Reversed <= 0)
				return;

			if (Main.rand.NextBool(2))
			{
				Dust d = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.GreenFairy, 0f, 0f, 100, default, 1.2f);
				d.noGravity = true;
				d.velocity *= 0.5f;
			}
			drawColor = Color.Lerp(drawColor, new Color(120, 255, 120), 0.7f); // green glow
			Lighting.AddLight(npc.Center, 0.2f, 0.8f, 0.2f);
		}

		// =============== AI ===============
		private static void Physics(NPC npc, float drag)
		{
			if (!npc.noGravity)
				npc.velocity.Y = Math.Min(npc.velocity.Y + 0.35f, 12f);
			else
				npc.velocity.Y *= drag;
			npc.velocity.X *= drag;
		}

		public override bool PreAI(NPC npc)
		{
			if (!npc.active)
				return true;

			// Reversed: the enemy hurts itself every 0.3 s
			if (Reversed > 0)
			{
				Reversed--;
				reverseHitTimer--;
				if (reverseHitTimer <= 0)
				{
					reverseHitTimer = ReverseHitIntervalTicks;
					if (Main.netMode != NetmodeID.MultiplayerClient)
					{
						ReverseSelfHit(npc);
						if (!npc.active)
							return true;
					}
				}
			}

			if (Launch > 0)
			{
				airTicks++;
				if (airTicks >= 3)
				{
					bool wall = npc.collideX && Math.Abs(lastVelocity.X) > 2f;
					bool floor = npc.collideY && lastVelocity.Y > 0f;
					bool ceiling = npc.collideY && lastVelocity.Y < -2f;
					if (wall || floor || ceiling)
					{
						Impact(npc);
						return false;
					}
				}

				Launch--;
				Physics(npc, 0.995f);
				lastVelocity = npc.velocity;
				return false;
			}

			if (Stun > 0)
			{
				Stun--;
				Physics(npc, 0.85f);
				if (Main.rand.NextBool(6))
				{
					Dust d = Dust.NewDustDirect(npc.position, npc.width, 4, DustID.YellowStarDust);
					d.noGravity = true;
					d.velocity = new Vector2(0f, -1f);
				}
				return false;
			}

			return true;
		}

		public override void PostAI(NPC npc)
		{
			if (Charge > 0 && !npc.HasBuff<VectorCharge>())
				Charge = 0;
		}

		public override bool CanHitPlayer(NPC npc, Player target, ref int cooldownSlot)
			=> Stun <= 0;

		public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (Charge > 0)
			{
				Utils.DrawBorderString(spriteBatch, Charge + "/" + MaxCharge,
					npc.Top - screenPos - new Vector2(0f, 14f), Color.Cyan, 0.8f, 0.5f, 0.5f);
			}
		}
	}
}
