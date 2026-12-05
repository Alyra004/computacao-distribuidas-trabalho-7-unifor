# Simulador de Busca P2P Não Estruturada

Implementação em C# (.NET 8) com threads dos algoritmos de busca **Flooding** e **Random Walk** em redes peer-to-peer não estruturadas, incluindo validação de topologia, respostas pelo caminho reverso salto a salto, modos CLI/benchmark e uma Web UI animada em tempo real.

## Pré-requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Executando os Testes

```bash
dotnet test
```

## Executando a Web UI ao Vivo (Grafo Animado + Gráfico Comparativo)

```bash
dotnet run --project src/P2PSearch.App
```

Abra `http://localhost:5050` no seu navegador para:
- Carregar, colar ou enviar topologias `.cfg`, `.json` ou `.yaml` (e visualizar erros de validação em topologias inválidas como `invalid-partitioned.cfg`).
- Clicar em qualquer nó no canvas para alternar seu estado entre **Online / Offline** em tempo real.
- Executar buscas **Flooding** ou **Random Walk** com pacotes de consulta/resposta animados ao vivo e rastreamento de eventos passo a passo.
- Comparar **Flooding vs. Random Walk** em múltiplas execuções para visualizar o não determinismo e a contagem de mensagens.

## Modo CLI

```bash
dotnet run --project src/P2PSearch.App -- cli topologies/small-12.cfg n1 r19 6 flooding --trace
dotnet run --project src/P2PSearch.App -- cli topologies/small-12.cfg n1 r19 6 random_walk --runs 5
```

## Modo Benchmark (Tabelas e CSV para Slides)

```bash
dotnet run --project src/P2PSearch.App -- benchmark --trials 20 --output benchmark-results.csv
```

## Regras de Topologia Verificadas no Carregamento

1. **Conectividade total**: Todo nó deve ser alcançável a partir de qualquer outro nó (sem partições ou ilhas).
2. **Limites de vizinhos**: A quantidade de vizinhos de cada nó deve estar dentro de `[min_neighbors, max_neighbors]`.
3. **Recursos não vazios**: Todo nó deve possuir pelo menos um recurso.
4. **Sem auto-laços**: Nenhuma aresta pode conectar um nó a si mesmo.
