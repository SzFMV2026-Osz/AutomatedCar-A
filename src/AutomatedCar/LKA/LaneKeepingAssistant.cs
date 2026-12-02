namespace AutomatedCar.LKA
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using AutomatedCar.Helpers;
    using AutomatedCar.Models;
    using AutomatedCar.SystemComponents;
    using AutomatedCar.SystemComponents.Movement;
    using Avalonia;
    using Avalonia.Input;

    public class LaneKeepingAssistant : SystemComponent
    {
        public const double MinLookahead = 250;
        public const double MaxLookahead = 1200;
        public const double LookaheadTime = 0.8;
        public const double WarningMargin = 150;
        public const double WarningTime = 1.5;
        public const double TrackingStep = 150;
        public const double CurvatureSpan = 300;
        public const double CorrectionPreview = 0.6;
        public const double VisibleFrom = 250;

        private static readonly string[] HardRoads = { "45left", "45right", "90left", "90right", "crossroad", "tjunction", "rotary" };

        private static readonly SteeringSystem Steering = new ();

        private readonly Models.AutomatedCar car;
        private readonly LkaPacket packet = new ();

        public LaneKeepingAssistant(VirtualFunctionBus virtualFunctionBus, Models.AutomatedCar car)
            : base(virtualFunctionBus)
        {
            this.car = car;
            virtualFunctionBus.LkaPacket = this.packet;
        }

        public bool Enabled { get; private set; }

        public static int? Evaluate(IEnumerable<WorldObject> roads, Point position, double rotation, double speed)
        {
            double lookahead = Math.Clamp(speed * LookaheadTime, MinLookahead, MaxLookahead);
            double warningDistance = Math.Max(lookahead + WarningMargin, speed * WarningTime);

            var tiles = roads
                .Select(road => (road, markings: GeometryHelper.GetWorldPolygons(road)
                    .Select(line => line.Select(p => LaneGeometry.ToCarFrame(p, position, rotation)).ToList())
                    .ToList()))
                .ToList();

            if (tiles.Any(tile => IsHard(tile.road) && tile.markings.Any(line => line.Any(p =>
                p.Y >= -LaneGeometry.LaneWidth && p.Y <= warningDistance && Math.Abs(p.X) <= 2 * LaneGeometry.LaneWidth))))
            {
                return null;
            }

            var markings = tiles.SelectMany(tile => tile.markings).ToList();
            double? ownLane = LaneGeometry.LaneCenter(LaneGeometry.MarkingsAt(markings, VisibleFrom), 0);
            if (ownLane == null || Math.Abs(ownLane.Value) > LaneGeometry.LaneWidth)
            {
                return null;
            }

            double end = Math.Max(lookahead, VisibleFrom + (2 * CurvatureSpan));
            int steps = (int)Math.Ceiling((end - VisibleFrom) / TrackingStep);
            double step = (end - VisibleFrom) / steps;
            var centers = new double[steps + 1];
            centers[0] = ownLane.Value;
            for (int i = 1; i <= steps; i++)
            {
                double expected = i == 1 ? centers[0] : (2 * centers[i - 1]) - centers[i - 2];
                double? center = LaneGeometry.LaneCenter(LaneGeometry.MarkingsAt(markings, VisibleFrom + (step * i)), expected);
                if (center == null)
                {
                    return null;
                }

                centers[i] = center.Value;
            }

            int k = Math.Max(1, (int)Math.Floor(CurvatureSpan / step));
            double curvature = LaneGeometry.FollowCurvature(centers[0], centers[k], centers[2 * k], VisibleFrom, step * k, lookahead * CorrectionPreview);
            return LaneGeometry.SteeringForCurvature(curvature, Steering);
        }

        public void Toggle()
        {
            this.Enabled = !this.Enabled;
        }

        public override void Process()
        {
            if (this.Enabled && (Keyboard.IsKeyDown(Key.Left) || Keyboard.IsKeyDown(Key.Right)))
            {
                this.Enabled = false;
            }

            var roads = this.virtualFunctionBus.CameraPacket?.RelevantRoads ?? new List<WorldObject>();
            int? steering = Evaluate(roads, new Point(this.car.X, this.car.Y), this.car.Rotation, Math.Abs(this.car.Speed));
            this.packet.Available = steering.HasValue;
            if (!this.Enabled)
            {
                steering = null;
            }

            this.packet.State = !this.Enabled ? LkaState.Off : steering.HasValue ? LkaState.Active : LkaState.Unavailable;
            this.car.MovementController.SetAssistInput(
                InputSource.LKA,
                steering.HasValue ? new DriverInput { Steering = steering.Value } : null);
        }

        private static bool IsHard(WorldObject road)
        {
            return HardRoads.Any(name => road.Filename.Contains(name));
        }
    }
}
