namespace SpruceBeetle
{
    // Groups run left to right. Icons in a group run top to bottom.
    // Grasshopper sorts a group by the component name. A zero-width space
    // is invisible, and more of them sort earlier, so the workflow order
    // does not show up in the name.
    static class Ribbon
    {
        internal const string Stock = "   Stock";
        internal const string Place = "  Place";
        internal const string Join = " Join";
        internal const string Fabricate = "Fabricate";

        internal static string Name(int order, string name)
        {
            return new string('\u200B', 20 - order) + name;
        }
    }
}
