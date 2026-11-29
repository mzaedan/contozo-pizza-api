using System.Xml.Linq;
using System.Xml.XPath;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace ContosoRecipes.OpenApi;

/// <summary>
/// Menyambungkan XML documentation comments (///) ke dokumen OpenAPI,
/// supaya summary, remarks, tag dan deskripsi response muncul di Swagger.
/// </summary>
public class XmlCommentsOperationTransformer : IOpenApiOperationTransformer
{
    private readonly XDocument? _document;

    public XmlCommentsOperationTransformer(string xmlFilePath)
    {
        if (File.Exists(xmlFilePath))
        {
            _document = XDocument.Load(xmlFilePath);
        }
    }

    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (_document is null)
        {
            return Task.CompletedTask;
        }

        var members = _document.XPathSelectElements("/doc/members/member")
            .ToDictionary(m => (string?)m.Attribute("name") ?? string.Empty);

        // Method + parameter type list, sama persis dengan format XML doc,
        // misal: M:ContosoRecipes.Controllers.RecipesController.GetRecipe(System.String,System.Threading.CancellationToken)
        var methodName = context.Description.ActionDescriptor is Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor action
            ? GetMemberName(action)
            : null;

        if (methodName is null || !members.TryGetValue(methodName, out var member))
        {
            return Task.CompletedTask;
        }

        var summary = Normalize(member.Element("summary")?.Value);
        if (!string.IsNullOrEmpty(summary))
        {
            operation.Summary = summary;
        }

        // <remarks> dipakai sebagai description supaya detail panjang tidak
        // memenuhi kolom summary di Swagger.
        var description = Normalize(member.Element("remarks")?.Value);
        if (!string.IsNullOrEmpty(description))
        {
            operation.Description = description;
        }

        // <tags> dirender sebagai tag OpenAPI. Saat ini hanya ada controller
        // resep, jadi tag-nya pun satu: "Recipes".
        ApplyTags(operation, member);

        foreach (var response in member.Elements("response"))
        {
            var code = (string?)response.Attribute("code");
            var responseDescription = Normalize(response.Value);

            if (code is null || string.IsNullOrEmpty(responseDescription))
            {
                continue;
            }

            // Bila endpoint tidak mendeklarasikan ProducesResponseType untuk kode
            // ini, entri response belum ada. Buat sendiri, jangan diamkan, supaya
            // dokumentasi di XML tidak hilang.
            if (operation.Responses is null)
            {
                operation.Responses = new OpenApiResponses();
            }

            if (operation.Responses.TryGetValue(code, out var openApiResponse) && openApiResponse is not null)
            {
                openApiResponse.Description = responseDescription;
            }
            else
            {
                operation.Responses[code] = new OpenApiResponse { Description = responseDescription };
            }
        }

        // Deskripsi untuk parameter (dari <param>)
        foreach (var param in member.Elements("param"))
        {
            var name = (string?)param.Attribute("name");
            var paramDescription = Normalize(param.Value);

            if (name is null || string.IsNullOrEmpty(paramDescription))
            {
                continue;
            }

            var match = operation.Parameters?
                .FirstOrDefault(p => p.Name == name);

            if (match is not null && string.IsNullOrEmpty(match.Description))
            {
                match.Description = paramDescription;
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Memberi tag OpenAPI pada operation. Sumber utamanya elemen &lt;tags&gt;,
    /// dengan fallback baris "Tags: a, b" di dalam &lt;remarks&gt;.
    /// </summary>
    private static void ApplyTags(OpenApiOperation operation, XElement member)
    {
        if (operation.Tags is not null && operation.Tags.Count > 0)
        {
            return;
        }

        var tags = member.Element("tags")?.Elements("tag")
            .Select(t => Normalize(t.Value))
            .Where(t => !string.IsNullOrEmpty(t))
            .Select(t => t!)
            .ToList();

        // Fallback: <remarks>Tags: a, b</remarks> agar tetap kompatibel dengan
        // gaya dokumentasi yang umum dipakai.
        if (tags is null || tags.Count == 0)
        {
            var remarks = member.Element("remarks")?.Value ?? string.Empty;
            var line = remarks.Split('\n')
                .Select(l => l.Trim())
                .FirstOrDefault(l => l.StartsWith("Tags:", StringComparison.OrdinalIgnoreCase));

            if (line is not null)
            {
                tags = line["Tags:".Length..]
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(t => t.Length > 0)
                    .ToList();
            }
        }

        if (tags is null || tags.Count == 0)
        {
            return;
        }

        operation.Tags = new HashSet<OpenApiTagReference>(
            tags.Select(t => new OpenApiTagReference(t)).ToList());
    }

    // Membuang indentasi XML doc (spasi di awal/akhir setiap baris) dan
    // merapikan baris kosong berlebih.
    private static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var lines = value
            .Split('\n')
            .Select(l => l.Trim())
            .Where(l => l.Length > 0);

        return string.Join("\n", lines);
    }

    private static string GetMemberName(Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor action)
    {
        var method = action.MethodInfo;
        var parameters = string.Join(",", method.GetParameters().Select(p => p.ParameterType.FullName));
        var typeName = method.DeclaringType?.FullName ?? string.Empty;

        return $"M:{typeName}.{method.Name}({parameters})";
    }
}
