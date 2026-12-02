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
        public void SwitchOn_SetSpeedIsCurrentSpeed_PacketOnTheBus()
        {
            var acc = this.Create();
            this.inputs.Current = Inputs(50 / 3.6);

            this.commands.Press(Toggle);
            acc.Step(Dt);

            Assert.Same(acc.Packet, this.bus.AccPacket);
            Assert.Equal(AccState.Active, acc.Packet.State);
            Assert.Equal(50, acc.Packet.SetSpeedKmh);
        }

        [Fact]
        public void Off_SendsNull_ButShowsLead()
        {
            var acc = this.Create();
            this.inputs.Current = Inputs(10, CarAhead(5, speedMps: 0));

            acc.Step(Dt);

            Assert.Null(this.powertrain.Last);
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

            Assert.True(this.powertrain.Last.Brake > 0);
            Assert.Equal(0, this.powertrain.Last.Throttle);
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
            Assert.Null(this.powertrain.Last);
        }
    }
}
