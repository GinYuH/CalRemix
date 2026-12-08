using CalamityMod;
using CalamityMod.Graphics.Primitives;
using CalamityMod.NPCs.Cryogen;
using CalamityMod.NPCs.Providence;
using CalamityMod.Physics;
using CalRemix.Content.Items.Materials;
using CalRemix.Content.Items.Potions.Recovery;
using CalRemix.Content.Projectiles.Weapons;
using CalRemix.Core.Biomes;
using CalRemix.Core.Graphics;
using CalRemix.Core.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;
using static CalamityMod.Systems.Mechanic.ArenaWallSystem;
using static System.Runtime.InteropServices.JavaScript.JSType;
using static Terraria.ModLoader.ModContent;

// So like, technically she's not in the Sealed Dimension, but Horizon is a mechanical extension of it so...
namespace CalRemix.Content.NPCs.Subworlds.Sealed
{
    public class Crevivience : ModNPC
    {
        public Player Target => Main.player[NPC.target];
        public ref float Timer => ref NPC.ai[0];
        public ref float State => ref NPC.ai[1];

        public int GemIndex
        {
            get => (int)NPC.ai[2];
            set => NPC.ai[2] = value;
        }

        public NPC Gem => Main.npc[(int)NPC.ai[2]];

        public ref float ExtraVar => ref NPC.ai[3];
        public Vector2 SavePosition
        {
            get => new Vector2(NPC.Calamity().newAI[2], NPC.Calamity().newAI[1]);
            set
            {
                NPC.Calamity().newAI[2] = value.X;
                NPC.Calamity().newAI[1] = value.Y;
            }
        }
        public Vector2 OldPosition
        {
            get => new Vector2(NPC.localAI[2], NPC.localAI[1]);
            set
            {
                NPC.localAI[2] = value.X;
                NPC.localAI[1] = value.Y;
            }
        }

        public enum PhaseType
        {
            SpawnAnimation = 0,
            Idle = 1,
            Melee_Sprouts = 2,
            Melee_CrystalDash = 3,
            Melee_Three = 4,
            Melee_Four = 5,
            Proj_Smite = 6,
            Proj_Debris = 7,
            Proj_Clones = 8,
            Proj_Crystals = 9,
            Special_Aura = 10,
            Special_Smite = 11,
            DeathAnimation = 12
        }

        public PhaseType CurrentPhase
        {
            get => (PhaseType)State;
            set => State = (float)value;
        }

        public static float SunOpacity = 1f;

        public static RopeHandle? LeftRibbon;
        public static RopeHandle? RightRibbon;

        public static CreviWing[] creviWings = new CreviWing[4];

        public static Asset<Texture2D> wingTexUpper;
        public static Asset<Texture2D> wingTexLower;
        public static Asset<Texture2D> bodyTexture;

        public override void Load()
        {
            wingTexUpper = Request<Texture2D>(Texture + "WingUpper");
            wingTexLower = Request<Texture2D>(Texture + "WingLower");
            bodyTexture = Request<Texture2D>(Texture + "BodyTest");
        }

        public override void SetStaticDefaults()
        {
            NPCID.Sets.TrailingMode[NPC.type] = 3;
            NPCID.Sets.TrailCacheLength[NPC.type] = 15;
            NPCID.Sets.MustAlwaysDraw[NPC.type] = true;
        }

