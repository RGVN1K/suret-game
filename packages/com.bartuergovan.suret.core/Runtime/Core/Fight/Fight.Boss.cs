using System;

namespace Suret.Core
{
    /// <summary>
    /// The gate in the middle of the mountain is held by one of three, the summit by one of the hero's own keepers. A boss makes one move at a time: a warning,
    /// the move itself, and after the big ones its weak spot stays open for a moment. That moment is the fight.
    /// </summary>
    public sealed partial class Fight
    {
        private const double BossComesAt = 3, BossRisesFor = 1.6;
        private const double CrowdBesideBoss = .6;
        /// <summary>A boss is tall: higher up his head would leave the picture.</summary>
        private const double BossTop = 88;
        private const double OpenBonus = 1.6;
        private const double ClubEvery = 2.7;
        private const double SipShare = .02;

        private bool _bossCalled;
        private double? _sips;
        private double _sippedAt;
        private BossAct[]? _moves;
        /// <summary>How far the hero was from the boss when the step began.</summary>
        private double _bossAway;

        /// <summary>The keeper of the gate, from the moment it stands. It stays here after its death.</summary>
        public FoeBody? Boss { get; private set; }
        public bool IsBossRound => _climb.BossAt(Round) != null;
        public bool IsSummit => Round == Climb.LastStop;

        private void CallTheBoss()
        {
            if (_bossCalled || Time <= BossComesAt || !(_climb.BossAt(Round) is string boss)) return;
            _bossCalled = true;
            _arrivals.Add(new Arrival { Kind = boss, X = Arena.Width / 2, Y = BossTop, TimeLeft = BossRisesFor });
            _happenings.Add(new Happening { Kind = HappeningKind.BossCalled, X = Arena.Width / 2, Y = BossTop, Blow = boss });
        }

        /// <summary>Returns how fast it walks now, as a share of its speed.</summary>
        private double LeadBoss(FoeBody boss, Intent intent, double distance, double dt)
        {
            if (boss.Kind == "troll") SwingClub(boss, intent, distance, dt);
            boss.OpenFor -= dt;
            var left = boss.Hp / boss.MaxHp;
            var phase = !IsSummit ? left < .5 ? 1 : 0 : left < .33 ? 2 : left < .66 ? 1 : 0;
            if (phase > boss.Phase)
            {
                boss.Phase = phase;
                Enrage(boss);
            }
            boss.ToHero = Math.Atan2(intent.Y, intent.X);
            _bossAway = distance;
            KeepItsRule(boss, dt);
            if (boss.Kind != "troll" && boss.StunFor <= 0) return Think(boss, dt);
            boss.Pose = boss.OpenFor > 0 ? BossPose.Open : boss.WaitFor > 0 ? BossPose.Warn : BossPose.Walk;
            return boss.OpenFor > 0 ? 0 : 1;
        }

        private void SwingClub(FoeBody troll, Intent intent, double distance, double dt)
        {
            if ((troll.ClubIn -= dt) > 0) return;
            troll.ClubIn = ClubEvery;
            if (distance >= 195)
            {
                troll.ClubIn = .5;
                return;
            }
            var reach = Math.Min(distance, 82);
            troll.WaitFor = .9;
            Threaten(troll.X + intent.X * reach, troll.Y + intent.Y * reach, 78, .9, 34, FallKind.Club, rock =>
            {
                rock.By = troll;
                rock.BreaksStone = troll.Phase > 0;
            });
        }

        /// <summary>One move of a boss. It is called every step until it says that it is over.</summary>
        internal delegate MoveEnd BossAct(FoeBody boss, BossMove move, double dt);

