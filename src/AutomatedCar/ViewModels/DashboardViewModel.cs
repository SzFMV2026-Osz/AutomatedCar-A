namespace AutomatedCar.ViewModels
{
    using AutomatedCar.Models;
    using AutomatedCar.SystemComponents.Packets;
    using ReactiveUI;
    using System.ComponentModel;

    public class DashboardViewModel : ViewModelBase
    {
        public CarViewModel ControlledCar { get; set; }
        public IReadOnlyCollisionWarningPacket CollisionWarning { get; set; }
        bool isWarningVisible;

        public DashboardViewModel(AutomatedCar controlledCar)
        {
            this.ControlledCar = new CarViewModel(controlledCar);
            this.CollisionWarning = controlledCar.VirtualFunctionBus.CollisionWarningPacket;

            IReadOnlyPowertrainPacket packet = controlledCar.VirtualFunctionBus.PowertrainPacket;
            if(packet != null)
            {
                this.isWarningVisible = packet.Velocity > 70;

                if(packet is INotifyPropertyChanged notifyPacket)
                {
                    notifyPacket.PropertyChanged += (sender, args) =>
                    {
                        if (args.PropertyName == nameof(IReadOnlyPowertrainPacket.Velocity))
                        {
                            this.IsWarningVisible = packet.Velocity > 70;
                        }
                    };
                }
            }
        }

        public bool IsWarningVisible
        {
            get => this.isWarningVisible;
            private set => this.RaiseAndSetIfChanged(ref this.isWarningVisible, value);
        }


    }
}