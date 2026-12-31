using System.Collections.Generic;
using System.Linq;
using G2.Core;
using NUnit.Framework;

namespace G2.Tests
{
    public class CoachTests
    {
        static List<Cue> Cues(DriveSession s, Flaw flaw, Cue atShift, out int shoulderWhileMoving)
        {
            var d = new ScriptedDriver(s, flaw); var c = new Coach(s); var seen = new List<Cue>(); shoulderWhileMoving = 0;
            while (!s.Done && s.T < 240)
            {
                var cue = c.Next(); if (seen.Count == 0 || seen[seen.Count - 1] != cue) seen.Add(cue);
                if (cue == atShift && s.Task.Kind == TaskKind.LaneChange && System.Math.Abs(s.Car.Heading) > 0.02) shoulderWhileMoving++;
                s.Step(d.Drive());
            }
            return seen;
        }

        [Test] public void A_good_drive_walks_through_every_cue_in_order()
        {
            var want = new[] { Cue.CentreMirror, Cue.Shoulder, Cue.Signal, Cue.StopAtLine, Cue.LookLeft, Cue.LookRight, Cue.Shoulder, Cue.Go, Cue.SideMirror, Cue.Signal, Cue.Shoulder, Cue.MoveOver, Cue.SignalOff };
            var got = Cues(Data.Session(), Flaw.None, Cue.None, out _); int i = 0;
            foreach (var c in got) if (i < want.Length && c == want[i]) i++;
            Assert.That(i, Is.EqualTo(want.Length), string.Join(" ", got));
        }

        [Test] public void A_missed_shoulder_check_is_still_being_asked_for_when_the_car_moves()
        {
            Cues(Data.Session(), Flaw.SkipsShoulderOnLaneChange, Cue.Shoulder, out int n);
            Assert.That(n, Is.GreaterThan(0));
        }

        [Test] public void A_car_in_the_blind_spot_gives_wait() =>
            Assert.That(Cues(Data.Session(Data.BlindSpotCar), Flaw.None, Cue.None, out _).Contains(Cue.Wait));

        [Test] public void A_driver_who_speeds_is_told_to_slow_down() =>
            Assert.That(Cues(Data.Session(), Flaw.SpeedsInSchoolZone, Cue.None, out _).Contains(Cue.SlowDown));
    }
}
