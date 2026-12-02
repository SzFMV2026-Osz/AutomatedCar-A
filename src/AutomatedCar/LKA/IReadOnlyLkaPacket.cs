namespace AutomatedCar.LKA
{
    public interface IReadOnlyLkaPacket
    {
        LkaState State { get; }

        string Color { get; }

        bool Available { get; }

        string ReadyColor { get; }

        string ReadyText { get; }
    }
}
