namespace AutomatedCar.LKA
{
    using ReactiveUI;

    public class LkaPacket : ReactiveObject, IReadOnlyLkaPacket
    {
        private LkaState state;
        private bool available;

        public LkaState State
        {
            get => this.state;
            set
            {
                this.RaiseAndSetIfChanged(ref this.state, value);
                this.RaisePropertyChanged(nameof(this.Color));
            }
        }

        public string Color => this.state switch
        {
            LkaState.Active => "Green",
            LkaState.Unavailable => "Gold",
            _ => "Gray",
        };

        public bool Available
        {
            get => this.available;
            set
            {
                this.RaiseAndSetIfChanged(ref this.available, value);
                this.RaisePropertyChanged(nameof(this.ReadyColor));
                this.RaisePropertyChanged(nameof(this.ReadyText));
            }
        }

        public string ReadyColor => this.available ? "LimeGreen" : "Red";

        public string ReadyText => this.available ? "Available" : "Unavailable";
    }
}
