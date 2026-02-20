using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;

public enum TokenType
{
    Number,
    Bool,
    Variable,
    Operator,
    LeftParen,
    RightParen
}

public class Token
{
    public TokenType TokenType { get;}
    public string Lexeme { get;}

    public Token(TokenType type, string lexeme)
    {
        TokenType = type;
        Lexeme = lexeme;
    }

    public override string ToString() => $"{TokenType}:{Lexeme}";
}

public enum ValueType { Number, Bool}

public readonly struct Value
{
    public ValueType Type { get;}
    public double Number { get;}
    public bool Bool { get;}

    private Value(ValueType type, double number, bool b)
    {
        Type = type;
        Number = number;
        Bool = b;
    }
     public static Value FromNumber(double x)
    {
        return new Value(ValueType.Number, x, false);
    }

    public static Value FromBool(bool b)
    {
        return new Value(ValueType.Bool, 0, b);
    }

    public override string ToString()
    {
        return Type == ValueType.Number
            ? Number.ToString(CultureInfo.InvariantCulture)
            : Bool.ToString().ToLowerInvariant();
    }
}

public static class ExpressionSolver
{
    private const string UnaryMinus = "u-";

    private static bool IsWordOperator(string s) =>
        s.Equals("and", StringComparison.OrdinalIgnoreCase) ||
        s.Equals("or", StringComparison.OrdinalIgnoreCase) ||
        s.Equals("not", StringComparison.OrdinalIgnoreCase);

    private static int Arity(string op)
    {
        op = op.ToLowerInvariant();
        return op switch
        {
            "not" => 1,
            UnaryMinus => 1,
            _ => 2
        };
    }

    private static int Precedence(string op)
    {
        op = op.ToLowerInvariant();

        return op switch
        {
            "not" => 7,
            UnaryMinus => 7,

            "^" => 6,

            "*" or "/" => 5,
            "+" or "-" => 4,

            "<" or "<=" or ">" or ">=" or "=" or "!=" => 3,

            "and" => 2,
            "or"  => 1,

            _ => throw new ArgumentException($"Unknown operator '{op}'.")
        };
    }

    private static bool IsRightAssociative(string op)
    {
        op = op.ToLowerInvariant();
        return op == "^" || op == "not" || op == UnaryMinus;
    }

