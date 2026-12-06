using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Reflection;

namespace DMS.API.StartupSetup.Swagger
{
    /// <summary>
    /// Swashbuckle doesn't mark optional multipart fields (Guid?, string?) as nullable, so the NSwag client
    /// throws when they are left empty. This marks them, and the client then just leaves them out.
    /// </summary>
    public class NullableFormFieldsOperationFilter : IOperationFilter
    {
        private static readonly NullabilityInfoContext NullabilityContext = new();

        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (operation.RequestBody?.Content.TryGetValue("multipart/form-data", out var content) != true)
                return;

            var properties = content!.Schema?.Properties;
            if (properties == null)
                return;

            foreach (var parameter in context.ApiDescription.ParameterDescriptions)
            {
                if (parameter.Source != BindingSource.Form
                    || !properties.TryGetValue(parameter.Name, out var schema)
                    || !IsNullable(parameter.ModelMetadata?.ContainerType, parameter.ModelMetadata?.PropertyName))
                    continue;

                schema.Nullable = true;
            }
        }

        private static bool IsNullable(Type? containerType, string? propertyName)
        {
            var property = propertyName == null ? null : containerType?.GetProperty(propertyName);
            if (property == null)
                return false;

            return Nullable.GetUnderlyingType(property.PropertyType) != null
                || NullabilityContext.Create(property).WriteState == NullabilityState.Nullable;
        }
    }
}
