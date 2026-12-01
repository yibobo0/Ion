namespace Ion.Modules.Analysis.Simulation;

internal static class AnalysisDemoData
{
    public const int SamplesPerSecond = 10;
    public const int WindowSeconds = 20;
    public const int WindowSamples = SamplesPerSecond * WindowSeconds;
    public const int ImageWidth = 128;
    public const int ImageHeight = 72;

    public static (double[] Seconds, double[] Temperature) CreateTemperatureHistory()
    {
        const int pointCount = 241;
        var seconds = new double[pointCount];
        var temperature = new double[pointCount];
        var noise = new Random(42);

        for (int i = 0; i < pointCount; i++)
        {
            double t = i * 0.25;
            seconds[i] = t;
            temperature[i] = 36 + 6.5 * (1 - Math.Exp(-t / 14))
                + 0.36 * Math.Sin(t * 0.48) + 0.45 * (noise.NextDouble() - 0.5);
        }

        return (seconds, temperature);
    }

    public static (double ChannelA, double ChannelB) GetSensorSample(long index)
    {
        double t = (double)index / SamplesPerSecond;
        double envelope = 1 + 0.24 * Math.Sin(t * 0.35);
        return (
            5 * envelope * Math.Sin(t * 2.8) + 0.55 * Math.Sin(t * 17),
            3 * Math.Cos(t * 2.8 + 0.7) + 0.85 * Math.Sin(t * 5.5));
    }

    public static double[,] CreateIntensityMap()
    {
        var intensity = new double[ImageHeight, ImageWidth];
        var noise = new Random(27);

        for (int row = 0; row < ImageHeight; row++)
        {
            for (int column = 0; column < ImageWidth; column++)
            {
                double x = (double)column / (ImageWidth - 1);
                double y = (double)row / (ImageHeight - 1);
                double primarySpot = Gaussian(x - 0.34, y - 0.64, 0.13, 0.18);
                double secondarySpot = Gaussian(x - 0.72, y - 0.36, 0.09, 0.12);
                double reflection = Gaussian(x - 0.55, y - 0.48, 0.33, 0.075);
                intensity[row, column] = Math.Clamp(
                    0.04 + 0.87 * primarySpot + 0.64 * secondarySpot + 0.18 * reflection
                    + 0.035 * noise.NextDouble(), 0, 1);
            }
        }

        return intensity;
    }

    private static double Gaussian(double x, double y, double width, double height) =>
        Math.Exp(-0.5 * (x * x / (width * width) + y * y / (height * height)));
}
