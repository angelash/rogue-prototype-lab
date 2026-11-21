using System;

namespace RingToss.Core
{
    public static class ThrowGesture
    {
        // Drag distances are fractions of the viewport height, independent of desktop scaling.
        public const double MinimumPull = .012;
        public const double FullPull = .40;
        public const double DefaultElevation = 45;

        public static ThrowInput3D Read(double aimX, double aimZ, double pull, double elevation)
        {
            double bearing = Math.Atan2(aimX - Rules3D.LaunchPoint.X, aimZ - Rules3D.LaunchPoint.Z) * 180 / Math.PI;
            return new ThrowInput3D(Math.Max(-30, Math.Min(30, bearing)), elevation,
                4 + 8 * Math.Max(0, Math.Min(1, pull / FullPull)));
        }

        // Unassisted path at prize height. A fan or board can change the actual throw.
        public static Double3 FreeLanding(ThrowInput3D input)
        {
            Double3 v = input.InitialVelocity();
            double drop = Rules3D.LaunchPoint.Y - Rules3D.AcceptHeight;
            double t = (v.Y + Math.Sqrt(v.Y * v.Y + 2 * Rules.Gravity * drop)) / Rules.Gravity;
            return ContinuousGeometry3D.Position(Rules3D.LaunchPoint, v, t);
        }
    }
}