        /// <summary>The moves of a boss, in the order it makes them, again and again.</summary>
        private BossAct[] MovesOf(string boss)
        {
            switch (boss)
            {
                case "weaver": return new BossAct[] { Spit, LeapAt, LayEggs, LeapAt };
                case "bull": return new BossAct[] { ChargeAtWall, Stomp, ChargeAtWall, ChargeAtWall };
                case "lancer": return new BossAct[] { Thrust, SweepPike, Shove, Fence, SweepPike };
                case "bell": return new BossAct[] { Toll, DropBell, SwingBell, Toll, DropBell };
                case "sentry": return new BossAct[] { Cross, Lunge, Judge, Wheel, Judge };
                case "quiver": return new BossAct[] { RainQuills, Roll, ShakeOff, Volley, ShakeOff };
                case "stag": return new BossAct[] { Roam, Bellow, Roam, GrowAntlers };
                case "undertow": return new BossAct[] { Inhale, SpinGrit, TossRocks, Inhale, Gale };
                case "mirror": return new BossAct[] { CastRays, ThrowShards, StepThroughMirror, Pray };
                case "hush": return new BossAct[] { Stitch, CloseIn, LungeAtVoice, Stitch, CloseIn };
                case "glass": return new BossAct[] { Prism, RainGlass, StompGlass, Panes };
                case "tax": return new BossAct[] { Levy, Collect, Stamp, Audit, Collect };
                case "gilt": return new BossAct[] { SpillGold, GoldenFists, Melt, Magnet, GoldenFists };
                case "mole": return new BossAct[] { PopUp, Tremor, PopUp, Flurry, PopUp };
                case "arms": return new BossAct[] { FanOfSwords, PressPalms, WheelOfSwords, HurlSwords };
                case "puppet": return new BossAct[] { PuppetCut, PuppetSweep, PuppetThrust, PuppetSpin, PuppetBow };
                case "paper": return new BossAct[] { ShredPaper, DivePaper, SpinPaper, DivePaper, TurnPage };
                case "mask": return new BossAct[] { Mingle, FanOfKnives, Waltz, Mingle, Toast };
                case "second": return new BossAct[] { StabInTheBack, KnivesFromBothSides, StabInTheBack, WalkInSmoke, CrossTheRoom };
                case "lone": return new BossAct[] { ShakeCrumbs, Clap, TossCrumbs, ReachForHim };
                case "masters": return new BossAct[] { FirstLesson, SecondLesson, ThirdLesson, LastLesson };
                case "fists": return new BossAct[] { Jab, Grab, SlapTheGround, ClapHands, ReachForHands };
                case "client": return new BossAct[] { ClientCuts, ClientOrbs, ClientLeap, ClientRain, ClientBurst };
                case "daughter": return new BossAct[] { Play, CallFather, BringTheBear, Tantrum, CallFather };
                case "jars": return new BossAct[] { FillShelves, TossJars, CallNames, RattleJars, TossJars };
                case "unpaid": return new BossAct[] { ShadeClaws, ShadePools, ShadeCollects, ShadeWaves, ShadeSwallows };
                case "tribe": return new BossAct[] { CallTheVillage, ChiefsAxe, ChiefsHail, ChiefsBreath, ChiefsAxe };
                case "winter": return new BossAct[] { Gusts, WinterIcicles, Whiteout, Gusts, Avalanche };
                case "redself": return new BossAct[] { Chop, RedLeap, ThrowHatchets, RedWhirl, Chop, RedRoar };
                case "hangman": return new BossAct[] { Execute, Cleave, DropBlocks, Execute, GreatAxe };
                case "oathless": return new BossAct[] { Profane, MarchOfSentences, BlackHammer, BlackCharge, RingOfTheOath };
                case "blind": return new BossAct[] { TapWithTheSword, DropWeights, TapWithTheSword, Gavel };
                case "waiter": return new BossAct[] { SkyFalls, Halo, Suns, SkyFalls, Doze };
                case "flood": return new BossAct[] { Waves, Swirls, HeavyRain, Tide };
                case "lampless": return new BossAct[] { LampSmoke, Sigh, Sparks, Soot, Sigh };
                case "sewn": return new BossAct[] { BiteWithWolf, MaulWithBear, ThrowFeathers, Lurch };
                case "cleaner": return new BossAct[] { TrimTheRot, Snip, SprayClean, TrimTheRot, Hedge };
                case "evergreen": return new BossAct[] { Shackle, Vines, PetalStorm, LashBranches, PetalStorm };
                default: throw new InvalidOperationException(boss + " has no moves yet.");
            }
        }

