using System.ComponentModel.DataAnnotations;

namespace Passway.Api.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
internal sealed class NoControlCharactersAttribute() : RegularExpressionAttribute(@"^\P{Cc}*$");
