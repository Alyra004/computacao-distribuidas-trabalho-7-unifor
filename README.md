# Simulador de Busca P2P Não Estruturada

Implementação em C# (.NET 8) com threads dos algoritmos de busca **Flooding** e **Random Walk** em redes peer-to-peer não estruturadas, incluindo validação de topologia, respostas pelo caminho reverso salto a salto, modos CLI/benchmark e uma Web UI animada em tempo real.

## Pré-requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Python 3](https://www.python.org/downloads/) com `matplotlib` (opcional, para gerar os gráficos PNG a partir do CSV)

## Executando os Testes

```bash
dotnet test
```

## Executando a Web UI ao Vivo (Grafo Animado + Gráfico Comparativo)

```bash
dotnet run --project src/P2PSearch.App
```

Abra `http://localhost:5050` no seu navegador para:
- Carregar, colar ou enviar topologias `.json` (ou `.cfg`/`.yaml`) e visualizar erros de validação em topologias inválidas como `invalid-partitioned.json`.
- Clicar em qualquer nó no canvas para alternar seu estado entre **Online / Offline** em tempo real.
- Executar buscas **Flooding** ou **Random Walk** com pacotes de consulta/resposta animados ao vivo e rastreamento de eventos passo a passo.
- Comparar **Flooding vs. Random Walk** em múltiplas execuções para visualizar o não determinismo e a contagem de mensagens.

## Modo CLI

```bash
dotnet run --project src/P2PSearch.App -- cli topologies/small-12.json n1 r19 6 flooding --trace
dotnet run --project src/P2PSearch.App -- cli topologies/small-12.json n1 r19 6 random_walk --runs 5
```

## Modo Benchmark (Tabelas e CSV para Slides)

```bash
dotnet run --project src/P2PSearch.App -- benchmark --trials 20 --output results/csvs/benchmark-results.csv
```

