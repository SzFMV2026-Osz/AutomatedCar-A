namespace AutomatedCar.SystemComponents
{
    using AutomatedCar.ACC;
    using AutomatedCar.SystemComponents.Packets;
    using System.Collections.Generic;

    public class VirtualFunctionBus : GameBase
    {
        private List<SystemComponent> components = new List<SystemComponent>();

        public IReadOnlyDummyPacket DummyPacket { get; set; }
        public IRadarPacket RadarPacket { get; set; }
        public ICameraPacket CameraPacket { get; set; }

        public IReadOnlyPowertrainPacket PowertrainPacket { get; set; }

        public IReadOnlyAccPacket AccPacket { get; set; }

        public IReadOnlyCollisionWarningPacket CollisionWarningPacket { get; set; }
        public AutomatedCar.LKA.IReadOnlyLkaPacket LkaPacket { get; set; }

        public void RegisterComponent(SystemComponent component)
        {
            this.components.Add(component);
        }

        protected override void Tick()
        {
            foreach (SystemComponent component in this.components)
            {
                component.Process();
            }
        }
    }
}