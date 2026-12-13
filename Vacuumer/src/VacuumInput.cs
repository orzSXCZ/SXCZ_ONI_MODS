namespace Vacuumer
{
    internal static class VacuumInput
    {
        // Resolve the sentinel from the running game; enum constants are inlined when compiled.
        internal static readonly Action NoHotkey =
            (Action)System.Enum.Parse(typeof(Action), nameof(Action.NumActions));
    }
}
