using System;
using System.Collections.Generic;
using System.Linq;
using AutomatedCar.LKA;
using AutomatedCar.Models;
using AutomatedCar.SystemComponents.Movement;
using Avalonia;
using Avalonia.Media;
using Xunit;

namespace AutomatedCarTests.LKA
{
    public class LaneKeepingTests
    {
        private static WorldObject StraightRoad(string filename = "road_2lane_straight.png", int fromY = -5000, int toY = 1000)
        {
            var road = new WorldObject(0, 0, filename, worldObjectType: WorldObjectType.Road);
            foreach (int x in new[] { 10, 175, 340 })
            {
                road.RawGeometries.Add(new PolylineGeometry(new Points { new Point(x, fromY), new Point(x, toY) }, false));
            }

            return road;
        }

        [Fact]
        public void LaneCenterPicksTheLaneNearestToTheCar()
        {
            var markings = LaneGeometry.MarkingsAt(new List<List<Point>>
            {
                new () { new Point(-80, -10), new Point(-80, 10) },
                new () { new Point(85, -10), new Point(85, 10) },
                new () { new Point(250, -10), new Point(250, 10) },
            }, 0);

            Assert.Equal(2.5, LaneGeometry.LaneCenter(markings, 0));
            Assert.Equal(167.5, LaneGeometry.LaneCenter(markings, 150));
        }

        [Fact]
        public void SharedEdgesOfNeighbouringTilesCountOnce()
        {
            var markings = LaneGeometry.MarkingsAt(new List<List<Point>>
            {
                new () { new Point(0, -10), new Point(0, 0) },
                new () { new Point(0, 0), new Point(0, 10) },
            }, 0);

            Assert.Single(markings);
        }

        [Fact]
        public void CenteredCarDrivesStraight()
        {
            int? steering = LaneKeepingAssistant.Evaluate(new[] { StraightRoad() }, new Point(92.5, 0), 0, 500);

            Assert.Equal(0, steering);
        }

        [Theory]
        [InlineData(60, 1)]
        [InlineData(125, -1)]
        public void OffCenterCarSteersBackToTheCenter(double x, int expectedSign)
        {
            int? steering = LaneKeepingAssistant.Evaluate(new[] { StraightRoad() }, new Point(x, 0), 0, 500);

            Assert.Equal(expectedSign, Math.Sign(steering.Value));
        }

        [Fact]
        public void NoRoadReleasesTheControl()
        {
            Assert.Null(LaneKeepingAssistant.Evaluate(new List<WorldObject>(), new Point(92.5, 0), 0, 500));
        }

        [Fact]
        public void SharpCurveAheadReleasesTheControl()
        {
            var curve = StraightRoad("road_2lane_90left.png", fromY: -700, toY: -400);

            Assert.NotNull(LaneKeepingAssistant.Evaluate(new[] { StraightRoad() }, new Point(92.5, 0), 0, 500));
            Assert.Null(LaneKeepingAssistant.Evaluate(new[] { StraightRoad(), curve }, new Point(92.5, 0), 0, 500));
        }

        [Fact]
        public void FarAwaySharpCurveDoesNotReleaseTheControl()
        {
            var curve = StraightRoad("road_2lane_90left.png", fromY: -4000, toY: -3700);

            Assert.NotNull(LaneKeepingAssistant.Evaluate(new[] { StraightRoad(), curve }, new Point(92.5, 0), 0, 500));
        }

        [Fact]
        public void WarnsEarlierAtHigherSpeed()
        {
            var curve = StraightRoad("road_2lane_90left.png", fromY: -2300, toY: -2000);
            var roads = new[] { StraightRoad(), curve };

            Assert.NotNull(LaneKeepingAssistant.Evaluate(roads, new Point(92.5, 0), 0, 50 / 3.6 * LaneGeometry.PixelsPerMeter));
            Assert.Null(LaneKeepingAssistant.Evaluate(roads, new Point(92.5, 0), 0, 130 / 3.6 * LaneGeometry.PixelsPerMeter));
        }

        [Fact]
        public void CarOutsideTheLanesReleasesTheControl()
        {
            var otherRoad = StraightRoad();
            otherRoad.X = 3000;

            Assert.Null(LaneKeepingAssistant.Evaluate(new[] { otherRoad }, new Point(500, 0), 0, 500));
        }