        public override void SetDefaults()
        {
            NPC.aiStyle = -1;
            NPC.width = 80;
            NPC.height = 80;
            NPC.lifeMax = 300000;
            NPC.damage = 310;
            NPC.defense = 50;
            NPC.noGravity = true;
            NPC.HitSound = Cryogen.HitSound with { Pitch = -1 };
            NPC.DeathSound = Cryogen.DeathSound with { Pitch = 1 };
            NPC.knockBackResist = 0f;
            NPC.noTileCollide = true;
            NPC.boss = true;
            //NPC.alpha = 255;
            NPC.Calamity().canBreakPlayerDefense = true;
            SpawnModBiomes = new int[1] { GetInstance<VoidForestBiome>().Type };
            Music = CalRemixMusic.TheCalamity;
        }
        public override void AI()
        {
            //if (mesh != null)
            //mesh.ControlGrid(NPC.Center, 22);
            Vector2 ribbonL = NPC.Center + new Vector2(-60, 70).RotatedBy(NPC.rotation);
            Vector2 ribbonR = NPC.Center + new Vector2(60, 70).RotatedBy(NPC.rotation);
            if (LeftRibbon == null || RightRibbon == null)
            {
                int ribbonSegmentCount = 40;
                float distancePerSegment = 400 / ribbonSegmentCount;
                RopeSettings ribbonSettings = new RopeSettings()
                {
                    StartIsFixed = true,
                    Mass = 0.1f,
                    RespondToEntityMovement = true,
                    RespondToWind = false
                };
                LeftRibbon = GetInstance<RopeManagerSystem>().RequestNew(ribbonL, NPC.Center + Vector2.UnitY * 260, ribbonSegmentCount, distancePerSegment, Vector2.UnitY * 20, ribbonSettings, 80);
                RightRibbon = GetInstance<RopeManagerSystem>().RequestNew(ribbonR, NPC.Center + Vector2.UnitY * 260, ribbonSegmentCount, distancePerSegment, Vector2.UnitY * 20, ribbonSettings, 80);
            }
            else
            {
                RopeHandle left = LeftRibbon.Value;
                RopeHandle right = RightRibbon.Value;
                left.Start = ribbonL;
                left.Gravity = Vector2.UnitY.RotatedBy(NPC.rotation) * 10;
                right.Start = ribbonR;
                right.Gravity = Vector2.UnitY.RotatedBy(NPC.rotation) * 10;
            }
            if (!IsMeleePhase)
            {
                //ChangePhase();
            }
            NPC.TargetClosest(false);
            bool specialAnim = false;
            switch (CurrentPhase)
            {
                case PhaseType.SpawnAnimation:
                    {
                        if (true)
                        {
                            NPC.Opacity = 1;
                            ChangePhase();
                            return;
                        }
                        float startAction = 60;
                        float absorbSun = startAction + 300;
                        float waitForIt = absorbSun + 90;
                        float stopFade = waitForIt + 5;
                        float linger = stopFade + 120;
                        if (Timer < startAction)
                        {

                        }
                        else if (Timer < absorbSun)
                        {
                            SunOpacity = MathHelper.Lerp(1, 0.6f, Utils.GetLerpValue(startAction, absorbSun, Timer, true));
                            Main.LocalPlayer.Calamity().GeneralScreenShakePower = MathHelper.Lerp(0, 10, Utils.GetLerpValue(startAction + 60, absorbSun, Timer, true));
                        }
                        else if (Timer < waitForIt)
                        {

                        }
                        else if (Timer <= stopFade)
                        {
                            if (Timer % 5 == 0)
                            {
                                SoundEngine.PlaySound(Providence.HolyRaySound with { Pitch = -1, MaxInstances = 0, PitchVariance = 0.25f });
                                SoundEngine.PlaySound(Providence.HolyRaySound with { Pitch = 1, MaxInstances = 0, PitchVariance = 0.25f });
                                //Particle BS
                            }
                            NPC.Opacity = MathHelper.Lerp(0, 1, Utils.GetLerpValue(waitForIt, stopFade, Timer, true));
                        }
                        else if (Timer < linger)
                        {
                            NPC.Opacity = 1;
                            Main.LocalPlayer.Calamity().GeneralScreenShakePower = 3;
                        }
                        else if (Timer == linger)
                        {

                        }

                        if (Timer > absorbSun)
                        {
                            float cameraPanInterpolant = Utils.GetLerpValue(absorbSun + 10, absorbSun + 40, Timer, true);
                            //float cameraZoom = Utils.GetLerpValue(absorbSun + , 60f, Timer, true) * 0.2f;
                            CameraPanSystem.CameraFocusPoint = Main.LocalPlayer.Center;
                            CameraPanSystem.CameraPanInterpolant = cameraPanInterpolant;
                            //CameraPanSystem.Zoom = cameraZoom;
                        }
                    }
                    break;
                case PhaseType.Idle:
                    {
                        NPC.velocity = NPC.SafeDirectionTo(Target.Center, Vector2.UnitY) * 1;
                        if (Timer > 30)
                        {
                            ChangePhase();
                        }
                    }
                    break;
                case PhaseType.Melee_CrystalDash:
                    {
                        int anticipation = 40;
                        int dash = anticipation + 40;
                        int waitingWhileBeams = dash + 60;
                        int laserEnd = waitingWhileBeams + 40;
                        int attackEnd = laserEnd + 30;

                        if (Timer > 0 && Timer < 1)
                        {
                            if (creviWings[0] != null)
                                foreach (CreviWing wing in creviWings)
                            {
                                wing.PlayAnimationSingular(CreviWing.PositionType.Shrimp);
                                NPC.localAI[3] = MathHelper.Lerp(0, 1, Utils.GetLerpValue(anticipation, dash, Timer, true));
                                }
                            specialAnim = true;
                        }

                        if (Timer < anticipation)
                        {
                            if (Timer <= 1)
                            {
                                NPC.Center = Target.Center + new Vector2(800 * Main.rand.NextBool().ToDirectionInt(), -400);
                                NPC.direction = Math.Sign(NPC.DirectionTo(Target.Center).X);
                            }
                            else
                            {
                                OldPosition = NPC.Center;
                                SavePosition = new Vector2(NPC.Center.X + NPC.direction * 1600, NPC.Center.Y);
                            }
                        }
                        else if (Timer < dash)
                        {
                            NPC.LerpMovement(OldPosition, SavePosition, anticipation, dash, Timer, EaseType.SineOut);
                            if (Timer % 5 == 0)
                            {
                                if (Main.netMode != NetmodeID.MultiplayerClient)
                                {
                                    Projectile.NewProjectile(NPC.GetSource_FromThis(), NPC.Center, Vector2.Zero, ProjectileID.QueenSlimeGelAttack, CalRemixHelper.ProjectileDamage(260, 350), 1);
                                }
                            }
                            NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver2 + MathF.Sin(Timer * 0.5f) * MathHelper.ToRadians(22);
                        }
                        else if (Timer < waitingWhileBeams)
                        {
                            NPC.rotation = Utils.AngleLerp(NPC.rotation, 0, 0.1f);
                            NPC.LerpMovement(NPC.Center, new Vector2(Target.Center.X + NPC.direction * 700, Target.Center.Y), 0.1f);
                        }
                        else if (Timer < laserEnd)
                        {
                            NPC.velocity = Vector2.Zero;
                        }
                        else if (Timer <= attackEnd)
                        {
                            if (Timer == attackEnd)
                            {
                                ChangePhase();
                            }
                        }

                    }
                    break;
                case PhaseType.Melee_Sprouts:
                    {
                        int reelBack = 30;
                        int pauseAfterReel = reelBack + 20;
                        int mainDuration = pauseAfterReel + 270;
                        int wait = mainDuration + 60;

                        if (Timer < reelBack)
                        {
                            if (Timer <= 1)
                            {
                                OldPosition = NPC.Center;
                                SavePosition = NPC.Center - NPC.SafeDirectionTo(Target.Center) * 400;
                            }
                            else
                            {
                                NPC.LerpMovement(OldPosition, SavePosition, 0, reelBack, Timer, EaseType.SineInOut);
                            }
                        }
                        else if (Timer < pauseAfterReel)
                        {
                            NPC.velocity = Vector2.Zero;
                        }
                        else if (Timer < mainDuration)
                        {
                            float scaleFactor = 10;
                            float inertia = 20f;
                            Vector2 speed = NPC.DirectionTo(Target.Center).SafeNormalize(Vector2.UnitY) * scaleFactor;
                            NPC.velocity = (NPC.velocity * inertia + speed) / (inertia + 1f);
                            NPC.velocity.Normalize();
                            NPC.velocity *= scaleFactor;
                            if (Timer % 30 == 0)
                            {
                                if (Main.netMode != NetmodeID.MultiplayerClient)
                                {
                                    Projectile.NewProjectile(NPC.GetSource_FromThis(), NPC.Center, Vector2.Zero, ProjectileID.QueenSlimeGelAttack, CalRemixHelper.ProjectileDamage(260, 350), 1);
                                }
                            }
                            NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver2 + MathF.Sin(Timer * 0.2f) * MathHelper.ToRadians(22);
                        }
                        else if (Timer <= wait)
                        {
                            NPC.rotation = Utils.AngleLerp(NPC.rotation, 0, 0.1f);
                            NPC.velocity = Vector2.Zero;
                            if (Timer == wait)
                            {
                                ChangePhase();
                            }
                        }
                    }
                    break;
                case PhaseType.Melee_Three:
                    {

                    }
                    break;
                case PhaseType.Melee_Four:
                    {

                    }
                    break;
                case PhaseType.Proj_Clones:
                    {
                        int wait = 40;
                        int spawnTime = 10;
                        int fullSpawnTime = wait + spawnTime * 2;
                        int waitAfterSpawn = fullSpawnTime + 20;
                        int attackTime = waitAfterSpawn + 300;
                        int startFiring = attackTime + 20;
                        int finishAttack = startFiring + 30;
                        float dist = SavePosition.Distance(OldPosition);

                        if (Timer <= wait)
                        {
                            NPC.Center = Target.Center - Vector2.UnitY * 400;
                            NPC.velocity = Vector2.Zero;
                        }
                        else if (Timer <= fullSpawnTime)
                        {
                            if (Timer % spawnTime == 0)
                            {
                                if (Main.netMode != NetmodeID.MultiplayerClient)
                                {
                                    Projectile.NewProjectile(NPC.GetSource_FromThis(), NPC.Center, Vector2.Zero, ProjectileID.QueenSlimeGelAttack, CalRemixHelper.ProjectileDamage(200, 320), 1, ai0: NPC.whoAmI, ai1: (Timer - wait) % spawnTime);
                                }
                            }
                        }
                        else if (Timer <= waitAfterSpawn)
                        {
                            SavePosition = Target.Center;
                            OldPosition = NPC.Center;
                        }
                        else if (Timer <= startFiring)
                        {
                            NPC.LerpMovement(NPC.Center, SavePosition - Vector2.UnitY.RotatedBy(ExtraVar) * dist, 1);
                            ExtraVar += MathHelper.Lerp(0, 0.04f, Utils.GetLerpValue(waitAfterSpawn, waitAfterSpawn + 22, Timer, true));
                            NPC.rotation = Utils.AngleLerp(NPC.rotation, NPC.velocity.ToRotation() + MathHelper.PiOver2 + MathF.Sin(ExtraVar * 10) * MathHelper.ToRadians(20), 0.4f);
                        }
                        else if (Timer < finishAttack)
                        {
                            NPC.velocity *= 0.97f;
                            NPC.rotation = Utils.AngleLerp(NPC.rotation, 0, 0.2f);
                        }
                        else if (Timer == finishAttack)
                        {
                            ChangePhase();
                        }
                    }
                    break;
                case PhaseType.Proj_Crystals:
                    {
                        float wait = 10;
                        float reelBack = wait + 40;
                        float fire = reelBack + 5;
                        float waitAfter = fire + 20;
                        float rounds = 5;
                        float fullTime = waitAfter * rounds;
                        float localTime = Timer % waitAfter;
                        float end = fullTime + 120;
                        float breakWingComp = 0.7f;

                        if (Timer < end)
                        {
                            if (Timer < fullTime)
                            {
                                if (localTime <= wait)
                                {
                                    if (localTime == 0)
                                    {
                                        NPC.Center = Target.Center + new Vector2(-500 * Math.Sign(NPC.Center.X - Target.Center.X), -290);
                                    }
                                    NPC.velocity = Vector2.Zero;
                                    OldPosition = NPC.Center;
                                    SavePosition = NPC.Center + Vector2.UnitY * 90;
                                    specialAnim = true;
                                }
                                else if (localTime <= reelBack)
                                {
                                    NPC.LerpMovement(OldPosition, SavePosition, wait, reelBack, localTime, EaseType.SineInOut);
                                    for (int i = 0; i < creviWings.Length; i++)
                                    {
                                        CreviWing wing = creviWings[i];
                                        wing.PlayAnimationSingular(CreviWing.PositionType.BothUp);
                                    }
                                    NPC.localAI[3] = MathHelper.Lerp(0, 1, CalamityUtils.SineInEasing(Utils.GetLerpValue(wait, reelBack, localTime, true), 1));
                                    specialAnim = true;
                                }
                                else if (localTime <= fire)
                                {
                                    NPC.LerpMovement(SavePosition, OldPosition, reelBack, fire, localTime, EaseType.ExpIn);
                                    if (localTime == reelBack + 1)
                                    {
                                        int projAmt = 5;
                                        for (int i = 0; i < projAmt; i++)
                                        {
                                            if (Main.netMode != NetmodeID.MultiplayerClient)
                                            {
                                                Projectile.NewProjectile(NPC.GetSource_FromThis(), NPC.Center, Vector2.UnitY.RotatedByRandom(MathHelper.ToRadians(80)) * Main.rand.NextFloat(6, 10), ProjectileID.QueenSlimeGelAttack, CalRemixHelper.ProjectileDamage(210, 340), 1);
                                            }
                                        }
                                    }
                                    for (int i = 0; i < creviWings.Length; i++)
                                    {
                                        CreviWing wing = creviWings[i];
                                        wing.PlayAnimationSingular(CreviWing.PositionType.BothDown);
                                    }
                                    float comp = CalamityUtils.SineOutEasing(Utils.GetLerpValue(reelBack, fire, localTime, true), 1);
                                    NPC.localAI[3] = MathHelper.Lerp(0, breakWingComp, CalamityUtils.SineOutEasing(Utils.GetLerpValue(reelBack, fire, localTime, true), 1));
                                    specialAnim = true;
                                }
                                else if (localTime <= waitAfter)
                                {
                                    NPC.localAI[3] = MathHelper.Lerp(breakWingComp, 1, CalamityUtils.ExpOutEasing(Utils.GetLerpValue(fire, waitAfter, localTime, true), 1));
                                    NPC.velocity = Vector2.Zero;
                                    specialAnim = true;
                                }
                            }
                            else
                            {
                                NPC.velocity = Vector2.Zero;
                            }
                        }
                        else if (Timer >= end)
                        {
                            ChangePhase();
                        }
                    }
                    break;
                case PhaseType.Proj_Debris:
                    {
                        float wait = 50;
                        float stopDebris = wait + 100;
                        float pling = stopDebris + 30;
                        float endSpin = pling + 300;
                        float endAttack = endSpin + 60;

                        if (Timer <= wait)
                        {
                            NPC.velocity = Vector2.Zero;
                            if (Timer <= 1)
                            {
                                NPC.Center = Target.Center - Vector2.UnitY * 400;
                            }
                        }
                        else if (Timer <= stopDebris)
                        {
                            if (Main.netMode != NetmodeID.MultiplayerClient)
                            {
                                Projectile.NewProjectile(NPC.GetSource_FromThis(), NPC.Center, Vector2.UnitY.RotatedByRandom(MathHelper.TwoPi) * Main.rand.NextFloat(6, 10), ProjectileID.QueenSlimeGelAttack, CalRemixHelper.ProjectileDamage(240, 310), 1);
                            }
                        }
                        else if (Timer <= pling)
                        {
                            if (Timer == pling)
                            {
                                SoundEngine.PlaySound(BetterSoundID.DeathPixie, NPC.Center);
                            }
                        }
                        else if (Timer <= endSpin)
                        {

                        }
                        else if (Timer <= endAttack)
                        {
                            ChangePhase();
                        }
                    }
                    break;
                case PhaseType.Proj_Smite:
                    {
                        int wait = 40;
                        int reel = wait + 40;
                        int waitAfterReel = reel + 40;
                        int bop = waitAfterReel + 5;
                        int reelBack = bop + 20;
                        int push = reelBack + 5;
                        int waitAgain = push + 50;

                        CreviWing.PositionType executeType = NPC.direction == 1 ? CreviWing.PositionType.ExecuteAttackLeft : CreviWing.PositionType.ExecuteAttackRight;
                        CreviWing.PositionType readyType = NPC.direction == 1 ? CreviWing.PositionType.ReadyAttackLeft : CreviWing.PositionType.ReadyAttackRight;
                        bool isLeft = NPC.direction == 1;
                        bool isRight = NPC.direction == -1;

                        if (Timer < wait)
                        {
                            if (Timer == 1)
                            {
                                NPC.Center = Target.Center + new Vector2(-300 * Main.rand.NextBool().ToDirectionInt(), -200);
                                NPC.direction = Math.Sign(NPC.DirectionTo(Target.Center).X);
                                OldPosition = NPC.Center;
                                SavePosition = NPC.Center + new Vector2(-NPC.direction * 300, -100);
                            }
                        }
                        else if (Timer <= reel)
                        {
                            NPC.LerpMovement(OldPosition, SavePosition, wait, reel, Timer, EaseType.SineIn);
                            if (Timer == reel)
                            {
                                OldPosition = NPC.Center;
                                SavePosition = NPC.Center + new Vector2(NPC.direction * 40, 40);
                            }
                        }
                        else if (Timer <= waitAfterReel)
                        {
                            NPC.LerpMovement(OldPosition, SavePosition, reel, waitAfterReel, Timer, EaseType.ExpIn);

                            for (int i = 0; i < creviWings.Length; i++)
                            {
                                CreviWing wing = creviWings[i];
                                wing.PlayAnimationSingular(readyType);
                                if (wing.IsLeftWing && isLeft)
                                    wing.renderAboveCrevi = true;
                                if (wing.IsRightWing && isRight)
                                    wing.renderAboveCrevi = true;
                            }
                            NPC.localAI[3] = MathHelper.Lerp(0, 1, CalamityUtils.ExpOutEasing(Utils.GetLerpValue(reel, waitAfterReel, Timer, true), 1));
                            specialAnim = true;
                        }
                        else if (Timer <= bop)
                        {
                            NPC.velocity = Vector2.Zero;
                            if (Timer == bop)
                            {
                                SoundEngine.PlaySound(BetterSoundID.ItemMagicMount, NPC.Center);
                                OldPosition = NPC.Center;
                                SavePosition = NPC.Center + new Vector2(-NPC.direction * 200, -100);
                            }
                            specialAnim = true;
                        }
                        else if (Timer <= reelBack)
                        {
                            NPC.LerpMovement(OldPosition, SavePosition, bop, reelBack, Timer, EaseType.SineOut);
                            if (Timer == reelBack)
                            {
                                OldPosition = NPC.Center;
                                SavePosition = NPC.Center + new Vector2(NPC.direction * 10, 10);
                            }
                            for (int i = 0; i < creviWings.Length; i++)
                            {
                                CreviWing wing = creviWings[i];
                                wing.PlayAnimationSingular(executeType);
                            }
                            NPC.localAI[3] = MathHelper.Lerp(0, 1, CalamityUtils.ExpOutEasing(Utils.GetLerpValue(bop, reelBack, Timer, true), 1));
                            specialAnim = true;
                        }
                        else if (Timer <= push)
                        {
                            NPC.LerpMovement(OldPosition, SavePosition, reelBack, push, Timer);

                            for (int i = 0; i < creviWings.Length; i++)
                            {
                                CreviWing wing = creviWings[i];
                                wing.PlayAnimationSingular(readyType);
                            }
                            specialAnim = true;
                            NPC.localAI[3] = MathHelper.Lerp(0, 1, CalamityUtils.ExpOutEasing(Utils.GetLerpValue(reelBack, push, Timer, true), 1));
                        }
                        else if (Timer <= waitAgain)
                        {
                            specialAnim = true;
                            NPC.localAI[3] = 1;
                            NPC.velocity *= 0.9f;
                            if (Timer == waitAgain)
                            {
                                NPC.localAI[3] = 0;
                                ChangePhase();
                            }
                        }
                    }
                    break;
                case PhaseType.Special_Aura:
                    {

                    }
                    break;
                case PhaseType.Special_Smite:
                    {

                    }
                    break;
                case PhaseType.DeathAnimation:
                    {

                    }
                    break;
            }
            if (!specialAnim)
            {
                for (int i = 0; i < creviWings.Length; i++)
                {
                    CreviWing wing = creviWings[i];
                    wing.PlayAnimationSingular(CreviWing.PositionType.IdleFront);
                    wing.oldPos = CreviWing.PositionRotations[CreviWing.PositionType.IdleBack].desiredPosition;
                }
                NPC.localAI[3] = MathHelper.Lerp(0, 1, MathF.Sin(Main.GlobalTimeWrappedHourly * 7) * 0.5f + 0.5f);
            }
            Timer++;
        }

