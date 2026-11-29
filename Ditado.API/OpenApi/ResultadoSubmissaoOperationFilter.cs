using Ditado.API.Controllers;
using Ditado.Aplicacao.DTOs;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Ditado.API.OpenApi;

internal sealed class ResultadoSubmissaoOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.MethodInfo.DeclaringType != typeof(DitadosController) ||
            context.MethodInfo.Name != nameof(DitadosController.SubmeterResposta))
            return;

        var aluno = context.SchemaGenerator.GenerateSchema(typeof(ResultadoAlunoResponse), context.SchemaRepository);
        var detalhado = context.SchemaGenerator.GenerateSchema(typeof(ResultadoDitadoResponse), context.SchemaRepository);
        foreach (var tipo in operation.Responses["200"].Content.Values)
            tipo.Schema = new OpenApiSchema { AnyOf = [aluno, detalhado] };
    }
}
