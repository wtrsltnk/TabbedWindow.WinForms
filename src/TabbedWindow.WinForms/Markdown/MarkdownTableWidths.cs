using System.Collections.Generic;

namespace TabbedWindow.WinForms;

internal static class MarkdownTableWidths
{
    public static int[] Distribute(
        IReadOnlyList<int>? natural, IReadOnlyList<int> minimums, int available)
    {
        if (natural is null || natural.Count == 0)
        {
            return [];
        }

        int count = natural.Count;
        var result = new int[count];

        int total = 0;
        for (int i = 0; i < count; i++)
        {
            total += natural[i];
        }

        if (total <= available)
        {
            int share = (available - total) / count;
            int remainder = (available - total) % count;

            for (int i = 0; i < count; i++)
            {
                result[i] = natural[i] + share + (i < remainder ? 1 : 0);
            }

            return result;
        }

        var fixedAtMinimum = new bool[count];
        int free = count;
        int freeSpace = available;
        int freeTotal = total;

        for (bool stuck = true; stuck && free > 0;)
        {
            stuck = false;

            for (int i = 0; i < count; i++)
            {
                if (fixedAtMinimum[i]
                    || (freeTotal > 0 && (long)natural[i] * freeSpace / freeTotal >= minimums[i]))
                {
                    continue;
                }

                fixedAtMinimum[i] = true;
                result[i] = minimums[i];
                free--;
                freeSpace -= minimums[i];
                freeTotal -= natural[i];
                stuck = true;
            }
        }

        int assigned = 0;
        for (int i = 0; i < count; i++)
        {
            if (!fixedAtMinimum[i])
            {
                result[i] = (int)((long)natural[i] * freeSpace / freeTotal);
            }

            assigned += result[i];
        }

        for (int i = 0; i < count && assigned < available; i++)
        {
            if (fixedAtMinimum[i])
            {
                continue;
            }

            result[i]++;
            assigned++;
        }

        return result;
    }
}
