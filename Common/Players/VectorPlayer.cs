using LiminalHuntersMod.Common.Systems;
using LiminalHuntersMod.Content.Items.Weapons;
using LiminalHuntersMod.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Common.Players
{
	public class VectorPlayer : ModPlayer
	{
		// ================= PARRY TUNING =================
		public const float ParryRadius = 130f;              // px (16px = 1 tile)
		public const int ParryCooldownTicks = 60 * 3;       // 3 s
		public const int ParryDurationTicks = 36;           // 0.6 s (pose + effect)
		public const float ParryEnemyMultiplier = 1.5f;     // enemy contact damage x1.5 (+ saber damage)
		public const float ParryProjectileMultiplier = 1.8f;
		public const float ParryProjectileMinSpeed = 12f;
		public const int ParryIFrames = 30;                 // brief invulnerability after a successful parry (set 0 to disable)

		// Parry sound: placeholder (vanilla). To use your own, drop a .wav/.ogg at Assets/Sounds/ParrySound.wav and use:
		//   new SoundStyle("LiminalHuntersMod/Assets/Sounds/ParrySound")
		public static readonly SoundStyle ParrySound = SoundID.Item37 with { Volume = 0.9f };

		// ================= PARRY POSE TUNING =================
		public const float ArmAngleDegrees = 45f;           // arm raised 45° above horizontal, pointing forward
		public const float ArmLength = 14f;                 // shoulder -> hand distance
		public static readonly Vector2 ShoulderOffset = new Vector2(0f, -8f);
		/// <summary>Where the handle is inside the 69x69 sprite, measured in from the BOTTOM-LEFT corner.</summary>
		public static readonly Vector2 HandleInset = new Vector2(6f, 6f);

		// ================= Q PROJECTILE TUNING =================
		public const int ProjectileCooldownTicks = 90;      // 1.5 s (you didn't specify one, change freely)
		public const float ProjectileSpeed = 14f;

		// ================= STATE =================
		public int ParryTicks;
		public int ParryCooldown;
		public int ParryDirection = 1;
		public int ProjectileCooldown;
		public int SwingLock;

		public bool IsParrying => ParryTicks > 0;
		public bool HoldingSaber => Player.HeldItem != null && Player.HeldItem.type == ModContent.ItemType<VectorSaber>();

		public override void ProcessTriggers(TriggersSet triggersSet)
		{
			if (Player.dead || !HoldingSaber)
				return;

			// Right click = parry (handled here so it never interferes with the normal swing)
			if (PlayerInput.Triggers.JustPressed.MouseRight && !Player.mouseInterface && !Main.playerInventory)
				TryParry();

			if (KeybindSystem.VectorProjectileKey.JustPressed)
				TryVectorProjectile();
		}

		public override void PostUpdate()
		{
			if (ParryCooldown > 0) ParryCooldown--;
			if (ProjectileCooldown > 0) ProjectileCooldown--;
			if (SwingLock > 0) SwingLock--;

			if (ParryTicks > 0)
			{
				if (!HoldingSaber || Player.dead)
				{
					ParryTicks = 0;
					return;
				}
				ParryTicks--;
				Player.direction = ParryDirection;
				Player.itemAnimation = 0;
				Player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, GetArmDirection().ToRotation() - MathHelper.PiOver2);
			}
		}

		public Vector2 GetArmDirection()
		{
			float a = MathHelper.ToRadians(ArmAngleDegrees);
			return new Vector2(ParryDirection * (float)System.Math.Cos(a), -(float)System.Math.Sin(a));
		}

		public Vector2 GetHandPosition()
			=> Player.MountedCenter + ShoulderOffset + GetArmDirection() * ArmLength;

		// ==================================================================
		//  PARRY
		// ==================================================================
		private void TryParry()
		{
			if (ParryCooldown > 0 || ParryTicks > 0)
				return;

			Vector2 cursor = Main.MouseWorld; // "last known cursor location" at the moment of the parry
			ParryDirection = cursor.X >= Player.Center.X ? 1 : -1;
			Player.direction = ParryDirection;
			ParryTicks = ParryDurationTicks;
			ParryCooldown = ParryCooldownTicks;

			int saberDamage = Player.GetWeaponDamage(Player.HeldItem);
			bool success = false;

			// ---- Enemies: every enemy inside the area is handled independently ----
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (!npc.active || npc.friendly || npc.dontTakeDamage || npc.damage <= 0)
					continue;
				if (!VectorHelper.WithinRadius(Player.Center, npc.Hitbox, ParryRadius))
					continue;

				int returned = (int)(npc.damage * ParryEnemyMultiplier) + saberDamage;
				int dir = System.Math.Sign(npc.Center.X - Player.Center.X);
				if (dir == 0) dir = ParryDirection;

				VectorHelper.StrikeNPC(npc, returned, crit: false, knockback: 6f, direction: dir);
				VectorHelper.BurstDust(npc.Center, 12, DustID.Electric, 6f);
				success = true;
			}

			// ---- Projectiles: every hostile projectile inside the area is converted independently ----
			for (int i = 0; i < Main.maxProjectiles; i++)
			{
				Projectile proj = Main.projectile[i];
				if (!proj.active || !proj.hostile || proj.friendly || proj.damage <= 0)
					continue;
				if (!VectorHelper.WithinRadius(Player.Center, proj.Hitbox, ParryRadius))
					continue;

				float speed = System.Math.Max(proj.velocity.Length(), ParryProjectileMinSpeed);
				Vector2 dir = (cursor - proj.Center).SafeNormalize(new Vector2(ParryDirection, 0f));

				proj.owner = Player.whoAmI;
				proj.hostile = false;
				proj.friendly = true;
				proj.npcProj = false;
				proj.trap = false;
				proj.DamageType = ModContent.GetInstance<VectorDamageClass>();
				proj.damage = (int)(proj.damage * ParryProjectileMultiplier);
				proj.velocity = dir * speed;
				if (proj.timeLeft < 60) proj.timeLeft = 60;
				proj.netUpdate = true;

				VectorHelper.BurstDust(proj.Center, 8, DustID.Electric, 4f);
				success = true;
			}

			if (success && ParryIFrames > 0)
			{
				Player.SetImmuneTimeForAllTypes(ParryIFrames);
				Player.immune = true;
			}

			// Sound + 0.6s sprite effect (always plays on activation; wrap in `if (success)` if you only want it on a real parry)
			SoundEngine.PlaySound(ParrySound, Player.Center);
			Projectile.NewProjectile(Player.GetSource_ItemUse(Player.HeldItem), Player.Center, Vector2.Zero,
				ModContent.ProjectileType<ParryEffect>(), 0, 0f, Player.whoAmI);
		}

		// ==================================================================
		//  Q : VECTOR PROJECTILE
		// ==================================================================
		private void TryVectorProjectile()
		{
			if (ProjectileCooldown > 0 || ParryTicks > 0)
				return;

			Vector2 toCursor = (Main.MouseWorld - Player.Center).SafeNormalize(new Vector2(Player.direction, 0f));
			Player.direction = toCursor.X >= 0f ? 1 : -1;

			// Force a swing animation
			Player.itemAnimation = Player.itemAnimationMax = VectorSaber.SwingTicks;
			Player.itemTime = VectorSaber.SwingTicks;
			SwingLock = VectorSaber.SwingTicks + VectorSaber.RecoveryTicks;
			ProjectileCooldown = ProjectileCooldownTicks;

			SoundEngine.PlaySound(SoundID.Item1, Player.Center);
			Projectile.NewProjectile(Player.GetSource_ItemUse(Player.HeldItem), Player.Center, toCursor * ProjectileSpeed,
				ModContent.ProjectileType<VectorWave>(), Player.GetWeaponDamage(Player.HeldItem), 0f, Player.whoAmI);
		}
	}
}
