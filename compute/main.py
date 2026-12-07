import sympy
from fastapi import FastAPI, HTTPException

from models import DifferentiateRequest, IntegrateRequest, LimitRequest, SolveRequest, SimplifyRequest, MathResult, MatrixRequest, PreviewRequest, GraphResult, GraphRequest
from safe_parser import UnsafeExpressionError
from sandbox import ComputationFailed, ComputationTimeout, run_limited
from tasks import MathError, differentiate_task, integrate_task, limit_task, solve_task, simplify_task, matrix_task, preview_task, graph_task

app = FastAPI(title="MathForge Compute")

def run_task(task, *args) -> dict:
    try:
        return run_limited(task, *args)
    except UnsafeExpressionError as exc:
        raise HTTPException(status_code=400, detail=str(exc))
    except MathError as exc:
        raise HTTPException(status_code=422, detail=str(exc))
    except ComputationTimeout:
        raise HTTPException(status_code=422, detail="This problem took too long to solve.")
    except ComputationFailed as exc:
        raise HTTPException(status_code=422, detail=str(exc))

@app.get("/health")
def health():
    return {"status": "ok", "service": "compute", "sympy": sympy.__version__}

@app.post("/differentiate", response_model=MathResult)
def differentiate(req: DifferentiateRequest):
    return run_task(differentiate_task, req.expression, req.variable, req.order)

@app.post("/integrate", response_model=MathResult)
def integrate(req: IntegrateRequest):
    return run_task(integrate_task, req.expression, req.variable, req.lower, req.upper)

@app.post("/limit", response_model=MathResult)
def limit(req: LimitRequest):
    return run_task(limit_task, req.expression, req.variable, req.point, req.direction)

@app.post("/solve", response_model=MathResult)
def solve(req: SolveRequest):
    return run_task(solve_task, req.expression, req.variable)

@app.post("/simplify", response_model=MathResult)
def simplify(req: SimplifyRequest):
    return run_task(simplify_task, req.expression, req.operation)

@app.post("/matrix", response_model=MathResult)
def matrix(req: MatrixRequest):
    return run_task(matrix_task, req.matrix, req.operation)

@app.post("/preview", response_model=MathResult)
def preview(req: PreviewRequest):
    return run_task(preview_task, req.expression)

@app.post("/graph", response_model=GraphResult)
def graph(req: GraphRequest):
    return run_task(graph_task, req.expression, req.variable, req.x_min, req.x_max, req.points)