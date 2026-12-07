using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace KlinikM.Infrastructure;

/// <summary>
/// Türkçe işletim sistemi kültüründe (tr-TR) HTML5 number input'larının nokta (.) ile gönderdiği
/// ondalıklı sayıların (örn. 4.2 kg, 450.50 TL) yanı sıra virgül (,) girişlerini de hatasız ayrıştırır.
/// </summary>
public sealed class FlexibleNumberModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var underlyingType = Nullable.GetUnderlyingType(context.Metadata.ModelType) ?? context.Metadata.ModelType;
        if (underlyingType == typeof(decimal) || underlyingType == typeof(double))
        {
            return new FlexibleNumberModelBinder(underlyingType, context.Metadata.IsReferenceOrNullableType);
        }

        return null;
    }
}

internal sealed class FlexibleNumberModelBinder : IModelBinder
{
    private readonly Type _targetType;
    private readonly bool _isNullable;

    public FlexibleNumberModelBinder(Type targetType, bool isNullable)
    {
        _targetType = targetType;
        _isNullable = isNullable;
    }

    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var valueProviderResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (valueProviderResult == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueProviderResult);
        var rawValue = valueProviderResult.FirstValue?.Trim();

        if (string.IsNullOrEmpty(rawValue))
        {
            if (_isNullable)
            {
                bindingContext.Result = ModelBindingResult.Success(null);
            }
            return Task.CompletedTask;
        }

        // Hem nokta (4.2) hem virgül (4,2) ondalık ayırıcılarını tek biçime dönüştür.
        var normalized = rawValue.Replace(',', '.');

        if (_targetType == typeof(decimal) &&
            decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var decValue))
        {
            bindingContext.Result = ModelBindingResult.Success(decValue);
            return Task.CompletedTask;
        }

        if (_targetType == typeof(double) &&
            double.TryParse(normalized, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var dblValue))
        {
            bindingContext.Result = ModelBindingResult.Success(dblValue);
            return Task.CompletedTask;
        }

        bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, "Geçerli bir sayısal değer giriniz.");
        return Task.CompletedTask;
    }
}
