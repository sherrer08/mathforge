namespace MathForge.Api.Contracts;

public record DifferentiateRequest(string Expression, string Variable = "x", int Order = 1);

public record MathResult(string InputLatex, string Result, string ResultLatex);