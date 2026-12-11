using System;

namespace Lab3
{
    public static class StringExtensions
    {
        /// <summary>
        /// Інвертує заданий рядок.
        /// </summary>
        public static string ReverseString(this string input)
        {
            if (input == null)
                throw new ArgumentNullException(nameof(input));

            char[] chars = input.ToCharArray();
            Array.Reverse(chars);
            return new string(chars);
        }

        /// <summary>
        /// Підраховує кількість входжень заданого символа у рядок.
        /// </summary>
        public static int CountChar(this string input, char symbol)
        {
            if (input == null)
                throw new ArgumentNullException(nameof(input));

            int count = 0;
            foreach (char c in input)
            {
                if (c == symbol)
                    count++;
            }
            return count;
        }
    }
}