        public static float ElasticEase(float x)
        {
                float c4 = (2 * MathF.PI) / 3;

                return x == 0
                  ? 0
                  : x == 1
                  ? 1
                  : MathF.Pow(2, -10 * x) * MathF.Sin((x * 10 - 0.75f) * c4) + 1;
        }

        public bool IsMeleePhase => CurrentPhase <= PhaseType.Melee_Four && CurrentPhase >= PhaseType.Melee_Sprouts;
        public bool IsProjPhase => CurrentPhase <= PhaseType.Proj_Crystals && CurrentPhase >= PhaseType.Proj_Smite;

        public float LifeRatio => NPC.life / (float)NPC.lifeMax;

        public void ChangePhase(PhaseType newPhase = PhaseType.SpawnAnimation)
        {
            WeightedRandom<PhaseType> phaseChoices = new();
            if (!IsMeleePhase)
            {
                phaseChoices.Add(PhaseType.Melee_Three);
                phaseChoices.Add(PhaseType.Melee_CrystalDash);
                if (LifeRatio <= 0.75f)
                    phaseChoices.Add(PhaseType.Melee_Four);
                if (LifeRatio <= 0.5f)
                    phaseChoices.Add(PhaseType.Melee_Sprouts);
            }
            else if (!IsProjPhase)
            {
                phaseChoices.Add(PhaseType.Proj_Smite);
                phaseChoices.Add(PhaseType.Proj_Debris);
                if (LifeRatio <= 0.75f)
                    phaseChoices.Add(PhaseType.Proj_Crystals);
                if (LifeRatio <= 0.5f)
                    phaseChoices.Add(PhaseType.Proj_Clones);

            }
            CurrentPhase = (newPhase == PhaseType.SpawnAnimation) ? phaseChoices.Get() : newPhase;
            CurrentPhase = PhaseType.Proj_Smite;
            for (int i = 0; i < creviWings.Length; i++)
            {
                CreviWing wing = creviWings[i];
                wing.renderAboveCrevi = false;
            }
            Timer = 0;
            ExtraVar = 0;
            OldPosition = Vector2.Zero;
            SavePosition = Vector2.Zero;
            NPC.velocity = Vector2.Zero;
            NPC.netUpdate = true;
        }


        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[] {
        new FlavorTextBestiaryInfoElement(CalRemixHelper.LocalText($"Bestiary.{Name}").Value)
            });
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemType<GildedShard>(), 1, 30, 60);
        }

        public override void BossLoot(ref int potionType)
        {
            potionType = ItemType<MiracleRoot>();
        }

        public override void OnKill()
        {
            RemixDowned.downedCrevi = true;
            CalRemixWorld.UpdateWorldBool();
        }

        public override bool CheckActive()
        {
            return !NPC.HasValidTarget;
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Microsoft.Xna.Framework.Color drawColor)
        {
            Texture2D tex = TextureAssets.Npc[Type].Value;
            Texture2D ring = Request<Texture2D>("CalamityMod/Particles/BloomRing").Value;
            Texture2D bloom = Request<Texture2D>("CalamityMod/Particles/Light").Value;

            #region Wings
            bool anyNulls = false;
            int x = 6;
            int y = 6;
            int spaceX = wingTexUpper.Value.Width / x;
            int spaceY = wingTexUpper.Value.Height / y;
            int spaceXL = wingTexLower.Value.Width / x;
            int spaceYL = wingTexLower.Value.Height / y;

            if (false)
            {
                creviWings = new CreviWing[4];
            }

            for (int i = 0; i < 4; i++)
            {
                if (creviWings[i] == null)
                {
                    int finalSpaceX = i >= 2 ? spaceX : spaceXL;
                    int finalSpaceY = i >= 2 ? spaceY : spaceYL;
                    int wingType = i switch
                    {
                        2 => (int)CreviWing.WingType.Left,
                        3 => (int)CreviWing.WingType.Right,
                        0 => (int)CreviWing.WingType.LowerLeft,
                        1 => (int)CreviWing.WingType.LowerRight,
                        _ => 0
                    };
                    creviWings[i] = new CreviWing(TextureMesh.CreateRectangularMesh(Vector3.Zero, x, y, finalSpaceX, finalSpaceY, Color.White), wingType, NPC.whoAmI);
                    if (wingType == (int)CreviWing.WingType.Left || wingType == (int)CreviWing.WingType.LowerLeft)
                    {
                        creviWings[i].flipped = true;
                        creviWings[i].defaultFlip = true;
                    }
                    anyNulls = true;
                }
            }
            if (anyNulls)
                return false;

            /*int readyLength = 30;
            int wait = readyLength + 30;
            int execute = wait + 20;
            int end = execute + 60;
            float init = NPC.localAI[3];
            if (NPC.localAI[2] < wait)
            {
                foreach (CreviWing wing in creviWings)
                {
                    wing.PlayAnimationSingular(CreviWing.PositionType.ReadyAttack);
                }
                //Main.NewText("Pulling back!");
                NPC.localAI[3] = MathHelper.Lerp(0, 1, CalamityUtils.ExpOutEasing(Utils.GetLerpValue(0, readyLength, NPC.localAI[2], true), 1));
            }
            else
            {
                //Main.NewText("ONWARDS!");
                foreach (CreviWing wing in creviWings)
                {
                    wing.PlayAnimationSingular(CreviWing.PositionType.ExecuteAttack);
                }
                NPC.localAI[3] = MathHelper.Lerp(0, 1, CalamityUtils.ExpOutEasing(Utils.GetLerpValue(wait, execute, NPC.localAI[2], true), 1));
            }
            if (NPC.localAI[2] > end)
                NPC.localAI[2] = 0;
            NPC.localAI[2]++;*/

            for (int i = 0; i < 4; i ++)
            {
                if (!creviWings[i].renderAboveCrevi)
                {
                    DrawWing(spriteBatch, screenPos, creviWings[i]);
                    //creviWings[i].flipped = false;
                    creviWings[i].DoWingRotation();
                }
            }
            #endregion

            #region Body Drawing
            Vector2 ribbonOffset = -Vector2.UnitY.RotatedBy(NPC.rotation) * -44f;
            float currentSegmentRotation = NPC.rotation;
            List<Vector2> ribbonDrawPositions = new List<Vector2>();
            for (int i = 0; i < 12; i++)
            {
                float ribbonCompletionRatio = i / 12f;
                float wrappedAngularOffset = MathHelper.WrapAngle(NPC.oldRot[i + 1] - currentSegmentRotation) * 0.25f;

                Vector2 ribbonSegmentOffset = Vector2.UnitY.RotatedBy(currentSegmentRotation) * ribbonCompletionRatio * 500;
                ribbonDrawPositions.Add(NPC.Center + ribbonSegmentOffset + ribbonOffset);

                currentSegmentRotation += wrappedAngularOffset;
            }

            Vector2 segmentAreaTopLeft = Vector2.One * 999999f;
            Vector2 segmentAreaTopRight = Vector2.Zero;
            Vector2[] segmentPositions = ribbonDrawPositions.ToArray();

            for (int i = 0; i < segmentPositions.Length; i++)
            {
                if (segmentAreaTopLeft.X > segmentPositions[i].X)
                    segmentAreaTopLeft.X = segmentPositions[i].X;
                if (segmentAreaTopLeft.Y > segmentPositions[i].Y)
                    segmentAreaTopLeft.Y = segmentPositions[i].Y;

                if (segmentAreaTopRight.X < segmentPositions[i].X)
                    segmentAreaTopRight.X = segmentPositions[i].X;
                if (segmentAreaTopRight.Y < segmentPositions[i].Y)
                    segmentAreaTopRight.Y = segmentPositions[i].Y;
            }
            Vector2 primitiveArea = new Vector2(bodyTexture.Value.Width, 0);
            GameShaders.Misc["CalamityMod:PrimitiveTexture"].SetShaderTexture(bodyTexture);
            GameShaders.Misc["CalamityMod:PrimitiveTexture"].Shader.Parameters["uPrimitiveSize"].SetValue(primitiveArea);
            Main.instance.GraphicsDevice.BlendState = BlendState.AlphaBlend;
            PrimitiveRenderer.RenderTrail(ribbonDrawPositions, new((_, _) => 60, (_, _) => Color.White, pixelate: false, shader: GameShaders.Misc["CalamityMod:PrimitiveTexture"]), 80);
            #endregion

            #region Head
            spriteBatch.Draw(tex, NPC.Center - screenPos, null, Color.White * NPC.Opacity, NPC.rotation, tex.Size() / 2, NPC.scale, 0, 0);
            #endregion

            #region Tendrils
            if (NPC.Opacity > 0)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    List<Vector2> poses = new();
                    RopeHandle handle = i == -1 ? LeftRibbon.Value : RightRibbon.Value;
                    for (int j = 0; j < handle.SegmentCount; j++)
                    {
                        Vector2 ribPos = handle.Positions.ToList()[j] + (j == 0 ? Vector2.Zero : (Vector2.UnitX * MathF.Cos(i * Main.GlobalTimeWrappedHourly * 2 + j * 0.2f) * MathHelper.Lerp(10, 40, j / 19f)));
                        poses.Add(ribPos);
                        if (j == handle.SegmentCount - 1)
                        {
                            //spriteBatch.Draw(bloom, ribPos - screenPos, null, new Color(254, 152, 232) * NPC.Opacity, 0, bloom.Size() / 2, NPC.scale * 0.8f, 0, 0);
                        }
                    }
                    //PrimitiveRenderer.RenderTrail(poses, new((float f, Vector2 v) => 3, (float f, Vector2 v) => Color.DarkGoldenrod * NPC.Opacity));
                }
            }
            #endregion

            for (int i = 0; i < 4; i++)
            {
                if (creviWings[i].renderAboveCrevi)
                {
                    DrawWing(spriteBatch, screenPos, creviWings[i]);
                    creviWings[i].DoWingRotation();
                }
            }
            return false;
        }

        public void DrawWing(SpriteBatch spriteBatch, Vector2 screenPos, CreviWing wing)
        {
            Vector2 realPos = new Vector2(50 * -wing.IsLeftWing.ToDirectionInt(), 30 + (wing.IsLowerWing ? 80 : 0));
            Vector2 drawPos = NPC.Center + realPos.RotatedBy(NPC.rotation) - screenPos;
            Asset<Texture2D> tex = wing.IsLowerWing ? wingTexLower : wingTexUpper;
            if (Main.LocalPlayer.selectedItem == 0)
            tex = ModContent.Request<Texture2D>("CalRemix/Assets/ExtraTextures/Fannyl");
            wing.mesh.DrawMesh(spriteBatch, drawPos, tex);
            //if (Main.LocalPlayer.selectedItem < 5)
                //wing.mesh.DrawDebugGrid(drawPos, spriteBatch);

            //spriteBatch.Draw(TextureAssets.MagicPixel.Value, drawPos, new Rectangle(0, 0, 70, 70), wing.IsLeftWing ? Color.Indigo : Color.Red, 0, new Vector2(35, 35), 1, 0, 0);
        }
    }

    public class CreviWing(TextureMesh mesh, int wingType, int creviIndex)
    {
        /// <summary>
        /// Used for identifying individual wings
        /// </summary>
        public enum WingType
        {
            Left = 0,
            Right = 1,
            LowerLeft = 2,
            LowerRight = 3,
            UpperLeft = 0,
            UpperRight = 1,
        }
        /// <summary>
        /// Used to identify which wings should be affected by the given animation
        /// </summary>
        public enum AnimType
        {
            UpperLeft = 0,
            UpperRight = 1,
            LowerLeft = 2,
            LowerRight = 3,
            BothLeft = 4,
            BothRight = 5,
            BothLower = 6,
            BothUpper = 7,
            All = 8
        }
        public enum PositionType
        {
            None = -1,
            IdleBack = 0,
            IdleFront = 1,
            ReadyAttackLeft = 2,
            ExecuteAttackLeft = 3,
            ReadyAttackRight = 4,
            ExecuteAttackRight = 5,
            Shrimp = 6,
            BothUp = 7,
            BothDown = 8
        }

        public int creviIndex = creviIndex;

        public NPC Crevi => Main.npc[creviIndex];

        public bool IsUpperWing => wingType <= WingType.Right;

        public bool IsLowerWing => wingType >= WingType.LowerLeft;

        public bool IsLeftWing => wingType == WingType.Left || wingType == WingType.LowerLeft;

        public bool IsRightWing => wingType == WingType.Right || wingType == WingType.LowerRight;

        /// <summary>
        /// Should this wing draw above Crevi's body?
        /// </summary>
        public bool renderAboveCrevi = false;

        // TREAD - CAN - TIRE
        public static Dictionary<PositionType, CreviWingAnim> PositionRotations => new()
        {
            { PositionType.IdleBack, new CreviWingAnim(AnimType.All, new Vector3(0, MathHelper.ToRadians(-70), 0)) },
            { PositionType.IdleFront, new CreviWingAnim(AnimType.All, new Vector3(0, MathHelper.ToRadians(30), 0)) },
            { PositionType.ReadyAttackLeft, new CreviWingAnim(AnimType.All, new Vector3(MathHelper.ToRadians(10), 0, MathHelper.ToRadians(-100)), new() { WingType.UpperLeft, WingType.LowerLeft }) },
            { PositionType.ExecuteAttackLeft, new CreviWingAnim(AnimType.All, new Vector3(MathHelper.ToRadians(-180), 0, MathHelper.ToRadians(30)), new() { WingType.UpperLeft, WingType.LowerLeft }) },
            { PositionType.ReadyAttackRight, new CreviWingAnim(AnimType.All, new Vector3(MathHelper.ToRadians(10), 0, MathHelper.ToRadians(-100)), new() { WingType.UpperRight, WingType.LowerRight }) },
            { PositionType.ExecuteAttackRight, new CreviWingAnim(AnimType.All, new Vector3(MathHelper.ToRadians(-180), 0, MathHelper.ToRadians(30)), new() { WingType.UpperRight, WingType.LowerRight }) },
            { PositionType.Shrimp, new CreviWingAnim(AnimType.All, new Vector3(0, 0, MathHelper.ToRadians(80))) },
            { PositionType.BothUp, new CreviWingAnim(AnimType.All, new Vector3(MathHelper.ToRadians(40), 0, MathHelper.ToRadians(-80))) },
            { PositionType.BothDown, new CreviWingAnim(AnimType.All, new Vector3(MathHelper.ToRadians(80), 0, MathHelper.ToRadians(80))) },
        };

        public TextureMesh mesh = mesh;
        public WingType wingType = (WingType)wingType;
        public Vector3 newPos = PositionRotations[PositionType.IdleFront].desiredPosition;
        public Vector3 oldPos = PositionRotations[PositionType.IdleBack].desiredPosition;
        public PositionType currentAnimation = PositionType.None;

        public float wingCompletion = 0;

        /// <summary>
        /// Is this wing currently drawing flipped?
        /// </summary>
        public bool flipped = false;

        public bool defaultFlip = false;

        public bool IsAnimating()
        {
            if (currentAnimation == PositionType.None)
                return false;
            CreviWingAnim currentAnimType = PositionRotations[currentAnimation];
            AnimType animType = currentAnimType.whichWings2Anim;
            if (animType == AnimType.All)
                return true;
            if (IsLeftWing && (animType == AnimType.BothLeft || animType == AnimType.LowerLeft || animType == AnimType.UpperLeft))
                return true;
            if (IsRightWing && (animType == AnimType.BothRight || animType == AnimType.LowerRight || animType == AnimType.UpperRight))
                return true;
            if (IsUpperWing && (animType == AnimType.BothUpper || animType == AnimType.UpperRight || animType == AnimType.UpperLeft))
                return true;
            if (IsLowerWing && (animType == AnimType.BothLower || animType == AnimType.LowerLeft || animType == AnimType.LowerRight))
                return true;
            return false;
        }

        public void PlayAnimationSingular(PositionType animationPosition)
        {
            if (newPos != PositionRotations[animationPosition].desiredPosition)
            {
                oldPos = newPos;
                newPos = PositionRotations[animationPosition].desiredPosition;
                currentAnimation = animationPosition;
                flipped = defaultFlip;
                PositionRotations[animationPosition].wingsToFlip.ForEach(w => flipped = (w == wingType) ? !flipped : flipped);
            }
        }

        public void DoWingRotation()
        {
            if (IsAnimating())
            {
                Vector3 finale = Vector3.Lerp(oldPos, newPos, Crevi.localAI[3]);
                float origin = IsUpperWing ? (mesh.segmentsY - 2) * mesh.segmentHeight : 2 * mesh.segmentHeight;
                TextureMesh.RotateGrid(mesh, finale.X * flipped.ToDirectionInt(), finale.Y * flipped.ToDirectionInt() + (flipped ? MathHelper.Pi : 0), finale.Z * -flipped.ToDirectionInt() + Crevi.rotation, new Vector2(0, origin));
            }
        }
    }

    public class CreviWingAnim(CreviWing.AnimType wingType, Vector3 desiredPosition, List<CreviWing.WingType> wingsToFlip = default)
    {
        public CreviWing.AnimType whichWings2Anim = wingType;

        public Vector3 desiredPosition = desiredPosition;

        public List<CreviWing.WingType> wingsToFlip = wingsToFlip ?? new List<CreviWing.WingType>();

    }
}
