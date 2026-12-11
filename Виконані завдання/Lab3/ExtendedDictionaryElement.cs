using System;

namespace Lab3
{
    public class ExtendedDictionaryElement<T, U, V>
    {
        public T Key { get; }
        public U FirstValue { get; set; }
        public V SecondValue { get; set; }

        public ExtendedDictionaryElement(T key, U firstValue, V secondValue)
        {
            Key = key;
            FirstValue = firstValue;
            SecondValue = secondValue;
        }

        public override string ToString()
        {
            return $"[{Key}] => ({FirstValue}, {SecondValue})";
        }
    }
}
