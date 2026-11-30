namespace MathForge.Api.Contracts;

public record DifferentiateRequest(string Expression, string Variable = "x", int Order = 1);

public record IntegrateRequest(string Expression, string Variable = "x", string? Lower = null, string? Upper = null);

public record LimitRequest(string Expression, string Point, string Variable = "x", string Direction = "+-");

public record SolveRequest(string Expression, string Variable = "x");

public record SimplifyRequest(string Expression, string Operation = "simplify", string Variable = "x");

public record MatrixRequest(List<List<string>> Matrix, string Operation);

public record MathResult(string InputLatex, string Result, string ResultLatex);