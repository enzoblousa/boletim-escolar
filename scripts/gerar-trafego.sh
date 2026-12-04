#!/usr/bin/env bash
# Gera tráfego na API para popular o dashboard do Grafana (latência, tráfego, taxa de erros, recursos).
# Mistura requisições válidas com erros propositais (404 de aluno inexistente e 400 de nota inválida).
#
# Uso: scripts/gerar-trafego.sh [BASE_URL] [DURACAO_SEGUNDOS]
#   ex.: scripts/gerar-trafego.sh http://localhost:8080 120
set -uo pipefail

BASE_URL="${1:-http://localhost:8080}"
DURACAO="${2:-60}"
FIM=$((SECONDS + DURACAO))
total=0

echo "[trafego] gerando tráfego em ${BASE_URL} por ${DURACAO}s (Ctrl+C para parar)..."
while [ "$SECONDS" -lt "$FIM" ]; do
  # fluxo feliz: cadastra, registra notas aleatórias (aprovados e reprovados) e consulta
  id=$(curl -s -X POST "${BASE_URL}/alunos" -H "Content-Type: application/json" \
    -d "{\"nome\":\"Aluno ${RANDOM}\"}" | sed -n 's/.*"id":\([0-9]*\).*/\1/p')
  if [ -n "$id" ]; then
    n1=$((RANDOM % 11)); n2=$((RANDOM % 11))
    curl -s -o /dev/null -X POST "${BASE_URL}/alunos/${id}/notas" -H "Content-Type: application/json" \
      -d "{\"nota1\":${n1},\"nota2\":${n2}}"
    curl -s -o /dev/null "${BASE_URL}/alunos/${id}"
  fi
  curl -s -o /dev/null "${BASE_URL}/alunos"
  curl -s -o /dev/null "${BASE_URL}/version"
  total=$((total + 5))

  # ~1 em cada 5 iterações: erros de cliente propositais (aparecem no painel de taxa de erros)
  if [ $((RANDOM % 5)) -eq 0 ]; then
    curl -s -o /dev/null "${BASE_URL}/alunos/999999"
    [ -n "$id" ] && curl -s -o /dev/null -X POST "${BASE_URL}/alunos/${id}/notas" \
      -H "Content-Type: application/json" -d '{"nota1":11,"nota2":-1}'
    total=$((total + 2))
  fi
  sleep 0.2
done
echo "[trafego] fim: ~${total} requisições enviadas"
