using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using LiminalHuntersMod.Content.DamageClasses;

namespace LiminalHuntersMod.Content.Projectiles.Transformations
{
    public class AcridEpidemic : ModProjectile
    {
        // If your PNG is NOT named "AcridEpidemic.png" inside the Projectiles folder,
        // uncomment the line below and replace "YourSpriteName" with your actual PNG name:
        // public override string Texture => "AcridMod/Projectiles/YourSpriteName";

        // 30m in Risk of Rain 2 ≈ 30 tiles (480 pixels) in Terraria
        private const float SpreadRange = 480f;
        private const int MaxSpreadsPerCast = 20;
        private const int MaxBranchesPerHit = 2;
        private const int PoisonDurationTicks = 600; // 10 seconds (60 ticks/sec)

        private class EpidemicChainState
        {
            public readonly HashSet<int> AffectedNPCs = new HashSet<int>();
            public int SpreadsRemaining = MaxSpreadsPerCast;
            public int ActiveOrbs = 0;
        }

        private static readonly Dictionary<int, EpidemicChainState> ActiveChains = new Dictionary<int, EpidemicChainState>();
        private static int nextCastId = 1;

        private bool IsSpreadOrb => Projectile.ai[0] == 1f;
        private int TargetNpcIndex => (int)Projectile.ai[1];
        private int CastId => (int)Projectile.ai[2];

        private bool hasImpacted = false;

        public override void SetStaticDefaults()
        {
            // Tells tModLoader the vertical spritesheet has 6 frames
            Main.projFrames[Type] = 6;
        }

        public override void SetDefaults()
        {
            Projectile.width = 24;
            Projectile.height = 24;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<MorpherDamageClass>();
            Projectile.penetrate = 1;
            Projectile.timeLeft = 180;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
            Projectile.scale = 2f; // Matches Acrid's 2x pixel scale (adjust if too big/small)
        }

        public override void AI()
        {
            // --- 1. ANIMATE 6 FRAMES ---
            Projectile.frameCounter++;
            if (Projectile.frameCounter >= 5) // Lower = faster animation, higher = slower
            {
                Projectile.frameCounter = 0;
                Projectile.frame++;
                if (Projectile.frame >= Main.projFrames[Type])
                {
                    Projectile.frame = 0;
                }
            }

            // --- 2. SPIN CONTINUOUSLY ---
            float spinDir = Projectile.velocity.X >= 0f ? 1f : -1f;
            Projectile.rotation += 0.25f * spinDir; // Increase/decrease 0.25f to change spin speed

            if (!IsSpreadOrb)
            {
                // --- INITIAL EPIDEMIC PROJECTILE ---
                if (Main.rand.NextBool(2))
                {
                    int dust = Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.CursedTorch, 0f, 0f, 100, default, 1.5f);
                    Main.dust[dust].noGravity = true;
                    Main.dust[dust].velocity *= 0.25f;
                }
                return;
            }

            // --- SPREAD ORB BEHAVIOR ---
            Projectile.tileCollide = false;
            Projectile.scale = 1.25f; // Slightly smaller while bouncing between enemies

            if (TargetNpcIndex < 0 || TargetNpcIndex >= Main.maxNPCs)
            {
                Projectile.Kill();
                return;
            }

            NPC target = Main.npc[TargetNpcIndex];
            if (!target.active || target.life <= 0 || target.dontTakeDamage)
            {
                Projectile.Kill();
                return;
            }

            float speed = 22f;
            Vector2 toTarget = target.Center - Projectile.Center;
            float distance = toTarget.Length();

            if (distance <= speed)
            {
                Projectile.Center = target.Center;
                Projectile.velocity = Vector2.Zero;
            }
            else
            {
                Projectile.velocity = (toTarget / distance) * speed;
            }

            int trailDust = Dust.NewDust(Projectile.Center - new Vector2(4f, 4f), 8, 8, DustID.CursedTorch, 0f, 0f, 100, default, 1.3f);
            Main.dust[trailDust].noGravity = true;
            Main.dust[trailDust].velocity *= 0.1f;
        }

