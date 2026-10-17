public sealed class Tests
{
    [Test]
    public void SourceAuthoritativeLocalizedDiagnostics() => Scenarios.VerifyLocalizedDiagnostics();

    [Test]
    public void Contracts() => Scenarios.Verify();

    [Test]
    public void NumericOracle()
    {
        var random = new Random(995);
        for (int curve = 0; curve < 200; curve++)
        {
            double x1 = random.NextDouble(), x2 = random.NextDouble();
            double y1 = random.NextDouble(), y2 = random.NextDouble();
            var spline = new System.Windows.Media.Animation.KeySpline(x1, y1, x2, y2);
            for (int sample = 0; sample < 50; sample++)
            {
                double x = random.NextDouble(), lo = 0, hi = 1;
                for (int n = 0; n < 60; n++)
                {
                    double t = (lo + hi) / 2;
                    if (Bezier(x1, x2, t) < x) lo = t; else hi = t;
                }
                double expected = Bezier(y1, y2, (lo + hi) / 2);
                if (Math.Abs(expected - spline.GetSplineProgress(x)) > .0031)
                    throw new InvalidOperationException("Independent bisection oracle mismatch.");
            }
        }
    }

    private static double Bezier(double a, double b, double t) => 3 * a * t * (1 - t) * (1 - t) + 3 * b * t * t * (1 - t) + t * t * t;
}
