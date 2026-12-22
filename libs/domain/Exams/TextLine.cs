namespace Passway.Domain.Exams;

/// <summary>A line of a PDF. The indent is measured in points from the left margin of its column.</summary>
public sealed record TextLine(double Indent, string Text);