        /// <summary>A small rule of its own that runs beside the moves, also while it is stunned.</summary>
        private void KeepItsRule(FoeBody boss, double dt)
        {
            switch (boss.Kind)
            {
                case "sentry": KeepOath(boss, dt); break;
                case "undertow": if (boss.OpenFor <= 0) DragHero(boss, (12 + 6 * boss.Phase) * dt); break;
                case "mirror": TurnMirror(boss, dt); break;
                case "hush": ListenForSpell(boss, dt); break;
                case "glass": BreakGlass(boss); break;
                case "tax": PocketCoins(boss); break;
                case "mole": TreadOnHoles(dt); break;
                case "arms": GrowArms(boss); break;
                case "paper": UnfoldPaper(boss); break;
                case "mask": LeadTheDance(boss, dt); break;
                case "lone": FallApart(boss, dt); break;
                case "masters": CallTheOther(boss); break;
                case "client": JoinHisHands(boss); break;
                case "unpaid": GrowWithTheDebt(boss, dt); break;
                case "tribe": WarmTheKin(boss, dt); break;
                case "winter": FreezeTheHero(boss, dt); break;
                case "redself": FeedTheRedSelf(boss, dt); break;
                case "oathless": PressTheSeals(boss, dt); break;
                case "blind": Listen(boss, dt); break;
                case "waiter": LetLightFall(boss, dt); break;
                case "flood": LetWaterRise(boss, dt); break;
                case "lampless": LightTheLamps(boss, dt); break;
                case "sewn": SewItBack(boss, dt); break;
                case "cleaner": LetThingsRot(boss, dt); break;
                case "evergreen": PullTheChains(boss, dt); break;
            }
        }

        /// <summary>What a blow is still worth against a boss that is not open. Some of them remember the blow.</summary>
        private double MeetTheKeeper(FoeBody boss, double damage, bool struck, double angle, ref bool held)
        {
            switch (boss.Kind)
            {
                case "mirror": return struck ? StrikeMirror(boss, damage, angle, ref held) : damage;
                case "glass": return StrikeGlass(boss, damage, struck, ref held);
                case "tax": return damage * (1 - Math.Min(.5, .02 * boss.Bag.Count));
                case "arms": return StrikeArms(boss, damage, struck, ref held);
                case "puppet": return StrikePuppet(boss, damage, ref held);
                case "paper": return StrikePaper(boss, damage, struck, angle, ref held);
                case "mask": return StrikeHost(boss, damage, struck);
                case "lone": return StrikeGiant(boss, damage, ref held);
                case "masters": return _throughElder != null ? damage : StrikeMaster(boss, damage, ref held);
                case "fists": return StrikePalms(boss, damage, struck, ref held);
                case "client":
                    if (struck) PayTheClient(boss);
                    return damage;
                case "daughter": return StrikeDaughter(damage, ref held);
                case "jars": return StrikeJarKeeper(damage, ref held);
                case "unpaid": return StrikeShade(boss, damage, struck, ref held);
                case "tribe": return StrikeChief(damage, ref held);
                case "redself": return damage * (boss.RagesFor > 0 ? 1.2 : .78);
                case "waiter": return StrikeWaiter(boss, damage, ref held);
                case "lampless": return StrikeLamp(damage, ref held);
                case "sewn": return StrikeSewn(boss, damage, struck);
                case "cleaner": return StrikeCleaner(boss, damage, ref held);
                case "evergreen": return StrikeEvergreen(damage, ref held);
                default: return damage;
            }
        }

        private double Think(FoeBody boss, double dt)
        {
            if (boss.Kind == "mole" && boss.OpenFor > 0) boss.IsUnder = false;
            if (boss.OpenFor > 0) return 0;
            boss.Pose = BossPose.Walk;
            if (boss.Move == null)
            {
                if ((boss.NextMoveIn -= dt) > 0) return 1;
                _moves ??= MovesOf(boss.Kind);
                boss.Move = new BossMove(_moves[boss.Turn++ % _moves.Length]);
            }
            var move = boss.Move;
            move.Time += dt;
            boss.Stride = 0;
            boss.IsPulling = false;
            var end = move.Do(boss, move, dt);
            if (end == MoveEnd.NotYet) return boss.Stride;
            boss.IsVeiled = false;
            if (end == MoveEnd.Open)
            {
                Expose(boss, 2.1);
                boss.NextMoveIn = .9 - .2 * boss.Phase;
            }
            else
            {
                boss.Move = null;
                boss.Flies = false;
                boss.NextMoveIn = 1.3 - .3 * boss.Phase;
            }
            return 0;
        }

