namespace Ion.Modules.Analysis.Simulation;

internal sealed record InspectionCount(int Passed, int Surface, int Size, int Position)
{
    public int Defects => Surface + Size + Position;
}

internal static class InspectionDemoData
{
    public static IReadOnlyList<string> Stations { get; } = ["A01", "A02", "A03", "A04"];

    public static IReadOnlyList<InspectionCount> DayShift { get; } =
    [
        new(486, 12, 8, 4),
        new(558, 17, 6, 9),
        new(435, 21, 9, 6),
        new(511, 9, 13, 5),
    ];

    public static IReadOnlyList<InspectionCount> NightShift { get; } =
    [
        new(418, 6, 11, 15),
        new(397, 13, 7, 12),
        new(485, 8, 18, 9),
        new(449, 10, 14, 16),
    ];
}
