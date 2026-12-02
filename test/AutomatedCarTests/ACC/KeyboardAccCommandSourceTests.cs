namespace AutomatedCarTests.ACC
{
    using System.Collections.Generic;
    using AutomatedCar.ACC;
    using Avalonia.Input;
    using Xunit;

    public class KeyboardAccCommandSourceTests
    {
        private readonly HashSet<Key> down = new HashSet<Key>();
        private bool active = true;

        private KeyboardAccCommandSource Create() => new KeyboardAccCommandSource(k => this.down.Contains(k), () => this.active);

        [Fact]
        public void KeyPress_CountsOnce()
        {
            var source = this.Create();

            this.down.Add(Key.C);
            Assert.True(source.Poll().Toggle);
            Assert.False(source.Poll().Toggle);
        }

        [Fact]
        public void InactiveCar_GetsNothing_AndNoLatePress()
        {
            var source = this.Create();
            this.active = false;
            this.down.Add(Key.T);
            Assert.False(source.Poll().CycleTimeGap);

            // the car becomes active while the key is still held: that is not a new press
            this.active = true;
            Assert.False(source.Poll().CycleTimeGap);
        }
    }
}
