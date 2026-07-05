using System.Text;

namespace MarkovGen.Core;

public static class TokenDisplay {
    public static string VisualizeWhitespace(string token) {
        if (token.Length == 0) {
            return token;
        }

        StringBuilder visualized = new(token.Length);

        for (int i = 0; i < token.Length; i++) {
            char character = token[i];
            switch (character) {
                case ' ':
                    visualized.Append('⋅');
                    break;
                case '\n':
                    visualized.Append('↵');
                    break;
                case '\r':
                    if (i + 1 < token.Length && token[i + 1] == '\n') {
                        continue;
                    }

                    visualized.Append('↵');
                    break;
                default:
                    visualized.Append(character);
                    break;
            }
        }

        return visualized.ToString();
    }
}
