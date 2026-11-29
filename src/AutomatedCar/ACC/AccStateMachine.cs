using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutomatedCar.ACC
{
    public sealed class AccStateMachine
    {
        public AccState State { get; private set; } = AccState.Off;

        public AccDeactivationReason LastDeactivationReason { get; private set; } = AccDeactivationReason.None;

        public AccTransition Update(bool togglePressed, AccInputs input)
        {
            ArgumentNullException.ThrowIfNull(input);

            if (this.State == AccState.Off)
            {
                if (togglePressed && input.InDrive && !input.DriverBrake && !input.AebActive)
                {
                    this.State = input.DriverThrottle ? AccState.Overridden : AccState.Active;
                    this.LastDeactivationReason = AccDeactivationReason.None;
                    return AccTransition.Activated;
                }

                return AccTransition.None;
            }

            // order matters: AEB > brake > gear > button
            if (input.AebActive)
            {
                return this.SwitchOff(AccDeactivationReason.Aeb);
            }

            if (input.DriverBrake)
            {
                return this.SwitchOff(AccDeactivationReason.Brake);
            }

            if (!input.InDrive)
            {
                return this.SwitchOff(AccDeactivationReason.Gear);
            }

            if (togglePressed)
            {
                return this.SwitchOff(AccDeactivationReason.Driver);
            }

            this.State = input.DriverThrottle ? AccState.Overridden : AccState.Active;
            return AccTransition.None;
        }

        private AccTransition SwitchOff(AccDeactivationReason reason)
        {
            this.State = AccState.Off;
            this.LastDeactivationReason = reason;
            return AccTransition.Deactivated;
        }
    }
}
