using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using System.Numerics;

namespace Simulturn.Core.Rules.Extensions;

internal static class DictionaryExtensions
{
    extension<TKey, TValue>(IDictionary<TKey, TValue> dict)
        where TKey : notnull
        where TValue : IAdditionOperators<TValue, TValue, TValue>
    {
        public void Merge(TKey key, TValue addition)
        {
            if (!dict.TryGetValue(key, out TValue? existingValue))
            {
                dict.Add(key, addition);
                return;
            }
            TValue newValue = existingValue + addition;
            if (newValue.Equals(default(TValue)))
            {
                dict.Remove(key);
                return;
            }
            dict[key] = newValue;
        }
    }

    extension<TInner>(IReadOnlyDictionary<string, TInner> dict)
        where TInner : IReadOnlyDictionary<Hexagon, Command>
    {
        public IReadOnlyDictionary<Hexagon, Command> GetOrDefault(string key)
        {
            if (dict.TryGetValue(key, out var innerDict))
            {
                return innerDict;
            }
            return ImmutableDictionary<Hexagon, Command>.Empty;
        }
    }
}
