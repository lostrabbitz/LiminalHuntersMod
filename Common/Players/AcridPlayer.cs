using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using LiminalHuntersMod.Content.DamageClasses;
using LiminalHuntersMod.Content.Items.Mounts;
using LiminalHuntersMod.Content.Projectiles.Transformations;
using LiminalHuntersMod.Common.Systems;

namespace LiminalHuntersMod.Common.Players
{
    public class AcridPlayer : ModPlayer
    {
        public struct LeapAfterimage
        {
            public Vector2 WorldPosition;
            public int JumpFrame;
            public int Direction;
            public int TimeLeft;
            public int MaxTime;
        }

        private readonly List<LeapAfterimage> leapAfterimages = new List<LeapAfterimage>();
        public IReadOnlyList<LeapAfterimage> LeapAfterimages => leapAfterimages;
        public bool IsAcrid => Player.mount.Active && Player.mount.Type == ModContent.MountType<AcridMount>();

        // --- COOLDOWN & CHARGE CONSTANTS ---
        public const int PrimaryMaxCooldown = 24;
        public const int SecondaryMaxCooldown = 150;
        public const int UtilityMaxCooldown = 300;
        public const int SpecialMaxCooldown = 420;

        public const int SecondaryMaxCharges = 1;
        public const int UtilityMaxCharges = 1; // Change to 2 for RoR2's 2-charge Caustic Leap
        public const int SpecialMaxCharges = 1;

        // --- NORMAL ANIMATION ---
        public int acridFrame;
        public int acridFrameCounter;

        // --- JUMP / FALL ANIMATION ---
        public bool IsAirborne { get; private set; }
        public int acridJumpFrame = 0;
        private float prevVelocityY = 0f;
        private const float JumpPeakThreshold = 2f;

        // --- PRIMARY (SLASH/BITE) ANIMATION ---
        public bool IsSlashing => primaryAnimTimer > 0;
        public int primaryAnimTimer = 0;
        public int acridPrimaryFrame = 0;
        public int primaryVariant = 1;
        public const int PrimaryTotalFrames = 6;
        public const int PrimaryTicksPerFrame = 4;
        private int currentPrimaryAnimDuration = PrimaryTotalFrames * PrimaryTicksPerFrame;
        private bool hasSpawnedPrimaryHitbox = false;

        // --- SECONDARY (SPIT) ANIMATION ---
        public bool IsSpitting => secondaryAnimTimer > 0;
        public int secondaryAnimTimer = 0;
        public int acridSpitFrame = 0;
        public const int SpitTotalFrames = 9;
        public const int SpitTicksPerFrame = 4;
        private bool hasSpawnedSpit = false;
        private Vector2 savedSpitAim;

        // --- SPECIAL (EPIDEMIC) ANIMATION ---
        public bool IsUsingSpecial => specialAnimTimer > 0;
        public int specialAnimTimer = 0;
        public int acridSpecialFrame = 0;
        public const int SpecialTotalFrames = 11;
        public const int SpecialTicksPerFrame = 4;
        private bool hasSpawnedSpecial = false;
        private Vector2 savedSpecialAim;

        // --- UTILITY (CAUSTIC LEAP) ---
        public bool IsLeaping { get; private set; }
        private int leapElapsed = 0;
        private int leapImmuneTimer = 0;
        private Vector2 leapPreMoveVelocity;
        private const int LeapGraceTicks = 5;
        private const int LeapMaxDuration = 180;

        // --- COOLDOWNS & CHARGES ---
        private int primaryCooldown;
        private int secondaryCooldown;
        private int utilityCooldown;
        private int specialCooldown;

        private int secondaryCharges = SecondaryMaxCharges;
        private int utilityCharges = UtilityMaxCharges;
        private int specialCharges = SpecialMaxCharges;

        // --- HUD READ-ONLY PROPERTIES ---
        public int PrimaryCooldown => primaryCooldown;
        public int SecondaryCooldown => secondaryCooldown;
        public int UtilityCooldown => utilityCooldown;
        public int SpecialCooldown => specialCooldown;

