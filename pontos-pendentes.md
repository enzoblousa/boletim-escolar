# Pontos pendentes: Entrega A3 (10/12)

Checklist do que falta neste repositório para atender a **Avaliação A3 — Projeto Fase 3: Pipeline Completo, DevSecOps e Observabilidade**, conforme [`enunciado-A3.md`](enunciado-A3.md).

> Levantamento feito em 01/12/2026 sobre o estado atual do repositório (fim da A2).
>
> A pasta `Documentation/` da A2 foi removida no commit `3f309f6`. Os arquivos antigos continuam no histórico e podem ser consultados com `git show 3f309f6^:Documentation/<arquivo>.md`.

## Resumo

| # | Entrega exigida | Situação | Base já existente |
|---|---|---|---|
| 1 | Pipeline DevSecOps (SAST + scan de dependências + scan de contêineres) | ❌ Pendente | CI/CD da A2 (lint, testes, build, deploy) |
| 2 | Stack de observabilidade (logs, métricas, Grafana) | ❌ Pendente | Endpoint `/health`, docker compose |
| 3 | Documentação técnica (README da A3) | 🟡 Parcial | README da A2 |
| 4 | Apresentação e live demo | ❌ Pendente | Pipeline Commit → Deploy já funciona |

---

## 1. Pipeline DevSecOps completo

Hoje o `ci-cd.yml` só faz `dotnet format`, testes, build, e2e e deploy. Não há nenhuma etapa de segurança.

- [ ] **SAST (segurança estática):** adicionar SonarQube/SonarCloud **ou** CodeQL/Trivy (config) ao CI.
  - [ ] Escolher a ferramenta e justificar no README.
  - [ ] Criar o projeto/token (se SonarCloud) e guardar como secret do GitHub.
  - [ ] Rodar a análise a cada push/PR para `main`.
- [ ] **Scan de dependências:** verificar pacotes NuGet vulneráveis.
  - [ ] `dotnet list package --vulnerable --include-transitive` ou Trivy `fs`, no CI.
  - [ ] (Opcional) habilitar Dependabot (`.github/dependabot.yml`).
- [ ] **Scan de contêineres:** Trivy (ou similar) na imagem Docker construída.
  - [ ] Rodar depois do `docker build` e **antes** do push para o GHCR.
- [ ] **Quality gate:** definir o critério de falha (ex.: falhar com vulnerabilidade `HIGH`/`CRITICAL`) para o pipeline barrar o build.
- [ ] Publicar os relatórios de segurança como artifact (ex.: SARIF na aba *Security* do GitHub ou arquivo no `evidencias-pipeline`).
- [ ] Ajustar a ordem do pipeline para: **Testes/SAST → Build → scan da imagem → Push → Deploy**.
- [ ] Documentar as novas etapas do pipeline no README (o antigo `CI-CD.md` pode servir de base).

## 2. Stack de observabilidade e telemetria

Hoje a aplicação só expõe `/health` e `/version`. Não há métricas, logs estruturados, Prometheus nem Grafana.

### Instrumentação da aplicação
- [ ] **Métricas:** expor `/metrics` no formato Prometheus (ex.: `prometheus-net.AspNetCore` ou OpenTelemetry).
  - [ ] Latência das requisições (histograma de duração).
  - [ ] Taxa de erros (respostas 4xx/5xx).
  - [ ] Tráfego (requisições por segundo/endpoint).
  - [ ] Consumo de recursos (CPU/memória do processo .NET, ex.: métricas de runtime).
- [ ] **Logs:** logs estruturados (ex.: Serilog em JSON) com nível, rota, status e tempo de resposta.
- [ ] Testes cobrindo o novo endpoint de métricas (o CI exige testes verdes).

