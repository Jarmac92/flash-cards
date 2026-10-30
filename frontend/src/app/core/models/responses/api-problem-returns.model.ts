export interface ApiProblem
{
    title: string;
    status: number;
    detail?: string;
}

export interface ValidationProblem extends ApiProblem
{
    errors: Record<string, string[]>;
}

export interface ConflictProblem<T> extends ApiProblem
{
    serverValue: T;
}