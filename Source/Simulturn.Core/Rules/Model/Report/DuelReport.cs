namespace Simulturn.Core.Rules.Model.Report;

/// <summary>
/// Two armies against each other with everything the fight rule computes on the way (see
/// <see cref="Engine.Combat.Duel"/>). It explains a fight; the result of a fight is the
/// <see cref="FightReport"/>.
/// </summary>
public readonly record struct DuelReport(DuelSide First, DuelSide Second);

/// <summary>
/// One side of a <see cref="DuelReport"/>.
/// </summary>
/// <param name="Army">The army as it entered the fight.</param>
/// <param name="CounterLosses">The units the counters of the opponent killed before the armies measured their strength.</param>
/// <param name="Strength">The strength of the units the counters left.</param>
/// <param name="Losses">All losses, the <paramref name="CounterLosses"/> included, rounded to the nearest unit. The weaker side loses the whole army.</param>
public readonly record struct DuelSide(Army Army, Army CounterLosses, double Strength, Army Losses);
