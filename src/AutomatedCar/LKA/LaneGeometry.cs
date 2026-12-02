namespace AutomatedCar.LKA
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using AutomatedCar.SystemComponents.Movement;
    using Avalonia;

    public static class LaneGeometry
    {
        public const double LaneWidth = 165;
        public const double PixelsPerMeter = PhysicsConstants.PixelsPerMeter;

        private const double SameMarkingTolerance = 20;
        private const double LaneWidthTolerance = 45;
        private const double TileGapTolerance = 5;

        public static Point ToCarFrame(Point world, Point carPosition, double carRotationDegrees)
        {
            double rotation = carRotationDegrees * Math.PI / 180.0;
            double dx = world.X - carPosition.X;
            double dy = world.Y - carPosition.Y;
            return new Point(
                (dx * Math.Cos(rotation)) + (dy * Math.Sin(rotation)),
                (dx * Math.Sin(rotation)) - (dy * Math.Cos(rotation)));
        }

        public static List<double> MarkingsAt(IEnumerable<List<Point>> markings, double forward)
        {
            var laterals = new List<double>();
            foreach (var line in markings)
            {
                for (int i = 0; i < line.Count - 1; i++)
                {
                    Point a = line[i];
                    Point b = line[i + 1];
                    if (a.Y == b.Y || forward < Math.Min(a.Y, b.Y) - TileGapTolerance || forward > Math.Max(a.Y, b.Y) + TileGapTolerance)
                    {
                        continue;
                    }

                    double t = (forward - a.Y) / (b.Y - a.Y);
                    laterals.Add(a.X + (t * (b.X - a.X)));
                }
            }

            laterals.Sort();
            var merged = new List<double>();
            foreach (double lateral in laterals)
            {
                if (merged.Count == 0 || lateral - merged[^1] > SameMarkingTolerance)
                {
                    merged.Add(lateral);
                }
            }

            return merged;
        }

        public static double? LaneCenter(IList<double> markings, double around)
        {
            return Enumerable.Range(0, Math.Max(0, markings.Count - 1))
                .Where(i => Math.Abs(markings[i + 1] - markings[i] - LaneWidth) <= LaneWidthTolerance)
                .Select(i => (double?)((markings[i] + markings[i + 1]) / 2))
                .OrderBy(center => Math.Abs(center.Value - around))
                .FirstOrDefault();
        }

        public static double FollowCurvature(double near, double mid, double far, double start, double h, double preview)
        {
            double c = (far - (2 * mid) + near) / (2 * h * h);
            double slopeAtStart = ((mid - near) / h) - (c * h);
            double a = near - (slopeAtStart * start) + (c * start * start);
            double b = slopeAtStart - (2 * c * start);

            return (2 * c) + (2 * (a + (b * preview)) / (preview * preview));
        }

        public static int SteeringForCurvature(double curvature, SteeringSystem steering)
        {
            if (Math.Abs(curvature) < 1e-9)
            {
                return 0;
            }

            double radius = 1 / Math.Abs(curvature) / PixelsPerMeter;

            double wheelAngle = radius <= steering.CarWidth
                ? steering.MaxWheelAngle
                : Math.Atan(steering.WheelBase / (radius - steering.CarWidth)) * 180 / Math.PI;

            int input = (int)Math.Round(Math.Sign(curvature) * wheelAngle * DriverInput.SteeringMax / steering.MaxWheelAngle);
            return Math.Clamp(input, -DriverInput.SteeringMax, DriverInput.SteeringMax);
        }
    }
}
