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
            if (boss.Kind == "sentry") KeepOath(boss, dt);
            if (boss.Kind != "troll" && boss.StunFor <= 0) return Think(boss, intent, dt);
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

        private static string[] MovesOf(string boss)
        {
            switch (boss)
            {
                case "weaver": return new[] { "spit", "leap", "eggs", "leap" };
                case "bull": return new[] { "charge", "stomp", "charge", "charge" };
                case "lancer": return new[] { "thrust", "sweep", "shove", "fence", "sweep" };
                case "bell": return new[] { "toll", "drop", "swing", "toll", "drop" };
                case "sentry": return new[] { "cross", "lunge", "judge", "wheel", "judge" };
                default: throw new InvalidOperationException(boss + " has no moves yet.");
            }
        }

        private double Think(FoeBody boss, Intent intent, double dt)
        {
            if (boss.OpenFor > 0) return 0;
            boss.Pose = BossPose.Walk;
            if (boss.Move == null)
            {
                if ((boss.NextMoveIn -= dt) > 0) return 1;
                var order = MovesOf(boss.Kind);
                boss.Move = new BossMove { Name = order[boss.Turn++ % order.Length] };
            }
            var move = boss.Move;
            move.Time += dt;
            var end = move.Name switch
            {
                "spit" => Spit(boss, move),
                "leap" => LeapAt(boss, move),
                "eggs" => LayEggs(boss, move),
                "charge" => ChargeAtWall(boss, move, dt),
                "stomp" => Stomp(boss, move),
                "thrust" => Thrust(boss, move),
                "sweep" => SweepPike(boss, move, dt),
                "shove" => Shove(boss, move),
                "fence" => Fence(boss, move, dt),
                "toll" => Toll(boss, move, Math.Atan2(intent.Y, intent.X)),
                "drop" => DropBell(boss, move),
                "swing" => SwingBell(boss, move),
                "cross" => Cross(boss, move),
                "lunge" => Lunge(boss, move),
                "judge" => Judge(boss, move),
                _ => Wheel(boss, move, dt),
            };
            if (end == MoveEnd.Open)
            {
                Expose(boss, 2.1);
                boss.NextMoveIn = .9 - .2 * boss.Phase;
            }
            else if (end == MoveEnd.Done)
            {
                boss.Move = null;
                boss.Flies = false;
                boss.NextMoveIn = 1.3 - .3 * boss.Phase;
            }
            return 0;
        }

        private enum MoveEnd { NotYet, Done, Open }

        /// <summary>Three balls of web, one of them right at the hero. What it covers slows him down.</summary>
        private MoveEnd Spit(FoeBody boss, BossMove move)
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

        private MoveEnd LeapAt(FoeBody boss, BossMove move)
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

        private MoveEnd LayEggs(FoeBody boss, BossMove move)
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

        private MoveEnd Stomp(FoeBody boss, BossMove move)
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

        private (double X, double Y) NearHero(double spread)
        {
            var x = Geometry.Clamp(Hero.X + (_rng.Next() - .5) * spread, 22, Arena.Width - 22);
            var y = Geometry.Clamp(Hero.Y + (_rng.Next() - .5) * spread * .8, 22, Arena.Height - 22);
            return (x, y);
        }

        private static double ToWall(FoeBody boss, double angle)
        {
            var cos = Math.Cos(angle);
            var sin = Math.Sin(angle);
            var acrossX = cos > .001 ? (Arena.Width - boss.Radius - boss.X) / cos : cos < -.001 ? (boss.Radius - boss.X) / cos : 1e9;
            var acrossY = sin > .001 ? (Arena.Height - boss.Radius - boss.Y) / sin : sin < -.001 ? (BossTop - boss.Y) / sin : 1e9;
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
