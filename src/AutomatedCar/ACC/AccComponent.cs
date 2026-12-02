namespace AutomatedCar.ACC
{
    using System;
    using AutomatedCar.SystemComponents;
    using AutomatedCar.SystemComponents.Movement;
    using AutomatedCar.SystemComponents.EmergencyBraking;

    public sealed class AccComponent : SystemComponent
    {
        private const double KmhPerMps = 3.6;

        private readonly IAccInputSource inputs;
        private readonly IAccCommandSource commands;
        private readonly Action<DriverInput> sendToPowertrain;
        private readonly AccSettings settings;
        private readonly AccStateMachine stateMachine = new AccStateMachine();
        private readonly LeadVehicleSelector selector;
        private readonly LeadTracker tracker = new LeadTracker();
        private readonly AccController controller;
        private readonly AccPacket packet = new AccPacket();

        public AccComponent(
            VirtualFunctionBus virtualFunctionBus,
            IAccInputSource inputs,
            IAccCommandSource commands,
            Action<DriverInput> sendToPowertrain,
            AccSettings settings = null,
            LeadVehicleSelector selector = null,
            AccController controller = null)
            : base(virtualFunctionBus)
        {
            this.inputs = inputs ?? throw new ArgumentNullException(nameof(inputs));
            this.commands = commands ?? throw new ArgumentNullException(nameof(commands));
            this.sendToPowertrain = sendToPowertrain ?? throw new ArgumentNullException(nameof(sendToPowertrain));
            this.settings = settings ?? new AccSettings();
            this.selector = selector ?? new LeadVehicleSelector();
            this.controller = controller ?? new AccController();

            virtualFunctionBus.AccPacket = this.packet;
            this.Publish(AccOutput.None, null, default);
        }

        public IReadOnlyAccPacket Packet => this.packet;

        public static AccComponent AttachTo(Models.AutomatedCar car)
        {
            ArgumentNullException.ThrowIfNull(car);

            return new AccComponent(
                car.VirtualFunctionBus,
                new WorldAccInputSource(
                    car,
                    () => Models.World.Instance.WorldObjects,
                    () => car.EmergencyBrake != null && car.EmergencyBrake.IsBraking,
                    () => null),
                new KeyboardAccCommandSource(() => WorldAccInputSource.IsSelected(car)),
                input => car.MovementController.SetAssistInput(InputSource.ACC, input));
        }

        public override void Process() => this.Step(1.0 / GameBase.TicksPerSecond);

        public void Step(double deltaSeconds)
        {
            AccInputs input = this.inputs.Read();
            AccCommands command = this.commands.Poll();

            var transition = this.stateMachine.Update(command.Toggle, input);
            if (transition == AccTransition.Activated)
            {
                this.settings.InitFromCurrentSpeed(input.EgoSpeedMps * KmhPerMps);
            }

            if (command.CycleTimeGap)
            {
                this.settings.CycleTimeGap();
            }

            if (this.stateMachine.State != AccState.Off)
            {
                if (command.SpeedUp)
                {
                    this.settings.Increase();
                }

                if (command.SpeedDown)
                {
                    this.settings.Decrease();
                }
            }

            // tracked even when the ACC is off, so the dashboard can show it
            var candidate = this.selector.Select(input.Ego, input.Objects);
            var lead = this.tracker.Update(candidate, input.EgoSpeedMps, deltaSeconds);

            AccOutput output = AccOutput.None;
            PedalRequest pedals = default;
            if (this.stateMachine.State == AccState.Active)
            {
                double targetKmh = this.settings.SetSpeedKmh;
                if (input.SpeedLimitKmh is double limit)
                {
                    targetKmh = Math.Min(targetKmh, limit);
                }

                output = this.controller.Compute(input.EgoSpeedMps, targetKmh / KmhPerMps, lead, this.settings.TimeGapSeconds);
                pedals = AccPedalMapper.Map(output.AccelerationMps2, input.EgoSpeedMps, input.Vehicle);
                this.sendToPowertrain(new DriverInput { Throttle = pedals.Throttle, Brake = pedals.Brake });
            }
            else
            {
                // null = the ACC lets go of the pedals
                this.sendToPowertrain(null);
            }

            this.Publish(output, lead, pedals);
        }

        private void Publish(AccOutput output, LeadState lead, PedalRequest pedals)
        {
            this.packet.State = this.stateMachine.State;
            this.packet.DeactivationReason = this.stateMachine.LastDeactivationReason;
            this.packet.SetSpeedKmh = this.settings.SetSpeedKmh;
            this.packet.TimeGapSeconds = this.settings.TimeGapSeconds;
            this.packet.TargetSpeedKmh = output.TargetSpeedMps * KmhPerMps;
            this.packet.HasLead = lead != null;
            this.packet.LeadDistanceM = lead?.DistanceM ?? 0;
            this.packet.LeadSpeedKmh = (lead?.LeadSpeedMps ?? 0) * KmhPerMps;
            this.packet.DesiredGapM = output.DesiredGapM;
            this.packet.AccelerationRequestMps2 = output.AccelerationMps2;
            this.packet.ThrottleRequest = pedals.Throttle;
            this.packet.BrakeRequest = pedals.Brake;
        }
    }
}
