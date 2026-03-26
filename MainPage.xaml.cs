using System.Globalization;
using System.Text;

namespace midterm;

public partial class MainPage : ContentPage
{
    private readonly StringBuilder _expression = new();
    private bool _justEvaluated;

    public MainPage()
    {
        InitializeComponent();
        UpdateDisplay();
    }

    private void OnNumberClicked(object sender, EventArgs e)
    {
        if (sender is not Button button)
            return;

        if (_justEvaluated)
        {
            _expression.Clear();
            _justEvaluated = false;
        }

        string digit = button.Text;

        if (_expression.Length == 1 && _expression[0] == '0' && digit != "0")
        {
            _expression.Clear();
        }

        if (_expression.Length == 1 && _expression[0] == '0' && digit == "0")
        {
            UpdateDisplay();
            return;
        }

        _expression.Append(digit);
        UpdateDisplay();
    }

    private void OnDecimalClicked(object sender, EventArgs e)
    {
        if (_justEvaluated)
        {
            _expression.Clear();
            _justEvaluated = false;
        }

        string currentNumber = GetCurrentNumberSegment();

        if (currentNumber.Contains('.'))
            return;

        if (_expression.Length == 0 || IsOperator(_expression[^1]))
            _expression.Append("0.");
        else
            _expression.Append('.');

        UpdateDisplay();
    }

    private void OnOperatorClicked(object sender, EventArgs e)
    {
        if (sender is not Button button)
            return;

        if (_expression.Length == 0)
            return;

        _justEvaluated = false;

        string op = NormalizeOperator(button.Text);

        if (IsOperator(_expression[^1]))
            _expression[^1] = op[0];
        else
            _expression.Append(op);

        UpdateDisplay();
    }

    private void OnClearClicked(object sender, EventArgs e)
    {
        _expression.Clear();
        _justEvaluated = false;
        UpdateDisplay();
    }

    private void OnDeleteClicked(object sender, EventArgs e)
    {
        if (_justEvaluated)
        {
            _expression.Clear();
            _justEvaluated = false;
            UpdateDisplay();
            return;
        }

        if (_expression.Length > 0)
            _expression.Remove(_expression.Length - 1, 1);

        UpdateDisplay();
    }

    private void OnEqualsClicked(object sender, EventArgs e)
    {
        if (_expression.Length == 0)
            return;

        if (IsOperator(_expression[^1]))
            _expression.Remove(_expression.Length - 1, 1);

        if (_expression.Length == 0)
        {
            UpdateDisplay();
            return;
        }

        try
        {
            double result = EvaluateExpression(_expression.ToString());
            string formatted = FormatResult(result);

            _expression.Clear();
            _expression.Append(formatted);
            _justEvaluated = true;
            UpdateDisplay();
        }
        catch
        {
            DisplayLabel.Text = "Error";
            _expression.Clear();
            _justEvaluated = true;
        }
    }

    private void UpdateDisplay()
    {
        DisplayLabel.Text = _expression.Length == 0 ? "0" : _expression.ToString();
    }

    private static string NormalizeOperator(string op)
    {
        return op switch
        {
            "×" => "*",
            "÷" => "/",
            _ => op
        };
    }

    private static bool IsOperator(char c)
    {
        return c is '+' or '-' or '*' or '/';
    }

    private string GetCurrentNumberSegment()
    {
        if (_expression.Length == 0)
            return string.Empty;

        int i = _expression.Length - 1;

        while (i >= 0 && !IsOperator(_expression[i]))
            i--;

        return _expression.ToString(i + 1, _expression.Length - (i + 1));
    }

    private static string FormatResult(double value)
    {
        if (double.IsInfinity(value) || double.IsNaN(value))
            return "Error";

        if (Math.Abs(value % 1) < 0.0000000001)
            return ((long)Math.Round(value)).ToString(CultureInfo.InvariantCulture);

        return value.ToString("G15", CultureInfo.InvariantCulture);
    }

    private static double EvaluateExpression(string expression)
    {
        List<string> tokens = Tokenize(expression);
        List<string> postfix = ToPostfix(tokens);
        return EvaluatePostfix(postfix);
    }

    private static List<string> Tokenize(string expression)
    {
        List<string> tokens = new();
        StringBuilder current = new();

        foreach (char c in expression)
        {
            if (char.IsDigit(c) || c == '.')
            {
                current.Append(c);
            }
            else if (IsOperator(c))
            {
                if (current.Length > 0)
                {
                    tokens.Add(current.ToString());
                    current.Clear();
                }

                tokens.Add(c.ToString());
            }
        }

        if (current.Length > 0)
            tokens.Add(current.ToString());

        return tokens;
    }

    private static List<string> ToPostfix(List<string> tokens)
    {
        List<string> output = new();
        Stack<string> operators = new();

        foreach (string token in tokens)
        {
            if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
            {
                output.Add(token);
            }
            else
            {
                while (operators.Count > 0 && Precedence(operators.Peek()) >= Precedence(token))
                    output.Add(operators.Pop());

                operators.Push(token);
            }
        }

        while (operators.Count > 0)
            output.Add(operators.Pop());

        return output;
    }

    private static double EvaluatePostfix(List<string> postfix)
    {
        Stack<double> values = new();

        foreach (string token in postfix)
        {
            if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
            {
                values.Push(number);
            }
            else
            {
                if (values.Count < 2)
                    throw new InvalidOperationException("Invalid expression");

                double right = values.Pop();
                double left = values.Pop();

                double result = token switch
                {
                    "+" => left + right,
                    "-" => left - right,
                    "*" => left * right,
                    "/" => right == 0 ? throw new DivideByZeroException() : left / right,
                    _ => throw new InvalidOperationException("Unknown operator")
                };

                values.Push(result);
            }
        }

        if (values.Count != 1)
            throw new InvalidOperationException("Invalid expression");

        return values.Pop();
    }

    private static int Precedence(string op)
    {
        return op switch
        {
            "*" or "/" => 2,
            "+" or "-" => 1,
            _ => 0
        };
    }
}