    public static List<Token> TokeniseInfix(string expr)
    {
        if (expr is null) throw new ArgumentNullException(nameof(expr));

        var tokens = new List<Token>();
        TokenType? prevSignificant = null;

        int i = 0;
        while (i < expr.Length)
        {
            char c = expr[i];

            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            if (c == '(')
            {
                tokens.Add(new Token(TokenType.LeftParen, "("));
                prevSignificant = TokenType.LeftParen;
                i++;
                continue;
            }
            if (c == ')')
            {
                tokens.Add(new Token(TokenType.RightParen, ")"));
                prevSignificant = TokenType.RightParen;
                i++;
                continue;
            }

            if (char.IsDigit(c) || (c == '.' && i + 1 < expr.Length && char.IsDigit(expr[i + 1])))
            {
                int start = i;
                bool seenDot = false;

                while (i < expr.Length)
                {
                    char ch = expr[i];

                    if (char.IsDigit(ch))
                    {
                        i++;
                        continue;
                    }

                    if (ch == '.' && !seenDot)
                    {
                        seenDot = true;
                        i++;
                        continue;
                    }
                    break;
                }

                string lexeme = expr.Substring(start, i - start);

                if (!double.TryParse(lexeme, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                    throw new FormatException($"Invalid numeric literal: '{lexeme}'.");

                tokens.Add(new Token(TokenType.Number, lexeme));
                prevSignificant = TokenType.Number;
                continue;
            }

            if (char.IsLetter(c) || c == '_')
            {
                int start = i;
                i++;

                while (i < expr.Length && (char.IsLetterOrDigit(expr[i]) || expr[i] == '_'))
                    i++;

                string lexeme = expr.Substring(start, i - start);

                if (lexeme.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                    lexeme.Equals("false", StringComparison.OrdinalIgnoreCase))
                {
                    tokens.Add(new Token(TokenType.Bool, lexeme.ToLowerInvariant()));
                    prevSignificant = TokenType.Bool;
                    continue;
                }

                if (IsWordOperator(lexeme))
                {
                    tokens.Add(new Token(TokenType.Operator, lexeme.ToLowerInvariant()));
                    prevSignificant = TokenType.Operator;
                    continue;
                }

                tokens.Add(new Token(TokenType.Variable, lexeme));
                prevSignificant = TokenType.Variable;
                continue;
            }

            if (c == '<' || c == '>' || c == '!' || c == '=')
            {
                if (i + 1 < expr.Length)
                {
                    string two = expr.Substring(i, 2);
                    if (two == "<=" || two == ">=" || two == "!=")
                    {
                        tokens.Add(new Token(TokenType.Operator, two));
                        prevSignificant = TokenType.Operator;
                        i += 2;
                        continue;
                    }
                }

                if (c == '<' || c == '>' || c == '=')
                {
                    tokens.Add(new Token(TokenType.Operator, c.ToString()));
                    prevSignificant = TokenType.Operator;
                    i++;
                    continue;
                }

                throw new FormatException("Unexpected '!'. Did you mean '!='?");
            }

            if (c is '+' or '*' or '/' or '^')
            {
                tokens.Add(new Token(TokenType.Operator, c.ToString()));
                prevSignificant = TokenType.Operator;
                i++;
                continue;
            }

            if (c == '-')
            {
                bool isUnary =
                    prevSignificant is null ||
                    prevSignificant == TokenType.Operator ||
                    prevSignificant == TokenType.LeftParen;

                tokens.Add(new Token(TokenType.Operator, isUnary ? UnaryMinus : "-"));
                prevSignificant = TokenType.Operator;
                i++;
                continue;
            }

            throw new FormatException($"Unexpected character '{c}' at position {i}.");
        }

        return tokens;
    }

    public static List<Token> InfixToPostfix(List<Token> infixTokens)
    {
        if (infixTokens is null) throw new ArgumentNullException(nameof(infixTokens));

        var postfix = new List<Token>(infixTokens.Count);
        var opStack = new Stack<Token>();

        foreach (var t in infixTokens)
        {
            switch (t.TokenType)
            {
                case TokenType.Number:
                case TokenType.Bool:
                case TokenType.Variable:
                    postfix.Add(t);
                    break;

                case TokenType.LeftParen:
                    opStack.Push(t);
                    break;

                case TokenType.RightParen:
                {
                    bool matched = false;

                    while (opStack.Count > 0)
                    {
                        var top = opStack.Pop();

                        if (top.TokenType == TokenType.LeftParen)
                        {
                            matched = true;
                            break;
                        }

                        postfix.Add(top);
                    }

                    if (!matched)
                        throw new FormatException("Mismatched parentheses: missing '('.");

                    break;
                }

                case TokenType.Operator:
                {
                    while (opStack.Count > 0 && opStack.Peek().TokenType == TokenType.Operator)
                    {
                        var top = opStack.Peek();

                        int pTop = Precedence(top.Lexeme);
                        int pIn  = Precedence(t.Lexeme);

                        bool incomingRightAssoc = IsRightAssociative(t.Lexeme);

                        bool shouldPop = incomingRightAssoc ? (pTop > pIn) : (pTop >= pIn);

                        if (!shouldPop)
                            break;

                        postfix.Add(opStack.Pop());
                    }

                    opStack.Push(t);
                    break;
                }

                default:
                    throw new InvalidOperationException($"Unexpected token type: {t.TokenType}.");
            }
        
        }

        while (opStack.Count > 0)
        {
            var top = opStack.Pop();

            if (top.TokenType == TokenType.LeftParen || top.TokenType == TokenType.RightParen)
                throw new FormatException("Mismatched parentheses: missing ')'.");

            postfix.Add(top);
        }

        return postfix;
    }

    private static Value ParseValue(string input) 
    {
        input = input.Trim();

        if (input.Equals("true", StringComparison.OrdinalIgnoreCase)) return Value.FromBool(true);
        if (input.Equals("false", StringComparison.OrdinalIgnoreCase)) return Value.FromBool(false);

        if (double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out double n))
            return Value.FromNumber(n);

        throw new FormatException("Please enter a number or true/false.");
    }

    public static Dictionary<string, Value> PromptForVariables(IEnumerable<Token> tokens)
    {
        var vars = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in tokens)
        {
            if (t.TokenType == TokenType.Variable)
                vars.Add(t.Lexeme);
        }

        var env = new Dictionary<string, Value>(StringComparer.OrdinalIgnoreCase);

        foreach (var name in vars)
        {
            Console.Write($"Enter value for {name}: ");
            string input = Console.ReadLine() ?? "";

            env[name] = ParseValue(input);
        }

        return env;
    }

    

