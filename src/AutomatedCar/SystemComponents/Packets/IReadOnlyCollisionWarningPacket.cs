namespace AutomatedCar.SystemComponents.Packets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;

    public interface IReadOnlyCollisionWarningPacket
    {
        public bool IsWarningActive { get; set; }
        public bool IsWarningVisible { get; set; }
        public bool IsEmergencyBraking { get; set; }
        public double DistanceInMeters { get; set; }
        public double TimeToCollisionInSeconds { get; set; }
    }
}
