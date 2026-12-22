using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace Passway.Api.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
internal sealed class NoNullItemsAttribute() : ValidationAttribute("The field {0} must not have null items.")
{
    public override bool IsValid(object? value) =>
        value is not IEnumerable items || items.Cast<object?>().All(item => item is not null);
}
