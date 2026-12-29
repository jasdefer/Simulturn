using Simulturn.Lab.Learning;

namespace Simulturn.Lab.Test;

public sealed class LogisticRegressionTest
{
    /// <summary>
    /// Games that are won with the chance the weights give.
    /// </summary>
    private static List<Observation> Games(double[] weights, int count)
    {
        Random random = new(1);
        List<Observation> games = [];
        for (int game = 0; game < count; game++)
        {
            double[] features = [.. weights.Select(_ => (random.NextDouble() * 2) - 1)];
            double chance = 1 / (1 + Math.Exp(-features.Zip(weights, (x, y) => x * y).Sum()));
            games.Add(new Observation(features, random.NextDouble() < chance ? 1 : 0, Weight: 1));
        }
        return games;
    }

    [Test]
    public void Fit_FindsTheWeightsTheGamesWereWonBy()
    {
        double[] weights = [2, -1, 0];

        Fit fit = LogisticRegression.Of(Games(weights, 20_000), features: 3, ridge: 0.1);

        for (int i = 0; i < weights.Length; i++)
        {
            fit.Weights[i].ShouldBe(weights[i], 4 * fit.Errors[i]);
            fit.Errors[i].ShouldBeInRange(0.01, 0.1);
        }
    }

    [Test]
    public void Fit_IsLessSureWithFewerGames()
    {
        double few = LogisticRegression.Of(Games([1], 100), features: 1, ridge: 0.1).Errors[0];
        double many = LogisticRegression.Of(Games([1], 10_000), features: 1, ridge: 0.1).Errors[0];

        // A hundred times the games, a tenth of the error.
        (few / many).ShouldBeInRange(7, 13);
    }

    [Test]
    public void FeatureNoGameVaries_GetsNoWeight()
    {
        List<Observation> games = [.. Games([1], 100).Select(x => x with { Features = [x.Features[0], 0] })];

        LogisticRegression.Of(games, features: 2, ridge: 0.1).Weights[1].ShouldBe(0);
    }

    [Test]
    public void GameOfNoWeight_ChangesNothing()
    {
        List<Observation> games = Games([1], 100);

        Fit with = LogisticRegression.Of([.. games, new Observation([1], Result: 0, Weight: 0)], features: 1, ridge: 0.1);

        with.Weights[0].ShouldBe(LogisticRegression.Of(games, features: 1, ridge: 0.1).Weights[0], 1e-9);
    }
}
