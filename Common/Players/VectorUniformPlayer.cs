using System;
using LiminalHuntersMod.Common.GlobalNPCs;
using LiminalHuntersMod.Common.GlobalProjectiles;
using LiminalHuntersMod.Common.Systems;
using LiminalHuntersMod.Content.Buffs;
using LiminalHuntersMod.Content.Items.Armor;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Common.Players
{
	/// <summary>Abilities of the full "Vector Uniform" set: Vector Shove (passive) and Reversal (ultimate, E).</summary>
	public class VectorUniformPlayer : ModPlayer
	{
		// ============ PASSIVE: VECTOR SHOVE ============
		public const int ShoveCooldownTicks = 60 * 4;        // 4 s
		public const float ShoveBaseImpactDamage = 30f;      // scaled by your vector damage bonuses
		public const int ShoveIFrames = 0;                   // >0 = also block contact damage for that many ticks when the shove triggers

		// ============ ULTIMATE: REVERSAL ============
		public const int UltDurationTicks = 60 * 5;          // 5 s
		public const int UltCooldownTicks = 60 * 30;         // 30 s (not specified by you; counts from activation). Change freely.
		public const float UltProjectileDamageMultiplier = 1.8f;
		public const float UltProjectileRadius = 1400f;      // every hostile projectile within this distance is reversed
		public const float UltEnemyRadius = 700f;            // enemies within this distance start hurting themselves the moment E is pressed (no touch needed)

		public static bool IsSetEquipped(Player p)
			=> p.armor[0].type == ModContent.ItemType<VectorUniformCap>()
			&& p.armor[1].type == ModContent.ItemType<VectorUniformJacket>()
			&& p.armor[2].type == ModContent.ItemType<VectorUniformTrousers>();

		public bool SetEquipped => IsSetEquipped(Player);
		public bool UltActive => Player.HasBuff<VectorUltimate>();

		private int UltRemainingTicks
		{
			get
			{
				int idx = Player.FindBuffIndex(ModContent.BuffType<VectorUltimate>());
				return idx >= 0 ? Player.buffTime[idx] : 0;
			}
		}

		// ---------------------------------------------------------------
		public override void ProcessTriggers(TriggersSet triggersSet)
		{
			if (Player.dead || !SetEquipped)
				return;

			if (KeybindSystem.VectorUltimateKey.JustPressed)
				TryActivateUltimate();
		}

		public override void PreUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || Player.dead || !SetEquipped)
				return;

			if (UltActive)
				ReverseTouchingEnemies();
			else
				TryShove();
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || Player.dead || !SetEquipped || !UltActive)
				return;

			ReverseProjectiles();

			if (Main.rand.NextBool(2))
			{
				Vector2 pos = Player.Center + Main.rand.NextVector2CircularEdge(46f, 56f);
				Dust d = Dust.NewDustPerfect(pos, DustID.GreenFairy, Vector2.Zero, 100, default, 1.2f);
				d.noGravity = true;
			}
			Lighting.AddLight(Player.Center, 0.2f, 0.9f, 0.3f);
		}

		// Contact damage is nullified for the whole ult
		public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot)
		{
			if (SetEquipped && UltActive && npc.damage > 0)
				return false;
			return true;
		}

		private bool IsTouching(NPC npc)
			=> npc.active && !npc.friendly && npc.damage > 0 && !npc.dontTakeDamage && npc.Hitbox.Intersects(Player.Hitbox);

		// ============ PASSIVE ============
		private void TryShove()
		{
			if (Player.HasBuff<VectorShoveCooldown>())
				return;

			Vector2 dir = (Main.MouseWorld - Player.Center).SafeNormalize(new Vector2(Player.direction, 0f));
			int impact = (int)Player.GetTotalDamage<VectorDamageClass>().ApplyTo(ShoveBaseImpactDamage);
			bool activated = false;

			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (!IsTouching(npc) || !VectorNPC.CanBeDisplaced(npc))
					continue;

				VectorNPC vn = npc.GetGlobalNPC<VectorNPC>();
				if (vn.Launch > 0 || vn.Stun > 0)
					continue;

				vn.StartLaunch(npc, dir, impact);
				VectorHelper.BurstDust(npc.Center, 10, DustID.Electric, 5f);
				activated = true;
			}

			if (!activated)
				return;

			Player.AddBuff(ModContent.BuffType<VectorShoveCooldown>(), ShoveCooldownTicks);
			if (ShoveIFrames > 0)
			{
				Player.SetImmuneTimeForAllTypes(ShoveIFrames);
				Player.immune = true;
			}
			SoundEngine.PlaySound(SoundID.Item70, Player.Center); // placeholder sound
			VectorHelper.BurstDust(Player.Center, 12, DustID.Electric, 5f);
		}

		// ============ ULTIMATE ============
		private void TryActivateUltimate()
		{
			if (UltActive || Player.HasBuff<VectorUltCooldown>())
			{
				CombatText.NewText(Player.Hitbox, new Color(140, 255, 140), "Ultimate recharging");
				return;
			}

			Player.AddBuff(ModContent.BuffType<VectorUltimate>(), UltDurationTicks);
			Player.AddBuff(ModContent.BuffType<VectorUltCooldown>(), UltCooldownTicks);

			SoundEngine.PlaySound(SoundID.Item29, Player.Center); // placeholder sound
			VectorHelper.BurstDust(Player.Center, 40, DustID.GreenFairy, 9f);

			ReverseNearbyEnemies();
		}

		// Extra: enemies near you are reversed right when the ult starts, without having to touch you
		private void ReverseNearbyEnemies()
		{
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (!npc.active || npc.friendly || npc.damage <= 0 || npc.dontTakeDamage)
					continue;
				if (!VectorHelper.WithinRadius(Player.Center, npc.Hitbox, UltEnemyRadius))
					continue;

				npc.GetGlobalNPC<VectorNPC>().StartReversed(npc, UltDurationTicks, Player.whoAmI);
			}
		}

		private void ReverseTouchingEnemies()
		{
			int remaining = UltRemainingTicks;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (IsTouching(npc))
					npc.GetGlobalNPC<VectorNPC>().StartReversed(npc, remaining, Player.whoAmI);
			}
		}

		private void ReverseProjectiles()
		{
			for (int i = 0; i < Main.maxProjectiles; i++)
			{
				Projectile proj = Main.projectile[i];
				if (!proj.active || !proj.hostile || proj.friendly || proj.damage <= 0)
					continue;
				if (Vector2.Distance(Player.Center, proj.Center) > UltProjectileRadius)
					continue;

				// initial heading: nearest enemy, otherwise straight away from the player
				NPC nearest = null;
				float best = float.MaxValue;
				for (int n = 0; n < Main.maxNPCs; n++)
				{
					NPC npc = Main.npc[n];
					if (!npc.CanBeChasedBy(proj)) continue;
					float d = Vector2.DistanceSquared(proj.Center, npc.Center);
					if (d < best) { best = d; nearest = npc; }
				}
				Vector2 dir = nearest != null
					? (nearest.Center - proj.Center).SafeNormalize(Vector2.UnitX)
					: (proj.Center - Player.Center).SafeNormalize(Vector2.UnitX);

				float speed = Math.Max(proj.velocity.Length(), VectorReflectedProjectile.MinSpeed);

				proj.owner = Player.whoAmI;
				proj.hostile = false;
				proj.friendly = true;
				proj.npcProj = false;
				proj.trap = false;
				proj.DamageType = ModContent.GetInstance<VectorDamageClass>();
				proj.damage = (int)(proj.damage * UltProjectileDamageMultiplier);
				proj.velocity = dir * speed;
				if (proj.timeLeft < 240) proj.timeLeft = 240;
				proj.GetGlobalProjectile<VectorReflectedProjectile>().Homing = true;
				proj.netUpdate = true;

				VectorHelper.BurstDust(proj.Center, 6, DustID.GreenFairy, 3f);
			}
		}
	}
}