Para gerar os gráficos PNG em ambiente isolado (`.venv`):

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r scripts/requirements.txt
.\.venv\Scripts\python.exe scripts/generate_charts.py
```

Os artefatos experimentais usados nos slides ficam organizados na pasta `results/`:
- `results/csvs/benchmark-results.csv`: relatório CSV gerado pelo modo `benchmark` (pronto para importação no Google Sheets / Google Slides).
- `results/images/`: gráficos comparativos em PNG gerados automaticamente por `scripts/generate_charts.py` (prontos para inserção no Google Slides):
  - `results/images/mensagens-flooding-vs-randomwalk.png`
  - `results/images/taxa-sucesso-flooding-vs-randomwalk.png`
  - `results/images/nos-envolvidos-flooding-vs-randomwalk.png`
  - `results/images/variancia-randomwalk-execucoes.png`

### Cenários Avaliados no Benchmark

O comando `benchmark` executa **Flooding** (1 execução determinística por cenário) e **Random Walk** (`--trials N` execuções por cenário) nos seguintes 10 cenários:
- `small-12 (mid)` — `small-12.json`: `n1` buscando `r12`, `TTL=4`
- `small-12 (far)` — `small-12.json`: `n1` buscando `r19`, `TTL=6`
- `ring-12 (short TTL)` — `ring-12.json`: `n1` buscando `r7`, `TTL=4`
- `ring-12 (full TTL)` — `ring-12.json`: `n1` buscando `r7`, `TTL=12`
- `dense-16 (TTL=3)` — `dense-16.json`: `n1` buscando `r24`, `TTL=3`
- `dense-16 (TTL=6)` — `dense-16.json`: `n1` buscando `r24`, `TTL=6`
- `medium-24 (TTL=4)` — `medium-24.json`: `n1` buscando `r14`, `TTL=4`
- `medium-24 (TTL=10)` — `medium-24.json`: `n1` buscando `r14`, `TTL=10`
- `large-100 (TTL=4)` — `large-100.json`: `n1` buscando `r58`, `TTL=4`
- `large-100 (TTL=12)` — `large-100.json`: `n1` buscando `r58`, `TTL=12`

### Colunas do CSV (`benchmark-results.csv`)

Cada linha do CSV exportado contém as seguintes 17 colunas:

| Coluna | Descrição |
| :--- | :--- |
| `topology` | Nome do cenário e topologia avaliada |
| `num_nodes` | Quantidade total de nós na topologia |
| `min_neighbors` | Grau mínimo configurado na topologia |
| `max_neighbors` | Grau máximo configurado na topologia |
| `origin_node` | Nó de origem que iniciou a busca |
| `resource_id` | Identificador do recurso buscado |
| `ttl` | Time-To-Live inicial da consulta |
| `flooding_messages` | Total de mensagens trocadas no **Flooding** |
| `flooding_nodes` | Total de nós envolvidos no **Flooding** |
| `flooding_hit_rate` | Taxa de sucesso (%) do **Flooding** |
| `rw_trials` | Quantidade de execuções do **Random Walk** |
| `rw_avg_messages` | Média de mensagens trocadas no **Random Walk** |
| `rw_min_messages` | Mínimo de mensagens em uma execução do **Random Walk** |
| `rw_max_messages` | Máximo de mensagens em uma execução do **Random Walk** |
| `rw_avg_nodes` | Média de nós envolvidos no **Random Walk** |
| `rw_hit_rate` | Taxa de sucesso (%) do **Random Walk** |
| `rw_trial_messages` | Lista de mensagens por execução separada por `;` |

## Resultados Experimentais (Flooding vs. Random Walk)

### Resumo das Topologias de Entrada (`.json`)

| Topologia | Nós | Arestas | Grau (`min–max`) | Grau Médio | Recursos |
| :--- | ---: | ---: | :---: | ---: | ---: |
| `small-12.json` | 12 | 20 | 2–4 | 3,33 | 24 (`r1`–`r24`) |
| `ring-12.json` | 12 | 12 | 2–2 | 2,00 | 12 (`r1`–`r12`) |
| `dense-16.json` | 16 | 34 | 3–5 | 4,25 | 32 (`r1`–`r32`) |
| `medium-24.json` | 24 | 34 | 2–4 | 2,83 | 24 (`r1`–`r24`) |
| `large-100.json` | 100 | 175 | 3–5 | 3,50 | 100 (`r1`–`r100`) |

### Tabela Comparativa dos Testes (`--trials 20`)

Dados extraídos diretamente de `results/csvs/benchmark-results.csv`:

| Cenário | Nós | Grau | Origem -> Recurso | TTL | Flooding Msgs | Flooding Nós | Flooding Acerto | RandomWalk Média (Min–Max) | RandomWalk Nós Médios | RandomWalk Acerto |
| :--- | ---: | :---: | :--- | ---: | ---: | ---: | :---: | :---: | ---: | ---: |
| `small-12 (mid)` | 12 | 2–4 | `n1 -> r12` | 4 | 29 | 12 | 100% | 4,20 (4–8) | 3,65 | 45,0% |
| `small-12 (far)` | 12 | 2–4 | `n1 -> r19` | 6 | 30 | 12 | 100% | 6,40 (6–10) | 5,30 | 20,0% |
| `ring-12 (short TTL)` | 12 | 2–2 | `n1 -> r7` | 4 | 8 | 9 | 0% | 4,00 (4–4) | 3,55 | 0,0% |
| `ring-12 (full TTL)` | 12 | 2–2 | `n1 -> r7` | 12 | 18 | 12 | 100% | 12,90 (12–18) | 5,30 | 25,0% |
| `dense-16 (TTL=3)` | 16 | 3–5 | `n1 -> r24` | 3 | 47 | 16 | 100% | 3,05 (3–4) | 3,80 | 5,0% |
| `dense-16 (TTL=6)` | 16 | 3–5 | `n1 -> r24` | 6 | 43 | 16 | 100% | 6,30 (6–10) | 5,45 | 15,0% |
| `medium-24 (TTL=4)` | 24 | 2–4 | `n1 -> r14` | 4 | 29 | 20 | 100% | 4,00 (4–4) | 4,00 | 10,0% |
| `medium-24 (TTL=10)` | 24 | 2–4 | `n1 -> r14` | 10 | 34 | 22 | 100% | 9,20 (4–14) | 6,90 | 25,0% |
| `large-100 (TTL=4)` | 100 | 3–5 | `n1 -> r58` | 4 | 79 | 47 | 100% | 4,00 (4–4) | 4,45 | 0,0% |
| `large-100 (TTL=12)` | 100 | 3–5 | `n1 -> r58` | 12 | 251 | 100 | 100% | 11,70 (6–16) | 8,45 | 20,0% |

### Gráficos Comparativos

![Mensagens Trocadas: Flooding vs. RandomWalk](results/images/mensagens-flooding-vs-randomwalk.png)

![Taxa de Sucesso: Flooding vs. RandomWalk](results/images/taxa-sucesso-flooding-vs-randomwalk.png)

![Nós Envolvidos: Flooding vs. RandomWalk](results/images/nos-envolvidos-flooding-vs-randomwalk.png)

![Não Determinismo do RandomWalk por Execução](results/images/variancia-randomwalk-execucoes.png)

## Regras de Topologia Verificadas no Carregamento

1. **Conectividade total**: Todo nó deve ser alcançável a partir de qualquer outro nó (sem partições ou ilhas).
2. **Limites de vizinhos**: A quantidade de vizinhos de cada nó deve estar dentro de `[min_neighbors, max_neighbors]`.
3. **Recursos não vazios**: Todo nó deve possuir pelo menos um recurso.
4. **Sem auto-laços**: Nenhuma aresta pode conectar um nó a si mesmo.
