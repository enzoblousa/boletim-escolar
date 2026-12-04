using Prometheus;

namespace MediaEscolar.Api.Observabilidade;

// Métricas de negócio e de versão expostas em /metrics, além das métricas HTTP e de runtime que o prometheus-net já coleta
public static class Metricas
{
    // Sempre 1; o label "versao" diz qual release está no ar (usado no dashboard para ver o deploy acontecer)
    public static readonly Gauge Info = Prometheus.Metrics.CreateGauge(
        "media_escolar_info", "Versão da API em execução (valor sempre 1)", "versao");

    public static readonly Counter AlunosCadastrados = Prometheus.Metrics.CreateCounter(
        "media_escolar_alunos_cadastrados_total", "Total de alunos cadastrados");

    public static readonly Counter NotasRegistradas = Prometheus.Metrics.CreateCounter(
        "media_escolar_notas_registradas_total", "Total de notas registradas, por situação resultante", "situacao");

    public static readonly Counter NotasInvalidas = Prometheus.Metrics.CreateCounter(
        "media_escolar_notas_invalidas_total", "Total de tentativas de registrar notas fora do intervalo 0-10");
}
