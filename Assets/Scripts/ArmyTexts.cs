using System.Collections.Generic;

// Holds all the text from the pseudo code and builds the welcome message.
// Keys are the card GameObject names, lowercase. Rename your cards to match.
public static class ArmyTexts
{
    // choice -> (A, B)
    private static readonly Dictionary<string, (string a, string b)> Gear = new Dictionary<string, (string, string)>
    {
        { "spiky boots",   ("spiky boots",   "climb mountains!") },
        { "gills",         ("gills",         "walk through water. But they need to breathe water! Every now and then, they need to submerge themselves in it...") },
        { "dragon scales", ("dragon scales", "walk straight through lava pits unharmed! But the dragon scales are quite heavy, which makes it hard to move swiftly...") },
    };

    // choice -> (C, D)
    private static readonly Dictionary<string, (string c, string d)> Behaviour = new Dictionary<string, (string, string)>
    {
        { "split up if needed",         ("split up if needed", "walk in groups, but don't mind going on solo missions") },
        { "flock",                      ("stay together",      "rarely go solo") },
        { "every boid for themselves",  ("be independent queens!", "take care of themselves, and business!") },
    };

    // choice -> (F, G)
    private static readonly Dictionary<string, (string f, string g)> Characteristic = new Dictionary<string, (string, string)>
    {
        { "aggressive",  ("aggressive", "fight than flee") },
        { "passive",     ("passive",    "flee than fight") },
        { "sweet n sour",("adaptable",  "choose their next action based on the current situation rather than their own feelings.") },
    };

    private static string Key(string cardName) => cardName.Trim().ToLowerInvariant();

    // Returns null (and logs an error) if a card name has no match.
    public static string Build(int player, string gearCard, string behaviourCard, string characteristicCard)
    {
        if (!Gear.TryGetValue(Key(gearCard), out var g))                     return Fail(gearCard);
        if (!Behaviour.TryGetValue(Key(behaviourCard), out var b))           return Fail(behaviourCard);
        if (!Characteristic.TryGetValue(Key(characteristicCard), out var c)) return Fail(characteristicCard);

        return $"Welcome to the battlefield, Player {player}. " +
               $"You have now created your army, and they are ready to fight! " +
               $"Your soldiers are equipped with {g.a}. " +
               $"This allows them to {End(g.b)} " +
               $"They have been trained to {b.c} and will {End(b.d)} " +
               $"In terms of temperament, they are {c.f} and would rather {End(c.g)}";
    }

    // Adds a full stop only if the text doesn't already end with punctuation.
    private static string End(string s)
    {
        char last = s[s.Length - 1];
        return (last == '.' || last == '!' || last == '?') ? s : s + ".";
    }

    private static string Fail(string cardName)
    {
        UnityEngine.Debug.LogError($"ArmyTexts: no text found for card named '{cardName}'. Check the card's name in the Hierarchy.");
        return null;
    }
}