        [Fact]
        public void CarJustOutsideTheRoadEdgeSteersBackIntoTheLane()
        {
            int? steering = LaneKeepingAssistant.Evaluate(new[] { StraightRoad() }, new Point(350, 0), 0, 500);

            Assert.True(steering < 0, $"steering: {steering}");
        }

        [Fact]
        public void ClosedLoopSettlesOnTheLaneCenter()
        {
            var road = new[] { StraightRoad(fromY: -100000) };
            var (_, maxOffset, _) = Drive(road, 52.5, 0, 5, 50, seconds: 10, settleSeconds: 5);

            Assert.True(maxOffset < 15, $"max offset from the lane center: {maxOffset:F1} px");
        }

        [Theory]
        [InlineData(30)]
        [InlineData(50)]
        [InlineData(90)]
        [InlineData(130)]
        public void KeepsTheLaneForAFullLapOfTheOval(int kmh)
        {
            var world = World.Instance;
            world.WorldObjects.Clear();
            world.PopulateFromJSON("AutomatedCar.Assets.oval.json");
            var roads = world.WorldObjects.FindAll(o => o.WorldObjectType == WorldObjectType.Road);

            var (activeRatio, maxOffset, turned) = Drive(roads, 555, 6400, 0, kmh, seconds: 90 * 50 / kmh, settleSeconds: 3);
            world.WorldObjects.Clear();

            string result = $"{kmh} km/h: turned {turned:F0} deg, active {activeRatio:P1}, max offset {maxOffset:F1} px";
            Assert.True(Math.Abs(turned) > 300 && activeRatio > 0.99 && maxOffset < 30, result);
        }

        private static (double activeRatio, double maxOffset, double turned) Drive(
            IList<WorldObject> roads, double x, double y, double rotation, double kmh, int seconds, int settleSeconds)
        {
            const double dt = 1.0 / 60;
            var steeringSystem = new SteeringSystem();
            double speed = kmh / 3.6;
            double maxOffset = 0;
            double startRotation = rotation;
            int active = 0;
            int ticks = 60 * seconds;

            for (int tick = 0; tick < ticks; tick++)
            {
                var position = new Point(x, y);
                int? steering = LaneKeepingAssistant.Evaluate(CameraView(roads, position, rotation), position, rotation, speed * LaneGeometry.PixelsPerMeter);
                if (steering.HasValue)
                {
                    active++;
                }

                if (tick > 60 * settleSeconds)
                {
                    var markings = new List<List<Point>>();
                    foreach (var road in roads)
                    {
                        foreach (var line in AutomatedCar.Helpers.GeometryHelper.GetWorldPolygons(road))
                        {
                            markings.Add(line.ConvertAll(p => LaneGeometry.ToCarFrame(p, position, rotation)));
                        }
                    }

                    double offset = LaneGeometry.LaneCenter(LaneGeometry.MarkingsAt(markings, 0), 0) ?? double.MaxValue;
                    maxOffset = Math.Max(maxOffset, Math.Abs(offset));
                }

                rotation += steeringSystem.GetYawRate(speed, steeringSystem.GetWheelAngle(steering ?? 0)) * dt;
                double heading = rotation * Math.PI / 180;
                x += Math.Sin(heading) * speed * dt * LaneGeometry.PixelsPerMeter;
                y -= Math.Cos(heading) * speed * dt * LaneGeometry.PixelsPerMeter;
            }

            return ((double)active / ticks, maxOffset, rotation - startRotation);
        }

        private static List<WorldObject> CameraView(IList<WorldObject> roads, Point position, double rotation)
        {
            double heading = rotation * Math.PI / 180;
            var windshield = new Point(position.X + (60 * Math.Sin(heading)), position.Y - (60 * Math.Cos(heading)));
            var view = new Triangle(60, 80 * LaneGeometry.PixelsPerMeter, rotation, windshield);
            return roads.Where(road => AutomatedCar.Helpers.GeometryHelper.IsInTriangle(road, view.MainPoint, view.Pt1, view.Pt2)).ToList();
        }
    }
}
