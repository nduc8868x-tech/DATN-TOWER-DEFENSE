using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using UnityEngine;

namespace TowerDefense.Ranked
{
    internal static class RankedLadder
    {
        internal const int InitialRating = 1000;

        [Serializable]
        internal sealed class Entry
        {
            public string name;
            public int rating;
            public bool privateOnly;
            public int wins, losses, draws;
            public List<Match> matches = new List<Match>();
        }

        [Serializable]
        internal sealed class Match
        {
            public string opponent;
            public int result, homeHp, awayHp, duration, elo, delta;
            public long endedAt;
            public bool ranked;
        }

        [Serializable]
        private sealed class Table
        {
            public List<Entry> players = new List<Entry>();
        }

        private static string PathName => Path.Combine(Application.persistentDataPath, "ranked-ladder.json");

        private static string RatingKey(string name) => "RankedLocal.Rating." + name.ToUpperInvariant();

        private static Table ReadTable()
        {
            var table = File.Exists(PathName) ? JsonUtility.FromJson<Table>(File.ReadAllText(PathName)) : new Table();
            if (table?.players == null) throw new IOException("Dữ liệu Elo không hợp lệ.");
            return table;
        }

        private static Table Read()
        {
            try
            {
                return ReadTable();
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
            {
                Debug.LogWarning("Không đọc được bảng Elo: " + error.Message);
                return new Table();
            }
        }

        internal static int Rating(string name)
        {
            name = name ?? "";
            var entry = Profile(name);
            return entry != null && !entry.privateOnly ? entry.rating : PlayerPrefs.GetInt(RatingKey(name), InitialRating);
        }

        internal static Entry Profile(string name) => Read().players.Find(item => EqualsName(item.name, name));

        internal static List<Entry> Standings()
        {
            var players = Read().players;
            players.RemoveAll(entry => entry.privateOnly);
            players.Sort((a, b) =>
            {
                int byRating = b.rating.CompareTo(a.rating);
                return byRating != 0 ? byRating : StringComparer.OrdinalIgnoreCase.Compare(a.name, b.name);
            });
            return players;
        }

        internal static void Save(RankedPlayer[] players)
        {
            if (!Update(table =>
            {
                foreach (var player in players) SaveRating(GetOrAdd(table, player.name), player.rating);
                return true;
            })) return;
            StoreRatings(players);
        }

        internal static void RecordMatch(RankedState state)
        {
            if (!Update(table =>
            {
                long endedAt = DateTime.UtcNow.Ticks;
                for (int side = 0; side < state.players.Length; side++)
                {
                    var player = state.players[side];
                    var opponent = state.players[1 - side];
                    var entry = GetOrAdd(table, player.name);
                    int result = state.winner == -1 ? 0 : state.winner == side ? 1 : -1;
                    if (state.rated)
                    {
                        SaveRating(entry, player.rating);
                        if (result == 1) entry.wins++;
                        else if (result == -1) entry.losses++;
                        else entry.draws++;
                    }
                    if (entry.matches == null) entry.matches = new List<Match>();
                    entry.matches.Insert(0, new Match
                    {
                        opponent = opponent.name, ranked = state.rated, result = result,
                        homeHp = player.hp, awayHp = opponent.hp, duration = state.tick / RankedRules.Rate,
                        elo = player.rating, delta = player.ratingChange, endedAt = endedAt
                    });
                    if (entry.matches.Count > 60) entry.matches.RemoveRange(60, entry.matches.Count - 60);
                }
                return true;
            })) return;
            if (state.rated) StoreRatings(state.players);
        }

        internal static bool TryRename(string oldName, string newName, out string error)
        {
            bool taken = false;
            bool success = Update(table =>
            {
                var current = table.players.Find(item => EqualsName(item.name, oldName));
                var existing = table.players.Find(item => EqualsName(item.name, newName));
                if ((existing != null && existing != current) ||
                    (!EqualsName(oldName, newName) && PlayerPrefs.HasKey(RatingKey(newName))))
                {
                    taken = true;
                    return false;
                }
                if (current != null) current.name = newName;
                return true;
            });
            if (!success)
            {
                error = taken ? "Tên này đã được dùng trong bảng xếp hạng." : "Chưa lưu được tên mới. Thử lại.";
                return false;
            }
            if (oldName.Length > 0 && PlayerPrefs.HasKey(RatingKey(oldName)))
                PlayerPrefs.SetInt(RatingKey(newName), PlayerPrefs.GetInt(RatingKey(oldName)));
            error = "";
            return true;
        }

        private static Entry GetOrAdd(Table table, string name)
        {
            var entry = table.players.Find(item => EqualsName(item.name, name));
            if (entry != null) return entry;
            entry = new Entry { name = name, privateOnly = true };
            table.players.Add(entry);
            return entry;
        }

        private static void SaveRating(Entry entry, int rating)
        {
            entry.rating = rating;
            entry.privateOnly = false;
        }

        private static void StoreRatings(RankedPlayer[] players)
        {
            foreach (var player in players) PlayerPrefs.SetInt(RatingKey(player.name), player.rating);
            PlayerPrefs.Save();
        }

        private static bool Update(Func<Table, bool> edit)
        {
            using var mutex = new Mutex(false, "DATN-Tower-Defense-Ranked-Ladder");
            bool locked = false;
            try
            {
                try { locked = mutex.WaitOne(TimeSpan.FromSeconds(2)); }
                catch (AbandonedMutexException) { locked = true; }
                if (!locked) return false;

                var table = ReadTable();
                if (!edit(table)) return false;
                string path = PathName;
                string temporary = path + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(table));
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
            {
                Debug.LogWarning("Không lưu được bảng Elo: " + error.Message);
                return false;
            }
            finally { if (locked) mutex.ReleaseMutex(); }
        }

        private static bool EqualsName(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
