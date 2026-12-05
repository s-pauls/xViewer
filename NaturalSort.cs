using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ImagePresenter
{
    /// <summary>
    /// Натуральная сортировка файлов: 1.png, 2.jpg, 10.jpg вместо 1.png, 10.jpg, 2.jpg
    /// </summary>
    public class NaturalSortComparer : IComparer<string>
    {
        private static readonly Regex Regex = new Regex(@"(\d+|\D+)", RegexOptions.Compiled);

        public int Compare(string? x, string? y)
        {
            if (x == null || y == null)
                return string.Compare(x, y, StringComparison.Ordinal);

            var xMatches = Regex.Matches(x);
            var yMatches = Regex.Matches(y);

            int minLength = Math.Min(xMatches.Count, yMatches.Count);

            for (int i = 0; i < minLength; i++)
            {
                string xPart = xMatches[i].Value;
                string yPart = yMatches[i].Value;

                // Если обе части — числа, сравниваем численно
                if (int.TryParse(xPart, out int xNum) && int.TryParse(yPart, out int yNum))
                {
                    if (xNum != yNum)
                        return xNum.CompareTo(yNum);
                }
                else
                {
                    // Иначе лексикографически
                    int cmp = string.Compare(xPart, yPart, StringComparison.OrdinalIgnoreCase);
                    if (cmp != 0)
                        return cmp;
                }
            }

            // Если одна строка — префикс другой, короче идёт раньше
            return xMatches.Count.CompareTo(yMatches.Count);
        }
    }
}
