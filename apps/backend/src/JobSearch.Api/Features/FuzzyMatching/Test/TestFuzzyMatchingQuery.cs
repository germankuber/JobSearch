using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.FuzzyMatching.Test;

public record TestFuzzyMatchingQuery(
    string InputText,
    int Threshold = 70) : IRequest<IResult>;
