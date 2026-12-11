using System;
using System.Text;

namespace Lab3
{
    internal class Program
    {
        private static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            Console.WriteLine("============================================================");
            Console.WriteLine("   1. ДЕМОНСТРАЦІЯ МЕТОДІВ РОЗШИРЕННЯ ДЛЯ КЛАСУ STRING");
            Console.WriteLine("============================================================");

            string text = "Житомирська політехніка — C# .NET";
            char targetChar = 'а';

            Console.WriteLine($"Початковий рядок:      \"{text}\"");
            Console.WriteLine($"Інвертований рядок:    \"{text.ReverseString()}\"");
            Console.WriteLine($"Кількість символів '{targetChar}': {text.CountChar(targetChar)}");
            Console.WriteLine($"Кількість символів 'і': {text.CountChar('і')}");
            Console.WriteLine();

            Console.WriteLine("============================================================");
            Console.WriteLine("   2. ДЕМОНСТРАЦІЯ МЕТОДІВ РОЗШИРЕННЯ ДЛЯ МАСИВІВ");
            Console.WriteLine("============================================================");

            int[] numbers = { 5, 2, 8, 5, 1, 2, 5, 9, 8, 3 };
            Console.WriteLine("Масив int:               [" + string.Join(", ", numbers) + "]");
            Console.WriteLine($"Кількість входжень 5:    {numbers.CountOccurrences(5)}");
            Console.WriteLine($"Кількість входжень 8:    {numbers.CountOccurrences(8)}");
            Console.WriteLine("Унікальні елементи int:  [" + string.Join(", ", numbers.GetUniqueElements()) + "]");
            Console.WriteLine();

            string[] words = { "C#", "Java", "C#", "Python", "Kotlin", "Java", "C#" };
            Console.WriteLine("Масив string:            [" + string.Join(", ", words) + "]");
            Console.WriteLine($"Кількість входжень \"C#\": {words.CountOccurrences("C#")}");
            Console.WriteLine("Унікальні елементи:      [" + string.Join(", ", words.GetUniqueElements()) + "]");
            Console.WriteLine();

            Console.WriteLine("============================================================");
            Console.WriteLine("   3. ДЕМОНСТРАЦІЯ ExtendedDictionary<T, U, V>");
            Console.WriteLine("============================================================");

            var dictionary = new ExtendedDictionary<string, string, int>();
            dictionary.Add("UA", "Україна", 380);
            dictionary.Add("PL", "Польща", 48);
            dictionary.Add("DE", "Німеччина", 49);
            dictionary.Add("US", "США", 1);

            Console.WriteLine($"Кількість елементів у словнику: {dictionary.Count}");
            Console.WriteLine("\nПеребір елементів за допомогою foreach:");
            foreach (var elem in dictionary)
            {
                Console.WriteLine($"  Код: {elem.Key} | Країна: {elem.FirstValue,-10} | Телефонний код: +{elem.SecondValue}");
            }

            Console.WriteLine("\nПеревірка індексатора dictionary[\"UA\"]:");
            var ua = dictionary["UA"];
            Console.WriteLine($"  Знайдено: {ua}");

            Console.WriteLine("\nПеревірка методів пошуку:");
            Console.WriteLine($"  ContainsKey(\"DE\"):              {dictionary.ContainsKey("DE")}");
            Console.WriteLine($"  ContainsKey(\"FR\"):              {dictionary.ContainsKey("FR")}");
            Console.WriteLine($"  ContainsValue(\"Польща\", 48):    {dictionary.ContainsValue("Польща", 48)}");
            Console.WriteLine($"  ContainsValue(\"Польща\", 99):    {dictionary.ContainsValue("Польща", 99)}");
            Console.WriteLine($"  ContainsFirstValue(\"США\"):      {dictionary.ContainsFirstValue("США")}");
            Console.WriteLine($"  ContainsSecondValue(380):       {dictionary.ContainsSecondValue(380)}");

            Console.WriteLine("\nВидалення елемента з ключем \"US\":");
            bool removed = dictionary.Remove("US");
            Console.WriteLine($"  Видалено: {removed}. Нова кількість елементів: {dictionary.Count}");

            Console.WriteLine("\nОновлений вміст словника:");
            foreach (var elem in dictionary)
            {
                Console.WriteLine($"  {elem}");
            }
        }
    }
}