        internal enum MoveEnd { NotYet, Done, Open }

        /// <summary>Three balls of web, one of them right at the hero. What it covers slows him down.</summary>
        private MoveEnd Spit(FoeBody boss, BossMove move, double dt)
        {
            if (!move.Begun)
            {
                boss.Pose = BossPose.Warn;
                if (move.Time > .55)
                {
                    for (var i = 0; i < 3 + 2 * boss.Phase; i++)
                    {
                        var (x, y) = i == 0 ? (Hero.X, Hero.Y) : NearHero(190);
                        Threaten(x, y, 32, .85, 16, FallKind.Web, rock => rock.LeavesWeb = true);
                    }
                    move.Begun = true;
                }
            }
            return move.Time > 1.3 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private MoveEnd LeapAt(FoeBody boss, BossMove move, double dt)
        {
            const double lasts = .95, crouches = .3;
            if (!move.Begun)
            {
                move.Begun = true;
                move.X = Geometry.Clamp(Hero.X, 30, Arena.Width - 30);
                move.Y = Geometry.Clamp(Hero.Y, BossTop - 20, Arena.Height - 30);
                Threaten(move.X, move.Y, 62, lasts, 38, FallKind.Leap, rock => rock.LeavesWeb = boss.Phase > 0);
                boss.Fly(0, 0);
            }
            boss.Pose = move.Time < crouches ? BossPose.Warn : BossPose.Strike;
            if (move.Time > crouches)
            {
                var left = Math.Max(.05, lasts - move.Time);
                boss.Fly((move.X - boss.X) / left, (Math.Max(BossTop, move.Y) - boss.Y) / left);
            }
            if (move.Time < lasts) return MoveEnd.NotYet;
            boss.Flies = false;
            return Repeats(boss, move, 0) ? MoveEnd.NotYet : MoveEnd.Open;
        }

        /// <summary>Once it is wounded, its big move comes twice in a row.</summary>
        private static bool Repeats(FoeBody boss, BossMove move, double startsAt)
        {
            if (boss.Phase == 0 || move.Repeated) return false;
            move.Repeated = true;
            move.Begun = false;
            move.Time = startsAt;
            return true;
        }

        private MoveEnd LayEggs(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            if (!move.Begun && move.Time > .5)
            {
                move.Begun = true;
                for (var i = 0; i < 5 + 2 * boss.Phase; i++)
                    if (_foes.Count < MostFoes)
                        _arrivals.Add(new Arrival
                        {
                            Kind = "spider",
                            TimeLeft = .6 + i * .08,
                            X = Geometry.Clamp(boss.X + (_rng.Next() - .5) * 120, 12, Arena.Width - 12),
                            Y = Geometry.Clamp(boss.Y + (_rng.Next() - .5) * 100, 12, Arena.Height - 12),
                        });
            }
            return move.Time > 1 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        /// <summary>Runs until the wall stops it. There its furnace opens.</summary>
        private MoveEnd ChargeAtWall(FoeBody boss, BossMove move, double dt)
        {
            const double warns = .8, speed = 380;
            if (!move.Begun)
            {
                move.Begun = true;
                move.Angle = Geometry.Angle(boss.X, boss.Y, Hero.X, Hero.Y);
                move.Length = ToWall(boss, move.Angle);
                _lines.Add(new WarningLine { X = boss.X, Y = boss.Y, Angle = move.Angle, Length = move.Length + boss.Radius, Width = 46, TimeLeft = warns, Lasts = warns });
            }
            if (move.Time < warns)
            {
                boss.Pose = BossPose.Warn;
                return MoveEnd.NotYet;
            }
            boss.Pose = BossPose.Strike;
            boss.Fly(Math.Cos(move.Angle) * speed, Math.Sin(move.Angle) * speed);
            if (boss.Phase > 0 && (move.DropIn -= dt) <= 0)
            {
                move.DropIn = .09;
                _patches.Add(new Patch { Kind = PatchKind.Fire, X = boss.X, Y = boss.Y + 10, Radius = 17, TimeLeft = 4.5 });
            }
            if (move.Time < warns + move.Length / speed) return MoveEnd.NotYet;
            boss.Flies = false;
            Say(HappeningKind.WallHit, boss.X + Math.Cos(move.Angle) * 20, boss.Y + Math.Sin(move.Angle) * 20, 46);
            return Repeats(boss, move, .15) ? MoveEnd.NotYet : MoveEnd.Open;
        }

        private MoveEnd Stomp(FoeBody boss, BossMove move, double dt)
        {
            boss.Pose = BossPose.Warn;
            if (!move.Begun)
            {
                move.Begun = true;
                Threaten(boss.X, boss.Y, 86, .9, 38, FallKind.Club);
                for (var i = 0; i < 4 + 2 * boss.Phase; i++)
                {
                    var (x, y) = NearHero(230);
                    Threaten(x, y, 24, 1.1 + i * .12, 16, FallKind.Rock, rock => rock.HitsFoes = true);
                }
            }
            return move.Time > 1.3 ? MoveEnd.Done : MoveEnd.NotYet;
        }

        private (double X, double Y) NearHero(double spread) => Near(Hero.X, Hero.Y, spread);

        private (double X, double Y) Near(double x, double y, double spread)
        {
            x = Geometry.Clamp(x + (_rng.Next() - .5) * spread, 22, Arena.Width - 22);
            y = Geometry.Clamp(y + (_rng.Next() - .5) * spread * .8, 22, Arena.Height - 22);
            return (x, y);
        }

        private static double ToWall(FoeBody boss, double angle) => ToWall(boss, angle, boss.Radius);

        private static double ToWall(FoeBody boss, double angle, double margin)
        {
            var cos = Math.Cos(angle);
            var sin = Math.Sin(angle);
            var acrossX = cos > .001 ? (Arena.Width - margin - boss.X) / cos : cos < -.001 ? (margin - boss.X) / cos : 1e9;
            var acrossY = sin > .001 ? (Arena.Height - margin - boss.Y) / sin : sin < -.001 ? (BossTop - boss.Y) / sin : 1e9;
            return Math.Max(0, Math.Min(acrossX, acrossY));
        }

        private void Threaten(double x, double y, double radius, double lasts, double damage, FallKind kind, Action<FallingRock>? more = null)
        {
            var rock = new FallingRock { X = x, Y = y, Radius = radius, TimeLeft = lasts, Lasts = lasts, Damage = damage, Kind = kind };
            more?.Invoke(rock);
            _rocks.Add(rock);
        }

        /// <summary>The weak spot is open: it stands still and takes much more.</summary>
        private void Expose(FoeBody boss, double seconds)
        {
            boss.OpenFor = seconds;
            boss.Move = null;
            boss.Flies = false;
            boss.Pose = BossPose.Open;
            Say(HappeningKind.WeakSpotOpen, boss.X, boss.Y);
        }

        /// <summary>A wounded boss changes the ground both of them stand on.</summary>
        private void Enrage(FoeBody boss)
        {
            _happenings.Add(new Happening { Kind = HappeningKind.BossEnraged, X = boss.X, Y = boss.Y, Foe = boss, Blow = boss.Kind });
            switch (boss.Kind)
            {
                case "weaver":
                    const double w = Arena.Width, h = Arena.Height;
                    foreach (var (x, y) in new[] { (30.0, 30.0), (w - 30, 30), (30, h - 30), (w - 30, h - 30), (w / 2, 16), (w / 2, h - 16), (16, h / 2), (w - 16, h / 2) })
                        _patches.Add(new Patch { Kind = PatchKind.Web, X = x, Y = y, Radius = 62, TimeLeft = 1000 });
                    break;
                case "bull": SplitTheGround(3, 20); break;
                case "daughter": ChangeDisguise(boss); break;
                case "masters": ChangeMasters(boss); break;
                case "flood": boss.Water = Math.Min(.9, boss.Water + .12); break;
                case "lancer": _pikesEvery = boss.Phase > 1 ? 1.7 : 2.6; break;
                case "bell": _echoesEvery = boss.Phase > 1 ? 2.4 : 3.6; break;
            }
        }

        private void SplitTheGround(int count, double radius)
        {
            for (int i = 0, made = 0; i < 40 && made < count; i++)
            {
                var pool = new LavaPool { X = 50 + _rng.Next() * (Arena.Width - 100), Y = 50 + _rng.Next() * (Arena.Height - 100), Radius = radius + _rng.Next() * 8 };
                if (AwayFromHero(pool.X, pool.Y) <= pool.Radius + 45) continue;
                if (Arena.Lava.Exists(other => Geometry.Distance(other.X, other.Y, pool.X, pool.Y) <= other.Radius + pool.Radius)) continue;
                Arena.Lava.Add(pool);
                made++;
            }
        }

        private void MoveBoss(FoeBody boss, Intent intent, double dt)
        {
            if (boss.Flies)
            {
                boss.X = Geometry.Clamp(boss.X + boss.FlyX * dt, boss.Radius, Arena.Width - boss.Radius);
                boss.Y = Geometry.Clamp(boss.Y + boss.FlyY * dt, BossTop, Arena.Height - boss.Radius);
                intent.Speed = 0;
            }
            boss.X = Geometry.Clamp(boss.X + intent.X * intent.Speed * dt, 5, Arena.Width - 5);
            boss.Y = Geometry.Clamp(boss.Y + intent.Y * intent.Speed * dt, BossTop - 14, Arena.Height - 5);
            foreach (var solid in Arena.Solids)   // nothing stands in its way for long
            {
                if (Geometry.Distance(solid.X, solid.Y, boss.X, boss.Y) >= solid.Radius + boss.Radius || !_crushed.Add(solid)) continue;
                Say(HappeningKind.WallHit, solid.X, solid.Y, solid.Radius + 10);
            }
        }

        /// <summary>Fire and web on the ground, and the arrows and charges that were announced.</summary>
        private void LetTheGroundBite(double dt)
        {
            ShineOnFoes();
            foreach (var print in _footprints) print.TimeLeft -= dt;
            _footprints.RemoveAll(print => print.TimeLeft <= 0);
            foreach (var patch in _patches) patch.TimeLeft -= dt;
            _patches.RemoveAll(patch => patch.TimeLeft <= 0);
            Hero.StingIn -= dt;
            if (Hero.StingIn > 0 || Hero.Dash != null || Hero.Dead || !StandsOn(PatchKind.Fire) && !StandsOn(PatchKind.Spores)) return;
            Hero.StingIn = .4;
            TakeDamage((5 + .9 * Round) * (StandsOn(PatchKind.Fire) ? 1 : .45));
        }

        private bool StandsOn(PatchKind kind) =>
            _patches.Exists(patch => patch.Kind == kind && AwayFromHero(patch.X, patch.Y) < patch.Radius);

        private void BurnInLava(double dt)
        {
            Hero.ScorchIn -= dt;
            if (Hero.Dash != null || Hero.ScorchIn > 0 || !Arena.IsLava(Hero.X, Hero.Y)) return;
            Hero.ScorchIn = .4;
            TakeDamage(3 + Round * .55);
        }

        private void ScorchFoe(FoeBody foe, double dt)
        {
            if (foe.IsBoss || foe.IsUnder || foe.Kind == "wraith" || !Arena.IsLava(foe.X, foe.Y) || (foe.ScorchIn -= dt) > 0) return;
            foe.ScorchIn = .4;
            HitFoe(foe, (4 + 4 * Round) * .35);
        }

        /// <summary>
        /// Health drunk from a foe. A boss is too big a cup: against it only a small share a second counts,
        /// or a hero who drains would never have to dodge.
        /// </summary>
        private void Drink(double amount)
        {
            if (Boss == null || !Boss.Alive)
            {
                Heal(amount);
                return;
            }
            var second = Stats.MaxHpOf(_loadout) * SipShare;
            _sips = Math.Min(second * 2, (_sips ?? second * 2) + Math.Max(0, Time - _sippedAt) * second);
            _sippedAt = Time;
            var drunk = Math.Min(amount, _sips.Value);
            _sips -= drunk;
            Heal(drunk);
        }
    }
}
