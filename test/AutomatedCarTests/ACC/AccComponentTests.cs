namespace AutomatedCarTests.ACC
{
    using AutomatedCar.ACC;
    using AutomatedCar.SystemComponents;
    using Xunit;
    using static AutomatedCarTests.ACC.AccTestHelper;

    public class AccComponentTests
    {
        private static readonly AccCommands Toggle = new AccCommands(true, false, false, false);

        private readonly VirtualFunctionBus bus = new VirtualFunctionBus();
        private readonly FakeAccInputSource inputs = new FakeAccInputSource();
        private readonly FakeAccCommandSource commands = new FakeAccCommandSource();
        private readonly FakePowertrain powertrain = new FakePowertrain();

        private AccComponent Create() => new AccComponent(this.bus, this.inputs, this.commands, this.powertrain.Send);

        [Fact]
        public void PublishesPacketOnTheBus()
        {
            var acc = this.Create();

            Assert.Same(acc.Packet, this.bus.AccPacket);
            Assert.Equal(AccState.Off, this.bus.AccPacket.State);
            Assert.Equal(30, this.bus.AccPacket.SetSpeedKmh);
        }

        [Fact]
        public void SwitchOn_SetSpeedIsCurrentSpeed()
        {
            var acc = this.Create();
            this.inputs.Current = Inputs(50 / 3.6);

            this.commands.Press(Toggle);
            acc.Step(Dt);

            Assert.Equal(AccState.Active, acc.Packet.State);
            Assert.Equal(50, acc.Packet.SetSpeedKmh);
        }

        [Fact]
        public void PlusMinus_OnlyWhenOn()
        {
            var acc = this.Create();

            this.commands.Press(new AccCommands(false, true, false, false));
            acc.Step(Dt);
            Assert.Equal(30, acc.Packet.SetSpeedKmh);

            this.commands.Press(Toggle);
            acc.Step(Dt);
            this.commands.Press(new AccCommands(false, true, false, false));
            acc.Step(Dt);
            Assert.Equal(40, acc.Packet.SetSpeedKmh);
        }

        [Fact]
        public void TimeGap_CanBeChangedAnyTime()
        {
            var acc = this.Create();

            this.commands.Press(new AccCommands(false, false, false, true));
            acc.Step(Dt);

            Assert.Equal(1.2, acc.Packet.TimeGapSeconds, 9);
        }

        [Fact]
        public void Off_SendsNull_ButShowsLead()
        {
            var acc = this.Create();
            this.inputs.Current = Inputs(10, CarAhead(5, speedMps: 0));

            acc.Step(Dt);

            Assert.Equal(1, this.powertrain.Calls);
            Assert.Null(this.powertrain.Last);
            Assert.Equal(0, acc.Packet.BrakeRequest);
            Assert.True(acc.Packet.HasLead);
            Assert.Equal(5, acc.Packet.LeadDistanceM, 6);
        }

        [Fact]
        public void Active_WithSlowLeadClose_SendsBrake()
        {
            var acc = this.Create();
            this.inputs.Current = Inputs(20, CarAhead(10, speedMps: 10));

            this.commands.Press(Toggle);
            acc.Step(Dt);

            Assert.True(acc.Packet.AccelerationRequestMps2 < 0);
            Assert.True(this.powertrain.Last.Brake > 0);
            Assert.Equal(0, this.powertrain.Last.Throttle);
            Assert.Equal(this.powertrain.Last.Brake, acc.Packet.BrakeRequest);
        }

        [Fact]
        public void Active_BelowSetSpeed_SendsThrottle()
        {
            var acc = this.Create();
            this.inputs.Current = Inputs(50 / 3.6);
            this.commands.Press(Toggle);
            acc.Step(Dt);

            this.commands.Press(new AccCommands(false, true, false, false));
            acc.Step(Dt);

            Assert.Equal(60, acc.Packet.SetSpeedKmh);
            Assert.True(this.powertrain.Last.Throttle > 0);
            Assert.Equal(0, this.powertrain.Last.Brake);
        }

        [Fact]
        public void SpeedLimit_LowersTarget()
        {
            var acc = this.Create();
            this.inputs.Current = Inputs(80 / 3.6) with { SpeedLimitKmh = 50 };

            this.commands.Press(Toggle);
            acc.Step(Dt);

            Assert.Equal(80, acc.Packet.SetSpeedKmh);
            Assert.Equal(50, acc.Packet.TargetSpeedKmh, 6);
            Assert.True(acc.Packet.AccelerationRequestMps2 < 0);
        }

        [Fact]
        public void DriverBrake_SwitchesOffAndLetsGo()
        {
            var acc = this.Create();
            this.inputs.Current = Inputs(20, CarAhead(10, speedMps: 10));
            this.commands.Press(Toggle);
            acc.Step(Dt);

            this.inputs.Current = this.inputs.Current with { DriverBrake = true };
            acc.Step(Dt);

            Assert.Equal(AccState.Off, acc.Packet.State);
            Assert.Equal(AccDeactivationReason.Brake, acc.Packet.DeactivationReason);
            Assert.Null(this.powertrain.Last);
        }

        [Fact]
        public void DriverThrottle_Overrides_SendsNull()
        {
            var acc = this.Create();
            this.inputs.Current = Inputs(20);
            this.commands.Press(Toggle);
            acc.Step(Dt);

            this.inputs.Current = this.inputs.Current with { DriverThrottle = true };
            acc.Step(Dt);

            Assert.Equal(AccState.Overridden, acc.Packet.State);
            Assert.Null(this.powertrain.Last);
        }
    }
}
