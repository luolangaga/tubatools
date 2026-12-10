using System.Globalization;

namespace Tubatools.Whiteboard.Board;

/// <summary>
/// 极简的可视化函数公式解析器。支持 x、数字、+ - * / ^、括号、常见三角函数/对数/根号。
/// 不引入第三方表达式库，插件保持单 DLL、零额外依赖。
/// </summary>
internal sealed class FunctionExpression
{
    private readonly string _text;
    private int _pos;

    private FunctionExpression(string text) => _text = text;

    public static bool TryParse(string? text, out Func<double, double> function, out string error)
    {
        function = _ => double.NaN;
        error = "";
        if (string.IsNullOrWhiteSpace(text))
        {
            error = "请输入公式，例如 sin(x)";
            return false;
        }

        var parser = new FunctionExpression(Normalize(text.Trim()));
        try
        {
            var parsed = parser.ParseExpression();
            parser.SkipSpace();
            if (!parser.AtEnd)
            {
                error = $"无法识别公式中的“{parser.Current}”";
                return false;
            }

            function = parsed;
            return true;
        }
        catch (FormatException ex)
        {
            error = ex.Message;
            return false;
        }
        catch (Exception)
        {
            error = "公式格式不正确";
            return false;
        }
    }

    private bool AtEnd => _pos >= _text.Length;

    private static string Normalize(string text) => text
        .Replace("π", "pi", StringComparison.Ordinal)
        .Replace("√", "sqrt", StringComparison.Ordinal)
        .Replace("²", "^2", StringComparison.Ordinal)
        .Replace("³", "^3", StringComparison.Ordinal)
        .Replace("×", "*", StringComparison.Ordinal)
        .Replace("÷", "/", StringComparison.Ordinal)
        .Replace("−", "-", StringComparison.Ordinal)
        .Replace("（", "(", StringComparison.Ordinal)
        .Replace("）", ")", StringComparison.Ordinal)
        .Replace("＋", "+", StringComparison.Ordinal)
        .Replace("－", "-", StringComparison.Ordinal)
        .Replace("＝", "=", StringComparison.Ordinal);

    private char Current => _text[_pos];

    private Func<double, double> ParseExpression()
    {
        var left = ParseTerm();
        while (true)
        {
            SkipSpace();
            if (Eat('+')) left = Chain(left, ParseTerm(), (a, b) => a + b);
            else if (Eat('-')) left = Chain(left, ParseTerm(), (a, b) => a - b);
            else return left;
        }
    }

    private Func<double, double> ParseTerm()
    {
        var left = ParseUnary();
        while (true)
        {
            SkipSpace();
            if (Eat('*')) left = Chain(left, ParseUnary(), (a, b) => a * b);
            else if (Eat('/')) left = Chain(left, ParseUnary(), (a, b) => a / b);
            else return left;
        }
    }

    private Func<double, double> ParseUnary()
    {
        SkipSpace();
        if (Eat('+')) return ParseUnary();
        if (Eat('-'))
        {
            var inner = ParseUnary();
            return x => -inner(x);
        }
        return ParsePower();
    }

    private Func<double, double> ParsePower()
    {
        var left = ParsePrimary();
        SkipSpace();
        // 右结合：2^x^2 = 2^(x^2)
        if (Eat('^')) return Chain(left, ParseUnary(), Math.Pow);
        return left;
    }

    private Func<double, double> ParsePrimary()
    {
        SkipSpace();
        if (AtEnd) throw new FormatException("公式不完整");

        if (Eat('('))
        {
            var inner = ParseExpression();
            SkipSpace();
            if (!Eat(')')) throw new FormatException("缺少右括号");
            return inner;
        }

        if (char.IsDigit(Current) || Current == '.')
        {
            int start = _pos;
            while (!AtEnd && (char.IsDigit(Current) || Current == '.')) _pos++;
            string number = _text[start.._pos];
            if (!double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                throw new FormatException($"数字“{number}”无效");
            return _ => value;
        }

        if (char.IsLetter(Current))
        {
            int start = _pos;
            while (!AtEnd && (char.IsLetterOrDigit(Current) || Current == '_')) _pos++;
            string name = _text[start.._pos].ToLowerInvariant();
            SkipSpace();

            if (name == "x") return x => x;
            if (name == "pi") return _ => Math.PI;
            if (name == "e") return _ => Math.E;

            if (!Eat('(')) throw new FormatException($"函数“{name}”需要括号");
            var argument = ParseExpression();
            SkipSpace();
            if (!Eat(')')) throw new FormatException($"函数“{name}”缺少右括号");

            return name switch
            {
                "sin" => x => Math.Sin(argument(x)),
                "cos" => x => Math.Cos(argument(x)),
                "tan" => x => Math.Tan(argument(x)),
                "asin" => x => Math.Asin(argument(x)),
                "acos" => x => Math.Acos(argument(x)),
                "atan" => x => Math.Atan(argument(x)),
                "sqrt" => x => Math.Sqrt(argument(x)),
                "abs" => x => Math.Abs(argument(x)),
                "ln" => x => Math.Log(argument(x)),
                "log" => x => Math.Log10(argument(x)),
                "exp" => x => Math.Exp(argument(x)),
                "floor" => x => Math.Floor(argument(x)),
                "ceil" => x => Math.Ceiling(argument(x)),
                "round" => x => Math.Round(argument(x)),
                "sign" => x => Math.Sign(argument(x)),
                _ => throw new FormatException($"不支持函数“{name}”")
            };
        }

        throw new FormatException($"无法识别“{Current}”");
    }

    private static Func<double, double> Chain(Func<double, double> left, Func<double, double> right,
        Func<double, double, double> operation) => x => operation(left(x), right(x));

    private bool Eat(char ch)
    {
        SkipSpace();
        if (AtEnd || _text[_pos] != ch) return false;
        _pos++;
        return true;
    }

    private void SkipSpace()
    {
        while (!AtEnd && char.IsWhiteSpace(Current)) _pos++;
    }
}
