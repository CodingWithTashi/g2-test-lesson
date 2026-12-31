using System;
using System.IO;
using System.Linq;
using G2.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace G2.Tests
{
    public static class Data
    {
        public static string Read(string path)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
                for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
                {
                    var f = Path.Combine(d.FullName, "Assets/G2/Resources", path);
                    if (File.Exists(f)) return File.ReadAllText(f);
                }
            throw new FileNotFoundException(path);
        }
        public static RuleSet Rules() => new RuleSet(Read("Data/rules.json"));
        public static DriveSession Session(Action<DriveSession> setup = null)
        {
            var s = new DriveSession(RoadMap.Parse(Read("Data/maps/block.json")), Rules()); setup?.Invoke(s); return s;
        }
        public static string List(ScoreSheet s) => string.Join(" ", s.Faults.Select(f => f.ToString()));
        /// <summary>A car that sits beside the player's left rear corner around the lane change, then overtakes.</summary>
        public static void BlindSpotCar(DriveSession s) => Follow(s, -4);
        /// <summary>A car close behind in the next lane: no contact, but no room either.</summary>
        public static void CloseCar(DriveSession s) => Follow(s, -9);
        static void Follow(DriveSession s, double offset) => s.Traffic.Actors.Add(new Actor
        { Id = "blind", Lane = s.Map.Lane("orchard_eb1"), S = 325, Speed = 0, Desired = 0, PaceOffset = offset, PaceSeconds = 9, PaceFromS = 308 });
        public static void Stream(DriveSession s)
        {
            for (int i = 0; i < 9; i++) s.Traffic.Actors.Add(new Actor { Id = "eb" + i, Lane = s.Map.Lane(i % 3 == 2 ? "orchard_eb1" : "orchard_eb0"), S = 250 - i * 60, Speed = 13, Desired = 13.5 });
        }
    }

    public class ScriptedDrivers
    {
        [Test] public void Perfect_driver_has_no_mistakes()
        {
            var r = ScriptedDriver.Run(Data.Session(), Flaw.None);
            Assert.That(Data.List(r), Is.Empty); Assert.That(r.Passed);
        }

        [TestCase(Flaw.RollsStop, "rolling_stop")]
        [TestCase(Flaw.RunsStop, "ran_stop")]
        [TestCase(Flaw.StopsPastLine, "stop_past_line")]
        [TestCase(Flaw.SkipsShoulderOnLaneChange, "missed_shoulder:left")]
        [TestCase(Flaw.QuickTapShoulder, "missed_shoulder:left")]
        [TestCase(Flaw.SkipsShoulderOnTurn, "missed_shoulder:right")]
        [TestCase(Flaw.LateSignalOnTurn, "late_signal:right")]
        [TestCase(Flaw.LateSignalOnLaneChange, "late_signal:left")]
        [TestCase(Flaw.NoSignalOnLaneChange, "no_signal:left")]
        [TestCase(Flaw.SpeedsInSchoolZone, "over_limit")]
        [TestCase(Flaw.SpeedsDangerously, "dangerous_speed")]
        [TestCase(Flaw.TurnsIntoWrongLane, "wrong_lane:right")]
        [TestCase(Flaw.TouchesCurb, "curb_touch")]
        [TestCase(Flaw.MountsCurb, "curb_mount")]
        [TestCase(Flaw.Hesitates, "hesitation")]
        [TestCase(Flaw.LeavesSignalOn, "signal_left_on:left")]
        [TestCase(Flaw.SkipsMirrorBeforeSlowing, "missed_mirror:right")]
        [TestCase(Flaw.SkipsLookLeft, "missed_look:left")]
        public void Bad_driver_is_caught_for_exactly_one_mistake(Flaw flaw, string expected) =>
            Assert.That(Data.List(ScriptedDriver.Run(Data.Session(), flaw)), Is.EqualTo(expected));

        [Test] public void Ignoring_mirrors_is_recorded_once_per_long_gap_and_as_nothing_else()
        {
            var r = ScriptedDriver.Run(Data.Session(), Flaw.IgnoresMirrors);
            Assert.That(r.Faults.Select(f => f.Code).Distinct(), Is.EqualTo(new[] { "mirror_rhythm" })); Assert.That(r.TopFixes().Count, Is.EqualTo(1));
        }

        [Test] public void Two_flaws_are_both_reported()
        {
            var r = ScriptedDriver.Run(Data.Session(), Flaw.RollsStop | Flaw.SkipsShoulderOnLaneChange);
            Assert.That(Data.List(r), Is.EqualTo("rolling_stop missed_shoulder:left"));
        }
    }

    public class WithTraffic
    {
        [Test] public void Perfect_driver_waits_for_the_car_in_the_blind_spot()
        {
            var s = Data.Session(Data.BlindSpotCar); var r = ScriptedDriver.Run(s, Flaw.None);
            Assert.That(Data.List(r), Is.Empty);
            Assert.That(s.Looks.All.Count(g => g.Target == Look.LeftShoulder), Is.GreaterThan(1), "the car must really have been in the way");
        }

        [Test] public void Skipping_the_shoulder_check_beside_a_car_is_one_critical_with_its_cause()
        {
            var r = ScriptedDriver.Run(Data.Session(Data.BlindSpotCar), Flaw.SkipsShoulderOnLaneChange);
            Assert.That(Data.List(r), Is.EqualTo("collision:left<-missed_shoulder"));
            Assert.That(r.Passed, Is.False); Assert.That((r.Critical, r.Major), Is.EqualTo((1, 0)));
        }

        [Test] public void Cutting_in_front_of_a_close_car_is_one_forced_brake_with_its_cause()
        {
            var r = ScriptedDriver.Run(Data.Session(Data.CloseCar), Flaw.SkipsShoulderOnLaneChange);
            Assert.That(Data.List(r), Is.EqualTo("forced_brake:left<-missed_shoulder")); Assert.That((r.Critical, r.Major), Is.EqualTo((1, 0)));
        }

        [Test] public void Perfect_driver_joins_a_busy_road_without_making_anyone_brake_hard()
        {
            var s = Data.Session(Data.Stream); var r = ScriptedDriver.Run(s, Flaw.None);
            Assert.That(Data.List(r), Is.Empty);
        }

        [Test] public void Same_input_gives_the_same_result_every_time()
        {
            string Once() { var s = Data.Session(Data.BlindSpotCar); var r = ScriptedDriver.Run(s, Flaw.SkipsShoulderOnLaneChange); return Data.List(r) + string.Join(",", s.Replay.Select(f => f.X.ToString("R") + f.Y.ToString("R"))); }
            Assert.That(Once(), Is.EqualTo(Once()));
        }

        [Test] public void Debrief_clip_shows_ten_seconds_around_the_mistake()
        {
            var s = Data.Session(); var fix = ScriptedDriver.Run(s, Flaw.SkipsShoulderOnLaneChange).TopFixes().Single(); var clip = s.Clip(fix);
            Assert.That(clip.Last().T - clip.First().T, Is.EqualTo(10).Within(0.1)); Assert.That(fix.Want, Is.EqualTo(Look.LeftShoulder));
            Assert.That(clip.Any(c => c.Look == Look.LeftMirror) && clip.All(c => c.Look != Look.LeftShoulder));
        }
    }

    public class Parts
    {
        [Test] public void A_tap_too_short_to_see_anything_does_not_count()
        {
            var g = new GlanceLog(); for (int i = 0; i <= 100; i++) g.Step(i >= 20 && i < 45 ? Look.LeftShoulder : Look.Ahead, i * 0.02);
            Assert.That(g.All.Single().Seen, Is.LessThan(0.2)); Assert.That(g.Find(0, 2, 0.4, Look.LeftShoulder), Is.Null); Assert.That(g.Find(0, 2, 0.1, Look.LeftShoulder), Is.Not.Null);
        }

        [Test] public void Car_creeps_coasts_stops_and_reverses()
        {
            var c = new Vehicle(new Vec2(0, 0), 0); void Run(double s, DriverInput u) { for (int i = 0; i < s * 50; i++) c.Step(u, 0.02); }
            Run(8, new DriverInput { Gear = Gear.D }); Assert.That(c.SpeedKmh, Is.InRange(5.5, 7.5), "creep");
            Run(6, new DriverInput { Gear = Gear.D, Gas = 0.8 }); double fast = c.Speed; Run(2, new DriverInput { Gear = Gear.D }); Assert.That(c.Speed, Is.LessThan(fast).And.GreaterThan(fast - 2), "coast");
            Run(4, new DriverInput { Gear = Gear.D, Brake = 0.6 }); Assert.That(c.Speed, Is.Zero, "stop");
            Run(3, new DriverInput { Gear = Gear.R }); Assert.That(c.Speed, Is.LessThan(-1), "reverse");
        }

        [Test] public void Turning_circle_is_that_of_a_compact_car()
        {
            var c = new Vehicle(new Vec2(0, 0), 0); double far = 0; for (int i = 0; i < 3000; i++) { c.Step(new DriverInput { Gear = Gear.D, Steer = -1 }, 0.02); far = Math.Max(far, c.Wheel(3).Y); }
            TestContext.WriteLine("kerb to kerb " + far.ToString("F1") + " m"); Assert.That(far, Is.InRange(9.0, 11.5));
        }

        [Test] public void Holding_the_wheel_angle_while_looking_keeps_the_car_in_its_lane()
        {
            double Drift(double hold)
            {
                var wheel = new ThumbWheel { HoldSeconds = hold }; var c = new Vehicle(new Vec2(0, 0), 0, 13); const double bend = 0.05; double r = Vehicle.Wheelbase / Math.Tan(bend * 0.61);
                for (int i = 0; i < 50; i++) wheel.Update(true, Math.Pow(bend, 1 / 1.6), 0.02);
                c.Steer = -bend * 0.61; for (int i = 0; i < 50; i++) c.Step(new DriverInput { Gear = Gear.D, Gas = 0.15, Steer = wheel.Update(false, 0, 0.02) }, 0.02);
                return Math.Abs((c.Rear - new Vec2(0, -r)).Length - r);
            }
            TestContext.WriteLine($"off line after a 1 s look: hold {Drift(1.0):F2} m, no hold {Drift(0):F2} m");
            Assert.That(Drift(1.0), Is.LessThan(0.1)); Assert.That(Drift(0), Is.GreaterThan(3 * Drift(1.0)));
        }
    }

    public class DataFiles
    {
        [Test] public void Every_rule_and_place_has_a_source_date_and_confidence()
        {
            var rules = JObject.Parse(Data.Read("Data/rules.json")); var route = JObject.Parse(Data.Read("Data/route.json"));
            foreach (var p in ((JObject)rules["rules"]).Properties().Concat(((JObject)route["limits"]).Properties()))
                foreach (var k in new[] { "value", "source", "checked_on", "confidence" }) Assert.That(p.Value[k]?.ToString(), Is.Not.Null.And.Not.Empty, p.Name + "." + k);
        }

        [Test] public void Rules_marked_as_scored_are_exactly_the_rules_scoring_uses()
        {
            var s = Data.Session(Data.CloseCar); ScriptedDriver.Run(s, Flaw.SkipsShoulderOnLaneChange); var used = s.Rules.Read.ToHashSet();
            foreach (var flaw in new[] { Flaw.TouchesCurb | Flaw.SpeedsInSchoolZone, Flaw.LeavesSignalOn | Flaw.RollsStop }) { s = Data.Session(); ScriptedDriver.Run(s, flaw); used.UnionWith(s.Rules.Read); }
            used.UnionWith(s.Rules.Faults.Select(f => f.Basis).Where(b => b != ""));
            var marked = ((JObject)JObject.Parse(Data.Read("Data/rules.json"))["rules"]).Properties().Where(p => (bool)p.Value["used_in_scoring"]).Select(p => p.Name);
            Assert.That(used, Is.EquivalentTo(marked));
        }

        [Test] public void Every_mistake_has_kind_feedback_text()
        {
            var text = JObject.Parse(Data.Read("Text/en.json"));
            foreach (var f in Data.Rules().Faults) Assert.That((string)text["fault." + f.Code], Is.Not.Null.And.Not.Empty, f.Code);
            foreach (var bad in new[] { "wrong!", "you will pass", "guarantee", "% chance" }) Assert.That(text.ToString().ToLowerInvariant(), Does.Not.Contain(bad));
        }
    }
}