        public int PrimaryCharges => primaryCooldown <= 0 ? 1 : 0;
        public int SecondaryCharges => secondaryCharges;
        public int UtilityCharges => utilityCharges;
        public int SpecialCharges => specialCharges;

        // Dynamic maxes (useful for AcridSkillHudSystem if Morpher accessories boost charges/CDR)
        public int CurrentSecondaryMaxCharges => SecondaryMaxCharges + Player.GetModPlayer<MorpherPlayer>().BonusSecondaryCharges;
        public int CurrentUtilityMaxCharges => UtilityMaxCharges + Player.GetModPlayer<MorpherPlayer>().BonusUtilityCharges;
        public int CurrentSpecialMaxCharges => SpecialMaxCharges + Player.GetModPlayer<MorpherPlayer>().BonusSpecialCharges;

        public int CurrentSecondaryMaxCooldown => Player.GetModPlayer<MorpherPlayer>().ScaleCooldown(SecondaryMaxCooldown);
        public int CurrentUtilityMaxCooldown => Player.GetModPlayer<MorpherPlayer>().ScaleCooldown(UtilityMaxCooldown);
        public int CurrentSpecialMaxCooldown => Player.GetModPlayer<MorpherPlayer>().ScaleCooldown(SpecialMaxCooldown);

        public float PrimaryActiveProgress => IsSlashing ? primaryAnimTimer / (float)Math.Max(1, currentPrimaryAnimDuration) : 0f;
        public float SecondaryActiveProgress => IsSpitting ? secondaryAnimTimer / (float)(SpitTotalFrames * SpitTicksPerFrame) : 0f;
        public float UtilityActiveProgress => IsLeaping ? Math.Clamp(1f - (leapElapsed / (float)LeapMaxDuration), 0f, 1f) : 0f;
        public float SpecialActiveProgress => IsUsingSpecial ? specialAnimTimer / (float)(SpecialTotalFrames * SpecialTicksPerFrame) : 0f;

        public override void OnEnterWorld()
        {
            primaryCooldown = 0;
            secondaryCooldown = 0;
            utilityCooldown = 0;
            specialCooldown = 0;
            secondaryCharges = SecondaryMaxCharges;
            utilityCharges = UtilityMaxCharges;
            specialCharges = SpecialMaxCharges;
        }

        public override bool CanUseItem(Item item)
        {
            if (IsAcrid)
                return false;

            return base.CanUseItem(item);
        }

        public override void HideDrawLayers(PlayerDrawSet drawInfo)
        {
            if (IsAcrid)
            {
                PlayerDrawLayers.Head.Hide();
                PlayerDrawLayers.HeadBack.Hide();
                PlayerDrawLayers.Torso.Hide();
                PlayerDrawLayers.Leggings.Hide();
                PlayerDrawLayers.Skin.Hide();
                PlayerDrawLayers.HairBack.Hide();
                PlayerDrawLayers.ArmorLongCoat.Hide();

                PlayerDrawLayers.HeldItem.Hide();
                PlayerDrawLayers.ArmOverItem.Hide();

                PlayerDrawLayers.Wings.Hide();
                PlayerDrawLayers.FaceAcc.Hide();
                PlayerDrawLayers.NeckAcc.Hide();
                PlayerDrawLayers.BackAcc.Hide();
                PlayerDrawLayers.Backpacks.Hide();
                PlayerDrawLayers.FrontAccFront.Hide();
                PlayerDrawLayers.HandOnAcc.Hide();
                PlayerDrawLayers.OffhandAcc.Hide();
                PlayerDrawLayers.Shield.Hide();
                PlayerDrawLayers.Shoes.Hide();
                PlayerDrawLayers.Tails.Hide();
                PlayerDrawLayers.WaistAcc.Hide();
                PlayerDrawLayers.BalloonAcc.Hide();

                PlayerDrawLayers.SolarShield.Hide();
                PlayerDrawLayers.BeetleBuff.Hide();
            }
        }

        public override void ResetEffects()
        {
            if (leapImmuneTimer > 0)
                leapImmuneTimer--;
        }

        public override void PostUpdateBuffs()
        {
            // Runs before PostUpdateEquips so MorpherPlayer knows we are morphed
            if (IsAcrid)
                Player.GetModPlayer<MorpherPlayer>().IsTransformed = true;
        }

