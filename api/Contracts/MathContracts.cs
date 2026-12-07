using System.ComponentModel.DataAnnotations;

namespace MathForge.Api.Contracts;

public record DifferentiateRequest(
    [Required, StringLength(Limits.Expression)] string Expression,
    [RegularExpression(Limits.Variable, ErrorMessage = Limits.VariableMessage)] string Variable = "x",
    [Range(1, 10)] int Order = 1);

public record IntegrateRequest(
    [Required, StringLength(Limits.Expression)] string Expression,
    [RegularExpression(Limits.Variable, ErrorMessage = Limits.VariableMessage)] string Variable = "x",
    [StringLength(Limits.Bound, MinimumLength = 1)] string? Lower = null,
    [StringLength(Limits.Bound, MinimumLength = 1)] string? Upper = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if ((Lower is null) != (Upper is null))
        {
            yield return new ValidationResult(
                "Provide both lower and upper bounds, or neither.",
                [nameof(Lower), nameof(Upper)]);
        }
    }
}

public record LimitRequest(
    [Required, StringLength(Limits.Expression)] string Expression,
    [Required, StringLength(Limits.Bound)] string Point,
    [RegularExpression(Limits.Variable, ErrorMessage = Limits.VariableMessage)] string Variable = "x",
    [AllowedValues("+", "-", "+-", ErrorMessage = "Direction must be '+', '-' or '+-'.")] string Direction = "+-");

public record SolveRequest(
    [Required, StringLength(Limits.Expression)] string Expression,
    [RegularExpression(Limits.Variable, ErrorMessage = Limits.VariableMessage)] string Variable = "x");

public record SimplifyRequest(
    [Required, StringLength(Limits.Expression)] string Expression,
    [AllowedValues("simplify", "expand", "factor", ErrorMessage = "Operation must be 'simplify', 'expand' or 'factor'.")] string Operation = "simplify",
    [RegularExpression(Limits.Variable, ErrorMessage = Limits.VariableMessage)] string Variable = "x");

public record MatrixRequest(
    [Required] List<List<string>> Matrix,
    [Required, AllowedValues("determinant", "inverse", "rref", "eigenvalues", "transpose",
        ErrorMessage = "Operation must be one of: determinant, inverse, rref, eigenvalues, transpose.")] string Operation)
    : IValidatableObject
{
    private static readonly HashSet<string> SquareOnly = ["determinant", "inverse", "eigenvalues"];

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Matrix.Count is < 1 or > Limits.MatrixSize
            || Matrix.Any(row => row is null || row.Count is < 1 or > Limits.MatrixSize))
        {
            yield return new ValidationResult(
                $"The matrix must be between 1x1 and {Limits.MatrixSize}x{Limits.MatrixSize}.",
                [nameof(Matrix)]);
            yield break;
        }

        if (Matrix.Any(row => row.Count != Matrix[0].Count))
        {
            yield return new ValidationResult("All rows must have the same number of entries.");
            yield break;
        }

        if (Matrix.SelectMany(row => row).Any(entry => string.IsNullOrEmpty(entry) || entry.Length > Limits.Bound))
        {
            yield return new ValidationResult(
                $"Each entry must be 1 to {Limits.Bound} characters.",
                [nameof(Matrix)]);
        }

        if (SquareOnly.Contains(Operation) && Matrix.Count != Matrix[0].Count)
        {
            yield return new ValidationResult($"'{Operation}' requires a square matrix.", [nameof(Operation)]);
        }
    }
}

public record GraphRequest(
    [Required, StringLength(Limits.Expression)] string Expression,
    [RegularExpression(Limits.Variable, ErrorMessage = Limits.VariableMessage)] string Variable = "x",
    [Range(-1e6, 1e6)] double XMin = -10,
    [Range(-1e6, 1e6)] double XMax = 10,
    [Range(2, 1000)] int Points = 400) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (XMin >= XMax)
        {
            yield return new ValidationResult("XMin must be less than XMax.", [nameof(XMin), nameof(XMax)]);
        }
    }
}

public record GraphResult(string InputLatex, List<double> X, List<double?> Y);

public record PreviewRequest([Required, StringLength(Limits.Expression)] string Expression);

public record MathResult(string InputLatex, string Result, string ResultLatex);