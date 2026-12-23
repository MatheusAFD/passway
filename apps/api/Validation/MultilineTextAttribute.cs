using System.ComponentModel.DataAnnotations;

namespace Passway.Api.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
internal sealed class MultilineTextAttribute() : RegularExpressionAttribute(@"^[\P{Cc}\t\r\n]*$");
