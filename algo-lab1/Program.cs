using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;

class PolynomialHashSet
{
    private const int P = 31; // непарне і взаємно просте з M, бо прописні латинські символи хешуємо
    private const int M = 1_000_007;
    private readonly List<(string word, int count)>[] table;

    public PolynomialHashSet()
    {
        table = new List<(string word, int count)>[M];
        for (int i = 0; i < M; i++)
            table[i] = new List<(string word, int count)>(); // для кожного значення (елементу масиву) свій список рядків
    }

    public int GetHash(string word)
    {
        long h = 0;
        long pow = 1;
        foreach (char ch in word)
        {
            int value = (ch - 'a' + 1); // для кожного символа своя цифра a -> 1 (int val = 97 - 97 + 1 = 1), ...           
            h = (h + value * pow) % M; 
            pow = (pow * P) % M; 
        }
        return (int)(h % M);                  
    }

    public void Add(string word)
    {
        int index = GetHash(word); 
        //Console.WriteLine($"Addition: word '{word}' with hash {index}");

        List<(string word, int count)> bucket = table[index];

        for (int i = 0; i < bucket.Count; i++)
        {
            if (bucket[i].word == word)
            {
                bucket[i] = (word, bucket[i].count + 1);
                return;
            }
        }

        bucket.Add((word, 1));
    }

    public void Remove(string w)
    {
        int idx = GetHash(w);
        List<(string word, int count)> bucket = table[idx];

        for (int i = 0; i < bucket.Count; i++)
        {
            if (bucket[i].word == w)
            {
                var (word, count) = bucket[i];
                if (count > 1)
                    bucket[i] = (word, count - 1);
                else
                    bucket.RemoveAt(i);
                return;
            }
        }
    }

    public bool Contains(string s)
    {
        int idx = GetHash(s);
        var bucket = table[idx];

        foreach (var t in bucket)
            if (t.word == s)
                return true;

        return false;
    }

    public List<(string word, int count)> RepeatedLines()
    {
        var results = new List<(string word, int count)>();
        foreach (var w in table)               
        {
            foreach (var (word, count) in w)   
            {
                if (count > 1)
                    results.Add((word, count));
            }
        }
        return results;
    }

}

class Program
{
    const int MAX_OPS = 1_000_000;

    static int Main(string[] args)
    {
        RunFromFile("/Users/macbook/Projects/algo-lab1/algo-lab1/test.txt");
        //RunRandomOperations(1_000_000);

        return 0;
    }

    static void RunFromFile(string filePath)
    {
        PolynomialHashSet set = new PolynomialHashSet();

        var sw = Stopwatch.StartNew();
        int ops = 0;

        foreach (var raw in File.ReadLines(filePath))
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;

            var line = raw.Trim(); // пробіли на початку та в кінці видаляємо

            if (line.Length > 0 && line[0] == '#') break;

            char op = line[0];

            string word;
            int space = line.IndexOf(' ');
            if (space >= 0)
                word = line.Substring(space + 1).Trim();
            else
                word = (line.Length > 1 ? line.Substring(1).Trim() : "");

            if (word.Length == 0) continue;

            if (word.Length > 15) continue; // перевірка чи слово не більше 15 символів

            bool ok = true;
            foreach (char c in word) { if (c < 'a' || c > 'z') { ok = false; break; } } // перевірка чи все у словах латинські літери
            if (!ok) continue;

            switch (op)
            {
                case '+':
                    set.Add(word);
                    break;
                case '-':
                    set.Remove(word);
                    break;
                case '?':
                    Console.WriteLine((set.Contains(word) ? "yes" : "no"));
                    break;
                default: continue;
            }

            ops++;
            if (ops >= MAX_OPS) // перевірка: не більше 10^6 операцій 
                break;
        }
        sw.Stop();
        double opsTime = sw.Elapsed.TotalSeconds;

        sw.Restart();
        var duplicates = set.RepeatedLines();
        sw.Stop();

        double dupTime = sw.Elapsed.TotalSeconds;
        double total = opsTime + dupTime;

        var fmt = CultureInfo.InvariantCulture;
        Console.WriteLine("\n" + string.Join(", ", duplicates.Select(t => $"({t.word}, {t.count})")));
        Console.WriteLine($"Searching for duplicates time: {dupTime.ToString("F6", fmt)} sec");
        Console.WriteLine($"Operations handling time: {opsTime.ToString("F6", fmt)} sec");
        Console.WriteLine($"Total time: {total.ToString("F6", fmt)} sec");
    }

    static void RunRandomOperations(int N)
    {
        if (N < 0) N = 0;

        if (N > 1_000_000)
        {
            Console.WriteLine("N занадто велике, обмежуємо до 1 000 000.");
            N = 1_000_000;
        }

        var rng = new Random(1234); 
        var set = new PolynomialHashSet();

        int pool = Math.Max(1, N / 2);
        var strings = new List<string>(pool);
        for (int i = 0; i < pool; i++)
            strings.Add(RandomString(rng, 2, 15));

        var ops = new List<(char op, string s)>(N);
        for (int i = 0; i < N; i++)
        {
            string s = strings[rng.Next(strings.Count)];
            char op = RandomOp(rng); 
            ops.Add((op, s));
        }

        var fmt = CultureInfo.InvariantCulture;
        var sw = Stopwatch.StartNew();

        int applied = 0;
        foreach (var (op, s) in ops)
        {
            switch (op)
            {
                case '+': set.Add(s); break;
                case '-': set.Remove(s); break;
                case '?': set.Contains(s); break;
            }
            applied++;
            if (applied >= MAX_OPS) break; 
        }

        //Console.WriteLine(Path.GetFullPath("ops.txt"));
        var path = "/Users/macbook/Projects/algo-lab1/algo-lab1/ops.txt";
        File.WriteAllLines(path, ops.Select(t => $"{t.op} {t.s}"));

        sw.Stop();
        double opsTime = sw.Elapsed.TotalSeconds;

        sw.Restart();
        var duplicates = set.RepeatedLines();
        sw.Stop();
        double dupTime = sw.Elapsed.TotalSeconds;

        
        Console.WriteLine(string.Join(", ", duplicates.Select(t => $"({t.word}, {t.count})")));
        Console.WriteLine($"Operations handling time: {opsTime.ToString("F6", fmt)} sec");
        Console.WriteLine($"Searching for duplicates time: {dupTime.ToString("F6", fmt)} sec");
        Console.WriteLine($"Total time: {(opsTime + dupTime).ToString("F6", fmt)} sec");
        Console.WriteLine($"Number of duplicates found: {duplicates.Count}");
    }

    static char RandomOp(Random rng)
    {
        int v = rng.Next(3); // 0..2
        return v == 0 ? '+' : (v == 1 ? '-' : '?');
    }

    static string RandomString(Random rng, int minLen, int maxLen)
    {
        int len = rng.Next(minLen, maxLen + 1);
        var sb = new StringBuilder(len);
        for (int i = 0; i < len; i++)
            sb.Append((char)('a' + rng.Next(26))); 
        return sb.ToString();
    }
}