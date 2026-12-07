using Shopping.Domain.Departments;
namespace Shopping.Domain.Matching;

/// <summary>A keyword of the dictionary (normalised, one or more word starts) and the department it points to.</summary>
public readonly record struct KeywordRule(string Keyword, DepartmentId DepartmentId);
