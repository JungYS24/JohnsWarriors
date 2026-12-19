using System;
namespace JohnsWarriors.Domain
{
    [Serializable]
    public class SimulationClock
    {
        public int completed, speed = 1;
        public double elapsed;
        public int Day => completed / 4 + 1;
        public int Slot => completed % 4 + 1;
        public void Advance(double seconds, double slotLength, Action<int> boundary = null)
        {
            if (slotLength <= 0 || seconds < 0) throw new ArgumentOutOfRangeException();
            elapsed += seconds * speed;
            while (elapsed >= slotLength)
            {
                elapsed -= slotLength;
                completed++;
                boundary?.Invoke(completed);
            }
        }
    }
}
