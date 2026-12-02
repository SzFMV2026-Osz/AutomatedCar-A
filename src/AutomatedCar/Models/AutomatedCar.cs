namespace AutomatedCar.Models
{
    using Avalonia;
    using Avalonia.Media;
    using global::AutomatedCar.SystemComponents.EmergencyBraking;
    using SystemComponents;
    using SystemComponents.Movement;
    using SystemComponents.Movement.Interfaces;

    public class AutomatedCar : Car
    {
        private VirtualFunctionBus virtualFunctionBus;
        public Radar radar { get; set; }
        public Camera camera { get; set; }
        public CollisionDetector collisionDetector { get; set; }

        public RadarObstacleSensor ObstacleSensor { get; set; }
        public EmergencyBrake EmergencyBrake { get; set; }
        public CollisionWarningMonitor CollisionWarningMonitor { get; set; }
        public AutomatedCar(int x, int y, string filename)
            : base(x, y, filename)
        {
            this.virtualFunctionBus = new VirtualFunctionBus();
            this.MovementController = new MovementController(this.virtualFunctionBus, this);
            this.ZIndex = 10;
            
            //this.radar = new Radar(this.virtualFunctionBus, new Triangle(60, 200 * 50, this.Rotation, new Point(this.X, this.Y)), this);
            //this.camera = new Camera(this.VirtualFunctionBus, new Triangle(60, 80 * 50, this.Rotation, new Point(this.X, this.Y)), this);
            //this.collisionDetector = new CollisionDetector(this.virtualFunctionBus, this);
            this.radar = new Radar(this.virtualFunctionBus, new Triangle(60,200*50,this.Rotation, new Point(this.X,this.Y)), this);
            this.camera = new Camera(this.VirtualFunctionBus, new Triangle(60, 80*50, this.Rotation, new Point(this.X, this.Y)),this);
            this.collisionDetector = new CollisionDetector(this.virtualFunctionBus,this);
            this.LaneKeeping = new LKA.LaneKeepingAssistant(this.virtualFunctionBus, this);
            this.ObstacleSensor = new RadarObstacleSensor(this, this.radar, this.MovementController);
            this.EmergencyBrake = new EmergencyBrake(this.virtualFunctionBus, this.MovementController, this.ObstacleSensor);
            this.CollisionWarningMonitor = new CollisionWarningMonitor(this.virtualFunctionBus, this.ObstacleSensor, this.MovementController, this.EmergencyBrake);
            
        }

        public LKA.LaneKeepingAssistant LaneKeeping { get; }

        public VirtualFunctionBus VirtualFunctionBus { get => this.virtualFunctionBus; }

        public IMovementController MovementController { get; }

        public int Revolution { get; set; }

        public int Velocity { get; set; }

        public PolylineGeometry Geometry { get; set; }

        /// <summary>Starts the automated cor by starting the ticker in the Virtual Function Bus, that cyclically calls the system components.</summary>
        public void Start()
        {
            this.virtualFunctionBus.Start();
        }

        /// <summary>Stops the automated cor by stopping the ticker in the Virtual Function Bus, that cyclically calls the system components.</summary>
        public void Stop()
        {
            this.virtualFunctionBus.Stop();
        }
    }
}