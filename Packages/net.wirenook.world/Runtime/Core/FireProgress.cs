namespace Wirenook.World.Core
{
    /// <summary>
    /// How far along something is that fills up one contact at a time. Engine-free on purpose:
    /// scripts/test.sh runs it with plain dotnet, and UdonSharp compiles the same static method
    /// into the behaviour that calls it.
    /// </summary>
    public static class FireProgress
    {
        /// <summary>The share of <paramref name="goal"/> reached, from 0 to 1.</summary>
        public static float Fraction(int count, int goal)
        {
            if (goal <= 0) return 1f;
            if (count <= 0) return 0f;
            if (count >= goal) return 1f;
            return (float)count / goal;
        }
    }
}
