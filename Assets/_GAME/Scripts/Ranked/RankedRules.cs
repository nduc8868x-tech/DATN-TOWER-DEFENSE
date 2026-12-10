using System;
using System.Collections.Generic;

namespace TowerDefense.Ranked
{
    [Serializable]
    public sealed class RankedPlayer
    {
        public string name;
        public int hp = 20, gold = 120, energy = 40, capacity = 60, rating = 1000, ratingChange;
        public int[] towers = new int[RankedField.PlotCount];
        public int[] levels = new int[RankedField.PlotCount];
        public RankedShot[] shots = new RankedShot[RankedField.PlotCount];
    }

    [Serializable]
    public struct RankedShot
    {
        public int tick, lane;
        public float progress;
    }

    [Serializable]
    public sealed class RankedSquad
    {
        public int id, owner, lane, kind, count, warning;
        public float progress;
        public bool redirected;
        public int frontHp;
    }

    [Serializable]
    public sealed class RankedState
    {
        public RankedPlayer[] players;
        public List<RankedSquad> squads = new List<RankedSquad>();
        public int tick, winner = -2;
        public bool forfeited;
        public bool rated = true;
    }

    public sealed class RankedRules
    {
        public const int Rate = 10, Prep = 20 * Rate, Surge = 270 * Rate;
        public const int DoubleDamage = 330 * Rate, Limit = 420 * Rate;
        public const float Fork = RankedField.Fork;
        public const int CampCost = 80, RedirectCost = 8;
        public const int Bow = 1, Magic = 2, Stone = 3;
        private static readonly int[] EnergyCosts = { 16, 22, 28 };
        private static readonly int[] UnitCounts = { 3, 2, 1 };
        private static readonly int[] HitPoints = { 30, 20, 85 };
        private static readonly int[] TowerCosts = { 0, 45, 55, 65 };
        private static readonly float[] TravelSeconds = { 23, 15, 30 };
        private readonly int[,] nextShot = new int[2, RankedField.PlotCount];
        private int nextId = 1;
        public RankedState State { get; }

        public RankedRules(string first, string second, int firstRating, int secondRating, bool rated = true)
        {
            State = new RankedState
            {
                rated = rated,
                players = new[]
                {
                    new RankedPlayer { name = first, rating = firstRating },
                    new RankedPlayer { name = second, rating = secondRating }
                }
            };
        }

        public static int TroopCost(int kind) => EnergyCosts[kind];
        public static int TowerCost(int type) => TowerCosts[type];
        public static int UpgradeCost(int level) => 20 + 20 * level;

        public bool Apply(int side, string action, int target, int value)
        {
            if (side < 0 || side > 1 || State.winner != -2) return false;
            var player = State.players[side];
            switch (action)
            {
                case "build":
                    if (target < 0 || target >= RankedField.PlotCount || value < Bow || value > Stone ||
                        player.towers[target] != 0 || player.gold < TowerCost(value)) return false;
                    player.gold -= TowerCost(value);
                    player.towers[target] = value;
                    player.levels[target] = 1;
                    return true;
                case "upgrade":
                    if (target < 0 || target >= RankedField.PlotCount) return false;
                    int level = player.levels[target];
                    if (level == 0 || level >= 3 || player.gold < UpgradeCost(level)) return false;
                    player.gold -= UpgradeCost(level);
                    player.levels[target]++;
                    return true;
                case "camp":
                    if (player.capacity >= 80 || player.gold < CampCost) return false;
                    player.gold -= CampCost;
                    player.capacity = 80;
                    return true;
                case "send":
                    if (State.tick < Prep || target < 0 || target > 1 || value < 0 || value >= EnergyCosts.Length ||
                        player.energy < TroopCost(value)) return false;
                    player.energy -= TroopCost(value);
                    State.squads.Add(new RankedSquad
                    {
                        id = nextId++, owner = side, lane = target, kind = value,
                        count = UnitCounts[value], frontHp = HitPoints[value], warning = 2 * Rate
                    });
                    return true;
                case "redirect":
                    if (player.energy < RedirectCost) return false;
                    var squad = State.squads.Find(group => group.id == target && group.owner == side);
                    if (squad == null || squad.redirected || squad.warning > 0 || squad.progress >= Fork) return false;
                    player.energy -= RedirectCost;
                    squad.redirected = true;
                    squad.lane = 1 - squad.lane;
                    squad.warning = 15;
                    return true;
                case "forfeit":
                    State.forfeited = true;
                    Finish(1 - side);
                    return true;
                default:
                    return false;
            }
        }

