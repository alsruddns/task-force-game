using System;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct RandomCheckpoint
    {
        public int seed, draws;
        internal bool Valid => draws is >= 0 and <= 2000000;
    }

    // Map01 uses the seeded System.Random compatibility sequence. The rolls here
    // each consume one sample from that sequence, including a small integer roll.
    internal sealed class CheckpointRandom : Random
    {
        private readonly int seed;
        private readonly Random stream;
        private int draws;

        internal CheckpointRandom(int seed)
        {
            this.seed = seed;
            stream = new Random(seed);
        }

        internal RandomCheckpoint Snapshot => new() { seed = seed, draws = draws };

        internal static CheckpointRandom FromCheckpoint(RandomCheckpoint saved)
        {
            if (!saved.Valid) return null;
            var restored = new CheckpointRandom(saved.seed);
            for (int i = 0; i < saved.draws; i++) restored.stream.NextDouble();
            restored.draws = saved.draws;
            return restored;
        }

        public override int Next(int maxValue)
        {
            int value = stream.Next(maxValue);
            draws++;
            return value;
        }

        public override int Next()
        {
            int value = stream.Next();
            draws++;
            return value;
        }

        public override int Next(int minValue, int maxValue)
        {
            int value = stream.Next(minValue, maxValue);
            draws += (long)maxValue - minValue > int.MaxValue ? 2 : 1;
            return value;
        }

        public override double NextDouble()
        {
            draws++;
            return stream.NextDouble();
        }

        public override void NextBytes(byte[] buffer)
        {
            stream.NextBytes(buffer);
            draws += buffer.Length;
        }

        protected override double Sample() => NextDouble();
    }
}
