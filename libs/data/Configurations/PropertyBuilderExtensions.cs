using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Passway.Data.Configurations;

internal static class PropertyBuilderExtensions
{
    private const int PointsPrecision = 6;

    private const int PointsScale = 2;

    public static PropertyBuilder<T> HasPointsPrecision<T>(this PropertyBuilder<T> property) =>
        property.HasPrecision(PointsPrecision, PointsScale);
}