### Infraestrutura (docker-compose)
- [ ] Serviço **Prometheus** com `prometheus.yml` apontando para a API.
- [ ] Serviço **Grafana** com datasource Prometheus provisionado (sem configuração manual).
- [ ] Coleta de **logs**: Loki + Promtail (ou equivalente) e datasource no Grafana.
- [ ] (Opcional) cAdvisor/node-exporter para consumo de recursos dos contêineres.
- [ ] Volumes e credenciais do Grafana via variáveis de ambiente (`.env.example`), sem senha no código.

### Dashboard no Grafana
- [ ] Dashboard versionado em JSON (ex.: `observabilidade/grafana/dashboards/`) e provisionado automaticamente.
- [ ] Painel de **latência** (média e percentis p95/p99).
- [ ] Painel de **taxa de erros**.
- [ ] Painel de **tráfego** (requisições por segundo).
- [ ] Painel de **consumo de recursos** (CPU e memória).
- [ ] Painel/consulta de **logs** (se usar Loki).
- [ ] Validar que o dashboard mostra dados reais ao gerar tráfego (ex.: script de carga simples).

## 3. Documentação técnica completa

O `README.md` atual descreve a A2. Precisa ser atualizado para a A3.

- [ ] **Arquitetura da solução:** diagrama e descrição (API, PostgreSQL, Prometheus, Grafana, Loki, registry, ambientes).
- [ ] **Diagrama do pipeline:** Commit → Testes/SAST → Build → scan → Push → Deploy → Observabilidade (ex.: Mermaid no README; o link do Excalidraw da A2 está no antigo `LINK-EXCALIDRAW.md`).
- [ ] **Instruções de execução local:** subir API + banco + stack de observabilidade com `docker compose`, e as URLs (API, Prometheus, Grafana).
- [ ] **Relatório simplificado de análise de riscos / post-mortem:**
  - [ ] Riscos identificados (segurança, disponibilidade, dados, segredos) com probabilidade/impacto e mitigação.
  - [ ] Post-mortem de um incidente (pode reaproveitar a falha simulada da `v1.1.0`, descrita no antigo `VERSIONAMENTO-E-ROLLBACK.md`, ou um incidente novo visto no dashboard): linha do tempo, causa raiz, correção, lições aprendidas.
- [ ] Atualizar as seções "Tecnologias" e "Pipeline CI/CD" do README com SAST, scans e observabilidade.
- [ ] Documentar no README as tecnologias (o antigo `TECNOLOGIAS.md` pode servir de base) e a stack de observabilidade (componentes, métricas expostas, como acessar o dashboard).
- [ ] Remover ou substituir os links do README que apontam para `Documentation/` (linhas 17, 41, 51, 54, 73, 76 e 90), que estão quebrados desde o commit `3f309f6`.
- [ ] Criar `RESUMO-IMPLEMENTACAO-A3.MD`, como foi feito na A2 (opcional).

## 4. Apresentação e demonstração ao vivo

- [ ] Preparar os **slides** da apresentação final.
- [ ] Roteiro da **live demo**: alteração de código → commit/push → Testes/SAST → Build/Deploy → dados aparecendo no dashboard do Grafana.
  - [ ] Definir qual alteração será feita (algo visível nas métricas, ex.: novo endpoint ou erro proposital).
  - [ ] Medir o tempo total do pipeline e garantir que cabe na apresentação (hoje a aprovação manual de `producao` e o job `release` alongam o ciclo).
  - [ ] Decidir onde o deploy da demo roda e como mostrar o dashboard ao vivo (hoje o deploy é simulado no runner do Actions; o Grafana precisa estar acessível na máquina da demo).
- [ ] **Ensaio** completo antes de 10/12, com plano B (vídeo/prints) caso a internet ou o runner falhem.
- [ ] Dividir a fala entre os integrantes da equipe.

---

## Ordem sugerida

1. Instrumentar a API (`/metrics`, logs) e subir Prometheus + Grafana no compose.
2. Montar o dashboard e validar com tráfego real.
3. Adicionar SAST, scan de dependências e scan da imagem ao pipeline.
4. Escrever README (arquitetura, pipeline, execução local, riscos/post-mortem).
5. Montar slides, roteiro e ensaiar a live demo.
