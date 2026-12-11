using System;
using System.Collections.Generic;

namespace Lab3
{
    public static class ArrayExtensions
    {
        /// <summary>
        /// Визначає, скільки разів зустрічається задане значення в одновимірному масиві.
        /// </summary>
        public static int CountOccurrences<T>(this T[] array, T value) where T : IEquatable<T>
        {
            if (array == null)
                throw new ArgumentNullException(nameof(array));

            int count = 0;
            foreach (T item in array)
            {
                if (item != null && item.Equals(value))
                {
                    count++;
                }
                else if (item == null && value == null)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Повертає новий масив такого ж типу, сформований лише з унікальних елементів.
        /// </summary>
        public static T[] GetUniqueElements<T>(this T[] array) where T : IEquatable<T>
        {
            if (array == null)
                throw new ArgumentNullException(nameof(array));

            var unique = new List<T>();
            foreach (T item in array)
            {
                bool exists = false;
                foreach (T existing in unique)
                {
                    if ((existing == null && item == null) ||
                        (existing != null && existing.Equals(item)))
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                    unique.Add(item!);
            }

            return unique.ToArray();
        }
    }
}