        public override bool? CanHitNPC(NPC target)
        {
            if (IsSpreadOrb && target.whoAmI != TargetNpcIndex)
                return false;

            return null;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(BuffID.Poisoned, PoisonDurationTicks);
            SpawnImpactBurst(target.Center);

            if (Main.myPlayer != Projectile.owner || hasImpacted)
                return;

            hasImpacted = true;

            if (!IsSpreadOrb)
            {
                (int castId, EpidemicChainState state) = CreateChainState();
                state.AffectedNPCs.Add(target.whoAmI);
                TrySpreadFrom(target.Center, castId, state);

                if (state.ActiveOrbs <= 0)
                    ActiveChains.Remove(castId);
            }
            else if (ActiveChains.TryGetValue(CastId, out EpidemicChainState state))
            {
                TrySpreadFrom(target.Center, CastId, state);
            }
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            if (IsSpreadOrb)
                return false;

            SpawnImpactBurst(Projectile.Center);

            if (Main.myPlayer == Projectile.owner && !hasImpacted)
            {
                hasImpacted = true;

                (int castId, EpidemicChainState state) = CreateChainState();
                TrySpreadFrom(Projectile.Center, castId, state);

                if (state.ActiveOrbs <= 0)
                    ActiveChains.Remove(castId);
            }

            return true;
        }

        public override void OnKill(int timeLeft)
        {
            if (IsSpreadOrb && Main.myPlayer == Projectile.owner && ActiveChains.TryGetValue(CastId, out EpidemicChainState state))
            {
                state.ActiveOrbs--;
                if (state.ActiveOrbs <= 0)
                {
                    ActiveChains.Remove(CastId);
                }
            }
        }

        private static (int castId, EpidemicChainState state) CreateChainState()
        {
            int castId = nextCastId++;
            if (nextCastId > 1_000_000)
                nextCastId = 1;

            var state = new EpidemicChainState();
            ActiveChains[castId] = state;
            return (castId, state);
        }

        private void TrySpreadFrom(Vector2 origin, int castId, EpidemicChainState state)
        {
            if (state.SpreadsRemaining <= 0)
                return;

            List<(NPC npc, float distSq)> candidates = new List<(NPC, float)>();
            float maxDistSq = SpreadRange * SpreadRange;

            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.friendly || npc.dontTakeDamage || npc.lifeMax <= 5 || NPCID.Sets.CountsAsCritter[npc.type])
                    continue;

                if (state.AffectedNPCs.Contains(npc.whoAmI))
                    continue;

                float distSq = Vector2.DistanceSquared(origin, npc.Center);
                if (distSq <= maxDistSq)
                {
                    candidates.Add((npc, distSq));
                }
            }

            if (candidates.Count == 0)
                return;

            candidates.Sort((a, b) => a.distSq.CompareTo(b.distSq));

            int branchesToSpawn = Math.Min(MaxBranchesPerHit, Math.Min(candidates.Count, state.SpreadsRemaining));

            for (int i = 0; i < branchesToSpawn; i++)
            {
                NPC nextTarget = candidates[i].npc;

                state.AffectedNPCs.Add(nextTarget.whoAmI);
                state.SpreadsRemaining--;

                Vector2 dir = (nextTarget.Center - origin).SafeNormalize(Vector2.UnitX);
                int projIndex = Projectile.NewProjectile(
                    Projectile.GetSource_FromThis(),
                    origin,
                    dir * 22f,
                    Type,
                    Projectile.damage,
                    0f,
                    Projectile.owner,
                    ai0: 1f,
                    ai1: nextTarget.whoAmI,
                    ai2: castId
                );

                if (projIndex >= 0 && projIndex < Main.maxProjectiles)
                {
                    state.ActiveOrbs++;
                }
            }
        }

        private static void SpawnImpactBurst(Vector2 center)
        {
            SoundEngine.PlaySound(SoundID.Item17 with { Volume = 0.45f }, center);

            for (int i = 0; i < 14; i++)
            {
                Vector2 vel = Main.rand.NextVector2CircularEdge(4.5f, 4.5f) * Main.rand.NextFloat(0.5f, 1.2f);
                int dust = Dust.NewDust(center, 0, 0, DustID.CursedTorch, vel.X, vel.Y, 100, default, 1.6f);
                Main.dust[dust].noGravity = true;
            }
        }
    }
}