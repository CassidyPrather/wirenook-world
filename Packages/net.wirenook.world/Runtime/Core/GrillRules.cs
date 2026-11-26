namespace Wirenook.World.Core
{
    /// <summary>
    /// How a patty on Cassidy's grill is doing, from how far it has cooked (0 raw, 1 charcoal).
    /// Engine-free: the generator sets the grill up from these numbers and the tests hold them to
    /// account.
    /// </summary>
    public static class GrillRules
    {
        /// <summary>Seconds over lit coals from a new patty to charcoal.</summary>
        public const float SecondsToCharcoal = 40f;

        /// <summary>From here it is done.</summary>
        public const float DoneFrom = 0.5f;

        /// <summary>Past here it is burnt.</summary>
        public const float DoneUntil = 0.68f;

        public const int Raw = 0;
        public const int Done = 1;
        public const int Burnt = 2;

        public static int Doneness(float cooked)
        {
            if (cooked < DoneFrom) return Raw;
            if (cooked > DoneUntil) return Burnt;
            return Done;
        }

        /// <summary>How long the patty is done for before it burns: the window in which to serve it.</summary>
        public static float SecondsDone()
        {
            return (DoneUntil - DoneFrom) * SecondsToCharcoal;
        }

        /// <summary>How long a new patty takes to be done.</summary>
        public static float SecondsUntilDone()
        {
            return DoneFrom * SecondsToCharcoal;
        }
    }
}
