using System.Reflection;
using MediaEscolar.Api.Data;
using MediaEscolar.Api.Models;
using MediaEscolar.Api.Observabilidade;
using Microsoft.EntityFrameworkCore;
using Prometheus;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Json;

var builder = WebApplication.CreateBuilder(args);

// Logs estruturados em JSON no stdout: o Grafana Alloy lê os logs do container e envia para o Loki
builder.Host.UseSerilog((context, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("app", "media-escolar-api")
    .WriteTo.Console(new JsonFormatter(renderMessage: true)));

// Connection string vem da configuração (variável de ambiente ConnectionStrings__Default), nunca fixa no código
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

var app = builder.Build();

// Cria o schema no banco na inicialização, caso ainda não exista
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
}

// Versão semântica da aplicação, injetada no build da imagem (ARG VERSION do Dockerfile)
var versao = typeof(Program).Assembly
    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "desconhecida";

Metricas.Info.WithLabels(versao).Set(1);

// Um log por requisição (método, rota, status, tempo); /metrics e /health ficam em Debug para não poluir (o Prometheus consulta a cada 5s)
app.UseSerilogRequestLogging(options =>
{
    options.GetLevel = (http, _, ex) =>
        ex is not null || http.Response.StatusCode >= 500 ? LogEventLevel.Error
        : http.Request.Path.StartsWithSegments("/metrics") || http.Request.Path.StartsWithSegments("/health") ? LogEventLevel.Debug
        : LogEventLevel.Information;
    options.EnrichDiagnosticContext = (diagnostico, http) =>
        diagnostico.Set("Rota", (http.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? http.Request.Path.Value);
});

// Métricas HTTP (histograma de latência por rota/método/status = latência, tráfego e taxa de erros)
app.UseRouting();
app.UseHttpMetrics();

app.MapHealthChecks("/health");
app.MapMetrics("/metrics");

app.MapGet("/version", () => Results.Ok(new { versao }));

app.MapPost("/alunos", async (CadastrarAlunoRequest request, AppDbContext db) =>
{
    var aluno = new Aluno { Nome = request.Nome };
    db.Alunos.Add(aluno);
    await db.SaveChangesAsync();
    Metricas.AlunosCadastrados.Inc();
    return Results.Created($"/alunos/{aluno.Id}", aluno);
});

app.MapPost("/alunos/{id:int}/notas", async (int id, RegistrarNotasRequest request, AppDbContext db) =>
{
    var aluno = await db.Alunos.FindAsync(id);
    if (aluno is null)
    {
        return Results.NotFound();
    }

    try
    {
        Calculadora.ValidarNota(request.Nota1);
        Calculadora.ValidarNota(request.Nota2);
    }
    catch (ArgumentOutOfRangeException ex)
    {
        Metricas.NotasInvalidas.Inc();
        return Results.BadRequest(new { erro = ex.Message });
    }

    aluno.Nota1 = request.Nota1;
    aluno.Nota2 = request.Nota2;
    await db.SaveChangesAsync();
    var situacaoAluno = Calculadora.CalcularSituacao(Calculadora.CalcularMedia(request.Nota1, request.Nota2));
    Metricas.NotasRegistradas.WithLabels(situacaoAluno).Inc();
    return Results.Ok(aluno);
});

app.MapGet("/alunos/{id:int}", async (int id, AppDbContext db) =>
{
    var aluno = await db.Alunos.FindAsync(id);
    if (aluno is null)
    {
        return Results.NotFound();
    }

    if (aluno.Nota1 is null || aluno.Nota2 is null)
    {
        return Results.Ok(new AlunoResponse(aluno.Id, aluno.Nome, aluno.Nota1, aluno.Nota2, null, null));
    }

    var media = Calculadora.CalcularMedia(aluno.Nota1.Value, aluno.Nota2.Value);
    var situacao = Calculadora.CalcularSituacao(media);
    return Results.Ok(new AlunoResponse(aluno.Id, aluno.Nome, aluno.Nota1, aluno.Nota2, media, situacao));
});

app.MapGet("/alunos", async (AppDbContext db) => await db.Alunos.OrderBy(a => a.Id).ToListAsync());

app.Run();

public record CadastrarAlunoRequest(string Nome);
public record RegistrarNotasRequest(double Nota1, double Nota2);
public record AlunoResponse(int Id, string Nome, double? Nota1, double? Nota2, double? Media, string? Situacao);

public partial class Program;
