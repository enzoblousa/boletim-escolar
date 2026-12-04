# Pontos pendentes: Entrega A3 (10/12)

Checklist do que falta neste repositório para atender a **Avaliação A3 — Projeto Fase 3: Pipeline Completo, DevSecOps e Observabilidade**, conforme [`enunciado-A3.md`](enunciado-A3.md).

> Levantamento feito em 01/12/2026 sobre o estado atual do repositório (fim da A2).
>
> **Atualizado em 04/12/2026:** os itens 1, 2 e 3 foram entregues no [PR #10](https://github.com/enzoblousa/boletim-escolar/pull/10), na release [`v1.2.0`](https://github.com/enzoblousa/boletim-escolar/releases/tag/v1.2.0) e no README da A3. O que falta está no item 4.
>
> A pasta `Documentation/` da A2 foi removida no commit `3f309f6`. Os arquivos antigos continuam no histórico e podem ser consultados com `git show 3f309f6^:Documentation/<arquivo>.md`.

## Resumo

| # | Entrega exigida | Situação | Base já existente |
|---|---|---|---|
| 1 | Pipeline DevSecOps (SAST + scan de dependências + scan de contêineres) | ✅ Feito | CodeQL, NuGet `--vulnerable`, Trivy (fs + imagem), quality gate HIGH/CRITICAL, SARIF, Dependabot |
| 2 | Stack de observabilidade (logs, métricas, Grafana) | ✅ Feito | prometheus-net + Serilog, Prometheus, Loki, Alloy, Grafana com dashboard provisionado |
| 3 | Documentação técnica (README da A3) | ✅ Feito | README com arquitetura, pipeline, execução local, riscos e 2 post-mortems |
| 4 | Apresentação e live demo | 🟡 Parcial | Fluxo completo validado na `v1.2.0`; gravações de plano B feitas; faltam slides, roteiro e ensaio |

---

## 1. Pipeline DevSecOps completo

Hoje o `ci-cd.yml` só faz `dotnet format`, testes, build, e2e e deploy. Não há nenhuma etapa de segurança.

- [x] **SAST (segurança estática):** adicionar SonarQube/SonarCloud **ou** CodeQL/Trivy (config) ao CI. ✅ CodeQL (`security-extended`) no job `sast-codeql`
  - [x] Escolher a ferramenta e justificar no README. ✅ seção "Por que essas ferramentas?"
  - [x] Criar o projeto/token (se SonarCloud) e guardar como secret do GitHub. ✅ não se aplica: o CodeQL não precisa de token
  - [x] Rodar a análise a cada push/PR para `main`.
- [x] **Scan de dependências:** verificar pacotes NuGet vulneráveis.
  - [x] `dotnet list package --vulnerable --include-transitive` ou Trivy `fs`, no CI. ✅ os dois, no job `scan-dependencias`
  - [x] (Opcional) habilitar Dependabot (`.github/dependabot.yml`). ✅ ignora saltos major
- [x] **Scan de contêineres:** Trivy (ou similar) na imagem Docker construída.
  - [x] Rodar depois do `docker build` e **antes** do push para o GHCR.
- [x] **Quality gate:** definir o critério de falha (ex.: falhar com vulnerabilidade `HIGH`/`CRITICAL`) para o pipeline barrar o build. ✅ já barrou 7 CVEs HIGH reais (run #24)
- [x] Publicar os relatórios de segurança como artifact (ex.: SARIF na aba *Security* do GitHub ou arquivo no `evidencias-pipeline`). ✅ SARIF na aba Security + artifact `relatorios-seguranca-dependencias`
- [x] Ajustar a ordem do pipeline para: **Testes/SAST → Build → scan da imagem → Push → Deploy**. ✅ `publish` depende dos 3 jobs de CI
- [x] Documentar as novas etapas do pipeline no README (o antigo `CI-CD.md` pode servir de base).

## 2. Stack de observabilidade e telemetria

Hoje a aplicação só expõe `/health` e `/version`. Não há métricas, logs estruturados, Prometheus nem Grafana.

### Instrumentação da aplicação
- [x] **Métricas:** expor `/metrics` no formato Prometheus (ex.: `prometheus-net.AspNetCore` ou OpenTelemetry). ✅ `prometheus-net.AspNetCore`
  - [x] Latência das requisições (histograma de duração).
  - [x] Taxa de erros (respostas 4xx/5xx).
  - [x] Tráfego (requisições por segundo/endpoint).
  - [x] Consumo de recursos (CPU/memória do processo .NET, ex.: métricas de runtime).
- [x] **Logs:** logs estruturados (ex.: Serilog em JSON) com nível, rota, status e tempo de resposta.
- [x] Testes cobrindo o novo endpoint de métricas (o CI exige testes verdes). ✅ 2 testes novos, 11 no total

### Infraestrutura (docker-compose)
- [x] Serviço **Prometheus** com `prometheus.yml` apontando para a API.
- [x] Serviço **Grafana** com datasource Prometheus provisionado (sem configuração manual).
- [x] Coleta de **logs**: Loki + Promtail (ou equivalente) e datasource no Grafana. ✅ Loki + Grafana Alloy, porque o Promtail foi descontinuado
- [ ] (Opcional) cAdvisor/node-exporter para consumo de recursos dos contêineres. ➖ Não feito: CPU e memória vêm das métricas do processo .NET, o que atende o enunciado.
- [x] Volumes e credenciais do Grafana via variáveis de ambiente (`.env.example`), sem senha no código.

### Dashboard no Grafana
- [x] Dashboard versionado em JSON (ex.: `observabilidade/grafana/dashboards/`) e provisionado automaticamente.
- [x] Painel de **latência** (média e percentis p95/p99).
- [x] Painel de **taxa de erros**.
- [x] Painel de **tráfego** (requisições por segundo).
- [x] Painel de **consumo de recursos** (CPU e memória).
- [x] Painel/consulta de **logs** (se usar Loki).
- [x] Validar que o dashboard mostra dados reais ao gerar tráfego (ex.: script de carga simples). ✅ `scripts/gerar-trafego.sh`

## 3. Documentação técnica completa

O `README.md` atual descreve a A2. Precisa ser atualizado para a A3.

- [x] **Arquitetura da solução:** diagrama e descrição (API, PostgreSQL, Prometheus, Grafana, Loki, registry, ambientes). ✅ Mermaid no README
- [x] **Diagrama do pipeline:** Commit → Testes/SAST → Build → scan → Push → Deploy → Observabilidade (ex.: Mermaid no README; o link do Excalidraw da A2 está no antigo `LINK-EXCALIDRAW.md`). ✅ Mermaid no README
- [x] **Instruções de execução local:** subir API + banco + stack de observabilidade com `docker compose`, e as URLs (API, Prometheus, Grafana).
- [x] **Relatório simplificado de análise de riscos / post-mortem:**
  - [x] Riscos identificados (segurança, disponibilidade, dados, segredos) com probabilidade/impacto e mitigação. ✅ 9 riscos
  - [x] Post-mortem de um incidente (pode reaproveitar a falha simulada da `v1.1.0`, descrita no antigo `VERSIONAMENTO-E-ROLLBACK.md`, ou um incidente novo visto no dashboard): linha do tempo, causa raiz, correção, lições aprendidas. ✅ 2 post-mortems: CVEs barradas pelo gate e falha da `v1.1.0`
- [x] Atualizar as seções "Tecnologias" e "Pipeline CI/CD" do README com SAST, scans e observabilidade.
- [x] Documentar no README as tecnologias (o antigo `TECNOLOGIAS.md` pode servir de base) e a stack de observabilidade (componentes, métricas expostas, como acessar o dashboard).
- [x] Remover ou substituir os links do README que apontam para `Documentation/` (linhas 17, 41, 51, 54, 73, 76 e 90), que estão quebrados desde o commit `3f309f6`.
- [ ] Criar `RESUMO-IMPLEMENTACAO-A3.MD`, como foi feito na A2 (opcional). ➖ Não feito: o README já cobre o conteúdo.

## 4. Apresentação e demonstração ao vivo

- [ ] Preparar os **slides** da apresentação final.
- [ ] Roteiro da **live demo**: alteração de código → commit/push → Testes/SAST → Build/Deploy → dados aparecendo no dashboard do Grafana.
  - [ ] Definir qual alteração será feita (algo visível nas métricas, ex.: novo endpoint ou erro proposital).
  - [x] Medir o tempo total do pipeline e garantir que cabe na apresentação (hoje a aprovação manual de `producao` e o job `release` alongam o ciclo). ✅ na `v1.2.0`, a CI (SAST + scans + build/test) levou ~2min15s; a tag até homologação, ~4min; produção + release, ~1min depois da aprovação
  - [ ] Decidir onde o deploy da demo roda e como mostrar o dashboard ao vivo (hoje o deploy é simulado no runner do Actions; o Grafana precisa estar acessível na máquina da demo).
- [ ] **Ensaio** completo antes de 10/12, com plano B (vídeo/prints) caso a internet ou o runner falhem. ⏳ Plano B gravado em 04/12: vídeo OBS do pipeline (gate barrando CVEs → correção → verde → Grafana), vídeo do merge/tag/deploy da `v1.2.0` até o gate de produção e GIF do dashboard. Falta o ensaio.
- [ ] Dividir a fala entre os integrantes da equipe.

---

## Ordem sugerida

1. Instrumentar a API (`/metrics`, logs) e subir Prometheus + Grafana no compose.
2. Montar o dashboard e validar com tráfego real.
3. Adicionar SAST, scan de dependências e scan da imagem ao pipeline.
4. Escrever README (arquitetura, pipeline, execução local, riscos/post-mortem).
5. Montar slides, roteiro e ensaiar a live demo.
