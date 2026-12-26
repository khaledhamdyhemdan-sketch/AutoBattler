// The generated roster also holds portrait colors. These stand in for the only
// Unity types that needs; the turn rules never look at them.
namespace UnityEngine
{
    public struct Color
    {
        public static Color white { get { return default(Color); } }
    }

    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string value, out Color color) { color = default(Color); return true; }
    }
}