        public void Step()
        {
            if (State.winner != -2) return;
            State.tick++;
            foreach (var player in State.players)
            {
                if (State.tick % (10 * Rate) == 0) player.gold += 12;
                if (State.tick % Rate == 0)
                    player.energy = Math.Min(player.capacity, player.energy + (State.tick >= Surge ? 7 : 5));
            }

            Shoot();
            for (int index = State.squads.Count - 1; index >= 0; index--)
            {
                var squad = State.squads[index];
                if (squad.warning > 0)
                {
                    squad.warning--;
                    continue;
                }
                squad.progress += 1f / (Rate * TravelSeconds[squad.kind]);
                if (squad.progress < 1) continue;
                var defender = State.players[1 - squad.owner];
                int damage = State.tick >= DoubleDamage ? 2 : 1;
                defender.hp = Math.Max(0, defender.hp - damage * squad.count);
                State.squads.RemoveAt(index);
            }
            int first = State.players[0].hp, second = State.players[1].hp;
            if (first == 0 || second == 0 || State.tick >= Limit)
                Finish(first == second ? -1 : first > second ? 0 : 1);
        }

        private void Shoot()
        {
            for (int side = 0; side < 2; side++)
            for (int slot = 0; slot < RankedField.PlotCount; slot++)
            {
                var player = State.players[side];
                int type = player.towers[slot];
                if (type == 0 || State.tick < nextShot[side, slot]) continue;
                var target = State.squads.Find(group => InRange(group, side, slot));
                if (target == null) continue;
                nextShot[side, slot] = State.tick + (type == Bow ? 7 : type == Magic ? 11 : 16);
                player.shots[slot] = new RankedShot { tick = State.tick, lane = target.lane, progress = target.progress };
                int bonus = (player.levels[slot] - 1) * 5;
                if (type == Stone)
                {
                    for (int index = State.squads.Count - 1; index >= 0; index--)
                    {
                        var group = State.squads[index];
                        if (InRange(group, side, slot) && RankedField.Position(group.owner, group.lane, group.progress).DistanceSquared(
                                RankedField.Position(target.owner, target.lane, target.progress)) <= 120 * 120)
                            Damage(group, 17 + bonus, true);
                    }
                }
                else
                {
                    int damage = type == Bow ? target.kind == 2 ? 5 : 15 : target.kind == 2 ? 28 : 16;
                    Damage(target, damage + bonus, false);
                }
            }
        }

        private static bool InRange(RankedSquad squad, int side, int slot) =>
            squad.owner != side && squad.warning == 0 && squad.progress >= .5f &&
            RankedField.Plot(slot, side).DistanceSquared(RankedField.Position(squad.owner, squad.lane, squad.progress)) <=
                RankedField.TowerRange * RankedField.TowerRange;

        private void Damage(RankedSquad squad, int amount, bool area)
        {
            squad.frontHp -= amount;
            if (squad.frontHp > 0) return;
            if (--squad.count == 0) State.squads.Remove(squad);
            else squad.frontHp = HitPoints[squad.kind] - (area ? Math.Min(amount / 2, HitPoints[squad.kind] - 1) : 0);
        }

        private void Finish(int winner)
        {
            State.winner = winner;
            if (!State.rated) return;
            var first = State.players[0];
            var second = State.players[1];
            double expected = 1 / (1 + Math.Pow(10, (second.rating - first.rating) / 400.0));
            double actual = winner == -1 ? .5 : winner == 0 ? 1 : 0;
            int change = (int)Math.Round(24 * (actual - expected));
            first.ratingChange = change;
            second.ratingChange = -change;
            first.rating += change;
            second.rating -= change;
        }
    }
}
