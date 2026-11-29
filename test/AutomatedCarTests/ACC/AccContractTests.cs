namespace AutomatedCarTests.ACC
{
    using System.Collections.Generic;
    using System.ComponentModel;
    using AutomatedCar.ACC;
    using Xunit;

    public class AccContractTests
    {
        [Fact]
        public void Vec2_AddSubtractDot()
        {
            var a = new Vec2(1, 2);
            var b = new Vec2(3, -4);

            Assert.Equal(new Vec2(4, -2), a + b);
            Assert.Equal(new Vec2(-2, 6), a - b);
            Assert.Equal(-5, a.Dot(b), 9);
        }

        [Fact]
        public void AccCommands_None_HasNoPress()
        {
            var none = AccCommands.None;

            Assert.False(none.Toggle || none.SpeedUp || none.SpeedDown || none.CycleTimeGap);
        }

        [Fact]
        public void AccPacket_RaisesPropertyChanged()
        {
            var packet = new AccPacket();
            var changed = new List<string>();
            ((INotifyPropertyChanged)packet).PropertyChanged += (s, e) => changed.Add(e.PropertyName);

            packet.SetSpeedKmh = 70;
            packet.HasLead = true;

            Assert.Contains(nameof(AccPacket.SetSpeedKmh), changed);
            Assert.Contains(nameof(AccPacket.HasLead), changed);
        }

        [Fact]
        public void AccPacket_IsControllingOnlyWhenActive()
        {
            var packet = new AccPacket();
            var changed = new List<string>();
            ((INotifyPropertyChanged)packet).PropertyChanged += (s, e) => changed.Add(e.PropertyName);

            Assert.False(packet.IsControlling);
            packet.State = AccState.Active;
            Assert.True(packet.IsControlling);
            packet.State = AccState.Overridden;
            Assert.False(packet.IsControlling);
            Assert.Contains(nameof(AccPacket.IsControlling), changed);
        }

        [Fact]
        public void AccPacket_IsReadOnlyForOthers()
        {
            IReadOnlyAccPacket packet = new AccPacket { SetSpeedKmh = 50 };

            Assert.Equal(50, packet.SetSpeedKmh);
            Assert.Null(typeof(IReadOnlyAccPacket).GetProperty(nameof(IReadOnlyAccPacket.SetSpeedKmh)).SetMethod);
        }
    }
}
