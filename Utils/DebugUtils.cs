
using System.Collections;
using System.Diagnostics;

namespace YuumiBot
{
    public static partial class DebugUtils
    {
        public static T? LogIfNull<T>(this T? obj, string str, bool throwException = true)
        {
            if (obj == null)
            {
                if (throwException)
                    throw new NullReferenceException(str);
                else
                    Console.WriteLine(str);
            }
            return obj;
        }
        public static T DumpToConsole<T>(this T o)
        {
            Console.WriteLine(ObjectDumper.Dump(o));
            return o;
        }

        public static T Log<T>(this T o, string prefix)
        {
            return Log(o, _ => prefix + _);
        }
        public static T Log<T>(this T o)
        {
            return Log(o, _ => _);
        }
        public static T Log<T>(this T o, Func<string?, string?> preprocessor)
        {
            string? str;
            if (o is IEnumerable e)
            {
                str = "[";
                foreach (var elem in e)
                {
                    str += elem is null ? "null" : elem.ToString() + ", ";
                }
                str += "]";
            }
            else if (o is null)
            {
                str = "null";
            }
            else
            {
                str = o.ToString();
            }

            Console.WriteLine(preprocessor(str));

            return o;
        }
        public class QuickBenchmark
        {
            /// <summary>
            /// Benchmark an operation
            /// </summary>
            public static event Action Now
            {
                add
                {
                    Start(out var b);
                    value.Invoke();
                    b.Stop();
                }
                remove
                {

                }
            }
            private Stopwatch stopwatch = new Stopwatch();
            private string? Name;
            public static void Start(out QuickBenchmark benchmark, string? name = null)
            {
                var b = new QuickBenchmark();
                b.stopwatch.Restart();
                b.Name = name;
                benchmark = b;
            }
            public void Restart() => stopwatch.Restart();
            public TimeSpan Stop(bool log = true)
            {
                stopwatch.Stop();
                var n = Name is null ? "" : "-" + Name;
                if (log)
                    Console.WriteLine($"[benchmark{n}] took " + stopwatch.ElapsedMilliseconds + "ms");
                return stopwatch.Elapsed;
            }

        }
    }
}