    public static Value EvaluatePostfix(List<Token> postfixTokens, Dictionary<string, Value> env)
    {
        if (postfixTokens is null) throw new ArgumentNullException(nameof(postfixTokens));

        if (env is null) throw new ArgumentNullException(nameof(env));

        var valStack = new Stack<Value>();

        foreach (var t in postfixTokens)
        {
            switch (t.TokenType)
            {
                case TokenType.Number:
                    valStack.Push(Value.FromNumber(ParseNumberLiteral(t.Lexeme)));
                    break;

                case TokenType.Bool:
                    valStack.Push(Value.FromBool(ParseBoolLiteral(t.Lexeme)));
                    break;

                case TokenType.Variable:
                    if (!env.TryGetValue(t.Lexeme, out var v))
                        throw new KeyNotFoundException($"No value supplied for variable '{t.Lexeme}'.");
                    valStack.Push(v);
                    break;

                case TokenType.Operator:
                    ApplyOperator(t.Lexeme, valStack);
                    break;

                default:
                    throw new InvalidOperationException($"Unexpected token type in postfix: {t.TokenType}.");
            }
        }

    

        if (valStack.Count != 1)
            throw new InvalidOperationException($"Postfix evaluation ended with {valStack.Count} values on the stack (expected 1).");

        return valStack.Pop();
    }

    private static void ApplyOperator(string op, Stack<Value> stack)
    {
        if (stack is null) throw new ArgumentNullException(nameof(stack));
        if (op is null) throw new ArgumentNullException(nameof(op));

        op = op.ToLowerInvariant();

        if (Arity(op) == 1)
        {
            if (stack.Count < 1)
                throw new InvalidOperationException($"Operator '{op}' requires 1 operand.");

            var a = stack.Pop();

            if (op == UnaryMinus)
            {
                double x = RequireNumber(a, op);
                stack.Push(Value.FromNumber(-x));
                return;
            }

            if (op == "not")
            {
                bool b = RequireBool(a, op);
                stack.Push(Value.FromBool(!b));
                return;
            }

            throw new InvalidOperationException($"Unknown unary operator '{op}'.");
        }

        if (stack.Count < 2)
            throw new InvalidOperationException($"Operator '{op}' requires 2 operands.");

        var right = stack.Pop();
        var left  = stack.Pop();

        switch (op)
        {
            case "+":
                stack.Push(Value.FromNumber(RequireNumber(left, op) + RequireNumber(right, op)));
                return;
            case "-":
                stack.Push(Value.FromNumber(RequireNumber(left, op) - RequireNumber(right, op)));
                return;
            case "*":
                stack.Push(Value.FromNumber(RequireNumber(left, op) * RequireNumber(right, op)));
                return;
            case "/":
            {
                double denom = RequireNumber(right, op);
                if (denom == 0.0)
                    throw new DivideByZeroException("Division by zero.");
                stack.Push(Value.FromNumber(RequireNumber(left, op) / denom));
                return;
            }
            case "^":
                stack.Push(Value.FromNumber(Math.Pow(RequireNumber(left, op), RequireNumber(right, op))));
                return;

            case "<":
                stack.Push(Value.FromBool(RequireNumber(left, op) < RequireNumber(right, op)));
                return;
            case "<=":
                stack.Push(Value.FromBool(RequireNumber(left, op) <= RequireNumber(right, op)));
                return;
            case ">":
                stack.Push(Value.FromBool(RequireNumber(left, op) > RequireNumber(right, op)));
                return;
            case ">=":
                stack.Push(Value.FromBool(RequireNumber(left, op) >= RequireNumber(right, op)));
                return;

            case "=":
                stack.Push(Value.FromBool(AreEqual(left, right)));
                return;
            case "!=":
                stack.Push(Value.FromBool(!AreEqual(left, right)));
                return;

            case "and":
                stack.Push(Value.FromBool(RequireBool(left, op) && RequireBool(right, op)));
                return;
            case "or":
                stack.Push(Value.FromBool(RequireBool(left, op) || RequireBool(right, op)));
                return;

            default:
                throw new InvalidOperationException($"Unknown binary operator '{op}'.");
        }
    }

