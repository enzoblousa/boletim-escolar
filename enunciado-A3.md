# Avaliação A3 — Projeto Fase 3

**Pipeline Completo, DevSecOps e Observabilidade (Apresentação Final)**

- **Data:** 10/12

## Entregas Esperadas

### 1. Pipeline DevSecOps Completo

Pipeline de CI/CD com etapas automatizadas de segurança:

- Segurança estática (SAST), por exemplo SonarQube ou Trivy.
- Escaneamento de vulnerabilidades em dependências.
- Escaneamento de vulnerabilidades em contêineres.

### 2. Stack de Observabilidade & Telemetria

- Aplicação instrumentada, enviando logs e métricas.
- Dashboard funcional no Grafana exibindo:
  - Latência
  - Taxa de erros
  - Tráfego
  - Consumo de recursos

### 3. Documentação Técnica Completa

`README.md` detalhado contendo:

- Arquitetura da solução
- Diagrama do pipeline
- Instruções para execução local
- Relatório simplificado de análise de riscos / post-mortem

### 4. Apresentação e Demonstração ao Vivo (Live Demo)

A equipe demonstra, em tempo real, uma alteração no código acionando o pipeline completo:

**Commit → Testes/SAST → Build/Deploy → Visualização dos dados no Dashboard**

## Checklist

- [ ] SAST no pipeline (SonarQube/Trivy)
- [ ] Scan de dependências
- [ ] Scan de contêineres
- [ ] Logs e métricas da aplicação
- [ ] Dashboard Grafana: latência, erros, tráfego, recursos
- [ ] README: arquitetura, diagrama do pipeline, execução local, análise de riscos/post-mortem
- [ ] Live demo: commit → testes/SAST → build/deploy → dashboard
