using GuandanDemo.Logic;
using System.Text;

namespace GuandanDemo;

// Program entry point. Note the class is named Program, not Main: a method may not share
// the name of its enclosing type (CS0542), so a class literally named `Main` can't hold a
// `static void Main()`. `Program` is the conventional holder.
public static class Program
{
    public static void Main()
    {
        // Suit symbols and box characters need UTF-8; some consoles won't allow setting it.
        try { Console.OutputEncoding = Encoding.UTF8; } catch { /* ignore */ }

        GameLoop.Run();
    }
}
