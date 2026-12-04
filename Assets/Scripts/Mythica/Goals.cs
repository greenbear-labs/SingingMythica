using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mythica
{
    public class GoalDef
    {
        public string Id;
        public string Title;
        public string Hint;
        public int Target;
        public Func<SaveData, int> Progress;
        public Currency Reward;
        public int Amount;
    }

    // A list of goals that walks new players through the game, then keeps giving longer-term aims.
    // Three are open at a time, in order. Finish one and claim it to get its reward and the next goal.
    public static class Goals
    {
        public const int OpenAtOnce = 3;

        static int MaxCreatureLevel(SaveData s)
        {
            int best = 0;
            foreach (var c in s.creatures) best = Mathf.Max(best, c.level);
            return best;
        }

        static GoalDef G(string id, string title, string hint, int target, Func<SaveData, int> progress, Currency reward, int amount)
        {
            return new GoalDef { Id = id, Title = title, Hint = hint, Target = target, Progress = progress, Reward = reward, Amount = amount };
        }

        public static readonly List<GoalDef> All = new List<GoalDef>
        {
            G("collect3", "Collect coins 3 times", "Tap a creature, or the coin bubble above it, when its coins are ready.", 3, s => s.stats.collects, Currency.Coins, 50),
            G("feed1", "Feed a creature", "Tap a creature, then press Feed. Food comes from the Bakery.", 1, s => s.stats.feeds, Currency.Food, 40),
            G("bake1", "Bake some food", "Tap the Bakery, pick a recipe, then come back to collect it.", 1, s => s.stats.bakes, Currency.Coins, 60),
            G("buy1", "Buy a new creature", "Open the Market and pick a creature to add to your chorus.", 1, s => s.stats.buys, Currency.Coins, 100),
            G("grow3", "Grow a creature to level 3", "Feed a creature four times to fill its bar and level it up.", 3, MaxCreatureLevel, Currency.Crystals, 1),
            G("player3", "Reach level 3", "You earn XP from almost everything: feeding, baking, buying and breeding.", 3, s => s.level, Currency.Coins, 150),
            G("breed1", "Breed two creatures", "Tap the Breeding Grove and pick two creatures at level 3 or higher.", 1, s => s.stats.breeds, Currency.Food, 80),
            G("hatch1", "Hatch an egg", "When an egg in the Nursery is ready, tap Hatch! and pick a spot.", 1, s => s.stats.hatches, Currency.Crystals, 1),
            G("decor1", "Place a decoration", "Decorations are in the Market's second tab.", 1, s => s.stats.decorations, Currency.Coins, 100),
            G("creatures5", "Have 5 creatures singing", "Buy or hatch more creatures. Each one adds its own part to the song.", 5, s => s.creatures.Count, Currency.Coins, 250),
            G("discover6", "Discover 6 creatures", "Breed parents with different magic types to find new variants.", 6, s => s.discovered.Count, Currency.Crystals, 2),
            G("nursery2", "Upgrade the Nursery", "Find upgrades in the Market's Buildings tab.", 2, s => s.nurseryLevel, Currency.Coins, 300),
            G("player5", "Reach level 5", "Higher levels open new creatures in the Market.", 5, s => s.level, Currency.Food, 150),
            G("grow6", "Grow a creature to level 6", "Bigger creatures earn more coins.", 6, MaxCreatureLevel, Currency.Crystals, 2),
            G("breed5", "Breed 5 times", "Every breed is a chance at a new discovery.", 5, s => s.stats.breeds, Currency.Coins, 400),
            G("creatures10", "Have 10 creatures singing", "Fill your island with song.", 10, s => s.creatures.Count, Currency.Crystals, 3),
            G("discover15", "Discover 15 creatures", "Try every magic type with every creature.", 15, s => s.discovered.Count, Currency.Coins, 800),
            G("grove2", "Upgrade the Breeding Grove", "A faster Grove means more eggs.", 2, s => s.groveLevel, Currency.Coins, 500),
            G("player10", "Reach level 10", "Keep your chorus growing.", 10, s => s.level, Currency.Crystals, 5),
            G("decor5", "Place 5 decorations", "Make the sanctuary your own.", 5, s => s.stats.decorations, Currency.Coins, 600),
            G("grow10", "Grow a creature to level 10", "A fully grown creature is a sight to see.", 10, MaxCreatureLevel, Currency.Crystals, 5),
            G("discover30", "Discover 30 creatures", "A quarter of all the creatures in Mythica.", 30, s => s.discovered.Count, Currency.Crystals, 8),
            G("player15", "Reach level 15", "A true keeper of the sanctuary.", 15, s => s.level, Currency.Coins, 3000),
            G("discover60", "Discover 60 creatures", "Halfway to the full Bestiary!", 60, s => s.discovered.Count, Currency.Crystals, 15),
            G("discover120", "Discover every creature", "All 20 creatures in all six magic types.", 120, s => s.discovered.Count, Currency.Crystals, 50),
        };

        public static bool Claimed(SaveData s, GoalDef g) { return s.goalsClaimed.Contains(g.Id); }

        public static bool Done(SaveData s, GoalDef g) { return g.Progress(s) >= g.Target; }

        public static List<GoalDef> Open(SaveData s)
        {
            var list = new List<GoalDef>();
            foreach (var g in All)
            {
                if (Claimed(s, g)) continue;
                list.Add(g);
                if (list.Count >= OpenAtOnce) break;
            }
            return list;
        }

        public static int ReadyCount(SaveData s)
        {
            int n = 0;
            foreach (var g in Open(s)) if (Done(s, g)) n++;
            return n;
        }

        public static string RewardText(GoalDef g)
        {
            switch (g.Reward)
            {
                case Currency.Coins: return UIKit.Num(g.Amount) + " coins";
                case Currency.Food: return UIKit.Num(g.Amount) + " food";
                default: return g.Amount + (g.Amount == 1 ? " crystal" : " crystals");
            }
        }
    }

    // A small gift for coming back each day. Coming back on consecutive days climbs a 7-day ladder.
    public static class DailyGift
    {
        public struct Reward
        {
            public Currency What;
            public int Amount;
        }

        static readonly Reward[] Ladder =
        {
            new Reward { What = Currency.Coins, Amount = 100 },
            new Reward { What = Currency.Food, Amount = 60 },
            new Reward { What = Currency.Coins, Amount = 250 },
            new Reward { What = Currency.Crystals, Amount = 1 },
            new Reward { What = Currency.Food, Amount = 150 },
            new Reward { What = Currency.Coins, Amount = 500 },
            new Reward { What = Currency.Crystals, Amount = 3 },
        };

        public const int Days = 7;

        public static int Today { get { return (int)(DateTime.Now.Date - new DateTime(2020, 1, 1)).TotalDays; } }

        public static bool Ready(SaveData s) { return s.giftDay != Today; }

        // Which day of the ladder the next gift is (0-based).
        public static int NextDay(SaveData s)
        {
            bool continues = s.giftDay == Today - 1 || s.giftDay == Today;
            int streak = continues ? s.giftStreak : 0;
            if (s.giftDay == Today) return (streak - 1 + Days) % Days;
            return streak % Days;
        }

        // Coins and food grow a little with the player's level so the gift stays worth opening.
        public static Reward For(int day, int playerLevel)
        {
            var r = Ladder[Mathf.Clamp(day, 0, Days - 1)];
            if (r.What != Currency.Crystals) r.Amount = Mathf.RoundToInt(r.Amount * (1f + (playerLevel - 1) * 0.15f));
            return r;
        }

        public static long SecondsUntilTomorrow
        {
            get { return (long)(DateTime.Now.Date.AddDays(1) - DateTime.Now).TotalSeconds; }
        }
    }
}
