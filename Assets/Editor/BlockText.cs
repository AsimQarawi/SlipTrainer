using System.Collections.Generic;

namespace SlipTrainer
{
    /// <summary>Square letters, like those on a stadium display, for drawing into textures.</summary>
    static class BlockText
    {
        const int Wide = 5, High = 7;
        static readonly Dictionary<char, string> Letters = new Dictionary<char, string>
        {
            ['S'] = " ####|#    |#    | ### |    #|    #|#### ", ['L'] = "#    |#    |#    |#    |#    |#    |#####", ['I'] = "#####|  #  |  #  |  #  |  #  |  #  |#####",
            ['P'] = "#### |#   #|#   #|#### |#    |#    |#    ", ['T'] = "#####|  #  |  #  |  #  |  #  |  #  |  #  ", ['R'] = "#### |#   #|#   #|#### |# #  |#  # |#   #",
            ['A'] = " ### |#   #|#   #|#####|#   #|#   #|#   #", ['N'] = "#   #|##  #|##  #|# # #|#  ##|#  ##|#   #", ['E'] = "#####|#    |#    |#### |#    |#    |#####",
            ['*'] = "     |  #  |# # #| ### |# # #|  #  |     ",
        };

        /// <summary>Whether a point is inside a letter. Both run from 0 to 1, from the bottom left of the whole text.</summary>
        public static bool Covers(string text, float x, float y)
        {
            if (x < 0f || x >= 1f || y < 0f || y >= 1f) return false;
            float across = x * (text.Length * (Wide + 1) - 1);
            int letter = (int)(across / (Wide + 1)), column = (int)(across - letter * (Wide + 1));
            if (column >= Wide || !Letters.TryGetValue(text[letter], out string shape)) return false;
            return shape[(High - 1 - (int)(y * High)) * (Wide + 1) + column] == '#';
        }
    }
}
