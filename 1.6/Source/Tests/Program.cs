using System;
using RJW_Genes;

// Run: dotnet run --project 1.6/Source/Tests
static class Program
{
    static int failed;

    static void Check(bool ok, string what)
    {
        Console.WriteLine((ok ? "ok    " : "FAIL  ") + what);
        if (!ok) failed++;
    }

    // Full siblings need both answers, half siblings exactly one.
    static int Shared(string father, string mother, string otherFather, string otherMother)
    {
        return (GeneRules.IsParentOf(father, otherFather, otherMother) ? 1 : 0)
             + (GeneRules.IsParentOf(mother, otherFather, otherMother) ? 1 : 0);
    }

    static int Main()
    {
        Check(Shared("Dad", "Mom", "Dad", "Mom") == 2, "same parents: full siblings");
        Check(Shared("Dad", "Mom", "Other", "Mom") == 1, "same mother only: half siblings");
        Check(Shared("Dad", "Mom", "Dad", "Other") == 1, "same father only: half siblings");
        Check(Shared("A", "B", "B", "A") == 2, "two fathers in swapped slots: full siblings");
        Check(Shared("A", "B", "C", "A") == 1, "two fathers, one shared in another slot: half siblings");
        Check(Shared("Dad", "Mom", "X", "Y") == 0, "no shared parent");
        Check(Shared(null, null, null, null) == 0, "unknown parents are not shared");

        Check(GeneRules.ExtraBirths(false, true, true) == 1, "no agitator: twins at most");
        Check(GeneRules.ExtraBirths(true, false, true) == 1, "agitator, triplets roll failed: twins");
        Check(GeneRules.ExtraBirths(true, true, false) == 2, "agitator: triplets");
        Check(GeneRules.ExtraBirths(true, true, true) == 3, "agitator: quadruplets");

        Check(GeneRules.FertilinGain(2f, 0.25f, false, 0.1f) == 0.5f, "gain uses the share");
        Check(GeneRules.FertilinGain(2f, 0f, false, 0.1f) == 0f, "drained donor gives nothing");
        Check(GeneRules.FertilinGain(2f, 0.5f, true, 3f) == 3f, "animal setting is used");

        Check(GeneRules.PersonalityFactor(0f, 5) == 1f, "average personality changes nothing");
        Check(Math.Abs(GeneRules.PersonalityFactor(5f, 5) - 1.25f) < 0.001f, "most willing personality: x1.25");
        Check(Math.Abs(GeneRules.PersonalityFactor(-6f, 6) - 0.8f) < 0.001f, "least willing personality: x0.8");

        Console.WriteLine(failed == 0 ? "All passed" : failed + " failed");
        return failed;
    }
}
