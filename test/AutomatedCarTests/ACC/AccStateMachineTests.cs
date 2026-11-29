namespace AutomatedCarTests.ACC
{
    using AutomatedCar.ACC;
    using Xunit;
    using static AutomatedCarTests.ACC.AccTestHelper;

    public class AccStateMachineTests
    {
        private static readonly AccInputs Normal = Inputs(20);

        [Fact]
        public void StartsOff()
        {
            Assert.Equal(AccState.Off, new AccStateMachine().State);
        }

        [Fact]
        public void Toggle_SwitchesOnAndOff()
        {
            var sm = new AccStateMachine();

            Assert.Equal(AccTransition.Activated, sm.Update(true, Normal));
            Assert.Equal(AccState.Active, sm.State);

            Assert.Equal(AccTransition.Deactivated, sm.Update(true, Normal));
            Assert.Equal(AccState.Off, sm.State);
            Assert.Equal(AccDeactivationReason.Driver, sm.LastDeactivationReason);
        }

        [Fact]
        public void Brake_SwitchesOff()
        {
            var sm = new AccStateMachine();
            sm.Update(true, Normal);

            Assert.Equal(AccTransition.Deactivated, sm.Update(false, Normal with { DriverBrake = true }));
            Assert.Equal(AccDeactivationReason.Brake, sm.LastDeactivationReason);
        }

        [Fact]
        public void Aeb_SwitchesOff()
        {
            var sm = new AccStateMachine();
            sm.Update(true, Normal);

            sm.Update(false, Normal with { AebActive = true });

            Assert.Equal(AccState.Off, sm.State);
            Assert.Equal(AccDeactivationReason.Aeb, sm.LastDeactivationReason);
        }

        [Fact]
        public void LeavingDrive_SwitchesOff()
        {
            var sm = new AccStateMachine();
            sm.Update(true, Normal);

            sm.Update(false, Normal with { InDrive = false });

            Assert.Equal(AccState.Off, sm.State);
            Assert.Equal(AccDeactivationReason.Gear, sm.LastDeactivationReason);
        }

        [Fact]
        public void CannotSwitchOn_WhileBraking_Aeb_OrNotInDrive()
        {
            var sm = new AccStateMachine();

            Assert.Equal(AccTransition.None, sm.Update(true, Normal with { DriverBrake = true }));
            Assert.Equal(AccTransition.None, sm.Update(true, Normal with { AebActive = true }));
            Assert.Equal(AccTransition.None, sm.Update(true, Normal with { InDrive = false }));
            Assert.Equal(AccState.Off, sm.State);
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

        [Fact]
        public void BrakeWhileOverridden_SwitchesOff()
        {
            var sm = new AccStateMachine();
            sm.Update(true, Normal with { DriverThrottle = true });

            sm.Update(false, Normal with { DriverThrottle = true, DriverBrake = true });

            Assert.Equal(AccState.Off, sm.State);
        }
    }
}