        private static void UpdateChargeCooldown(ref int cooldown, ref int charges, int maxCharges, int maxCooldown)
        {
            if (charges >= maxCharges)
            {
                charges = maxCharges;
                cooldown = 0;
                return;
            }

            if (cooldown > 0)
            {
                cooldown--;
                if (cooldown <= 0)
                {
                    charges++;
                    if (charges < maxCharges)
                        cooldown = maxCooldown;
                }
            }
            else
            {
                // Starts charging if maxCharges increased via an accessory
                cooldown = maxCooldown;
            }
        }

        public override void SetControls()
        {
            if (IsAcrid && IsLeaping)
            {
                Player.controlUseItem = false;
                Player.controlUseTile = false;
                Player.controlHook = false;
                Player.controlThrow = false;
                Player.controlMount = false;
                Player.controlQuickHeal = false;
                Player.controlQuickMana = false;
            }
        }

        public override void PostUpdateRunSpeeds()
        {
            if (IsAcrid && IsLeaping)
            {
                Player.maxRunSpeed = Math.Max(Player.maxRunSpeed * 1.75f, 14f);
                Player.accRunSpeed = Math.Max(Player.accRunSpeed * 1.75f, 14f);
                Player.runAcceleration *= 1.5f;
                Player.runSlowdown *= 0.2f;
                Player.maxFallSpeed = Math.Max(Player.maxFallSpeed, 22f);
                Player.gravity *= 0.85f;
                Player.noFallDmg = true;
            }
        }

        public override void PreUpdateMovement()
        {
            if (IsAcrid && IsLeaping)
            {
                leapPreMoveVelocity = Player.velocity;
            }
        }

        public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot)
        {
            if (IsAcrid && (IsLeaping || leapImmuneTimer > 0))
                return false;

            return base.CanBeHitByNPC(npc, ref cooldownSlot);
        }

