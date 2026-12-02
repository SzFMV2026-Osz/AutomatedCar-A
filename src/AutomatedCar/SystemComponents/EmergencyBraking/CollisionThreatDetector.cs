namespace AutomatedCar.SystemComponents.EmergencyBraking
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using AutomatedCar.Models;
    using AutomatedCar.NPC;
    using AutomatedCar.SystemComponents.Movement;
    using Avalonia;

    /// <summary>
    /// Predicts whether an object's footprint intersects the car's path, including
    /// moving pedestrians. Parallel traffic in another lane does not trigger AEB.
    /// The prediction assumes constant headings and velocities for a short horizon.
    /// </summary>
    public static class CollisionThreatDetector
    {
        public const double PredictionHorizonSeconds = 7.0;

        private const double SafetyClearancePixels = 12.5; // 0.25 m
        private const double Epsilon = 1e-8;

        public static CollisionThreat Assess(global::AutomatedCar.Models.AutomatedCar car, WorldObject target, double speedMps)
        {
            ArgumentNullException.ThrowIfNull(car);

            if (target == null || ReferenceEquals(target, car) || speedMps <= 0.01 || !IsObstacle(target))
            {
                return null;
            }

            Point[] own = GetFootprint(car);
            Point[] other = GetFootprint(target);
            double angle = PhysicsConstants.ToRadians(car.Rotation);
            var forward = new Point(Math.Sin(angle), -Math.Cos(angle));
            var ownVelocity = Scale(forward, speedMps * PhysicsConstants.PixelsPerMeter);
            Point otherVelocity = GetVelocity(target);
            Point relativeVelocity = Subtract(otherVelocity, ownVelocity);

            // Ignore objects completely behind the front bumper.
            double ownFront = own.Max(p => Dot(Subtract(p, new Point(car.X, car.Y)), forward));
            double otherFront = other.Max(p => Dot(Subtract(p, new Point(car.X, car.Y)), forward));
            if (otherFront < ownFront - 1.0)
            {
                return null;
            }

            double? collisionTime = FirstIntersectionTime(own, other, relativeVelocity);
            if (!collisionTime.HasValue)
            {
                return null;
            }

            double targetRear = other.Min(p => Dot(Subtract(p, new Point(car.X, car.Y)), forward));
            double gapMeters = Math.Max(0, targetRear - ownFront) / PhysicsConstants.PixelsPerMeter;
            double forwardSpeed = Dot(otherVelocity, forward) / PhysicsConstants.PixelsPerMeter;
            return new CollisionThreat(target, collisionTime.Value, gapMeters, forwardSpeed);
        }

        private static bool IsObstacle(WorldObject target)
        {
            return target.Collideable || target.WorldObjectType == WorldObjectType.Tree ||
                   target.WorldObjectType == WorldObjectType.Pedestrian || target.WorldObjectType == WorldObjectType.Car;
        }

        private static Point GetVelocity(WorldObject target)
        {
            double speed = 0;
            double heading = target.Rotation;
            if (target is IReadOnlyNpc npc)
            {
                speed = npc.SpeedMps;
                heading = npc.HeadingDeg;
            }
            else if (target is global::AutomatedCar.Models.AutomatedCar automated)
            {
                speed = automated.MovementController.Speed;
            }
            else if (target is Car car)
            {
                speed = car.Speed / PhysicsConstants.PixelsPerMeter;
            }

            double angle = PhysicsConstants.ToRadians(heading);
            return new Point(
                Math.Sin(angle) * speed * PhysicsConstants.PixelsPerMeter,
                -Math.Cos(angle) * speed * PhysicsConstants.PixelsPerMeter);
        }

        // Use a conservative, oriented footprint. A bounding rectangle is convex,
        // so the swept separating-axis test works for detailed/concave sprite polygons too.
        private static Point[] GetFootprint(WorldObject obj)
        {
            double minX;
            double maxX;
            double minY;
            double maxY;
            var points = obj.RawGeometries
                .Where(g => g != null)
                .SelectMany(g => g.Points)
                .ToList();

            if (points.Count > 0)
            {
                minX = points.Min(p => p.X) - obj.RotationPoint.X;
                maxX = points.Max(p => p.X) - obj.RotationPoint.X;
                minY = points.Min(p => p.Y) - obj.RotationPoint.Y;
                maxY = points.Max(p => p.Y) - obj.RotationPoint.Y;
            }
            else
            {
                double width = obj.WorldObjectType switch
                {
                    WorldObjectType.Car => 53,
                    WorldObjectType.Pedestrian => 18,
                    WorldObjectType.Tree => 22,
                    _ => 25,
                };
                double length = obj.WorldObjectType switch
                {
                    WorldObjectType.Car => 120,
                    WorldObjectType.Pedestrian => 18,
                    WorldObjectType.Tree => 22,
                    _ => 25,
                };
                if (obj is global::AutomatedCar.Models.AutomatedCar)
                {
                    width = 53;
                    length = 120;
                }

                minX = -width;
                maxX = width;
                minY = -length;
                maxY = length;
            }

            double angle = PhysicsConstants.ToRadians(obj.Rotation);
            double cos = Math.Cos(angle);
            double sin = Math.Sin(angle);
            Point Corner(double localX, double localY) => new Point(
                obj.X + (localX * cos) - (localY * sin),
                obj.Y + (localX * sin) + (localY * cos));

            return new[]
            {
                Corner(minX, minY),
                Corner(maxX, minY),
                Corner(maxX, maxY),
                Corner(minX, maxY),
            };
        }

        /// <summary>
        /// Continuous separating-axis intersection for two oriented rectangles.
        /// The relative velocity makes this detect pedestrians crossing the road
        /// while rejecting vehicles passing safely in an adjacent lane.
        /// </summary>
        private static double? FirstIntersectionTime(Point[] own, Point[] other, Point relativeVelocity)
        {
            double start = 0;
            double end = PredictionHorizonSeconds;
            foreach (Point axis in EdgeNormals(own).Concat(EdgeNormals(other)))
            {
                double ownMin = own.Min(p => Dot(p, axis)) - SafetyClearancePixels;
                double ownMax = own.Max(p => Dot(p, axis)) + SafetyClearancePixels;
                double otherMin = other.Min(p => Dot(p, axis));
                double otherMax = other.Max(p => Dot(p, axis));
                double relativeSpeed = Dot(relativeVelocity, axis);

                if (Math.Abs(relativeSpeed) < Epsilon)
                {
                    if (ownMax < otherMin || otherMax < ownMin)
                    {
                        return null;
                    }

                    continue;
                }

                double enter = (ownMin - otherMax) / relativeSpeed;
                double leave = (ownMax - otherMin) / relativeSpeed;
                start = Math.Max(start, Math.Min(enter, leave));
                end = Math.Min(end, Math.Max(enter, leave));
                if (start > end)
                {
                    return null;
                }
            }

            return start <= end ? start : null;
        }

        private static IEnumerable<Point> EdgeNormals(Point[] rectangle)
        {
            for (int i = 0; i < rectangle.Length; i++)
            {
                Point edge = Subtract(rectangle[(i + 1) % rectangle.Length], rectangle[i]);
                double length = Math.Sqrt(Dot(edge, edge));
                if (length > Epsilon)
                {
                    yield return new Point(-edge.Y / length, edge.X / length);
                }
            }
        }

        private static Point Subtract(Point a, Point b) => new Point(a.X - b.X, a.Y - b.Y);

        private static Point Scale(Point a, double s) => new Point(a.X * s, a.Y * s);

        private static double Dot(Point a, Point b) => (a.X * b.X) + (a.Y * b.Y);
    }
}
