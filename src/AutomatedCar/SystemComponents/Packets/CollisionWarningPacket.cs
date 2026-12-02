namespace AutomatedCar.SystemComponents.Packets
{
    using ReactiveUI;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;

    public class CollisionWarningPacket : ReactiveObject, IReadOnlyCollisionWarningPacket
    {
        private bool isWarningActive;
        private bool isWarningVisible;
        private bool isEmergencyBraking;
        private double distanceMeters;
        private double timeToCollisionSeconds;

        public bool IsWarningActive
        {
            get => this.isWarningActive;
            set => this.RaiseAndSetIfChanged(ref this.isWarningActive, value);
        }

        public bool IsWarningVisible
        {
            get => this.isWarningVisible;
            set => this.RaiseAndSetIfChanged(ref this.isWarningVisible, value);
        }

        public bool IsEmergencyBraking
        {
            get => this.isEmergencyBraking;
            set => this.RaiseAndSetIfChanged(ref this.isEmergencyBraking, value);
        }

        public double DistanceInMeters
        {
            get => this.distanceMeters;
            set => this.RaiseAndSetIfChanged(ref this.distanceMeters, value);
        }

        public double TimeToCollisionInSeconds
        {
            get => this.timeToCollisionSeconds;
            set => this.RaiseAndSetIfChanged(ref this.timeToCollisionSeconds, value);
        }
    }
}