        public override void PostUpdate()
        {
            MorpherPlayer morpher = Player.GetModPlayer<MorpherPlayer>();

            if (!Player.dead)
            {
                if (primaryCooldown > 0)
                    primaryCooldown--;

                UpdateChargeCooldown(ref secondaryCooldown, ref secondaryCharges, CurrentSecondaryMaxCharges, CurrentSecondaryMaxCooldown);
                UpdateChargeCooldown(ref utilityCooldown, ref utilityCharges, CurrentUtilityMaxCharges, CurrentUtilityMaxCooldown);
                UpdateChargeCooldown(ref specialCooldown, ref specialCharges, CurrentSpecialMaxCharges, CurrentSpecialMaxCooldown);
            }

            if (!IsAcrid || Player.dead)
            {
                acridFrame = 0;
                acridFrameCounter = 0;
                IsAirborne = false;
                acridJumpFrame = 0;
                prevVelocityY = 0f;
                primaryAnimTimer = 0;
                secondaryAnimTimer = 0;
                specialAnimTimer = 0;
                hasSpawnedPrimaryHitbox = false;
                hasSpawnedSpit = false;
                hasSpawnedSpecial = false;
                IsLeaping = false;
                leapElapsed = 0;
                leapImmuneTimer = 0;

                if (Player.dead)
                {
                    primaryCooldown = 0;
                    secondaryCooldown = 0;
                    utilityCooldown = 0;
                    specialCooldown = 0;
                    secondaryCharges = CurrentSecondaryMaxCharges;
                    utilityCharges = CurrentUtilityMaxCharges;
                    specialCharges = CurrentSpecialMaxCharges;
                }
                leapAfterimages.Clear();
                return;
            }

            if (IsUsingSpecial || IsSpitting || IsSlashing || IsLeaping)
            {
                Player.direction = abilityDirection;
            }

            UpdateAnimation();
            prevVelocityY = Player.velocity.Y;

            // Fade out active Caustic Leap afterimages
            for (int i = leapAfterimages.Count - 1; i >= 0; i--)
            {
                LeapAfterimage ghost = leapAfterimages[i];
                ghost.TimeLeft--;
                if (ghost.TimeLeft <= 0)
                    leapAfterimages.RemoveAt(i);
                else
                    leapAfterimages[i] = ghost;
            }

            if (IsLeaping)
            {
                UpdateCausticLeap();
                return;
            }

            Vector2 mouseAim = (Main.MouseWorld - Player.Center).SafeNormalize(Vector2.UnitX * Player.direction);

            // 1. Primary: Festering Wounds (Left-Click)
            if (Player.controlUseItem && primaryCooldown <= 0 && !IsSpitting && !IsUsingSpecial)
            {
                abilityDirection = mouseAim.X >= 0 ? 1 : -1;
                Player.direction = abilityDirection;

                float attackSpeed = Math.Max(0.5f, Player.GetTotalAttackSpeed<MorpherDamageClass>());
                int scaledPrimaryCooldown = Math.Max(PrimaryTotalFrames, (int)(PrimaryMaxCooldown / attackSpeed));

                primaryCooldown = scaledPrimaryCooldown;
                currentPrimaryAnimDuration = scaledPrimaryCooldown;
                primaryVariant = Main.rand.NextBool() ? 1 : 2;
                primaryAnimTimer = currentPrimaryAnimDuration;
                hasSpawnedPrimaryHitbox = false;
            }

            // 2. Secondary: Corrosive Spit (Right-Click)
            if (Player.controlUseTile && secondaryCharges > 0 && !IsUsingSpecial && !IsSlashing)
            {
                abilityDirection = mouseAim.X >= 0 ? 1 : -1;
                Player.direction = abilityDirection;
                secondaryCharges--;
                if (secondaryCooldown <= 0)
                    secondaryCooldown = CurrentSecondaryMaxCooldown;

                secondaryAnimTimer = SpitTotalFrames * SpitTicksPerFrame;
                hasSpawnedSpit = false;
                savedSpitAim = mouseAim;
            }

            // 3. Utility: Caustic Leap (Shift Key)
            if (AcridKeybinds.UtilityKey.JustPressed && utilityCharges > 0 && !IsSpitting && !IsUsingSpecial)
            {
                primaryAnimTimer = 0;
                hasSpawnedPrimaryHitbox = false;

                abilityDirection = mouseAim.X >= 0 ? 1 : -1;
                Player.direction = abilityDirection;
                UseUtility(mouseAim);
                utilityCharges--;
                if (utilityCooldown <= 0)
                    utilityCooldown = CurrentUtilityMaxCooldown;
            }

            // 4. Special: Epidemic (Q Key)
            if (AcridKeybinds.SpecialKey.JustPressed && specialCharges > 0 && !IsSpitting && !IsSlashing)
            {
                abilityDirection = mouseAim.X >= 0 ? 1 : -1;
                Player.direction = abilityDirection;
                specialCharges--;
                if (specialCooldown <= 0)
                    specialCooldown = CurrentSpecialMaxCooldown;

                specialAnimTimer = SpecialTotalFrames * SpecialTicksPerFrame;
                hasSpawnedSpecial = false;
                savedSpecialAim = mouseAim;
            }
        }

