namespace MarkovGen.Core;

internal static class SeededRandom {
    public static Random Create(long seed) {
        if (seed is >= int.MinValue and <= int.MaxValue) {
            return new Random((int)seed);
        }

        return new Random(HashCode.Combine((int)(seed >> 32), (int)seed));
    }
}
