# API de Média Escolar

![CI-CD](https://github.com/enzoblousa/boletim-escolar/actions/workflows/ci-cd.yml/badge.svg)

## Descrição
API para cadastrar alunos, registrar duas notas e calcular automaticamente a média e a situação (Aprovado/Reprovado). O projeto é da disciplina Testes e Qualidade de Software e foi evoluindo em fases:

- **A2:** Docker, testes automatizados, Infraestrutura como Código e esteira de CI/CD com versionamento semântico e rollback.
- **A3 (este estágio, versão `v1.2.0`):** pipeline **DevSecOps** (SAST, scan de dependências e scan de contêineres com quality gate) e stack de **observabilidade** (métricas, logs e dashboard no Grafana).

## Sumário
- [Arquitetura da solução](#arquitetura-da-solução)
- [Tecnologias utilizadas](#tecnologias-utilizadas)
- [Funcionalidades](#funcionalidades)
- [Como executar localmente](#como-executar-localmente)
- [Pipeline CI/CD + DevSecOps](#pipeline-cicd--devsecops)
- [Observabilidade e telemetria](#observabilidade-e-telemetria)
- [Testes](#testes)
- [Segredos e configuração](#segredos-e-configuração)
- [Versionamento e rollback](#versionamento-e-rollback)
- [Análise de riscos](#análise-de-riscos)
- [Post-mortems](#post-mortems)
- [Evidências](#evidências)
- [Conclusão](#conclusão)

## Arquitetura da solução

```mermaid
flowchart LR
    U([Cliente HTTP]) -->|REST :8080| API

    subgraph app [Aplicação - docker-compose.yml]
        API[MediaEscolar.Api<br/>.NET 8 Minimal API<br/>Serilog + prometheus-net]
        DB[(PostgreSQL 16)]
        API -->|EF Core / Npgsql| DB
    end

    subgraph obs [Observabilidade - docker-compose.observabilidade.yml]
        PROM[Prometheus]
        ALLOY[Grafana Alloy]
        LOKI[Loki]
        GRAF[Grafana<br/>dashboard provisionado]
    end

    PROM -->|scrape /metrics a cada 5s| API
    ALLOY -->|lê stdout dos containers<br/>via docker.sock| API
    ALLOY -->|push de logs| LOKI
    GRAF -->|PromQL| PROM
    GRAF -->|LogQL| LOKI

    subgraph gh [GitHub]
        ACT[GitHub Actions<br/>CI/CD + DevSecOps]
        GHCR[(GHCR<br/>imagens versionadas)]
        SEC[Aba Security<br/>SARIF]
        ENV[Environments<br/>homologacao / producao]
    end

    ACT -->|push da imagem aprovada| GHCR
    ACT -->|CodeQL + Trivy| SEC
    ACT -->|deploy + smoke test| ENV
    GHCR -.->|docker pull| ENV
```

| Componente | Papel |
|---|---|
| **MediaEscolar.Api** | API REST (.NET 8). Expõe `/metrics` no formato Prometheus e escreve logs estruturados em JSON no stdout. Roda como usuário não-root, com healthcheck. |
| **PostgreSQL 16** | Persistência dos alunos e notas, em volume Docker. |
| **Prometheus** | Coleta as métricas da API a cada 5s, com retenção de 7 dias. |
| **Grafana Alloy** | Descobre os containers do projeto pelo `docker.sock`, lê os logs e envia ao Loki com os labels `servico` e `container`. Substitui o Promtail, que foi descontinuado. |
| **Loki** | Armazena e indexa os logs. |
| **Grafana** | Datasources e dashboard provisionados como código, sem configuração manual. |
| **GitHub Actions / GHCR / Environments** | Esteira de CI/CD com gates de segurança, registry de imagens e ambientes de deploy (homologação e produção com aprovação manual). |

## Tecnologias utilizadas
- **Linguagem:** C# / .NET 8.
- **Framework:** ASP.NET Core Minimal API e Health Checks.
- **Persistência:** PostgreSQL 16 e Entity Framework Core 8 (Npgsql).
- **Testes:** xUnit, coverlet (cobertura), `Microsoft.AspNetCore.Mvc.Testing` e EF Core InMemory.
- **Docker:** Dockerfile multi-stage, com `sdk:8.0` no build e `aspnet:8.0-alpine` no runtime. A imagem roda com usuário não-root, tem healthcheck e aplica `apk upgrade` para receber os patches de segurança.
- **Orquestração:** Docker Compose. A aplicação fica num arquivo e a observabilidade em outro.
- **CI/CD:** GitHub Actions, GitHub Container Registry (GHCR), GitHub Environments/Secrets e GitHub Releases.
- **DevSecOps:**
  - **CodeQL (SAST):** análise estática do código C#.
  - **`dotnet list package --vulnerable`:** verifica as dependências NuGet.
  - **Trivy 0.77.0:** varre o repositório (vulnerabilidades, segredos e IaC) e a imagem Docker.
  - **Dependabot:** atualizações semanais automáticas.
- **Observabilidade:**
  - **Métricas:** `prometheus-net.AspNetCore` e Prometheus v3.
  - **Logs:** Serilog (JSON), Grafana Alloy e Loki.
  - **Dashboards:** Grafana.

## Funcionalidades
- Cadastrar aluno (`POST /alunos`).
- Registrar duas notas de um aluno, validadas entre 0 e 10 (`POST /alunos/{id}/notas`).
- Consultar aluno com média e situação calculadas (`GET /alunos/{id}`).
- Listar todos os alunos cadastrados (`GET /alunos`).
- Health check com verificação do banco (`GET /health`).
- Versão semântica em execução (`GET /version`).
- Métricas no formato Prometheus (`GET /metrics`).

## Como executar localmente

Pré-requisitos: Docker Desktop (ou Docker Engine + Compose v2) e Git. O SDK do .NET 8 só é necessário para rodar os testes fora do Docker.

```bash
git clone https://github.com/enzoblousa/boletim-escolar.git
cd boletim-escolar

cp .env.example .env          # preencha POSTGRES_PASSWORD e GRAFANA_ADMIN_PASSWORD (o .env não vai para o git)
docker compose up -d --build  # sobe API + PostgreSQL + Prometheus + Loki + Alloy + Grafana
docker compose ps             # todos os serviços "Up"; api e db "healthy"

./scripts/gerar-trafego.sh http://localhost:8080 120   # gera 2 min de tráfego (inclui erros 400/404 propositais)
```

O `.env.example` já define `COMPOSE_FILE=docker-compose.yml:docker-compose.observabilidade.yml`. Por isso o `docker compose` sobe as duas partes juntas. Para subir só a aplicação, sem observabilidade (é o que o pipeline faz):

```bash
docker compose -f docker-compose.yml up -d --build
```

Para subir uma versão já publicada no registry, sem build:

```bash
APP_VERSION=1.2.0 docker compose up -d --no-build
```

| Serviço | URL | Observação |
|---|---|---|
| API | http://localhost:8080/alunos | |
| Health / versão | http://localhost:8080/health · http://localhost:8080/version | |
| Métricas | http://localhost:8080/metrics | formato Prometheus |
| **Grafana** | **http://localhost:3000** | usuário `admin` e a senha do `GRAFANA_ADMIN_PASSWORD`. Abre direto no dashboard "Media Escolar API — Observabilidade" |
| Prometheus | http://localhost:9090/targets | o target `media-escolar-api` deve aparecer `UP` |

Exemplo de uso da API:

```bash
curl -X POST http://localhost:8080/alunos -H "Content-Type: application/json" -d '{"nome":"Maria"}'
curl -X POST http://localhost:8080/alunos/1/notas -H "Content-Type: application/json" -d '{"nota1":8,"nota2":6}'
curl http://localhost:8080/alunos/1        # {"id":1,"nome":"Maria","nota1":8,"nota2":6,"media":7,"situacao":"Aprovado"}
```

Smoke test completo (health, versão e fluxo cadastro → notas → consulta): `./scripts/smoke-test.sh`. Ele precisa de `curl` e `jq`.

Para encerrar: `docker compose down`. Para apagar também os dados do banco, métricas e logs: `docker compose down -v`.

## Pipeline CI/CD + DevSecOps
Os workflows ficam em `.github/workflows/ci-cd.yml` e `.github/workflows/deploy.yml`. O Dependabot é configurado em `.github/dependabot.yml`.

```mermaid
flowchart LR
    C([Commit / PR<br/>na main]) --> SAST
    C --> DEP
    C --> BT

    subgraph CI [CI - todo push e PR]
        SAST[SAST<br/>CodeQL security-extended]
        DEP[Scan de dependências<br/>NuGet vulnerable +<br/>Trivy fs: vuln, segredos, IaC]
        BT[build-and-test<br/>dotnet format → testes + cobertura<br/>→ docker build → Trivy image<br/>→ e2e docker compose + screenshot]
    end

    T([Tag vX.Y.Z]) -.-> CD
    SAST --> G{Quality gate<br/>HIGH/CRITICAL = falha}
    DEP --> G
    BT --> G

    subgraph CD [CD - só em tags semver]
        P[publish<br/>push no GHCR]
        H[deploy homologação<br/>smoke test + rollback]
        A{{aprovação manual}}
        PR[deploy produção<br/>smoke test + rollback]
        R[release<br/>latest + GitHub Release]
        P --> H --> A --> PR --> R
    end

    G -->|tudo verde| P
    R --> O([Observabilidade<br/>Grafana: latência, erros,<br/>tráfego, recursos])
```

### CI (todo push/PR para `main` e toda tag)
Três jobs rodam em paralelo:

1. **`sast-codeql`: SAST.** O CodeQL analisa o código C# com o conjunto de regras `security-extended`. Os alertas vão para a aba *Security → Code scanning*.
2. **`scan-dependencias`: dependências, segredos e IaC.**
   - `dotnet list package --vulnerable --include-transitive` falha o job se houver pacote NuGet com vulnerabilidade **High ou Critical**.
   - `trivy fs` com os scanners `vuln,secret,misconfig` varre o repositório inteiro: dependências, segredos commitados por engano e más configurações no Dockerfile e no compose. Ele gera SARIF (aba *Security*) e tabela, e falha com HIGH/CRITICAL.
   - Os relatórios são publicados no artifact `relatorios-seguranca-dependencias`.
3. **`build-and-test`: qualidade, build e scan do contêiner.**
   1. Análise estática de estilo (`dotnet format`, com relatório `format-report.json`).
   2. Testes com cobertura (`dotnet test --collect:"XPlat Code Coverage"`).
   3. Build da imagem Docker.
   4. **Scan da imagem com Trivy** (`--ignore-unfixed`), **antes** de qualquer push. Uma CVE HIGH/CRITICAL com correção disponível barra o pipeline. O resultado vai para a aba *Security*.
   5. Teste end-to-end: `docker compose` (imagem buildada + PostgreSQL), `scripts/smoke-test.sh` e screenshot automático com Playwright.
   6. Evidências no artifact `evidencias-pipeline`.

**Quality gate:** o job `publish` depende (`needs`) dos três jobs acima. Se qualquer verificação de segurança encontrar algo HIGH/CRITICAL, nenhuma imagem é publicada nem implantada. Esse gate já barrou uma entrega real; veja o [post-mortem 1](#1-cves-high-na-imagem-base-barradas-pelo-quality-gate-04122026).

**Por que essas ferramentas?**
- **CodeQL:** é o SAST nativo do GitHub, gratuito para repositórios públicos. Não exige servidor nem token externo (como o SonarQube exigiria) e roda sem compilação (`build-mode: none`).
- **Trivy:** uma ferramenta cobre três exigências: dependências, contêiner e IaC/segredos. Ela roda pela imagem oficial com a versão fixada (`aquasec/trivy:0.77.0`), e não pela action de terceiros, para reduzir o risco de *supply chain* nas Actions.

### CD (tags semver `vX.Y.Z`)
1. **`publish`:** push da imagem já escaneada para o GHCR (`ghcr.io/enzoblousa/boletim-escolar`), com as tags `X.Y.Z`, `X.Y` e `sha-…`.
2. **`deploy-homologacao`:** deploy com docker compose no Environment `homologacao`, smoke test e rollback automático se falhar.
3. **`deploy-producao`:** o mesmo processo no Environment `producao`, que exige **aprovação manual** de um revisor.
4. **`release`:** promove a imagem para `latest` e cria a GitHub Release. Isso só acontece para versões que passaram nos dois ambientes.

**Rollback manual:** pelo workflow `Deploy` (`workflow_dispatch`), informando o ambiente e a versão.

## Observabilidade e telemetria

### Métricas (Prometheus)
A API expõe `/metrics` com o `prometheus-net.AspNetCore` (`UseHttpMetrics` + `MapMetrics`):

| Métrica | Tipo | Uso no dashboard |
|---|---|---|
| `http_request_duration_seconds` (labels `endpoint`, `method`, `code`) | histograma | **latência** (p50/p95/p99/média), **tráfego** (req/s) e **taxa de erros** (4xx/5xx) |
| `process_cpu_seconds_total`, `process_working_set_bytes`, `dotnet_total_memory_bytes`, `process_num_threads`, `dotnet_collection_count_total` | contador/gauge | **consumo de recursos** (CPU, memória, threads, GC) |
| `media_escolar_info{versao}` | gauge | versão em execução |
| `media_escolar_alunos_cadastrados_total` | contador | evento de negócio |
| `media_escolar_notas_registradas_total{situacao}` | contador | aprovados × reprovados |
| `media_escolar_notas_invalidas_total` | contador | tentativas de nota fora de 0–10 |

As rotas `/metrics` e `/health` ficam fora dos painéis para não distorcer latência e tráfego.

### Logs (Serilog → Alloy → Loki)
- Cada requisição gera **um log estruturado em JSON** (`UseSerilogRequestLogging`) com método, rota, status e tempo de resposta. Respostas 5xx e exceções saem com nível `Error`. `/metrics` e `/health` saem como `Debug` e não poluem o log.
- O Grafana Alloy (`observabilidade/alloy/config.alloy`) descobre os containers do projeto, lê o stdout e envia ao Loki com os labels `projeto`, `servico` e `container`.
- Exemplo de consulta no Grafana (Explore → Loki): `{servico="api"} | json | Properties_StatusCode >= 400`.

### Dashboard no Grafana
O dashboard está versionado em `observabilidade/grafana/dashboards/media-escolar.json` e é **provisionado automaticamente** junto com os datasources (`observabilidade/grafana/provisioning/`). Ele atualiza a cada 5s e mostra os últimos 15 minutos.

| Seção | Painéis |
|---|---|
| **Visão geral** | versão no ar, tráfego (req/s), taxa de erros (%), latência p95, alunos cadastrados |
| **Latência** | percentis p50/p95/p99 e média; p95 por rota |
| **Tráfego e erros** | req/s por rota, respostas por status HTTP, taxa de erros 4xx/5xx ao longo do tempo, eventos de negócio |
| **Recursos** | CPU (%), memória (working set + heap do GC), threads e coletas do GC |
| **Logs (Loki)** | respostas de erro extraídas dos logs (por rota e status, por minuto) e o fluxo de logs da API |

Para ver dados, rode `./scripts/gerar-trafego.sh`. O script mistura fluxos válidos com erros propositais (404 de aluno inexistente e 400 de nota inválida), e a taxa de erros reage em segundos.

## Testes
Os testes rodam localmente sem Docker e sem banco, porque os testes de integração usam EF Core InMemory:

```bash
dotnet test MediaEscolar.sln
```

São **11 testes automatizados**, todos rodando no CI:
- **Testes unitários** (`CalculadoraTests.cs`): cálculo da média, aprovação, reprovação e validação de notas inválidas.
- **Teste de regressão** (`CalculadoraTests.cs`): trava o valor exato da nota de corte (6.0) para a regra de aprovação.
- **Testes de integração/API** (`ApiIntegrationTests.cs`): fluxo completo via HTTP real (`WebApplicationFactory`): cadastro, registro de notas e consulta de média e situação, além de `/health` e `/version`.
- **Testes de observabilidade** (`ApiIntegrationTests.cs`):
  - `/metrics` expõe o histograma de latência por rota, as métricas de CPU/memória e a versão.
  - Uma nota inválida retorna 400 e incrementa `media_escolar_notas_invalidas_total`.
- **Smoke test** (`scripts/smoke-test.sh`): roda contra a imagem real com PostgreSQL, no CI e em cada deploy. É ele que decide o rollback.

## Segredos e configuração
Nenhuma senha fica no código:
- **Localmente:** o `.env` fica fora do git (o modelo está em `.env.example`) e guarda as senhas do PostgreSQL e do admin do Grafana. O compose **se recusa a subir** se elas estiverem vazias (`${VAR:?}`).
- **No pipeline:** Secrets e Variables dos Environments `homologacao` e `producao`, mais o `GITHUB_TOKEN` efêmero para o registry.
- **Verificação contínua:** o Trivy roda com o scanner `secret` em todo push, para detectar credenciais commitadas por engano.

## Versionamento e rollback
O versionamento é semântico, por tags git (`v1.0.0`, `v1.1.0`, `v1.2.0`, …). A tag é a fonte da verdade e se propaga para:
- a imagem no GHCR;
- as labels OCI;
- o assembly;
- o `GET /version`;
- a métrica `media_escolar_info`;
- as GitHub Releases.

```bash
git tag -a v1.2.0 -m "v1.2.0: descrição"
git push origin v1.2.0      # CI + gates → publish → homologação → (aprovação) produção → release
```

**Rollback automático** (`scripts/deploy.sh`):
1. Lê a versão no ar.
2. Sobe a nova versão.
3. Roda o smoke test.
4. Se o teste falhar, volta para a versão anterior e marca o job como falho, o que impede a promoção.

O ambiente de deploy é restaurado a partir da última Release antes do deploy. Assim, a nova versão sobe **por cima de um banco com dados**, como num servidor real.

**Rollback manual:**

```bash
gh workflow run deploy.yml -f ambiente=producao -f versao=1.1.1
```

## Análise de riscos

Probabilidade (P) e impacto (I): **A** = alto, **M** = médio, **B** = baixo.

| # | Risco | P | I | Mitigação implementada | Risco residual / próximo passo |
|---|---|:-:|:-:|---|---|
| R1 | Vulnerabilidade conhecida (CVE) na imagem base ou em dependência chegar à produção | A | A | Trivy na imagem antes do push, `dotnet list package --vulnerable`, gate HIGH/CRITICAL, `apk upgrade` no Dockerfile, Dependabot semanal | CVEs **sem** correção (`--ignore-unfixed`) não bloqueiam; ficam visíveis na aba Security para acompanhamento |
| R2 | Falha de segurança no código (injeção, desserialização etc.) | M | A | CodeQL `security-extended` em todo push/PR; EF Core com consultas parametrizadas | SAST não cobre falhas de lógica; revisão de código no PR |
| R3 | Vazamento de segredo (senha do banco/Grafana, token) | M | A | `.env` fora do git, `${VAR:?}` no compose, GitHub Environments/Secrets, Trivy `secret` scanner | Rotacionar credenciais se um alerta disparar |
| R4 | Release defeituosa derrubar produção | M | A | Homologação com estado antes de produção, smoke test, rollback automático, aprovação manual, `latest` só depois de produção | Ver [post-mortem 2](#2-release-v110-quebrada-por-mudança-de-schema-23102026) |
| R5 | Mudança de schema incompatível com o banco existente | M | A | Smoke test sobre banco com dados em homologação | Migrar de `EnsureCreated()` para migrations do EF Core |
| R6 | Degradação de latência ou aumento de erros sem ninguém perceber | M | M | Dashboard com latência p95/p99, taxa de erros 4xx/5xx, logs de erro por rota no Loki | Criar alertas no Grafana (ex.: p95 > 500 ms ou erros > 5% por 5 min) |
| R7 | Escalonamento de privilégio a partir do contêiner | B | A | Usuário não-root (`app`), imagem Alpine mínima, multi-stage sem SDK no runtime, socket do Docker montado como somente leitura só no Alloy | Rodar o Alloy com proxy de socket em produção real |
| R8 | Ataque à cadeia de suprimentos nas GitHub Actions | B | A | Trivy pela imagem oficial com versão fixada (não pela `trivy-action`), permissões mínimas por job (`permissions:`), Dependabot para as actions | Fixar actions por SHA |
| R9 | Perda de dados do banco | B | A | Volume Docker persistente; o rollback troca só a imagem da API | Backup agendado do PostgreSQL |

## Post-mortems

### 1. CVEs HIGH na imagem base barradas pelo quality gate (04/12/2026)

**Resumo:** no primeiro push da entrega A3 (PR #10), o pipeline **falhou de propósito**. O scan da imagem com o Trivy encontrou **7 vulnerabilidades HIGH** com correção disponível e impediu a publicação. Nenhuma imagem vulnerável chegou ao registry ou aos ambientes.

**Linha do tempo:**

| Hora | Evento |
|---|---|
| 14:31 | Push do commit `3142667` (observabilidade + DevSecOps), que dispara a [run #24](https://github.com/enzoblousa/boletim-escolar/actions/runs/47389361235). |
| ~14:34 | `build-and-test` ❌ no passo "Scan de vulnerabilidades da imagem (Trivy)". Os alertas aparecem na aba *Security* e no PR. CodeQL e scan de dependências passam. |
| 14:42 | Correção no commit `b8839a6` (`RUN apk upgrade --no-cache` no Dockerfile). |
| ~14:44 | [Run #25](https://github.com/enzoblousa/boletim-escolar/actions/runs/47389887570) ✅ em 2m07s. Os alertas foram marcados como *fixed*. |

**Causa raiz:** a imagem `mcr.microsoft.com/dotnet/aspnet:8.0-alpine` estava com o Alpine 3.24.4 desatualizado em relação aos patches já publicados: BusyBox (CVE-2026-140044) e várias CVEs do OpenSSL (`libcrypto3`/`libssl3`). A imagem base da Microsoft ainda não tinha sido reconstruída com esses pacotes.

**Correção:** `apk upgrade --no-cache` no estágio final do Dockerfile, antes de trocar para o usuário não-root. A imagem passa a receber os patches do Alpine a cada build.

**Lições aprendidas:**
- O gate funciona como previsto. Sem ele, a imagem vulnerável teria ido para o GHCR e para os ambientes, porque testes e e2e passavam.
- Uma imagem base "oficial" não significa imagem atualizada. Por isso o scan precisa rodar **na imagem final**, e não só nas dependências do código.
- O Dependabot (`docker`) agora abre PRs quando a imagem base muda.

### 2. Release `v1.1.0` quebrada por mudança de schema (23/10/2026)

**Resumo:** uma release com defeito proposital ([PR #3](https://github.com/enzoblousa/boletim-escolar/pull/3)) passou em todos os testes automatizados, mas falhou no smoke test em homologação. O **rollback automático** devolveu o ambiente à `1.0.1`, e a produção não foi tocada.

**Linha do tempo:**
1. A `v1.1.0` sobe em homologação, que já tinha dados da `1.0.1`.
2. O smoke test detecta `POST /alunos` retornando 500.
3. O deploy faz rollback automático para a `1.0.1` e o smoke test passa de novo.
4. O job termina com falha. `deploy-producao` e `release` ficam *skipped* ([run](https://github.com/enzoblousa/boletim-escolar/actions/runs/39965267691)).
5. O defeito é revertido na `main` ([PR #4](https://github.com/enzoblousa/boletim-escolar/pull/4)) e a `v1.1.1` vai para produção ([run](https://github.com/enzoblousa/boletim-escolar/actions/runs/39966956719)).

**Causa raiz:** a propriedade `Email` foi adicionada ao `Aluno` **sem migration**. Os testes InMemory e o e2e com banco vazio passavam, porque o `EnsureCreated()` cria a tabela já com a coluna. No banco de homologação, onde a tabela já existia, o `EnsureCreated()` não altera nada, e o resultado foi `42703: column "Email" of relation "alunos" does not exist`.

**Lições aprendidas:**
- Um ambiente **com estado** antes da produção pega o que os testes não pegam.
- A tag `latest` chegou a apontar para a versão defeituosa. Desde então, ela só é promovida depois de produção, no job `release`.
- Mudanças de schema devem usar migrations do EF Core. Isso continua como débito técnico (R5).
- Com a observabilidade da A3, esse tipo de falha também aparece no dashboard: o pico de 5xx em `/alunos` aparece no painel de taxa de erros e no log com nível `Error` no Loki.

## Evidências
- Execuções da pipeline: https://github.com/enzoblousa/boletim-escolar/actions
- Pipeline completo da `v1.2.0` (CodeQL → scans → build/test → publish → homologação → aprovação → produção → release): https://github.com/enzoblousa/boletim-escolar/actions/runs/47412635378
- Alertas de segurança (CodeQL e Trivy): aba *Security → Code scanning* do repositório
- Imagens publicadas: https://github.com/enzoblousa/boletim-escolar/pkgs/container/boletim-escolar
- Releases: https://github.com/enzoblousa/boletim-escolar/releases
- Histórico de deploys por ambiente: https://github.com/enzoblousa/boletim-escolar/deployments
- Artifacts de cada execução:
  - `evidencias-pipeline`: relatório do linter, `.trx`, cobertura e `screenshot-execucao.png`.
  - `relatorios-seguranca-dependencias`: SARIF e tabelas do Trivy, e relatório do NuGet.

## Conclusão
O Docker e o Docker Compose garantem que a aplicação e suas dependências rodam do mesmo jeito em qualquer máquina, no CI e nos ambientes de deploy.

Na A3, a esteira passou a tratar segurança como etapa obrigatória:
- **Código:** SAST com CodeQL.
- **Dependências:** scan do NuGet e do Trivy.
- **Contêiner:** scan da imagem com o Trivy.

Os três funcionam como quality gate antes de qualquer publicação. Esse gate já barrou uma imagem vulnerável em uso real.

A aplicação também passou a ser observável: métricas no Prometheus, logs estruturados no Loki e um dashboard no Grafana com latência, erros, tráfego e recursos, todos provisionados como código. O ciclo completo é: **commit → testes/SAST → build/scan → deploy com rollback → dados no dashboard**.
