namespace TaskForce.Rts
{
    internal sealed class DefeatReward
    {
        private int generation;
        private bool claimed = true;

        internal void BeginLife(int currentGeneration)
        {
            generation = currentGeneration;
            claimed = false;
        }

        internal bool TryClaim(int defeatedGeneration)
        {
            if (claimed || generation != defeatedGeneration)
                return false;

            claimed = true;
            return true;
        }
    }
}
