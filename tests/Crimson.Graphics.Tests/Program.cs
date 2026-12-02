using Crimson.Graphics.Tests;
using Crimson.Graphics.Tests.Tests;

Test[] tests =
[
    new Test("Simple Sprite Test", typeof(SimpleSpriteTest))
];

Console.WriteLine("Crimson Renderer Tests");
Console.WriteLine("======================");
Console.WriteLine();

Console.WriteLine("Tests:");

for (int i = 0; i < tests.Length; i++)
{
    Console.WriteLine($"  {i + 1}. {tests[i].Name}");
}

while (true)
{
    Console.WriteLine();
    Console.Write("Select a test by typing in the test number: ");

    string? text = Console.ReadLine();
    if (text is null)
    {
        Console.WriteLine("An error occurred.");
        continue;
    }

    if (!int.TryParse(text, out int testNum) || testNum <= 0 || testNum > tests.Length)
    {
        Console.WriteLine("Enter a valid test number!");
        continue;
    }

    ref readonly Test testToLoad = ref tests[--testNum];
    TestBase? test = (TestBase?) Activator.CreateInstance(testToLoad.Type);
    if (test is null)
    {
        Console.WriteLine("An error occurred.");
        continue;
    }

    test!.Run(testToLoad.Name);
    break;
}

readonly struct Test
{
    public readonly string Name;

    public readonly Type Type;

    public Test(string name, Type type)
    {
        Name = name;
        Type = type;
    }
}