    private static double RequireNumber(Value v, string op)
    {
        if (v.Type != ValueType.Number)
            throw new InvalidOperationException($"Operator '{op}' requires numeric operands.");
        return v.Number;
    }

    private static bool RequireBool(Value v, string op)
    {
        if (v.Type != ValueType.Bool)
            throw new InvalidOperationException($"Operator '{op}' requires boolean operands.");
        return v.Bool;
    }

    private static bool AreEqual(Value a, Value b)
    {
        if (a.Type != b.Type)
            throw new InvalidOperationException("Equality comparison requires both operands to have the same type.");

        return a.Type switch
        {
            ValueType.Number => a.Number.Equals(b.Number),
            ValueType.Bool   => a.Bool == b.Bool,
            _ => throw new InvalidOperationException("Unknown ValueType.")
        };
    }

    private static double ParseNumberLiteral(string lexeme)
    {
        if (!double.TryParse(lexeme, NumberStyles.Float, CultureInfo.InvariantCulture, out double n))
            throw new FormatException($"Invalid numeric literal: '{lexeme}'.");
        return n;
    }

    private static bool ParseBoolLiteral(string lexeme)
    {
        if (lexeme.Equals("true", StringComparison.OrdinalIgnoreCase)) return true;
        if (lexeme.Equals("false", StringComparison.OrdinalIgnoreCase)) return false;
        throw new FormatException($"Invalid boolean literal: '{lexeme}'.");
    }

}

public static class Program
{
    public static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

        Console.WriteLine("Expression Solver (infix).");
        Console.WriteLine("Supported: + - * / ^, unary -, and/or/not, < <= > >= = !=");
        Console.WriteLine("Type 'exit' to quit.\n");

        while (true)
        {
            Console.Write("expr> ");
            string? expr = Console.ReadLine();

            if (expr is null) break;
            if (expr.Trim().Equals("exit", StringComparison.OrdinalIgnoreCase)) break;
            if (string.IsNullOrWhiteSpace(expr)) continue;

            try
            {
                List<Token> infix = ExpressionSolver.TokeniseInfix(expr);

                List<Token> postfix = ExpressionSolver.InfixToPostfix(infix);

                Dictionary<string, Value> env = ExpressionSolver.PromptForVariables(infix);

                Value result = ExpressionSolver.EvaluatePostfix(postfix, env);

                Console.WriteLine($"= {FormatValue(result)}\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}\n");
            }
        }
    }

    private static string FormatValue(Value v)
    {
        return v.Type switch
        {
            ValueType.Number => v.Number.ToString("G17", CultureInfo.InvariantCulture),
            ValueType.Bool => v.Bool ? "true" : "false",
            _ => throw new InvalidOperationException("Unknown ValueType.")
        };
    }
}
