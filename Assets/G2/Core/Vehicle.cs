using System;

namespace G2.Core
{
    public enum Gear { P, R, N, D }
    public enum Signal { Left = -1, Off = 0, Right = 1 }

    public struct DriverInput
    {
        /// <summary>-1 is full left, 1 is full right.</summary>
        public double Steer;
        public double Gas, Brake;
        public Signal Signal;
        public Gear Gear;
        public bool Hazards, ParkingBrake;
        public Look Look;
    }

    /// <summary>
    /// Compact automatic sedan. Bicycle model about the rear axle, which is exact enough at city speed
    /// and at parking speed. There is no tyre slip, on purpose: the brief rules out drift.
    /// </summary>
    public sealed class Vehicle
    {
        public const double Length = 4.6, Width = 1.8, Wheelbase = 2.7, RearOverhang = 0.95, HalfTrack = 0.85;
        const double MaxSteer = 0.61, SteerRate = 0.75;     // rad and rad/s at the road wheels
        const double CreepSpeed = 1.9, GasAccel = 3.2, BrakeDecel = 8.0;

        public Vec2 Rear; public double Heading, Speed, Steer, Accel;
        public Gear Gear = Gear.D;
        public Signal Signal { get; private set; }
        public bool Hazards, ParkingBrake, BrakeLights;
        Signal _stalk; bool _turned;

        public Vehicle(Vec2 rear, double heading, double speed = 0) { Rear = rear; Heading = heading; Speed = speed; }

        public Vec2 Forward => Vec2.FromAngle(Heading);
        public Vec2 Centre => Rear + Forward * (Length / 2 - RearOverhang);
        public Vec2 Front => Rear + Forward * (Length - RearOverhang);
        public Box Body => new Box(Centre, Heading, Length, Width);
        public double SpeedKmh => Math.Abs(Speed) * 3.6;

        public Vec2 Wheel(int i)
        {
            var axle = i < 2 ? Rear : Rear + Forward * Wheelbase;
            return axle + Forward.Left * (i % 2 == 0 ? HalfTrack : -HalfTrack);
        }

        public void Step(in DriverInput u, double dt)
        {
            Gear = u.Gear; Hazards = u.Hazards; ParkingBrake = u.ParkingBrake; BrakeLights = u.Brake > 0.02;
            Steer = MathG.Toward(Steer, -MathG.Clamp(u.Steer, -1, 1) * MaxSteer, SteerRate * dt);

            double dir = Gear == Gear.D ? 1 : Gear == Gear.R ? -1 : 0, v = Speed, drive = 0;
            if (dir != 0)
            {
                double along = v * dir;
                drive = dir * MathG.Clamp(u.Gas, 0, 1) * GasAccel * MathG.Clamp(1.2 - along / 40, 0, 1);
                if (along < CreepSpeed) drive += dir * 0.9 * (1 - along / CreepSpeed);
            }
            double resist = MathG.Clamp(u.Brake, 0, 1) * BrakeDecel + (ParkingBrake || Gear == Gear.P ? 4 : 0);
            if (Math.Abs(v) > CreepSpeed) resist += 0.25 + 0.0008 * v * v + (Gear == Gear.N ? 0 : 0.15);

            double next = v + drive * dt;
            next = MathG.Toward(next, 0, resist * dt);
            Accel = (next - v) / dt;
            double mean = (v + next) / 2, yaw = mean * Math.Tan(Steer) / Wheelbase * dt;
            Rear += Vec2.FromAngle(Heading + yaw / 2) * (mean * dt);
            Heading = MathG.WrapAngle(Heading + yaw);
            Speed = next;
            StepSignal(u.Signal);
        }

        /// <summary>The stalk cancels itself after a real turn of the wheel, not after a lane change.</summary>
        void StepSignal(Signal stalk)
        {
            if (stalk != _stalk) { _stalk = stalk; Signal = stalk; _turned = false; }
            if (Signal == Signal.Off) return;
            double toward = -Steer * (int)Signal;
            if (toward > 0.17) _turned = true;
            else if (_turned && toward < 0.05) { Signal = Signal.Off; _turned = false; }
        }
    }

    /// <summary>
    /// Thumb steering for touch. When the thumb leaves to look somewhere, the wheel keeps its angle for a
    /// moment, then eases back. Without the hold, a proper shoulder check would pull the car off line.
    /// </summary>
    public sealed class ThumbWheel
    {
        public double HoldSeconds = 1.0, CentreSeconds = 0.4, Curve = 1.6;
        public double Value { get; private set; }
        double _free;

        public double Update(bool touching, double raw, double dt)
        {
            if (touching)
            {
                _free = 0;
                raw = MathG.Clamp(raw, -1, 1);
                Value = Math.Sign(raw) * Math.Pow(Math.Abs(raw), Curve);
            }
            else if ((_free += dt) > HoldSeconds) Value *= Math.Exp(-dt / CentreSeconds);
            return Value;
        }
    }
}
