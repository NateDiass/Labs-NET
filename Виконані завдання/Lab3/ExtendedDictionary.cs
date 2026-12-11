using System;
using System.Collections;
using System.Collections.Generic;

namespace Lab3
{
    public class ExtendedDictionary<T, U, V> : IEnumerable<ExtendedDictionaryElement<T, U, V>>
        where T : notnull
    {
        private readonly List<ExtendedDictionaryElement<T, U, V>> _items = new();

        public int Count => _items.Count;

        public ExtendedDictionaryElement<T, U, V> this[T key]
        {
            get
            {
                var element = FindByKey(key);
                if (element == null)
                    throw new KeyNotFoundException($"Елемент із ключем '{key}' не знайдено у словнику.");
                return element;
            }
        }

        public void Add(T key, U firstValue, V secondValue)
        {
            if (ContainsKey(key))
                throw new ArgumentException($"Елемент із ключем '{key}' вже існує у словнику.", nameof(key));

            _items.Add(new ExtendedDictionaryElement<T, U, V>(key, firstValue, secondValue));
        }

        public bool Remove(T key)
        {
            var element = FindByKey(key);
            if (element == null)
                return false;

            return _items.Remove(element);
        }

        public bool ContainsKey(T key)
        {
            return FindByKey(key) != null;
        }

        public bool ContainsValue(U firstValue, V secondValue)
        {
            var comparerU = EqualityComparer<U>.Default;
            var comparerV = EqualityComparer<V>.Default;

            foreach (var item in _items)
            {
                if (comparerU.Equals(item.FirstValue, firstValue) &&
                    comparerV.Equals(item.SecondValue, secondValue))
                {
                    return true;
                }
            }
            return false;
        }

        public bool ContainsFirstValue(U firstValue)
        {
            var comparerU = EqualityComparer<U>.Default;
            foreach (var item in _items)
            {
                if (comparerU.Equals(item.FirstValue, firstValue))
                    return true;
            }
            return false;
        }

        public bool ContainsSecondValue(V secondValue)
        {
            var comparerV = EqualityComparer<V>.Default;
            foreach (var item in _items)
            {
                if (comparerV.Equals(item.SecondValue, secondValue))
                    return true;
            }
            return false;
        }

        private ExtendedDictionaryElement<T, U, V>? FindByKey(T key)
        {
            var comparer = EqualityComparer<T>.Default;
            foreach (var item in _items)
            {
                if (comparer.Equals(item.Key, key))
                    return item;
            }
            return null;
        }

        public IEnumerator<ExtendedDictionaryElement<T, U, V>> GetEnumerator()
        {
            return _items.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