        private void UpdateCausticLeap()
        {
            leapElapsed++;
            if (!Main.dedServ && leapElapsed % 2 == 1)
            {
                leapAfterimages.Add(new LeapAfterimage
                {
                    WorldPosition = Player.position + new Vector2(Player.width / 2f, Player.height + Player.gfxOffY),
                    JumpFrame = acridJumpFrame,
                    Direction = Player.direction,
                    TimeLeft = 14,
                    MaxTime = 14
                });
            }
            Player.noFallDmg = true;

            if (Main.rand.NextBool(2))
            {
                int dust = Dust.NewDust(Player.position, Player.width, Player.height, DustID.CursedTorch, 0f, 0f, 100, default, 1.4f);
                Main.dust[dust].noGravity = true;
                Main.dust[dust].velocity *= 0.3f;
            }

            bool hitEnemy = false;
            Rectangle hitCheckBox = Player.Hitbox;
            hitCheckBox.Inflate(4, 4);

            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.friendly && !npc.dontTakeDamage && npc.lifeMax > 5 && hitCheckBox.Intersects(npc.Hitbox))
                {
                    hitEnemy = true;
                    break;
                }
            }

            bool hitSolidBlock = false;
            if (leapElapsed >= LeapGraceTicks)
            {
                if (Collision.SolidCollision(Player.position - new Vector2(2f, 2f), Player.width + 4, Player.height + 4))
                {
                    hitSolidBlock = true;
                }
                else if (leapPreMoveVelocity.Y > 0.5f && Player.velocity.Y == 0f)
                {
                    if (Collision.TileCollision(Player.position, new Vector2(0f, 4f), Player.width, Player.height, fallThrough: Player.controlDown).Y < 4f)
                    {
                        hitSolidBlock = true;
                    }
                }
            }

            if (hitEnemy || hitSolidBlock || leapElapsed >= LeapMaxDuration)
            {
                TriggerLeapImpact(hitEnemy, hitSolidBlock);
            }
        }

        private void TriggerLeapImpact(bool hitEnemy, bool hitSolidBlock)
        {
            IsLeaping = false;
            leapElapsed = 0;

            if (hitEnemy)
            {
                leapImmuneTimer = 15;
                if (!hitSolidBlock)
                {
                    Player.velocity = new Vector2(Player.velocity.X * 0.25f, -6f);
                }
            }

            SoundEngine.PlaySound(SoundID.Item14, Player.Center);

            for (int i = 0; i < 25; i++)
            {
                Vector2 dustVel = Main.rand.NextVector2CircularEdge(6f, 6f) * Main.rand.NextFloat(0.6f, 1.3f);
                int dust = Dust.NewDust(Player.Center, 0, 0, DustID.CursedTorch, dustVel.X, dustVel.Y, 100, default, 1.8f);
                Main.dust[dust].noGravity = true;
            }

            if (Main.myPlayer != Player.whoAmI) return;

            IEntitySource source = Player.GetSource_FromThis();

            int shockwaveDmg = (int)Player.GetTotalDamage<MorpherDamageClass>().ApplyTo(110);
            float shockwaveKb = Player.GetTotalKnockback<MorpherDamageClass>().ApplyTo(8f);
            Projectile.NewProjectile(source, Player.Center, Vector2.Zero, ModContent.ProjectileType<AcridLeapShockwave>(), shockwaveDmg, shockwaveKb, Player.whoAmI);

            int auraDmg = (int)Player.GetTotalDamage<MorpherDamageClass>().ApplyTo(25);
            Vector2 auraPos = hitSolidBlock ? Player.Bottom - new Vector2(0f, 16f) : Player.Center;
            Projectile.NewProjectile(source, auraPos, Vector2.Zero, ModContent.ProjectileType<AcridAcidAura>(), auraDmg, 0f, Player.whoAmI);
        }

        private int abilityDirection = 1;
        private void UpdateAnimation()
        {
            bool hasFloorBelow = Collision.TileCollision(
                Player.position,
                new Vector2(0f, 2f * Player.gravDir),
                Player.width,
                Player.height,
                fallThrough: Player.controlDown,
                gravDir: (int)Player.gravDir
            ).Y != 2f * Player.gravDir;

            bool onGround = Player.velocity.Y == 0f && (hasFloorBelow || prevVelocityY == 0f);
            IsAirborne = !onGround && Player.grapCount == 0 && !Player.pulley;

            if (IsAirborne)
            {
                float verticalVel = Player.velocity.Y * Player.gravDir;

                if (verticalVel < -JumpPeakThreshold)
                    acridJumpFrame = 0;
                else if (verticalVel <= JumpPeakThreshold)
                    acridJumpFrame = 1;
                else
                    acridJumpFrame = 2;
            }

            if (specialAnimTimer > 0)
            {
                specialAnimTimer--;
                int elapsed = (SpecialTotalFrames * SpecialTicksPerFrame) - specialAnimTimer;
                acridSpecialFrame = Math.Clamp(elapsed / SpecialTicksPerFrame, 0, SpecialTotalFrames - 1);

                if (!hasSpawnedSpecial && acridSpecialFrame >= 5)
                {
                    UseSpecial(savedSpecialAim);
                    hasSpawnedSpecial = true;
                }
                return;
            }

            if (secondaryAnimTimer > 0)
            {
                secondaryAnimTimer--;
                int elapsed = (SpitTotalFrames * SpitTicksPerFrame) - secondaryAnimTimer;
                acridSpitFrame = Math.Clamp(elapsed / SpitTicksPerFrame, 0, SpitTotalFrames - 1);

                if (!hasSpawnedSpit && acridSpitFrame >= 5)
                {
                    UseSecondary(savedSpitAim);
                    hasSpawnedSpit = true;
                }
                return;
            }

            if (primaryAnimTimer > 0)
            {
                primaryAnimTimer--;
                int elapsed = currentPrimaryAnimDuration - primaryAnimTimer;
                float progress = elapsed / (float)Math.Max(1, currentPrimaryAnimDuration);
                acridPrimaryFrame = Math.Clamp((int)(progress * PrimaryTotalFrames), 0, PrimaryTotalFrames - 1);

                if (!hasSpawnedPrimaryHitbox && acridPrimaryFrame >= 2)
                {
                    SpawnPrimaryHitbox();
                    hasSpawnedPrimaryHitbox = true;
                }
                return;
            }

            if (IsAirborne || IsLeaping)
            {
                acridFrame = 0;
                acridFrameCounter = 0;
                return;
            }

            bool isMoving = Math.Abs(Player.velocity.X) > 0.5f;

            if (isMoving)
            {
                acridFrameCounter++;
                if (acridFrameCounter >= 6)
                {
                    acridFrameCounter = 0;
                    acridFrame++;
                    if (acridFrame > 9)
                        acridFrame = 1;
                }
            }
            else
            {
                acridFrame = 0;
                acridFrameCounter = 0;
            }
        }

        private void SpawnPrimaryHitbox()
        {
            if (Main.myPlayer != Player.whoAmI) return;

            IEntitySource source = Player.GetSource_FromThis();
            int dmg = (int)Player.GetTotalDamage<MorpherDamageClass>().ApplyTo(45);
            float kb = Player.GetTotalKnockback<MorpherDamageClass>().ApplyTo(5f);

            Vector2 spawnPos = Player.Center + new Vector2(Player.direction * 36f, 0f);
            Projectile.NewProjectile(source, spawnPos, Vector2.Zero, ModContent.ProjectileType<AcridSlash>(), dmg, kb, Player.whoAmI);
        }

        private void UseSecondary(Vector2 aim)
        {
            if (Main.myPlayer != Player.whoAmI) return;

            IEntitySource source = Player.GetSource_FromThis();
            int dmg = (int)Player.GetTotalDamage<MorpherDamageClass>().ApplyTo(90);
            float kb = Player.GetTotalKnockback<MorpherDamageClass>().ApplyTo(4f);
            Vector2 spawnPos = Player.Center + new Vector2(Player.direction * 20f, -6f);

            Projectile.NewProjectile(source, spawnPos, aim * 14f, ModContent.ProjectileType<AcridSpit>(), dmg, kb, Player.whoAmI);
        }

        private void UseUtility(Vector2 aim)
        {
            IsLeaping = true;
            leapElapsed = 0;

            float leapSpeed = 18f;
            Vector2 launchVelocity = aim * leapSpeed;

            if (aim.Y < 0.4f)
                launchVelocity.Y -= 5f;

            if (aim.Y <= 0.1f && launchVelocity.Y > -12f)
                launchVelocity.Y = -12f;

            Player.velocity = launchVelocity;
        }

        private void UseSpecial(Vector2 aim)
        {
            if (Main.myPlayer != Player.whoAmI) return;

            IEntitySource source = Player.GetSource_FromThis();
            int dmg = (int)Player.GetTotalDamage<MorpherDamageClass>().ApplyTo(110);
            float kb = Player.GetTotalKnockback<MorpherDamageClass>().ApplyTo(2f);
            Vector2 spawnPos = Player.Center + new Vector2(Player.direction * 22f, -8f);

            Projectile.NewProjectile(source, spawnPos, aim * 11f, ModContent.ProjectileType<AcridEpidemic>(), dmg, kb, Player.whoAmI);
        }
    }
}