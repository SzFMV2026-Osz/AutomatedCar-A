namespace AutomatedCarTests.ACC
{
    using AutomatedCar.ACC;
    using Xunit;
    using static AutomatedCarTests.ACC.AccTestHelper;

    public class AccStateMachineTests
    {
        private static readonly AccInputs Normal = Inputs(20);

        [Fact]
        public void Toggle_SwitchesOnAndOff()
        {
            var sm = new AccStateMachine();

            Assert.Equal(AccTransition.Activated, sm.Update(true, Normal));
            Assert.Equal(AccState.Active, sm.State);

            sm.Update(true, Normal);
            Assert.Equal(AccState.Off, sm.State);
            Assert.Equal(AccDeactivationReason.Driver, sm.LastDeactivationReason);
        }

        [Fact]
        public void BrakeAebOrLeavingDrive_SwitchesOff_WithReason()
        {
            var cases = new[]
            {
                (Normal with { DriverBrake = true }, AccDeactivationReason.Brake),
                (Normal with { AebActive = true }, AccDeactivationReason.Aeb),
                (Normal with { InDrive = false }, AccDeactivationReason.Gear),
            };

            foreach (var (input, reason) in cases)
            {
                var sm = new AccStateMachine();
                sm.Update(true, Normal);

                sm.Update(false, input);

                Assert.Equal(AccState.Off, sm.State);
                Assert.Equal(reason, sm.LastDeactivationReason);
            }
        }

        [Fact]
        public void Throttle_OverridesUntilReleased()
        {
            var sm = new AccStateMachine();
            sm.Update(true, Normal);

            sm.Update(false, Normal with { DriverThrottle = true });
            Assert.Equal(AccState.Overridden, sm.State);

            sm.Update(false, Normal);
            Assert.Equal(AccState.Active, sm.State);
        }
    }
}
