namespace Simulturn.Lab.Learning;

/// <summary>
/// A game seen by the regression: what describes it, how it ended for the player it is seen from
/// (1 won, 0 lost, a draw in between) and how much it counts.
/// </summary>
public readonly record struct Observation(double[] Features, double Result, double Weight);

/// <summary>
/// What the regression found: a weight per feature and its standard error, how far chance alone may have moved it.
/// </summary>
public sealed record Fit(double[] Weights, double[] Errors);

/// <summary>
/// Fits the chance to win to the features of a game: the chance is 1 / (1 + e^-s), where s is the
/// sum of the features times their weights. A weight says how much more is won with one more of its
/// feature, all others the same, so one game tells something about every feature at once.
/// </summary>
public static class LogisticRegression
{
    private const int Iterations = 6;

    /// <param name="observations">The games. Every one has the same number of features.</param>
    /// <param name="ridge">How strongly a weight is held at zero, as if that many undecided games said so. Without it, features no game varies have no solution.</param>
    public static Fit Of(IReadOnlyList<Observation> observations, int features, double ridge)
    {
        double[] weights = new double[features];
        double[,] curvature = new double[features, features];
        // Newton's method: the function has one maximum, a few steps reach it.
        for (int iteration = 0; iteration < Iterations; iteration++)
        {
            (double[] gradient, curvature) = Derivatives(observations, weights, ridge);
            double[] step = Solve(Cholesky(curvature), gradient);
            for (int i = 0; i < features; i++)
            {
                weights[i] += step[i];
            }
        }
        return new Fit(weights, StandardErrors(Cholesky(curvature)));
    }

    private static (double[] Gradient, double[,] Curvature) Derivatives(IReadOnlyList<Observation> observations, double[] weights, double ridge)
    {
        int count = weights.Length;
        // A fixed number of parts, not one per core: the sums, and so the result, are the same on every computer.
        const int Parts = 32;
        var parts = new (double[] Gradient, double[,] Curvature)[Parts];
        Parallel.For(0, Parts, part =>
        {
            double[] gradient = new double[count];
            double[,] curvature = new double[count, count];
            for (int index = part; index < observations.Count; index += Parts)
            {
                Observation observation = observations[index];
                double[] features = observation.Features;
                double sum = 0;
                for (int i = 0; i < count; i++)
                {
                    sum += weights[i] * features[i];
                }
                double chance = 1 / (1 + Math.Exp(-sum));
                double error = observation.Weight * (observation.Result - chance);
                double certainty = observation.Weight * Math.Max(1e-4, chance * (1 - chance));
                for (int i = 0; i < count; i++)
                {
                    if (features[i] == 0)
                    {
                        continue;
                    }
                    gradient[i] += error * features[i];
                    double scaled = certainty * features[i];
                    for (int j = 0; j <= i; j++)
                    {
                        curvature[i, j] += scaled * features[j];
                    }
                }
            }
            parts[part] = (gradient, curvature);
        });

        double[] totalGradient = new double[count];
        double[,] totalCurvature = new double[count, count];
        foreach ((double[] gradient, double[,] curvature) in parts)
        {
            for (int i = 0; i < count; i++)
            {
                totalGradient[i] += gradient[i];
                for (int j = 0; j <= i; j++)
                {
                    totalCurvature[i, j] += curvature[i, j];
                }
            }
        }
        for (int i = 0; i < count; i++)
        {
            totalGradient[i] -= ridge * weights[i];
            totalCurvature[i, i] += ridge;
        }
        return (totalGradient, totalCurvature);
    }

    /// <summary>
    /// The lower triangle L of a positive definite matrix with L times its mirror image being the matrix. Only the lower half is read.
    /// </summary>
    private static double[,] Cholesky(double[,] matrix)
    {
        int count = matrix.GetLength(0);
        double[,] lower = new double[count, count];
        for (int i = 0; i < count; i++)
        {
            for (int j = 0; j <= i; j++)
            {
                double sum = matrix[i, j];
                for (int k = 0; k < j; k++)
                {
                    sum -= lower[i, k] * lower[j, k];
                }
                lower[i, j] = i == j ? Math.Sqrt(Math.Max(1e-12, sum)) : sum / lower[j, j];
            }
        }
        return lower;
    }

    private static double[] Solve(double[,] lower, double[] right)
    {
        int count = right.Length;
        double[] middle = new double[count];
        for (int i = 0; i < count; i++)
        {
            double sum = right[i];
            for (int k = 0; k < i; k++)
            {
                sum -= lower[i, k] * middle[k];
            }
            middle[i] = sum / lower[i, i];
        }
        double[] result = new double[count];
        for (int i = count - 1; i >= 0; i--)
        {
            double sum = middle[i];
            for (int k = i + 1; k < count; k++)
            {
                sum -= lower[k, i] * result[k];
            }
            result[i] = sum / lower[i, i];
        }
        return result;
    }

    /// <summary>
    /// The roots of the diagonal of the inverse curvature.
    /// </summary>
    private static double[] StandardErrors(double[,] lower)
    {
        int count = lower.GetLength(0);
        double[] errors = new double[count];
        for (int feature = 0; feature < count; feature++)
        {
            double[] unit = new double[count];
            unit[feature] = 1;
            errors[feature] = Math.Sqrt(Solve(lower, unit)[feature]);
        }
        return errors;
    }
}
